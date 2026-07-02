using System.Text;

namespace ZPL_PRINTER
{
    /// <summary>
    /// Generador de ZPL según documentación Zebra.
    /// 203 DPI = 8 puntos/mm. Referencia: ZPL II Programming Guide.
    ///
    /// IMPORTANTE (Gainscha GS-2406T): la emulación ZPL de Gainscha no soporta
    /// bien ^FT (posición por línea base) ni ^FB (bloque de texto con salto de
    /// línea automático). Por eso aquí se usa únicamente ^FO (origen esquina
    /// superior izquierda) y el salto de línea del nombre se calcula en C#.
    /// </summary>
    public static class ZplLabelGenerator
    {
        private const int DOTS_PER_MM = 8; // 203 DPI estándar

        /// <summary>
        /// Convierte milímetros a puntos (dots) para impresoras 203 DPI.
        /// </summary>
        public static int MmToDots(int mm) => mm * DOTS_PER_MM;

        /// <summary>
        /// Genera el ZPL completo para una etiqueta de precio 70x40mm.
        /// Diseño: nombre producto | precio | unidad | código barras | PLU | fecha.
        /// </summary>
        public static string GenerarEtiquetaPrecio(
            int anchoMm,
            int altoMm,
            int copias,
            string nombreProducto,
            string precio,
            string precioUnidad,
            string unidadMedida,
            string codigoBarras,
            string plu)
        {
            int pw = MmToDots(anchoMm);   // 70mm -> 560 dots
            int ll = MmToDots(altoMm);    // 40mm -> 320 dots
            int margen = 16;

            // Nombre en máximo 2 líneas (salto de línea manual, sin ^FB)
            var lineasNombre = PartirEnLineas(LimpiarZpl(nombreProducto), maxChars: 30, maxLineas: 2);

            var sb = new StringBuilder();

            // Envoltorio verificado en la GS-2406T: sin ^MN/^MMT y ^PQn,0,1,Y
            // la emulación descarta el formato completo sin imprimir nada.
            // ^MNM = sensado por MARCA NEGRA (el material es "etiqueta con marcas",
            // igual que la preferencia usada en Bartender). Con ^MNW (gap) el
            // contenido se corre hacia la parte inferior de la etiqueta.
            sb.Append("^XA^MNM");
            sb.AppendFormat("^PW{0}^LL{1}^LH0,0^MMT^CI28", pw, ll);

            // Nombre producto (franja amarilla superior) - hasta 2 líneas
            int yNombre = 16;
            foreach (var linea in lineasNombre)
            {
                sb.AppendFormat("^FO{0},{1}^A0N,40,30^FD{2}^FS", margen, yNombre, linea);
                yNombre += 46;
            }

            // Precio principal - grande, a la izquierda
            sb.AppendFormat("^FO{0},140^A0N,80,76^FD{1}^FS", margen, LimpiarZpl(precio));

            // Unidad de medida y precio por unidad - a la derecha
            sb.AppendFormat("^FO410,142^A0N,32,30^FD{0}^FS", LimpiarZpl(unidadMedida));
            sb.AppendFormat("^FO420,186^A0N,32,30^FD{0}^FS", LimpiarZpl(precioUnidad));

            // Código de barras EAN-13 (^BE) con línea interpretativa.
            // Se envían 12 dígitos; la impresora calcula el dígito de control.
            sb.Append("^BY3,3,45");
            sb.AppendFormat("^FO40,225^BEN,45,Y,N^FD{0}^FS", DatosEan13(codigoBarras));

            // PLU - derecha, a la altura del código de barras
            sb.AppendFormat("^FO390,237^A0N,30,28^FD{0}^FS", LimpiarZpl(plu));

            // Fecha - esquina inferior derecha
            sb.AppendFormat("^FO415,290^A0N,20,18^FD{0:dd/MM/yy HH:mm}^FS", DateTime.Now);

            // Cantidad de copias (formato completo ^PQq,0,1,Y requerido por la GS-2406T)
            sb.AppendFormat("^PQ{0},0,1,Y^XZ", Math.Max(1, copias));

            return sb.ToString();
        }

        /// <summary>
        /// Genera ZPL de demo para etiqueta 70x40mm (contenido fijo de prueba).
        /// </summary>
        public static string GenerarEtiquetaDemo(int anchoMm, int altoMm, int copias)
        {
            return GenerarEtiquetaPrecio(
                anchoMm, altoMm, copias,
                nombreProducto: "TEXTOS MUY LARGO QUE NECESITA SALTO DE LINEA X 750",
                precio: "$ 187.850",
                precioUnidad: "$ 5,9",
                unidadMedida: "GRAMO",
                codigoBarras: "7702002045787",
                plu: "PLU 0017292"
            );
        }

        /// <summary>
        /// Parte un texto en líneas por palabras, sin exceder maxChars por línea.
        /// Si el texto no cabe en maxLineas, se trunca.
        /// </summary>
        private static List<string> PartirEnLineas(string texto, int maxChars, int maxLineas)
        {
            var lineas = new List<string>();
            if (string.IsNullOrWhiteSpace(texto)) return lineas;

            var actual = new StringBuilder();
            foreach (var palabra in texto.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (actual.Length == 0)
                {
                    actual.Append(palabra.Length <= maxChars ? palabra : palabra[..maxChars]);
                }
                else if (actual.Length + 1 + palabra.Length <= maxChars)
                {
                    actual.Append(' ').Append(palabra);
                }
                else
                {
                    lineas.Add(actual.ToString());
                    if (lineas.Count == maxLineas) return lineas;
                    actual.Clear();
                    actual.Append(palabra.Length <= maxChars ? palabra : palabra[..maxChars]);
                }
            }
            if (actual.Length > 0 && lineas.Count < maxLineas) lineas.Add(actual.ToString());
            return lineas;
        }

        /// <summary>
        /// Elimina caracteres de control ZPL (^ y ~) del texto.
        /// ZPL no usa escape con backslash: la forma segura es no enviarlos.
        /// </summary>
        private static string LimpiarZpl(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return "";
            return texto.Replace("^", "").Replace("~", "");
        }

        /// <summary>
        /// Prepara el dato para EAN-13 (^BE): deja solo dígitos y toma los
        /// primeros 12 (si viene el código completo de 13, se descarta el
        /// dígito de control: la impresora lo recalcula).
        /// No se usan códigos de invocación (&gt;;) porque la emulación
        /// Gainscha no los soporta de forma fiable.
        /// </summary>
        private static string DatosEan13(string dato)
        {
            if (string.IsNullOrEmpty(dato)) return "";
            var sb = new StringBuilder();
            foreach (char c in dato)
                if (char.IsDigit(c)) sb.Append(c);
            string digitos = sb.ToString();
            return digitos.Length > 12 ? digitos[..12] : digitos;
        }
    }
}

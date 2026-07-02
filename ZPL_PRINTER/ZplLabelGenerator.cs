using System.Text;

namespace ZPL_PRINTER
{
    /// <summary>
    /// Generador de ZPL según documentación Zebra.
    /// 203 DPI = 8 puntos/mm. Referencia: ZPL II Programming Guide.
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
        /// Diseño: nombre producto | precio | código barras | PLU | fecha.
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
            int pw = MmToDots(anchoMm);
            int ll = MmToDots(altoMm);

            // Coordenadas en puntos (203 DPI). 70x40mm = 560x320 dots.
            // Distribución según diseño: nombre | precio | gramo | código | PLU | fecha
            var sb = new StringBuilder();

            sb.Append("^XA");
            sb.Append("^MNW");  // Media Web/Gap - etiquetas con espacio (crítico para ^LL)
            sb.AppendFormat("^PW{0}^LL{1}^LH0,0^MMT^CI28", pw, ll);

            // Nombre producto - Y=82 (10mm)
            sb.AppendFormat("^FT20,82^A0N,42,41^FB{0},2,0,L^FD{1}^FS", pw - 40, EscaparZpl(nombreProducto));

            // Precio principal - Y=220 (27.5mm)
            sb.AppendFormat("^FT5,220^A0N,90,91^FB{0},1,23,C^FD{1}^FS", (int)(pw * 0.7), EscaparZpl(precio));

            // Gramo / unidad - Y=160, 200
            sb.AppendFormat("^FT{0},160^A0N,30,30^FB150,1,23,C^FD{1}^FS", pw - 160, EscaparZpl(unidadMedida));
            sb.AppendFormat("^FT{0},200^A0N,30,30^FB150,1,23,C^FD{1}^FS", pw - 160, EscaparZpl(precioUnidad));

            // Código de barras - Y=270
            sb.Append("^BY3,3,39");
            sb.AppendFormat("^FT30,270^BCN,,Y,N^FD{0}^FS", EscaparZpl(codigoBarras));

            // PLU - Y=260
            sb.AppendFormat("^FT{0},260^A0N,30,30^FD{1}^FS", pw - 180, EscaparZpl(plu));

            // Fecha - Y=295
            sb.AppendFormat("^FT{0},295^A0N,18,17^FD{1:dd/MM/yy HH:mm}^FS", pw - 115, DateTime.Now);

            // Cantidad de copias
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
                codigoBarras: ">;7702002045787",
                plu: "PLU 0017292"
            );
        }

        private static string EscaparZpl(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return "";
            return texto
                .Replace("\\", "\\\\")
                .Replace("^", "\\^")
                .Replace("~", "\\~")
                .Replace("_", "\\_");
        }
    }
}

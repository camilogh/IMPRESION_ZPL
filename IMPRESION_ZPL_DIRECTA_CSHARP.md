# Impresión directa ZPL desde C# (RAW / Winspool)

Guía técnica para implementar impresión de etiquetas **ZPL** enviando datos
**RAW** al spooler de Windows, sin depender del driver gráfico ni de librerías
externas. Al terminar, tu aplicación podrá imprimir la etiqueta de precio
70×40 mm que se muestra en `preview_v1.png`.

Validado físicamente en una **Gainscha GS-2406T** (203 DPI) con etiquetas de
cartón de **marca negra** ("etiqueta con marcas"). Aplica igual a impresoras
Zebra y a cualquier térmica con emulación ZPL.

---

## 1. Conceptos previos

### 1.1 ¿Qué es ZPL?

ZPL (Zebra Programming Language) es un lenguaje de comandos en texto plano. Una
etiqueta es una cadena que empieza con `^XA` y termina con `^XZ`. Ejemplo mínimo:

```
^XA^FO50,50^A0N,40,40^FDHola Mundo^FS^XZ
```

### 1.2 ¿Por qué "RAW" y no impresión normal?

Si imprimes con `System.Drawing.Printing` o el diálogo normal de Windows, el
**driver gráfico** convierte tu contenido en un mapa de bits y lo rasteriza. La
impresora nunca "ve" tus comandos ZPL: recibiría la cadena `^XA...^XZ` como si
fuera texto a dibujar, y saldría impresa literalmente.

La solución es enviar los bytes **RAW** (sin procesar) directamente a la cola de
impresión mediante la API `winspool.drv` de Windows. Así la impresora recibe el
ZPL tal cual y lo interpreta.

### 1.3 Unidades: milímetros a puntos (dots)

A **203 DPI** hay **8 dots por milímetro**. Toda coordenada y tamaño en ZPL va
en dots:

| Medida         | mm | dots (× 8) |
|----------------|----|------------|
| Ancho etiqueta | 70 | 560        |
| Alto etiqueta  | 40 | 320        |

Fórmula: `dots = mm * 8`. Si tu impresora es de 300 DPI, usa `× 12`.

---

## 2. La clase RawPrinterHelper

Esta es la pieza central: encapsula las llamadas P/Invoke a `winspool.drv`.
Cópiala tal cual a tu proyecto. No requiere paquetes NuGet.

```csharp
using System;
using System.Runtime.InteropServices;

namespace TuApp.Impresion
{
    /// <summary>
    /// Envía datos RAW (ZPL, EPL, etc.) directamente al spooler de Windows,
    /// evitando el procesamiento del driver gráfico.
    /// </summary>
    public static class RawPrinterHelper
    {
        // Estructura que describe el documento a la cola de impresión.
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private class DOCINFOA
        {
            [MarshalAs(UnmanagedType.LPStr)] public string pDocName;
            [MarshalAs(UnmanagedType.LPStr)] public string pOutputFile;
            [MarshalAs(UnmanagedType.LPStr)] public string pDataType;
        }

        [DllImport("winspool.Drv", EntryPoint = "OpenPrinterA", SetLastError = true,
            CharSet = CharSet.Ansi, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool OpenPrinter(
            [MarshalAs(UnmanagedType.LPStr)] string szPrinter, out IntPtr phPrinter, IntPtr pd);

        [DllImport("winspool.Drv", EntryPoint = "ClosePrinter", SetLastError = true,
            ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool ClosePrinter(IntPtr phPrinter);

        [DllImport("winspool.Drv", EntryPoint = "StartDocPrinterA", SetLastError = true,
            CharSet = CharSet.Ansi, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool StartDocPrinter(
            IntPtr hPrinter, int level, [In, MarshalAs(UnmanagedType.LPStruct)] DOCINFOA di);

        [DllImport("winspool.Drv", EntryPoint = "EndDocPrinter", SetLastError = true,
            ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool EndDocPrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "StartPagePrinter", SetLastError = true,
            ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool StartPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "EndPagePrinter", SetLastError = true,
            ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool EndPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "WritePrinter", SetLastError = true,
            ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool WritePrinter(
            IntPtr hPrinter, IntPtr pBytes, int dwCount, out int dwWritten);

        /// <summary>
        /// Envía una cadena de comandos (ZPL) a la impresora indicada.
        /// </summary>
        /// <param name="printerName">Nombre exacto de la impresora instalada en Windows.</param>
        /// <param name="zpl">Comandos ZPL a enviar.</param>
        /// <returns>true si se escribieron todos los bytes.</returns>
        /// <exception cref="System.ComponentModel.Win32Exception">Si falla la API de Windows.</exception>
        public static bool Send(string printerName, string zpl)
        {
            // El ZPL viaja como bytes ANSI (1 byte por carácter).
            IntPtr pBytes = Marshal.StringToCoTaskMemAnsi(zpl);
            int dwCount = zpl.Length;

            var di = new DOCINFOA
            {
                pDocName = "Etiqueta ZPL",
                pDataType = "RAW"   // CLAVE: indica al spooler que NO procese los datos.
            };

            bool ok = false;
            try
            {
                if (!OpenPrinter(printerName, out IntPtr hPrinter, IntPtr.Zero))
                    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());

                try
                {
                    if (StartDocPrinter(hPrinter, 1, di))
                    {
                        if (StartPagePrinter(hPrinter))
                        {
                            ok = WritePrinter(hPrinter, pBytes, dwCount, out int written)
                                 && written == dwCount;
                            EndPagePrinter(hPrinter);
                        }
                        EndDocPrinter(hPrinter);
                    }

                    if (!ok)
                        throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                }
                finally
                {
                    ClosePrinter(hPrinter);
                }
            }
            finally
            {
                Marshal.FreeCoTaskMem(pBytes);   // Siempre liberar la memoria no administrada.
            }

            return ok;
        }
    }
}
```

> **Nota sobre codificación:** `StringToCoTaskMemAnsi` usa la página de códigos
> ANSI del sistema. Para etiquetas con acentos/ñ, incluye `^CI28` en el ZPL
> (UTF-8) y, si tu impresora lo soporta, envía bytes UTF-8. Para la etiqueta de
> ejemplo (mayúsculas sin tildes) ANSI es suficiente.

---

## 3. Listar impresoras instaladas

Para poblar un `ComboBox` con las impresoras del sistema:

```csharp
using System.Drawing.Printing;

foreach (string nombre in PrinterSettings.InstalledPrinters)
    cmbImpresoras.Items.Add(nombre);

// Seleccionar la predeterminada, si existe:
var def = new PrinterSettings().PrinterName;
if (cmbImpresoras.Items.Contains(def))
    cmbImpresoras.SelectedItem = def;
```

El nombre que elijas es exactamente el que pasarás a `RawPrinterHelper.Send`.

---

## 4. Generar el ZPL de la etiqueta (preview_v1.png)

### 4.1 Anatomía de los comandos usados

| Comando            | Qué hace                                                            |
|--------------------|---------------------------------------------------------------------|
| `^XA` … `^XZ`      | Inicio / fin del formato de etiqueta.                               |
| `^MNM`             | Modo de sensor de medios = **marca negra** (black mark).            |
| `^PW560`           | Print Width: ancho del área imprimible en dots (70 mm).             |
| `^LL320`           | Label Length: alto de la etiqueta en dots (40 mm).                  |
| `^LH0,0`           | Label Home: origen de coordenadas (esquina superior izquierda).     |
| `^MMT`             | Media Mode = Tear-off (corte manual).                               |
| `^CI28`            | Codificación de caracteres UTF-8.                                   |
| `^FOx,y`           | Field Origin: posición (x,y) en dots desde el origen.               |
| `^A0N,alto,ancho`  | Fuente escalable 0, orientación Normal, alto y ancho en dots.       |
| `^FD … ^FS`        | Field Data (el texto/dato) y Field Separator (fin del campo).       |
| `^BY ancho,ratio,alto` | Valores por defecto del código de barras.                       |
| `^BEN,alto,Y,N`    | Código de barras **EAN-13**, Normal, altura, con línea legible.     |
| `^PQn,0,1,Y`       | Print Quantity: n copias.                                           |

> **⚠️ Compatibilidad crítica (emulación ZPL no-Zebra, p. ej. Gainscha):**
> - Usa **solo `^FO`** para posicionar. `^FT` (posición por línea base) y
>   `^FB` (bloque con salto de línea automático) **no funcionan** en muchas
>   emulaciones: el formato entero se descarta y no imprime nada.
> - El envoltorio `^MN...`, `^MMT` y la forma completa `^PQn,0,1,Y` son
>   **obligatorios**; omitirlos hace que la etiqueta no salga.
> - Los saltos de línea de texto se calculan en C# (ver §4.3), no con `^FB`.
> - En impresoras **Zebra reales** `^FT`/`^FB` sí funcionan; este subconjunto
>   conservador funciona en **ambas**.

### 4.2 El ZPL exacto de la etiqueta

Esta cadena produce `preview_v1.png`:

```
^XA^MNM^PW560^LL320^LH0,0^MMT^CI28
^FO16,16^A0N,40,30^FDTEXTOS MUY LARGO QUE^FS
^FO16,62^A0N,40,30^FDNECESITA SALTO DE LINEA X 750^FS
^FO16,140^A0N,80,76^FD$ 187.850^FS
^FO410,142^A0N,32,30^FDGRAMO^FS
^FO420,186^A0N,32,30^FD$ 5,9^FS
^BY3,3,45^FO40,225^BEN,45,Y,N^FD770200204578^FS
^FO390,237^A0N,30,28^FDPLU 0017292^FS
^FO415,290^A0N,20,18^FD02/07/26 10:00^FS
^PQ1,0,1,Y^XZ
```

(En tu código va todo en una sola línea, sin los saltos que aquí se muestran
por claridad.)

**Mapa de posiciones (dots):**

```
 (0,0)                                                    (560,0)
   +--------------------------------------------------------+
   | TEXTOS MUY LARGO QUE            [FranjaAmarilla]        |  y=16
   | NECESITA SALTO DE LINEA X 750                           |  y=62
   |                                                         |
   |  $ 187.850                          GRAMO               |  y=140/142
   |                                     $ 5,9               |  y=186
   |  |||||| ||| || |||||                PLU 0017292         |  y=225/237
   |  7 702002 045784                                        |
   |                                        02/07/26 10:00   |  y=290
   +--------------------------------------------------------+
 (0,320)                                                 (560,320)
```

> **Sobre el EAN-13:** se envían **12 dígitos** (`770200204578`); la impresora
> calcula automáticamente el 13.º dígito de control (aquí `4`), por eso el
> código escaneado será `7702002045784`. Si necesitas Code 128 en lugar de
> EAN-13, cambia `^BEN,45,Y,N` por `^BCN,45,Y,N` y envía el dato completo.

### 4.3 Generador reutilizable en C#

Clase que arma el ZPL con datos variables y parte el nombre largo en 2 líneas
(sin depender de `^FB`):

```csharp
using System.Text;

namespace TuApp.Impresion
{
    public static class ZplLabelGenerator
    {
        private const int DOTS_PER_MM = 8; // 203 DPI

        public static int MmToDots(int mm) => mm * DOTS_PER_MM;

        public static string GenerarEtiquetaPrecio(
            int anchoMm, int altoMm, int copias,
            string nombreProducto, string precio, string precioUnidad,
            string unidadMedida, string codigoBarras, string plu)
        {
            int pw = MmToDots(anchoMm);   // 70 -> 560
            int ll = MmToDots(altoMm);    // 40 -> 320
            int margen = 16;

            var lineas = PartirEnLineas(Limpiar(nombreProducto), maxChars: 30, maxLineas: 2);

            var sb = new StringBuilder();
            sb.Append("^XA^MNM");
            sb.AppendFormat("^PW{0}^LL{1}^LH0,0^MMT^CI28", pw, ll);

            // Nombre (hasta 2 líneas)
            int y = 16;
            foreach (var linea in lineas)
            {
                sb.AppendFormat("^FO{0},{1}^A0N,40,30^FD{2}^FS", margen, y, linea);
                y += 46;
            }

            // Precio grande
            sb.AppendFormat("^FO{0},140^A0N,80,76^FD{1}^FS", margen, Limpiar(precio));

            // Unidad y precio por unidad (derecha)
            sb.AppendFormat("^FO410,142^A0N,32,30^FD{0}^FS", Limpiar(unidadMedida));
            sb.AppendFormat("^FO420,186^A0N,32,30^FD{0}^FS", Limpiar(precioUnidad));

            // Código de barras EAN-13
            sb.Append("^BY3,3,45");
            sb.AppendFormat("^FO40,225^BEN,45,Y,N^FD{0}^FS", DatosEan13(codigoBarras));

            // PLU y fecha
            sb.AppendFormat("^FO390,237^A0N,30,28^FD{0}^FS", Limpiar(plu));
            sb.AppendFormat("^FO415,290^A0N,20,18^FD{0:dd/MM/yy HH:mm}^FS", DateTime.Now);

            sb.AppendFormat("^PQ{0},0,1,Y^XZ", Math.Max(1, copias));
            return sb.ToString();
        }

        /// <summary>Parte el texto en líneas por palabras sin exceder maxChars.</summary>
        private static List<string> PartirEnLineas(string texto, int maxChars, int maxLineas)
        {
            var lineas = new List<string>();
            if (string.IsNullOrWhiteSpace(texto)) return lineas;

            var actual = new StringBuilder();
            foreach (var palabra in texto.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (actual.Length == 0)
                    actual.Append(palabra.Length <= maxChars ? palabra : palabra[..maxChars]);
                else if (actual.Length + 1 + palabra.Length <= maxChars)
                    actual.Append(' ').Append(palabra);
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

        /// <summary>Elimina caracteres de control ZPL (^ y ~) del texto.</summary>
        private static string Limpiar(string t) =>
            string.IsNullOrEmpty(t) ? "" : t.Replace("^", "").Replace("~", "");

        /// <summary>Deja solo dígitos y toma los primeros 12 para EAN-13.</summary>
        private static string DatosEan13(string dato)
        {
            if (string.IsNullOrEmpty(dato)) return "";
            var sb = new StringBuilder();
            foreach (char c in dato) if (char.IsDigit(c)) sb.Append(c);
            var d = sb.ToString();
            return d.Length > 12 ? d[..12] : d;
        }
    }
}
```

---

## 5. Imprimir (poniéndolo todo junto)

```csharp
private void btnImprimir_Click(object sender, EventArgs e)
{
    string printer = cmbImpresoras.Text;
    if (string.IsNullOrEmpty(printer))
    {
        MessageBox.Show("Seleccione una impresora.");
        return;
    }

    string zpl = ZplLabelGenerator.GenerarEtiquetaPrecio(
        anchoMm: 70, altoMm: 40, copias: 1,
        nombreProducto: "TEXTOS MUY LARGO QUE NECESITA SALTO DE LINEA X 750",
        precio: "$ 187.850",
        precioUnidad: "$ 5,9",
        unidadMedida: "GRAMO",
        codigoBarras: "7702002045787",
        plu: "PLU 0017292");

    try
    {
        RawPrinterHelper.Send(printer, zpl);
        MessageBox.Show("Impresión enviada.");
    }
    catch (Exception ex)
    {
        MessageBox.Show($"Error al imprimir: {ex.Message}");
    }
}
```

Al pulsar el botón, sale la etiqueta de `preview_v1.png`.

---

## 6. Calibración de medios (~JC)

Si la etiqueta sale **descuadrada** (partida entre dos etiquetas, o el contenido
corrido hacia abajo), la impresora perdió la referencia del inicio de etiqueta.
Envía **una vez** el comando de calibración; la impresora alimentará algunas
etiquetas y sincronizará el sensor:

```csharp
RawPrinterHelper.Send(printerName, "~JC\r\n");
```

Recomendado ejecutarlo tras **cambiar el rollo** de etiquetas. Es buena idea
exponerlo como un botón "Calibrar" en tu UI.

---

## 7. Diagnóstico y prueba sin escribir código

| Herramienta | Uso |
|-------------|-----|
| **Labelary** (`labelary.com/viewer.html`) | Pega el ZPL y previsualiza la etiqueta en el navegador. Ideal para ajustar posiciones antes de gastar etiquetas. |
| **Comando `~WC`** | Envía `~WC` con `RawPrinterHelper.Send`: imprime la **etiqueta de configuración** de la impresora. Si sale, la emulación ZPL está activa. |
| **Guardar a .zpl** | Vuelca la cadena a un archivo de texto y ábrelo en Labelary o envíalo con `COPY /B archivo.zpl \\equipo\impresora`. |

Render por API (útil para tests automatizados), etiqueta de 2.76×1.57 in (70×40 mm):

```
POST http://api.labelary.com/v1/printers/8dpmm/labels/2.76x1.57/0/
Body: <tu cadena ZPL>
```

---

## 8. Checklist de implementación

- [ ] Copiar `RawPrinterHelper.cs` al proyecto (sin NuGet).
- [ ] Poblar el `ComboBox` con `PrinterSettings.InstalledPrinters`.
- [ ] Copiar `ZplLabelGenerator.cs`.
- [ ] Cablear el botón Imprimir → `RawPrinterHelper.Send(printer, zpl)`.
- [ ] (Opcional) Botón Calibrar → `Send(printer, "~JC\r\n")`.
- [ ] Verificar el diseño en Labelary antes de imprimir físico.
- [ ] Imprimir: debe salir la etiqueta de `preview_v1.png`.

---

## 9. Problemas frecuentes

| Síntoma | Causa probable | Solución |
|---------|----------------|----------|
| Sale el ZPL como texto literal (`^XA^FO...`) | Se imprimió con el driver gráfico, no RAW | Usar `RawPrinterHelper` con `pDataType = "RAW"`. |
| No sale nada | Falta `^MN`/`^MMT` o `^PQ` incompleto; o se usó `^FT`/`^FB` en emulación | Usar el envoltorio y solo `^FO` (ver §4.1). |
| Texto amontonado arriba | `^FT` ignorado por la emulación | Reemplazar todo por `^FO`. |
| Etiqueta partida en dos / corrida | Sensor de medios mal calibrado o modo equivocado | `^MNM` para marca negra + enviar `~JC` una vez. |
| Código de barras no imprime | Códigos de invocación `>;` no soportados | Enviar dígitos limpios; `^BEN` (EAN-13) o `^BCN` (Code 128). |
| Acentos/ñ salen mal | Codificación | Incluir `^CI28` y enviar bytes UTF-8. |
| `Win32Exception` al abrir | Nombre de impresora incorrecto o sin permisos | Verificar el nombre exacto de `InstalledPrinters`. |

---

### Referencia

- ZPL II Programming Guide (Zebra): comandos `^XA`, `^FO`, `^A`, `^BE`, `^PQ`, `~JC`.
- API `winspool.drv`: `OpenPrinter`, `StartDocPrinter`, `WritePrinter`.
- Validado en Gainscha GS-2406T (203 DPI, 8 dots/mm), etiqueta 70×40 mm de marca negra.
```

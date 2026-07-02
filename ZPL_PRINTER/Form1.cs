using System.Drawing.Printing;
using System.Runtime.InteropServices;
using System.Text;

namespace ZPL_PRINTER
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Llena un ComboBox con los nombres de todas las impresoras instaladas en el sistema.
        /// </summary>
        /// <param name="cmbImpresoras">La instancia del ComboBox a poblar.</param>
        public static void CargarImpresorasEnComboBox(ComboBox cmbImpresoras)
        {
            // Limpiar elementos existentes antes de cargar
            cmbImpresoras.Items.Clear();

            // Iterar sobre la colección de impresoras instaladas
            foreach (string nombreImpresora in PrinterSettings.InstalledPrinters)
            {
                // Agregar cada nombre de impresora al ComboBox
                cmbImpresoras.Items.Add(nombreImpresora);
            }

            // Opcional: Seleccionar automáticamente la impresora por defecto (default)
            try
            {
                PrinterSettings settings = new PrinterSettings();
                string nombreImpresoraDefault = settings.PrinterName;

                // Si la impresora por defecto se encuentra en la lista, seleccionarla.
                if (cmbImpresoras.Items.Contains(nombreImpresoraDefault))
                {
                    cmbImpresoras.SelectedItem = nombreImpresoraDefault;
                }
            }
            catch (Exception ex)
            {
                // Manejo de error si no se puede obtener la impresora por defecto
                Console.WriteLine($"Advertencia: No se pudo obtener la impresora por defecto. {ex.Message}");
            }

            if (cmbImpresoras.Items.Count > 0 && cmbImpresoras.SelectedItem == null)
            {
                // Si hay impresoras pero ninguna seleccionada, seleccionar la primera.
                cmbImpresoras.SelectedIndex = 0;
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            CargarImpresorasEnComboBox(cmbImpresoras);
            cmbcopias.SelectedIndex = 0;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            string printerName = cmbImpresoras.Text;
            if (string.IsNullOrEmpty(printerName))
            {
                MessageBox.Show("Seleccione una impresora.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string zpl = GenerarZpl();

            try
            {
                SendStringToPrinter(printerName, zpl);
                MessageBox.Show("Impresión enviada correctamente.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al imprimir: {ex.Message}", "Error de Impresión", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Envía ~JC (calibración de medios) a la impresora seleccionada.
        /// La impresora alimenta algunas etiquetas para sincronizar el sensor
        /// de marca negra; usar tras cambiar el rollo o si el inicio de la
        /// etiqueta queda descuadrado.
        /// </summary>
        private void btnCalibrar_Click(object sender, EventArgs e)
        {
            string printerName = cmbImpresoras.Text;
            if (string.IsNullOrEmpty(printerName))
            {
                MessageBox.Show("Seleccione una impresora.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                SendStringToPrinter(printerName, "~JC\r\n");
                MessageBox.Show("Comando de calibración (~JC) enviado.\nLa impresora alimentará algunas etiquetas para calibrar el sensor.", "Calibración", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al calibrar: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnGuardarZpl_Click(object sender, EventArgs e)
        {
            string zpl = GenerarZpl();
            using var saveDialog = new SaveFileDialog
            {
                Filter = "Archivo ZPL (*.zpl)|*.zpl|Todos (*.*)|*.*",
                FileName = $"etiqueta_70x40_{DateTime.Now:yyyyMMdd_HHmmss}.zpl",
                DefaultExt = ".zpl"
            };
            if (saveDialog.ShowDialog() == DialogResult.OK)
            {
                File.WriteAllText(saveDialog.FileName, zpl, Encoding.UTF8);
                MessageBox.Show($"ZPL guardado en:\n{saveDialog.FileName}\n\nPuede enviarlo a la impresora con GoDoctor o probar en labelary.com", "Guardado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private string GenerarZpl()
        {
            int anchoMm = 70, altoMm = 40, copias = 1;
            if (int.TryParse(txtancho.Text, out int w) && w > 0) anchoMm = w;
            if (int.TryParse(txtalto.Text, out int h) && h > 0) altoMm = h;
            if (int.TryParse(cmbcopias.Text, out int c) && c > 0) copias = c;

            return ZplLabelGenerator.GenerarEtiquetaDemo(anchoMm, altoMm, copias);
        }


        #region CONFIGURACIONES DE IMPRECIÓN RAW DATA
        // *******************************************************************
        // FUNCIÓN DE AYUDA: Envía datos sin procesar (raw data) a la impresora
        // *******************************************************************

        // Importaciones para manejar la API de Windows (Winspool.drv)
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private class DOCINFOA
        {
            [MarshalAs(UnmanagedType.LPStr)] public string pDocName;
            [MarshalAs(UnmanagedType.LPStr)] public string pOutputFile;
            [MarshalAs(UnmanagedType.LPStr)] public string pDataType;
        }

        [DllImport("winspool.Drv", EntryPoint = "OpenPrinterA", SetLastError = true, CharSet = CharSet.Ansi, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool OpenPrinter([MarshalAs(UnmanagedType.LPStr)] string szPrinter, out IntPtr phPrinter, IntPtr pd);

        [DllImport("winspool.Drv", EntryPoint = "ClosePrinter", SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool ClosePrinter(IntPtr phPrinter);

        [DllImport("winspool.Drv", EntryPoint = "StartDocPrinterA", SetLastError = true, CharSet = CharSet.Ansi, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool StartDocPrinter(IntPtr hPrinter, Int32 level, [In, MarshalAs(UnmanagedType.LPStruct)] DOCINFOA di);

        [DllImport("winspool.Drv", EntryPoint = "EndDocPrinter", SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool EndDocPrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "StartPagePrinter", SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool StartPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "EndPagePrinter", SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool EndPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "WritePrinter", SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool WritePrinter(IntPtr hPrinter, IntPtr pBytes, Int32 dwCount, out Int32 dwWritten);

        /// <summary>
        /// Envía la cadena de comandos a la impresora especificada.
        /// </summary>
        /// <param name="szPrinterName">Nombre de la impresora.</param>
        /// <param name="szString">Comandos ZPL.</param>
        public static bool SendStringToPrinter(string szPrinterName, string szString)
        {
            IntPtr hPrinter = new IntPtr(0);
            Int32 dwError = 0;
            Int32 dwWritten = 0;
            Int32 dwCount = 0;
            IntPtr pBytes = new IntPtr(0);

            // El contenido ZPL debe enviarse como una matriz de bytes ANSI
            dwCount = szString.Length;
            pBytes = Marshal.StringToCoTaskMemAnsi(szString);

            DOCINFOA di = new DOCINFOA();
            di.pDocName = "ZPL Raw Document"; // Nombre que aparecerá en la cola de impresión
            di.pDataType = "RAW"; // Muy importante: RAW indica que no debe ser interpretado por el driver.

            // Abre la impresora
            if (OpenPrinter(szPrinterName, out hPrinter, IntPtr.Zero))
            {
                // Inicia el documento de impresión
                if (StartDocPrinter(hPrinter, 1, di))
                {
                    // Inicia la página de impresión
                    if (StartPagePrinter(hPrinter))
                    {
                        // Escribe el ZPL en la impresora
                        bool success = WritePrinter(hPrinter, pBytes, dwCount, out dwWritten);
                        EndPagePrinter(hPrinter); // Termina la página
                        EndDocPrinter(hPrinter);  // Termina el documento

                        // Comprueba si se escribieron todos los bytes
                        if (!success || dwWritten != dwCount)
                        {
                            dwError = Marshal.GetLastWin32Error();
                            ClosePrinter(hPrinter);
                            Marshal.FreeCoTaskMem(pBytes);
                            throw new System.ComponentModel.Win32Exception(dwError);
                        }
                    }
                }
                ClosePrinter(hPrinter);
            }
            else
            {
                dwError = Marshal.GetLastWin32Error();
                Marshal.FreeCoTaskMem(pBytes);
                throw new System.ComponentModel.Win32Exception(dwError);
            }

            Marshal.FreeCoTaskMem(pBytes);
            return true;
        }
        #endregion

    }
}

/*
============================================================
REFERENCIA RÁPIDA DE COMANDOS ZPL
Generado por Asistente de Programación
guia completa en:
https://www.zebra.com/content/dam/support-dam/en/documentation/unrestricted/guide/software/zpl-zbi2-pg-en.pdf
============================================================

------------------------------------------------------------
SECCIÓN 1: COMANDOS DE CONFIGURACIÓN Y CONTROL GLOBAL
(Bloque de configuración, enviado una vez al inicio del trabajo)
------------------------------------------------------------

^XA         | Start Format                 | Inicia el formato de la etiqueta.
^XZ         | End Format                   | Finaliza el formato de la etiqueta.
~TA         | Tear-Off Adjust              | Ajuste vertical del punto de desgarre del papel (ej: ~TA000 = Sin ajuste).
~JSN        | Serial Number                | Desactiva el envío del número de serie.
^LT         | Label Top                    | Ajusta la posición de inicio vertical (margen superior). Usar valores negativos para mover hacia arriba (ej: ^LT-24).
^MNN        | Media Tracking               | Modo de seguimiento de medios (ej: ^MNN = Normal/Sensor de separación).
^MTT        | Media Type                   | Tipo de medio (ej: ^MTT = Transferencia Térmica / Requiere cinta).
^PON        | Print Orientation            | Orientación de impresión (ej: ^PON = Normal).
^PMN        | Print Mode                   | Modo de impresión (sin volcado de memoria).
^LH         | Label Home                   | Define el origen de las coordenadas (0,0) para todos los campos (ej: ^LH0,0).
~JMA        | Set All Media                | Comando de calibración para cargar los ajustes de medios guardados.
^PR         | Print Rate                   | Velocidad y factor de suavizado de impresión.
~SD         | Set Darkness                 | Nivel de oscuridad (densidad) de la impresión (ej: ~SD15 es un valor medio).
^JUS        | Store Setup                  | Almacena temporalmente la configuración de comandos en la memoria.
^LRN        | Label Reverse                | Impresión normal (no invertida).
^CI         | Change International Font    | Selección de la codificación de caracteres (ej: ^CI27 = ASCII).
^PA         | Auto-Configuration           | Parámetros avanzados de configuración de página.


------------------------------------------------------------
SECCIÓN 2: COMANDOS DE CONTENIDO, DISEÑO Y CAMPOS
(Bloque de diseño, que se repite por cada etiqueta)
------------------------------------------------------------

^PW         | Print Width                  | Ancho del búfer de impresión en puntos (dots). (Ej: ^PW559 para 70mm @ 203 DPI).
^LL         | Label Length                 | Largo de la etiqueta en puntos (dots). (Ej: ^LL320 para 40mm @ 203 DPI).
^LS         | Label Shift                  | Desplazamiento horizontal de todo el diseño (Ej: ^LS0 = Sin desplazamiento).
^FT         | Field Position               | Posición de inicio del siguiente campo (x,y). (Ej: ^FT59,82).
^A          | Font Selection               | Selecciona la fuente y sus dimensiones (Fuente, Orientación, Alto, Ancho). (Ej: ^A0N,49,48).
^FH         | Field Hex                    | Indica que se pueden usar códigos hexadecimales en la data.
^FD         | Field Data                   | Define los datos de la variable o texto a imprimir. (¡Aquí van tus datos dinámicos!).
^FS         | Field Separator              | Finaliza la definición del campo.
^BY         | Barcode Defaults             | Establece los parámetros predeterminados para el código de barras (ancho de barra, ratio, altura).
^BC         | Code 128 Barcode             | Comando para imprimir un Código 128 (cambiar por ^BQ para QR, ^BE para EAN-13, etc.).
^PQ         | Print Quantity               | Cantidad de etiquetas a imprimir (Ej: ^PQ1 = Una copia). 


 */
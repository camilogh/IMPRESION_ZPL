using System.Drawing.Printing;
using System.Runtime.InteropServices;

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
            // 1. CONFIGURACIÓN
            // IMPORTANTE: Reemplaza "NombreDeTuImpresoraGS2406T" con el nombre exacto de tu impresora 
            // tal como aparece en "Dispositivos e impresoras" de Windows.
            string printerName = cmbImpresoras.Text;

            // Ejemplo de etiqueta ZPL para 70x40mm
            string zplData = ObtenerZplData("");
            

            // 3. ENVÍO DE DATOS
            try
            {
                // Llama a la función para enviar los datos ZPL brutos a la impresora
                SendStringToPrinter(printerName, zplData);
                Close();
                //MessageBox.Show("Comando ZPL enviado con éxito a la impresora.", "Impresión Exitosa", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al imprimir: {ex.Message}", "Error de Impresión", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string ObtenerZplData(string tipo)
        {
            // CÓDIGO ZPL PARA LA ETIQUETA 70x40mm
            // ZPL (Zebra Programming Language) es un lenguaje basado en comandos.
            // Asumiendo 8 puntos por mm (203 DPI, común en impresoras térmicas).
            // 70mm * 8 = 560 puntos de ancho
            // 40mm * 8 = 320 puntos de alto

            /*
            ^LT-18 
            ^LH0,0
            
            ^FT59,82 // Posición inicial X=59, Y=82
            ^A0N,49,48 // TAMAÑO DE FUENTE: 49 alto, 48 ancho
            ^FB441,3,0,L // FIELD BLOCK: Ancho 441, 3 líneas máx., Sin sangría, Justificación Izquierda (L)
             */
            int anchoEtiqueta = 560;
            int altoEtiqueta = 320;

            Int32.TryParse(cmbcopias.Text, out int copias);
            Int32.TryParse(txtancho.Text, out anchoEtiqueta);
            Int32.TryParse(txtalto.Text, out altoEtiqueta);

            string data = $@"
                ^XA
                ^MMT
                ^PW{anchoEtiqueta}
                ^LL{altoEtiqueta}

                // NOMBRE DE PRODUCTO
                ^FT20,82^A0N,42,41^FB520,2,0,L^FH\^CI28^FDTEXTOS MUY LARGO QUE NECESITA SALTO DE LINEA X 750^FS^CI27

                // PRECIO
                ^FT5,220^A0N,90,91^FB390,1,23,C^FH\^CI28^FD$ 187.850^FS^CI27

                // PRECIO POR UNIDAD DE MEDIDA (PUM)
                ^FT400,160^A0N,30,30^FB150,1,23,C^FH\^CI28^FDGRAMO^FS^CI27
                ^FT400,200^A0N,30,30^FB150,1,23,C^FH\^CI28^FD$ 5,9^FS^CI27

                // CÓDIGO DE BARRAS EAN-13
                ^BY3,3,39^FT30,270^BCN,,Y,N
                ^FH\^FD>;7702002045787^FS

                // PLU
                ^FT380,260^A0N,30,30^FH\^CI28^FDPLU 0017292^FS^CI27

                // FECHA Y HORA DE IMPRESIÓN
                ^FT445,295^A0N,18,17^FH\^CI28^FD{DateTime.Now:dd/MM/yy HH:mm}^FS^CI27

                ^PQ{copias},0,1,N
                ^XZ
                ";

            return data;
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
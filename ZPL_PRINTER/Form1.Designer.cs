namespace ZPL_PRINTER
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            button1 = new Button();
            btnGuardarZpl = new Button();
            btnCalibrar = new Button();
            cmbImpresoras = new ComboBox();
            cmbcopias = new ComboBox();
            label1 = new Label();
            label2 = new Label();
            txtancho = new TextBox();
            txtalto = new TextBox();
            label3 = new Label();
            label4 = new Label();
            SuspendLayout();
            // 
            // button1
            // 
            button1.Location = new Point(104, 151);
            button1.Name = "button1";
            button1.Size = new Size(110, 48);
            button1.TabIndex = 0;
            button1.Text = "IMPRIMIR";
            button1.UseVisualStyleBackColor = true;
            button1.Click += button1_Click;
            //
            // btnGuardarZpl
            //
            btnGuardarZpl.Location = new Point(230, 151);
            btnGuardarZpl.Name = "btnGuardarZpl";
            btnGuardarZpl.Size = new Size(110, 48);
            btnGuardarZpl.TabIndex = 9;
            btnGuardarZpl.Text = "Guardar ZPL";
            btnGuardarZpl.UseVisualStyleBackColor = true;
            btnGuardarZpl.Click += btnGuardarZpl_Click;
            //
            // btnCalibrar
            //
            btnCalibrar.Location = new Point(356, 151);
            btnCalibrar.Name = "btnCalibrar";
            btnCalibrar.Size = new Size(110, 48);
            btnCalibrar.TabIndex = 10;
            btnCalibrar.Text = "Calibrar (~JC)";
            btnCalibrar.UseVisualStyleBackColor = true;
            btnCalibrar.Click += btnCalibrar_Click;
            //
            // cmbImpresoras
            // 
            cmbImpresoras.FormattingEnabled = true;
            cmbImpresoras.Location = new Point(104, 52);
            cmbImpresoras.Name = "cmbImpresoras";
            cmbImpresoras.Size = new Size(175, 23);
            cmbImpresoras.TabIndex = 1;
            // 
            // cmbcopias
            // 
            cmbcopias.FormattingEnabled = true;
            cmbcopias.Items.AddRange(new object[] { "1", "2", "3", "4", "5" });
            cmbcopias.Location = new Point(104, 99);
            cmbcopias.Name = "cmbcopias";
            cmbcopias.Size = new Size(175, 23);
            cmbcopias.TabIndex = 2;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(21, 55);
            label1.Name = "label1";
            label1.Size = new Size(60, 15);
            label1.TabIndex = 3;
            label1.Text = "Impresora";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new Point(21, 102);
            label2.Name = "label2";
            label2.Size = new Size(43, 15);
            label2.TabIndex = 4;
            label2.Text = "Copias";
            // 
            // txtancho
            // 
            txtancho.Location = new Point(419, 52);
            txtancho.Name = "txtancho";
            txtancho.Size = new Size(100, 23);
            txtancho.TabIndex = 5;
            txtancho.Text = "70";
            // 
            // txtalto
            // 
            txtalto.Location = new Point(419, 99);
            txtalto.Name = "txtalto";
            txtalto.Size = new Size(100, 23);
            txtalto.TabIndex = 6;
            txtalto.Text = "40";
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new Point(329, 55);
            label3.Name = "label3";
            label3.Size = new Size(75, 15);
            label3.TabIndex = 7;
            label3.Text = "Ancho (mm)";
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Location = new Point(329, 102);
            label4.Name = "label4";
            label4.Size = new Size(62, 15);
            label4.TabIndex = 8;
            label4.Text = "Alto (mm)";
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(601, 319);
            Controls.Add(btnCalibrar);
            Controls.Add(btnGuardarZpl);
            Controls.Add(label4);
            Controls.Add(label3);
            Controls.Add(txtalto);
            Controls.Add(txtancho);
            Controls.Add(label2);
            Controls.Add(label1);
            Controls.Add(cmbcopias);
            Controls.Add(cmbImpresoras);
            Controls.Add(button1);
            Name = "Form1";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Form1";
            Load += Form1_Load;
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Button button1;
        private Button btnGuardarZpl;
        private Button btnCalibrar;
        private ComboBox cmbImpresoras;
        private ComboBox cmbcopias;
        private Label label1;
        private Label label2;
        private TextBox txtancho;
        private TextBox txtalto;
        private Label label3;
        private Label label4;
    }
}

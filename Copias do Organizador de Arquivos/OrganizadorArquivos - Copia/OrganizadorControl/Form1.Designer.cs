namespace OrganizadorControl
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>

        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.TextBox txtPasta;
        private System.Windows.Forms.NumericUpDown numIntervalo;
        private System.Windows.Forms.Button btnSalvar;
        private System.Windows.Forms.Button btnIniciar;
        private System.Windows.Forms.Button btnParar;
        private System.Windows.Forms.Button btnStatus;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label label2;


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

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            txtPasta = new TextBox();
            numIntervalo = new NumericUpDown();
            btnSalvar = new Button();
            btnIniciar = new Button();
            btnParar = new Button();
            label1 = new Label();
            label2 = new Label();
            btnStatus = new Button();
            ((System.ComponentModel.ISupportInitialize)numIntervalo).BeginInit();
            SuspendLayout();

            //
            // txtPasta
            //
            txtPasta.Location = new Point(20, 40);
            txtPasta.Name = "txtPasta";
            txtPasta.Size = new Size(400, 23);
            txtPasta.TabIndex = 1;
            txtPasta.TextChanged += txtPasta_TextChanged;
            // 
            // numIntervalo
            // 
            numIntervalo.Location = new Point(20, 100);
            numIntervalo.Maximum = new decimal(new int[] { 1440, 0, 0, 0 });
            numIntervalo.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            numIntervalo.Name = "numIntervalo";
            numIntervalo.Size = new Size(120, 23);
            numIntervalo.TabIndex = 3;
            numIntervalo.Value = new decimal(new int[] { 5, 0, 0, 0 });
            // 
            // btnSalvar
            // 
            btnSalvar.Location = new Point(20, 150);
            btnSalvar.Name = "btnSalvar";
            btnSalvar.Size = new Size(120, 30);
            btnSalvar.TabIndex = 4;
            btnSalvar.Text = "Salvar Config";
            btnSalvar.UseVisualStyleBackColor = true;
            btnSalvar.Click += btnSalvar_Click;
            // 
            // btnIniciar
            // 
            btnIniciar.Location = new Point(160, 150);
            btnIniciar.Name = "btnIniciar";
            btnIniciar.Size = new Size(120, 30);
            btnIniciar.TabIndex = 5;
            btnIniciar.Text = "Iniciar Serviço";
            btnIniciar.UseVisualStyleBackColor = true;
            btnIniciar.Click += btnIniciar_Click;
            // 
            // btnParar
            // 
            btnParar.Location = new Point(300, 150);
            btnParar.Name = "btnParar";
            btnParar.Size = new Size(120, 30);
            btnParar.TabIndex = 6;
            btnParar.Text = "Parar Serviço";
            btnParar.UseVisualStyleBackColor = true;
            btnParar.Click += btnParar_Click;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(20, 20);
            label1.Name = "label1";
            label1.Size = new Size(65, 15);
            label1.TabIndex = 0;
            label1.Text = "Pasta Alvo:";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new Point(20, 80);
            label2.Name = "label2";
            label2.Size = new Size(111, 15);
            label2.TabIndex = 2;
            label2.Text = "Intervalo (minutos):";
            // 
            // btnStatus
            // 
            btnStatus.Location = new Point(25, 192);
            btnStatus.Name = "btnStatus";
            btnStatus.Size = new Size(75, 23);
            btnStatus.TabIndex = 7;
            btnStatus.Text = "Ver Status";
            btnStatus.UseVisualStyleBackColor = true;
            btnStatus.Click += btnStatus_Click;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(450, 220);
            Controls.Add(btnStatus);
            Controls.Add(btnParar);
            Controls.Add(btnIniciar);
            Controls.Add(btnSalvar);
            Controls.Add(numIntervalo);
            Controls.Add(label2);
            Controls.Add(txtPasta);
            Controls.Add(label1);
            Name = "Form1";
            Text = "Organizador de Arquivos - Controle";
            Load += Form1_Load;
            ((System.ComponentModel.ISupportInitialize)numIntervalo).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }
        private Button btnStatus;

            this.components = new System.ComponentModel.Container();
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(800, 450);
            this.Text = "Form1";
        #endregion
    }
}


namespace OrganizadorControl
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel panelSidebar;
        private System.Windows.Forms.Panel panelContent;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblVersion;
        private System.Windows.Forms.Button btnNavConfig;
        private System.Windows.Forms.Button btnNavPaths;
        private System.Windows.Forms.Panel panelIndicator;
        private System.Windows.Forms.Panel panelConfigPage;
        private System.Windows.Forms.Panel panelPathsPage;
        private System.Windows.Forms.TextBox txtPasta;
        private System.Windows.Forms.NumericUpDown numIntervalo;
        private System.Windows.Forms.Button btnBrowse;
        private System.Windows.Forms.Label lblPasta;
        private System.Windows.Forms.Label lblIntervalo;
        private System.Windows.Forms.DataGridView dgvCaminhos;
        private System.Windows.Forms.Button btnAdicionarCaminho;
        private System.Windows.Forms.Button btnRemoverCaminho;
        private System.Windows.Forms.Button btnIniciar;
        private System.Windows.Forms.Button btnParar;
        private System.Windows.Forms.Button btnStatus;
        private System.Windows.Forms.Label lblServiceStatus;
        private System.Windows.Forms.Panel panelStatusIndicator;
        private System.Windows.Forms.Button btnSalvar;
        private System.Windows.Forms.Label lblConfigTitle;
        private System.Windows.Forms.Label lblPathsTitle;
        private System.Windows.Forms.Panel panelServiceControl;
        private System.Windows.Forms.Label lblServiceTitle;
        private System.Windows.Forms.Button btnInstalarServico;

        private void InitializeComponent()
        {
            DataGridViewCellStyle dataGridViewCellStyle1 = new DataGridViewCellStyle();
            DataGridViewCellStyle dataGridViewCellStyle2 = new DataGridViewCellStyle();
            panelSidebar = new Panel();
            lblVersion = new Label();
            panelIndicator = new Panel();
            btnNavPaths = new Button();
            btnNavConfig = new Button();
            lblTitle = new Label();
            panelContent = new Panel();
            panelConfigPage = new Panel();
            panelServiceControl = new Panel();
            btnInstalarServico = new Button();
            lblServiceTitle = new Label();
            panelStatusIndicator = new Panel();
            lblServiceStatus = new Label();
            btnStatus = new Button();
            btnParar = new Button();
            btnIniciar = new Button();
            btnSalvar = new Button();
            numIntervalo = new NumericUpDown();
            lblIntervalo = new Label();
            btnBrowse = new Button();
            txtPasta = new TextBox();
            lblPasta = new Label();
            lblConfigTitle = new Label();
            panelPathsPage = new Panel();
            btnRemoverCaminho = new Button();
            btnAdicionarCaminho = new Button();
            dgvCaminhos = new DataGridView();
            lblPathsTitle = new Label();
            panelSidebar.SuspendLayout();
            panelContent.SuspendLayout();
            panelConfigPage.SuspendLayout();
            panelServiceControl.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)numIntervalo).BeginInit();
            panelPathsPage.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgvCaminhos).BeginInit();
            SuspendLayout();
            // 
            // panelSidebar
            // 
            panelSidebar.BackColor = Color.FromArgb(250, 251, 252);
            panelSidebar.Controls.Add(lblVersion);
            panelSidebar.Controls.Add(panelIndicator);
            panelSidebar.Controls.Add(btnNavPaths);
            panelSidebar.Controls.Add(btnNavConfig);
            panelSidebar.Controls.Add(lblTitle);
            panelSidebar.Dock = DockStyle.Left;
            panelSidebar.Location = new Point(0, 0);
            panelSidebar.Name = "panelSidebar";
            panelSidebar.Size = new Size(220, 650);
            panelSidebar.TabIndex = 0;
            panelSidebar.Paint += panelSidebar_Paint;
            // 
            // lblVersion
            // 
            lblVersion.Font = new Font("Segoe UI", 8F);
            lblVersion.ForeColor = Color.FromArgb(142, 149, 158);
            lblVersion.Location = new Point(20, 75);
            lblVersion.Name = "lblVersion";
            lblVersion.Size = new Size(180, 20);
            lblVersion.TabIndex = 1;
            lblVersion.Text = "v2.0 • File Manager";
            lblVersion.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // panelIndicator
            // 
            panelIndicator.BackColor = Color.FromArgb(99, 110, 114);
            panelIndicator.Location = new Point(0, 130);
            panelIndicator.Name = "panelIndicator";
            panelIndicator.Size = new Size(4, 45);
            panelIndicator.TabIndex = 5;
            // 
            // btnNavPaths
            // 
            btnNavPaths.BackColor = Color.Transparent;
            btnNavPaths.Cursor = Cursors.Hand;
            btnNavPaths.FlatAppearance.BorderSize = 0;
            btnNavPaths.FlatStyle = FlatStyle.Flat;
            btnNavPaths.Font = new Font("Segoe UI", 10F);
            btnNavPaths.ForeColor = Color.FromArgb(87, 96, 111);
            btnNavPaths.Location = new Point(15, 180);
            btnNavPaths.Name = "btnNavPaths";
            btnNavPaths.Size = new Size(205, 45);
            btnNavPaths.TabIndex = 3;
            btnNavPaths.Text = "  Caminhos";
            btnNavPaths.TextAlign = ContentAlignment.MiddleLeft;
            btnNavPaths.UseVisualStyleBackColor = false;
            btnNavPaths.Click += BtnNav_Click;
            // 
            // btnNavConfig
            // 
            btnNavConfig.BackColor = Color.Transparent;
            btnNavConfig.Cursor = Cursors.Hand;
            btnNavConfig.FlatAppearance.BorderSize = 0;
            btnNavConfig.FlatStyle = FlatStyle.Flat;
            btnNavConfig.Font = new Font("Segoe UI", 10F);
            btnNavConfig.ForeColor = Color.FromArgb(87, 96, 111);
            btnNavConfig.Location = new Point(15, 130);
            btnNavConfig.Name = "btnNavConfig";
            btnNavConfig.Size = new Size(205, 45);
            btnNavConfig.TabIndex = 2;
            btnNavConfig.Text = "  Configurações";
            btnNavConfig.TextAlign = ContentAlignment.MiddleLeft;
            btnNavConfig.UseVisualStyleBackColor = false;
            btnNavConfig.Click += BtnNav_Click;
            // 
            // lblTitle
            // 
            lblTitle.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            lblTitle.ForeColor = Color.FromArgb(30, 39, 46);
            lblTitle.Location = new Point(20, 30);
            lblTitle.Name = "lblTitle";
            lblTitle.Size = new Size(180, 60);
            lblTitle.TabIndex = 0;
            lblTitle.Text = "Organizador";
            lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // panelContent
            // 
            panelContent.BackColor = Color.White;
            panelContent.Controls.Add(panelConfigPage);
            panelContent.Controls.Add(panelPathsPage);
            panelContent.Dock = DockStyle.Fill;
            panelContent.Location = new Point(220, 0);
            panelContent.Name = "panelContent";
            panelContent.Padding = new Padding(40);
            panelContent.Size = new Size(780, 650);
            panelContent.TabIndex = 1;
            panelContent.Paint += panelContent_Paint;
            // 
            // panelConfigPage
            // 
            panelConfigPage.Controls.Add(panelServiceControl);
            panelConfigPage.Controls.Add(btnSalvar);
            panelConfigPage.Controls.Add(numIntervalo);
            panelConfigPage.Controls.Add(lblIntervalo);
            panelConfigPage.Controls.Add(btnBrowse);
            panelConfigPage.Controls.Add(txtPasta);
            panelConfigPage.Controls.Add(lblPasta);
            panelConfigPage.Controls.Add(lblConfigTitle);
            panelConfigPage.Dock = DockStyle.Fill;
            panelConfigPage.Location = new Point(40, 40);
            panelConfigPage.Name = "panelConfigPage";
            panelConfigPage.Size = new Size(700, 570);
            panelConfigPage.TabIndex = 0;
            // 
            // panelServiceControl
            // 
            panelServiceControl.BackColor = Color.FromArgb(247, 249, 250);
            panelServiceControl.BorderStyle = BorderStyle.FixedSingle;
            panelServiceControl.Controls.Add(btnInstalarServico);
            panelServiceControl.Controls.Add(lblServiceTitle);
            panelServiceControl.Controls.Add(panelStatusIndicator);
            panelServiceControl.Controls.Add(lblServiceStatus);
            panelServiceControl.Controls.Add(btnStatus);
            panelServiceControl.Controls.Add(btnParar);
            panelServiceControl.Controls.Add(btnIniciar);
            panelServiceControl.ForeColor = SystemColors.ButtonShadow;
            panelServiceControl.Location = new Point(0, 290);
            panelServiceControl.Name = "panelServiceControl";
            panelServiceControl.Padding = new Padding(25, 20, 25, 20);
            panelServiceControl.Size = new Size(700, 180);
            panelServiceControl.TabIndex = 7;
            panelServiceControl.Paint += panelServiceControl_Paint;
            // 
            // btnInstalarServico
            // 
            btnInstalarServico.BackColor = Color.FromArgb(52, 152, 219);
            btnInstalarServico.Cursor = Cursors.Hand;
            btnInstalarServico.FlatAppearance.BorderSize = 0;
            btnInstalarServico.FlatStyle = FlatStyle.Flat;
            btnInstalarServico.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnInstalarServico.ForeColor = Color.White;
            btnInstalarServico.Location = new Point(285, 105);
            btnInstalarServico.Name = "btnInstalarServico";
            btnInstalarServico.Size = new Size(130, 45);
            btnInstalarServico.TabIndex = 7;
            btnInstalarServico.Text = "⚙ Instalar";
            btnInstalarServico.UseVisualStyleBackColor = false;
            btnInstalarServico.Click += btnInstalarServico_Click;
            // 
            // lblServiceTitle
            // 
            lblServiceTitle.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            lblServiceTitle.ForeColor = Color.FromArgb(30, 39, 46);
            lblServiceTitle.Location = new Point(0, 0);
            lblServiceTitle.Name = "lblServiceTitle";
            lblServiceTitle.Size = new Size(650, 30);
            lblServiceTitle.TabIndex = 6;
            lblServiceTitle.Text = "Controle do Serviço";
            lblServiceTitle.Click += lblServiceTitle_Click;
            // 
            // panelStatusIndicator
            // 
            panelStatusIndicator.BackColor = Color.FromArgb(189, 195, 199);
            panelStatusIndicator.Location = new Point(0, 45);
            panelStatusIndicator.Name = "panelStatusIndicator";
            panelStatusIndicator.Size = new Size(35, 35);
            panelStatusIndicator.TabIndex = 5;
            // 
            // lblServiceStatus
            // 
            lblServiceStatus.Font = new Font("Segoe UI", 10F);
            lblServiceStatus.ForeColor = Color.FromArgb(87, 96, 111);
            lblServiceStatus.Location = new Point(50, 45);
            lblServiceStatus.Name = "lblServiceStatus";
            lblServiceStatus.Size = new Size(625, 35);
            lblServiceStatus.TabIndex = 4;
            lblServiceStatus.Text = "Verificando status...";
            lblServiceStatus.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // btnStatus
            // 
            btnStatus.BackColor = Color.White;
            btnStatus.Cursor = Cursors.Hand;
            btnStatus.FlatAppearance.BorderColor = Color.FromArgb(223, 230, 233);
            btnStatus.FlatStyle = FlatStyle.Flat;
            btnStatus.Font = new Font("Segoe UI", 9F);
            btnStatus.ForeColor = Color.FromArgb(87, 96, 111);
            btnStatus.Location = new Point(420, 105);
            btnStatus.Name = "btnStatus";
            btnStatus.Size = new Size(130, 45);
            btnStatus.TabIndex = 3;
            btnStatus.Text = "🔄 Atualizar";
            btnStatus.UseVisualStyleBackColor = false;
            btnStatus.Click += btnStatus_Click;
            // 
            // btnParar
            // 
            btnParar.BackColor = Color.White;
            btnParar.Cursor = Cursors.Hand;
            btnParar.FlatAppearance.BorderColor = Color.FromArgb(223, 230, 233);
            btnParar.FlatStyle = FlatStyle.Flat;
            btnParar.Font = new Font("Segoe UI", 9F);
            btnParar.ForeColor = Color.FromArgb(87, 96, 111);
            btnParar.Location = new Point(150, 105);
            btnParar.Name = "btnParar";
            btnParar.Size = new Size(130, 45);
            btnParar.TabIndex = 2;
            btnParar.Text = "⏹ Parar";
            btnParar.UseVisualStyleBackColor = false;
            btnParar.Click += btnParar_Click;
            // 
            // btnIniciar
            // 
            btnIniciar.BackColor = Color.FromArgb(30, 39, 46);
            btnIniciar.Cursor = Cursors.Hand;
            btnIniciar.FlatAppearance.BorderSize = 0;
            btnIniciar.FlatStyle = FlatStyle.Flat;
            btnIniciar.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnIniciar.ForeColor = Color.White;
            btnIniciar.Location = new Point(0, 105);
            btnIniciar.Name = "btnIniciar";
            btnIniciar.Size = new Size(130, 45);
            btnIniciar.TabIndex = 1;
            btnIniciar.Text = "▶ Iniciar";
            btnIniciar.UseVisualStyleBackColor = false;
            btnIniciar.Click += btnIniciar_Click;
            // 
            // btnSalvar
            // 
            btnSalvar.BackColor = Color.FromArgb(30, 39, 46);
            btnSalvar.Cursor = Cursors.Hand;
            btnSalvar.FlatAppearance.BorderSize = 0;
            btnSalvar.FlatStyle = FlatStyle.Flat;
            btnSalvar.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            btnSalvar.ForeColor = Color.White;
            btnSalvar.Location = new Point(0, 500);
            btnSalvar.Name = "btnSalvar";
            btnSalvar.Size = new Size(200, 50);
            btnSalvar.TabIndex = 6;
            btnSalvar.Text = "💾 Salvar Tudo";
            btnSalvar.UseVisualStyleBackColor = false;
            btnSalvar.Click += btnSalvar_Click;
            // 
            // numIntervalo
            // 
            numIntervalo.BackColor = Color.FromArgb(250, 251, 252);
            numIntervalo.BorderStyle = BorderStyle.None;
            numIntervalo.Font = new Font("Segoe UI", 11F);
            numIntervalo.ForeColor = Color.FromArgb(30, 39, 46);
            numIntervalo.Location = new Point(20, 230);
            numIntervalo.Maximum = new decimal(new int[] { 1440, 0, 0, 0 });
            numIntervalo.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            numIntervalo.Name = "numIntervalo";
            numIntervalo.Size = new Size(200, 23);
            numIntervalo.TabIndex = 5;
            numIntervalo.Value = new decimal(new int[] { 5, 0, 0, 0 });
            // 
            // lblIntervalo
            // 
            lblIntervalo.Font = new Font("Segoe UI", 11F);
            lblIntervalo.ForeColor = Color.FromArgb(87, 96, 111);
            lblIntervalo.Location = new Point(0, 190);
            lblIntervalo.Name = "lblIntervalo";
            lblIntervalo.Size = new Size(700, 25);
            lblIntervalo.TabIndex = 4;
            lblIntervalo.Text = "Intervalo de Verificação (minutos)";
            // 
            // btnBrowse
            // 
            btnBrowse.BackColor = Color.FromArgb(250, 251, 252);
            btnBrowse.Cursor = Cursors.Hand;
            btnBrowse.FlatAppearance.BorderColor = Color.FromArgb(223, 230, 233);
            btnBrowse.FlatStyle = FlatStyle.Flat;
            btnBrowse.Font = new Font("Segoe UI", 9F);
            btnBrowse.ForeColor = Color.FromArgb(87, 96, 111);
            btnBrowse.Location = new Point(570, 110);
            btnBrowse.Name = "btnBrowse";
            btnBrowse.Size = new Size(110, 40);
            btnBrowse.TabIndex = 3;
            btnBrowse.Text = "📁 Procurar";
            btnBrowse.UseVisualStyleBackColor = false;
            // 
            // txtPasta
            // 
            txtPasta.BackColor = Color.FromArgb(250, 251, 252);
            txtPasta.BorderStyle = BorderStyle.None;
            txtPasta.Font = new Font("Segoe UI", 11F);
            txtPasta.ForeColor = Color.FromArgb(30, 39, 46);
            txtPasta.Location = new Point(20, 119);
            txtPasta.Name = "txtPasta";
            txtPasta.Size = new Size(540, 20);
            txtPasta.TabIndex = 2;
            txtPasta.TextChanged += txtPasta_TextChanged;
            // 
            // lblPasta
            // 
            lblPasta.Font = new Font("Segoe UI", 11F);
            lblPasta.ForeColor = Color.FromArgb(87, 96, 111);
            lblPasta.Location = new Point(0, 80);
            lblPasta.Name = "lblPasta";
            lblPasta.Size = new Size(700, 25);
            lblPasta.TabIndex = 1;
            lblPasta.Text = "Pasta Monitorada";
            // 
            // lblConfigTitle
            // 
            lblConfigTitle.Font = new Font("Segoe UI", 24F, FontStyle.Bold);
            lblConfigTitle.ForeColor = Color.FromArgb(30, 39, 46);
            lblConfigTitle.Location = new Point(0, 0);
            lblConfigTitle.Name = "lblConfigTitle";
            lblConfigTitle.Size = new Size(700, 50);
            lblConfigTitle.TabIndex = 0;
            lblConfigTitle.Text = "Configurações Gerais";
            // 
            // panelPathsPage
            // 
            panelPathsPage.Controls.Add(btnRemoverCaminho);
            panelPathsPage.Controls.Add(btnAdicionarCaminho);
            panelPathsPage.Controls.Add(dgvCaminhos);
            panelPathsPage.Controls.Add(lblPathsTitle);
            panelPathsPage.Dock = DockStyle.Fill;
            panelPathsPage.Location = new Point(40, 40);
            panelPathsPage.Name = "panelPathsPage";
            panelPathsPage.Size = new Size(700, 570);
            panelPathsPage.TabIndex = 1;
            panelPathsPage.Visible = false;
            // 
            // btnRemoverCaminho
            // 
            btnRemoverCaminho.BackColor = Color.Transparent;
            btnRemoverCaminho.Cursor = Cursors.Hand;
            btnRemoverCaminho.FlatAppearance.BorderColor = Color.FromArgb(223, 230, 233);
            btnRemoverCaminho.FlatStyle = FlatStyle.Flat;
            btnRemoverCaminho.Font = new Font("Segoe UI", 9F);
            btnRemoverCaminho.ForeColor = Color.FromArgb(87, 96, 111);
            btnRemoverCaminho.Location = new Point(160, 490);
            btnRemoverCaminho.Name = "btnRemoverCaminho";
            btnRemoverCaminho.Size = new Size(150, 45);
            btnRemoverCaminho.TabIndex = 3;
            btnRemoverCaminho.Text = "🗑 Remover";
            btnRemoverCaminho.UseVisualStyleBackColor = false;
            btnRemoverCaminho.Click += btnRemoverCaminho_Click;
            // 
            // btnAdicionarCaminho
            // 
            btnAdicionarCaminho.BackColor = Color.FromArgb(30, 39, 46);
            btnAdicionarCaminho.Cursor = Cursors.Hand;
            btnAdicionarCaminho.FlatAppearance.BorderSize = 0;
            btnAdicionarCaminho.FlatStyle = FlatStyle.Flat;
            btnAdicionarCaminho.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnAdicionarCaminho.ForeColor = Color.White;
            btnAdicionarCaminho.Location = new Point(0, 490);
            btnAdicionarCaminho.Name = "btnAdicionarCaminho";
            btnAdicionarCaminho.Size = new Size(150, 45);
            btnAdicionarCaminho.TabIndex = 2;
            btnAdicionarCaminho.Text = "+ Adicionar";
            btnAdicionarCaminho.UseVisualStyleBackColor = false;
            btnAdicionarCaminho.Click += btnAdicionarCaminho_Click;
            // 
            // dgvCaminhos
            // 
            dgvCaminhos.AllowUserToResizeRows = false;
            dgvCaminhos.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvCaminhos.BackgroundColor = Color.White;
            dgvCaminhos.BorderStyle = BorderStyle.None;
            dgvCaminhos.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgvCaminhos.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dataGridViewCellStyle1.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle1.BackColor = Color.White;
            dataGridViewCellStyle1.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dataGridViewCellStyle1.ForeColor = Color.FromArgb(87, 96, 111);
            dataGridViewCellStyle1.Padding = new Padding(10);
            dataGridViewCellStyle1.SelectionBackColor = Color.White;
            dataGridViewCellStyle1.SelectionForeColor = Color.FromArgb(87, 96, 111);
            dataGridViewCellStyle1.WrapMode = DataGridViewTriState.True;
            dgvCaminhos.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle1;
            dgvCaminhos.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridViewCellStyle2.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle2.BackColor = Color.White;
            dataGridViewCellStyle2.Font = new Font("Segoe UI", 10F);
            dataGridViewCellStyle2.ForeColor = Color.FromArgb(30, 39, 46);
            dataGridViewCellStyle2.Padding = new Padding(10);
            dataGridViewCellStyle2.SelectionBackColor = Color.FromArgb(250, 251, 252);
            dataGridViewCellStyle2.SelectionForeColor = Color.FromArgb(30, 39, 46);
            dataGridViewCellStyle2.WrapMode = DataGridViewTriState.False;
            dgvCaminhos.DefaultCellStyle = dataGridViewCellStyle2;
            dgvCaminhos.EnableHeadersVisualStyles = false;
            dgvCaminhos.GridColor = Color.FromArgb(240, 242, 245);
            dgvCaminhos.Location = new Point(0, 70);
            dgvCaminhos.Name = "dgvCaminhos";
            dgvCaminhos.RowHeadersVisible = false;
            dgvCaminhos.RowTemplate.Height = 50;
            dgvCaminhos.Size = new Size(700, 400);
            dgvCaminhos.TabIndex = 1;
            // 
            // lblPathsTitle
            // 
            lblPathsTitle.Font = new Font("Segoe UI", 24F, FontStyle.Bold);
            lblPathsTitle.ForeColor = Color.FromArgb(30, 39, 46);
            lblPathsTitle.Location = new Point(0, 0);
            lblPathsTitle.Name = "lblPathsTitle";
            lblPathsTitle.Size = new Size(700, 50);
            lblPathsTitle.TabIndex = 0;
            lblPathsTitle.Text = "Caminhos Personalizados";
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.White;
            ClientSize = new Size(1000, 650);
            Controls.Add(panelContent);
            Controls.Add(panelSidebar);
            Font = new Font("Segoe UI", 9F);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Name = "Form1";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Organizador de Arquivos";
            Load += Form1_Load;
            panelSidebar.ResumeLayout(false);
            panelContent.ResumeLayout(false);
            panelConfigPage.ResumeLayout(false);
            panelConfigPage.PerformLayout();
            panelServiceControl.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)numIntervalo).EndInit();
            panelPathsPage.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dgvCaminhos).EndInit();
            ResumeLayout(false);
        }
    }
}
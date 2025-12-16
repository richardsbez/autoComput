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
        private System.Windows.Forms.Label lblPasta;
        private System.Windows.Forms.Label lblIntervalo;
        private System.Windows.Forms.DataGridView dgvCaminhos;
        private System.Windows.Forms.Button btnAdicionarCaminho;
        private System.Windows.Forms.Button btnRemoverCaminho;
        private System.Windows.Forms.Label lblServiceStatus;
        private System.Windows.Forms.Label lblConfigTitle;
        private System.Windows.Forms.Label lblPathsTitle;
        private System.Windows.Forms.Label lblServiceTitle;

        private void InitializeComponent()
        {
            DataGridViewCellStyle dataGridViewCellStyle1 = new DataGridViewCellStyle();
            DataGridViewCellStyle dataGridViewCellStyle2 = new DataGridViewCellStyle();
            Guna.UI2.AnimatorNS.Animation animation1 = new Guna.UI2.AnimatorNS.Animation();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
            panelSidebar = new Panel();
            lblVersion = new Label();
            panelIndicator = new Panel();
            btnNavConfig = new Button();
            lblTitle = new Label();
            btnNavPaths = new Button();
            panelContent = new Panel();
            panelConfigPage = new Panel();
            btnSalvar = new Button();
            lblServiceTitle = new Label();
            button2 = new Button();
            panelStatusIndicator1 = new Panel();
            button3 = new Button();
            lblServiceStatus = new Label();
            button1 = new Button();
            button4 = new Button();
            listView1 = new ListView();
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
            guna2Transition1 = new Guna.UI2.WinForms.Guna2Transition();
            panelSidebar.SuspendLayout();
            panelContent.SuspendLayout();
            panelConfigPage.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)numIntervalo).BeginInit();
            panelPathsPage.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgvCaminhos).BeginInit();
            SuspendLayout();
            // 
            // panelSidebar
            // 
            panelSidebar.BackColor = Color.FromArgb(30, 39, 46);
            panelSidebar.Controls.Add(lblVersion);
            panelSidebar.Controls.Add(panelIndicator);
            panelSidebar.Controls.Add(btnNavConfig);
            panelSidebar.Controls.Add(lblTitle);
            panelSidebar.Controls.Add(btnNavPaths);
            guna2Transition1.SetDecoration(panelSidebar, Guna.UI2.AnimatorNS.DecorationType.None);
            panelSidebar.Dock = DockStyle.Left;
            panelSidebar.Location = new Point(0, 0);
            panelSidebar.Name = "panelSidebar";
            panelSidebar.Size = new Size(220, 650);
            panelSidebar.TabIndex = 0;
            panelSidebar.Paint += panelSidebar_Paint;
            // 
            // lblVersion
            // 
            guna2Transition1.SetDecoration(lblVersion, Guna.UI2.AnimatorNS.DecorationType.None);
            lblVersion.Font = new Font("JetBrainsMono NF", 8F);
            lblVersion.ForeColor = Color.White;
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
            guna2Transition1.SetDecoration(panelIndicator, Guna.UI2.AnimatorNS.DecorationType.None);
            panelIndicator.Location = new Point(0, 130);
            panelIndicator.Name = "panelIndicator";
            panelIndicator.Size = new Size(4, 45);
            panelIndicator.TabIndex = 5;
            // 
            // btnNavConfig
            // 
            btnNavConfig.BackColor = Color.Transparent;
            btnNavConfig.Cursor = Cursors.Hand;
            guna2Transition1.SetDecoration(btnNavConfig, Guna.UI2.AnimatorNS.DecorationType.None);
            btnNavConfig.FlatAppearance.BorderSize = 0;
            btnNavConfig.FlatStyle = FlatStyle.Flat;
            btnNavConfig.Font = new Font("JetBrainsMono NF ExtraBold", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            btnNavConfig.ForeColor = Color.White;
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
            guna2Transition1.SetDecoration(lblTitle, Guna.UI2.AnimatorNS.DecorationType.None);
            lblTitle.Font = new Font("JetBrainsMono NF", 15.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblTitle.ForeColor = Color.White;
            lblTitle.Location = new Point(20, 30);
            lblTitle.Name = "lblTitle";
            lblTitle.Size = new Size(180, 60);
            lblTitle.TabIndex = 0;
            lblTitle.Text = "Organizador";
            lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            lblTitle.Click += lblTitle_Click;
            // 
            // btnNavPaths
            // 
            btnNavPaths.BackColor = Color.Transparent;
            btnNavPaths.Cursor = Cursors.Hand;
            guna2Transition1.SetDecoration(btnNavPaths, Guna.UI2.AnimatorNS.DecorationType.None);
            btnNavPaths.FlatAppearance.BorderSize = 0;
            btnNavPaths.FlatStyle = FlatStyle.Flat;
            btnNavPaths.Font = new Font("JetBrainsMono NF ExtraBold", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            btnNavPaths.ForeColor = Color.White;
            btnNavPaths.Location = new Point(15, 181);
            btnNavPaths.Name = "btnNavPaths";
            btnNavPaths.Size = new Size(205, 45);
            btnNavPaths.TabIndex = 3;
            btnNavPaths.Text = "  Caminhos";
            btnNavPaths.TextAlign = ContentAlignment.MiddleLeft;
            btnNavPaths.UseVisualStyleBackColor = false;
            btnNavPaths.Click += BtnNav_Click;
            // 
            // panelContent
            // 
            panelContent.BackColor = Color.White;
            panelContent.Controls.Add(panelConfigPage);
            panelContent.Controls.Add(panelPathsPage);
            guna2Transition1.SetDecoration(panelContent, Guna.UI2.AnimatorNS.DecorationType.None);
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
            panelConfigPage.Controls.Add(btnSalvar);
            panelConfigPage.Controls.Add(lblServiceTitle);
            panelConfigPage.Controls.Add(button2);
            panelConfigPage.Controls.Add(panelStatusIndicator1);
            panelConfigPage.Controls.Add(button3);
            panelConfigPage.Controls.Add(lblServiceStatus);
            panelConfigPage.Controls.Add(button1);
            panelConfigPage.Controls.Add(button4);
            panelConfigPage.Controls.Add(listView1);
            panelConfigPage.Controls.Add(numIntervalo);
            panelConfigPage.Controls.Add(lblIntervalo);
            panelConfigPage.Controls.Add(btnBrowse);
            panelConfigPage.Controls.Add(txtPasta);
            panelConfigPage.Controls.Add(lblPasta);
            panelConfigPage.Controls.Add(lblConfigTitle);
            guna2Transition1.SetDecoration(panelConfigPage, Guna.UI2.AnimatorNS.DecorationType.None);
            panelConfigPage.Dock = DockStyle.Fill;
            panelConfigPage.Location = new Point(40, 40);
            panelConfigPage.Name = "panelConfigPage";
            panelConfigPage.Size = new Size(700, 570);
            panelConfigPage.TabIndex = 0;
            // 
            // btnSalvar
            // 
            btnSalvar.BackColor = Color.FromArgb(30, 39, 46);
            guna2Transition1.SetDecoration(btnSalvar, Guna.UI2.AnimatorNS.DecorationType.None);
            btnSalvar.FlatStyle = FlatStyle.Flat;
            btnSalvar.Font = new Font("JetBrainsMono NF", 9.75F, FontStyle.Bold);
            btnSalvar.ForeColor = Color.White;
            btnSalvar.Location = new Point(500, 502);
            btnSalvar.Name = "btnSalvar";
            btnSalvar.Size = new Size(200, 50);
            btnSalvar.TabIndex = 12;
            btnSalvar.Text = "💾 Salvar Tudo";
            btnSalvar.UseVisualStyleBackColor = false;
            btnSalvar.Click += btnSalvar_Click;
            // 
            // lblServiceTitle
            // 
            lblServiceTitle.BackColor = Color.FromArgb(247, 249, 250);
            guna2Transition1.SetDecoration(lblServiceTitle, Guna.UI2.AnimatorNS.DecorationType.None);
            lblServiceTitle.Font = new Font("JetBrainsMono NF", 11.9999981F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblServiceTitle.ForeColor = Color.FromArgb(30, 39, 46);
            lblServiceTitle.Location = new Point(20, 338);
            lblServiceTitle.Name = "lblServiceTitle";
            lblServiceTitle.Size = new Size(200, 22);
            lblServiceTitle.TabIndex = 6;
            lblServiceTitle.Text = "Controle do Serviço";
            lblServiceTitle.Click += lblServiceTitle_Click;
            // 
            // button2
            // 
            button2.BackColor = Color.FromArgb(52, 152, 219);
            button2.Cursor = Cursors.Hand;
            guna2Transition1.SetDecoration(button2, Guna.UI2.AnimatorNS.DecorationType.None);
            button2.FlatAppearance.BorderColor = Color.Gray;
            button2.FlatStyle = FlatStyle.System;
            button2.Font = new Font("Calibri", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            button2.ForeColor = Color.White;
            button2.Location = new Point(413, 425);
            button2.Name = "button2";
            button2.Size = new Size(125, 45);
            button2.TabIndex = 9;
            button2.Text = "🔄 Status";
            button2.UseVisualStyleBackColor = false;
            button2.Click += btnStatus_Click;
            // 
            // panelStatusIndicator1
            // 
            panelStatusIndicator1.BackColor = Color.FromArgb(189, 195, 199);
            guna2Transition1.SetDecoration(panelStatusIndicator1, Guna.UI2.AnimatorNS.DecorationType.None);
            panelStatusIndicator1.Font = new Font("JetBrainsMono NF", 9F);
            panelStatusIndicator1.Location = new Point(49, 388);
            panelStatusIndicator1.Name = "panelStatusIndicator1";
            panelStatusIndicator1.Size = new Size(20, 22);
            panelStatusIndicator1.TabIndex = 5;
            panelStatusIndicator1.Paint += panelServiceControl_Paint;
            // 
            // button3
            // 
            button3.BackColor = Color.FromArgb(52, 152, 219);
            button3.Cursor = Cursors.Hand;
            guna2Transition1.SetDecoration(button3, Guna.UI2.AnimatorNS.DecorationType.None);
            button3.FlatAppearance.BorderColor = Color.Gray;
            button3.FlatStyle = FlatStyle.System;
            button3.Font = new Font("Calibri", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            button3.ForeColor = Color.White;
            button3.Location = new Point(151, 425);
            button3.Name = "button3";
            button3.Size = new Size(125, 45);
            button3.TabIndex = 10;
            button3.Text = "⏹ Parar";
            button3.UseVisualStyleBackColor = false;
            button3.Click += btnParar_Click;
            // 
            // lblServiceStatus
            // 
            lblServiceStatus.BackColor = Color.FromArgb(247, 249, 250);
            guna2Transition1.SetDecoration(lblServiceStatus, Guna.UI2.AnimatorNS.DecorationType.None);
            lblServiceStatus.Font = new Font("JetBrainsMono NF", 9.75F, FontStyle.Regular, GraphicsUnit.Point, 0);
            lblServiceStatus.ForeColor = Color.FromArgb(87, 96, 111);
            lblServiceStatus.Location = new Point(75, 376);
            lblServiceStatus.Name = "lblServiceStatus";
            lblServiceStatus.Size = new Size(221, 46);
            lblServiceStatus.TabIndex = 4;
            lblServiceStatus.Text = "Verificando status...";
            lblServiceStatus.TextAlign = ContentAlignment.MiddleLeft;
            lblServiceStatus.Click += lblServiceStatus_Click;
            // 
            // button1
            // 
            button1.BackColor = Color.FromArgb(52, 152, 219);
            button1.Cursor = Cursors.Hand;
            guna2Transition1.SetDecoration(button1, Guna.UI2.AnimatorNS.DecorationType.None);
            button1.FlatAppearance.BorderColor = Color.Gray;
            button1.FlatStyle = FlatStyle.System;
            button1.Font = new Font("Calibri", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            button1.ForeColor = Color.White;
            button1.Location = new Point(282, 425);
            button1.Name = "button1";
            button1.Size = new Size(125, 45);
            button1.TabIndex = 8;
            button1.Text = "⚙ Instalar";
            button1.UseVisualStyleBackColor = false;
            button1.Click += btnInstalarServico_Click;
            // 
            // button4
            // 
            button4.BackColor = Color.FromArgb(52, 152, 219);
            button4.Cursor = Cursors.Hand;
            guna2Transition1.SetDecoration(button4, Guna.UI2.AnimatorNS.DecorationType.None);
            button4.FlatAppearance.BorderColor = Color.Gray;
            button4.FlatStyle = FlatStyle.System;
            button4.Font = new Font("Calibri", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            button4.ForeColor = Color.White;
            button4.Location = new Point(20, 425);
            button4.Name = "button4";
            button4.Size = new Size(125, 45);
            button4.TabIndex = 11;
            button4.Text = "▶ Iniciar";
            button4.UseVisualStyleBackColor = false;
            button4.Click += btnIniciar_Click;
            // 
            // listView1
            // 
            listView1.BackColor = Color.FromArgb(247, 249, 250);
            guna2Transition1.SetDecoration(listView1, Guna.UI2.AnimatorNS.DecorationType.None);
            listView1.Location = new Point(0, 329);
            listView1.Name = "listView1";
            listView1.Size = new Size(700, 155);
            listView1.TabIndex = 8;
            listView1.UseCompatibleStateImageBehavior = false;
            // 
            // numIntervalo
            // 
            numIntervalo.BackColor = Color.FromArgb(250, 251, 252);
            numIntervalo.BorderStyle = BorderStyle.None;
            guna2Transition1.SetDecoration(numIntervalo, Guna.UI2.AnimatorNS.DecorationType.None);
            numIntervalo.Font = new Font("JetBrainsMono NF", 11F);
            numIntervalo.ForeColor = Color.FromArgb(30, 39, 46);
            numIntervalo.Location = new Point(3, 230);
            numIntervalo.Maximum = new decimal(new int[] { 1440, 0, 0, 0 });
            numIntervalo.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            numIntervalo.Name = "numIntervalo";
            numIntervalo.Size = new Size(217, 23);
            numIntervalo.TabIndex = 5;
            numIntervalo.Value = new decimal(new int[] { 5, 0, 0, 0 });
            // 
            // lblIntervalo
            // 
            guna2Transition1.SetDecoration(lblIntervalo, Guna.UI2.AnimatorNS.DecorationType.None);
            lblIntervalo.Font = new Font("JetBrainsMono NF", 11.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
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
            guna2Transition1.SetDecoration(btnBrowse, Guna.UI2.AnimatorNS.DecorationType.None);
            btnBrowse.FlatAppearance.BorderColor = Color.FromArgb(223, 230, 233);
            btnBrowse.FlatStyle = FlatStyle.Flat;
            btnBrowse.Font = new Font("JetBrainsMono NF", 9F);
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
            guna2Transition1.SetDecoration(txtPasta, Guna.UI2.AnimatorNS.DecorationType.None);
            txtPasta.Font = new Font("Segoe UI", 11F);
            txtPasta.ForeColor = Color.FromArgb(30, 39, 46);
            txtPasta.Location = new Point(3, 119);
            txtPasta.Name = "txtPasta";
            txtPasta.Size = new Size(557, 20);
            txtPasta.TabIndex = 2;
            txtPasta.TextChanged += txtPasta_TextChanged;
            // 
            // lblPasta
            // 
            guna2Transition1.SetDecoration(lblPasta, Guna.UI2.AnimatorNS.DecorationType.None);
            lblPasta.Font = new Font("JetBrainsMono NF", 11.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            lblPasta.ForeColor = Color.FromArgb(87, 96, 111);
            lblPasta.Location = new Point(0, 80);
            lblPasta.Name = "lblPasta";
            lblPasta.Size = new Size(700, 25);
            lblPasta.TabIndex = 1;
            lblPasta.Text = "Pasta Monitorada";
            // 
            // lblConfigTitle
            // 
            guna2Transition1.SetDecoration(lblConfigTitle, Guna.UI2.AnimatorNS.DecorationType.None);
            lblConfigTitle.Font = new Font("JetBrainsMono NF", 23.9999962F, FontStyle.Bold, GraphicsUnit.Point, 0);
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
            guna2Transition1.SetDecoration(panelPathsPage, Guna.UI2.AnimatorNS.DecorationType.None);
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
            guna2Transition1.SetDecoration(btnRemoverCaminho, Guna.UI2.AnimatorNS.DecorationType.None);
            btnRemoverCaminho.FlatAppearance.BorderColor = Color.FromArgb(223, 230, 233);
            btnRemoverCaminho.FlatStyle = FlatStyle.Flat;
            btnRemoverCaminho.Font = new Font("JetBrainsMono NF", 9F);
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
            guna2Transition1.SetDecoration(btnAdicionarCaminho, Guna.UI2.AnimatorNS.DecorationType.None);
            btnAdicionarCaminho.FlatAppearance.BorderSize = 0;
            btnAdicionarCaminho.FlatStyle = FlatStyle.Flat;
            btnAdicionarCaminho.Font = new Font("JetBrainsMono NF", 9F, FontStyle.Bold);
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
            dataGridViewCellStyle1.Font = new Font("JetBrainsMono NF", 10F, FontStyle.Bold);
            dataGridViewCellStyle1.ForeColor = Color.FromArgb(87, 96, 111);
            dataGridViewCellStyle1.Padding = new Padding(10);
            dataGridViewCellStyle1.SelectionBackColor = Color.White;
            dataGridViewCellStyle1.SelectionForeColor = Color.FromArgb(87, 96, 111);
            dataGridViewCellStyle1.WrapMode = DataGridViewTriState.True;
            dgvCaminhos.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle1;
            dgvCaminhos.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            guna2Transition1.SetDecoration(dgvCaminhos, Guna.UI2.AnimatorNS.DecorationType.None);
            dataGridViewCellStyle2.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle2.BackColor = Color.White;
            dataGridViewCellStyle2.Font = new Font("JetBrainsMono NF", 10F);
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
            guna2Transition1.SetDecoration(lblPathsTitle, Guna.UI2.AnimatorNS.DecorationType.None);
            lblPathsTitle.Font = new Font("JetBrainsMono NF", 24F, FontStyle.Bold);
            lblPathsTitle.ForeColor = Color.FromArgb(30, 39, 46);
            lblPathsTitle.Location = new Point(0, 0);
            lblPathsTitle.Name = "lblPathsTitle";
            lblPathsTitle.Size = new Size(700, 50);
            lblPathsTitle.TabIndex = 0;
            lblPathsTitle.Text = "Caminhos Personalizados";
            // 
            // guna2Transition1
            // 
            guna2Transition1.Cursor = null;
            animation1.AnimateOnlyDifferences = true;
            animation1.BlindCoeff = (PointF)resources.GetObject("animation1.BlindCoeff");
            animation1.LeafCoeff = 0F;
            animation1.MaxTime = 1F;
            animation1.MinTime = 0F;
            animation1.MosaicCoeff = (PointF)resources.GetObject("animation1.MosaicCoeff");
            animation1.MosaicShift = (PointF)resources.GetObject("animation1.MosaicShift");
            animation1.MosaicSize = 0;
            animation1.Padding = new Padding(0);
            animation1.RotateCoeff = 0F;
            animation1.RotateLimit = 0F;
            animation1.ScaleCoeff = (PointF)resources.GetObject("animation1.ScaleCoeff");
            animation1.SlideCoeff = (PointF)resources.GetObject("animation1.SlideCoeff");
            animation1.TimeCoeff = 0F;
            animation1.TransparencyCoeff = 0F;
            guna2Transition1.DefaultAnimation = animation1;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.White;
            ClientSize = new Size(1000, 650);
            Controls.Add(panelContent);
            Controls.Add(panelSidebar);
            guna2Transition1.SetDecoration(this, Guna.UI2.AnimatorNS.DecorationType.None);
            Font = new Font("JetBrainsMono NF", 9F);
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
            ((System.ComponentModel.ISupportInitialize)numIntervalo).EndInit();
            panelPathsPage.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dgvCaminhos).EndInit();
            ResumeLayout(false);
        }
        private Button button1;
        private Button button2;
        private Button button3;
        private Button button4;
        private ListView listView1;
        private Button btnSalvar;
        private Button btnBrowse;
        private Panel panelStatusIndicator1;
        private Guna.UI2.WinForms.Guna2Transition guna2Transition1;
    }
}
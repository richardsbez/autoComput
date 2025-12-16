using Microsoft.Extensions.Logging;
using OrganizadorControl;
using OrganizadorShared.Services;
using OrganizadorShared.Models;
using OrganizadorShared.Utilities;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.ServiceProcess;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;


namespace OrganizadorControl
{
    public partial class Form1 : Form
    {
        private const string CONFIG_PATH = @"C:\AutoComput\OrganizadorArquivos\config.json";
        private const string SERVICE_NAME = "OrganizadorService";
        private const int CORNER_RADIUS = 8;

        private Dictionary<string, string> caminhosPersonalizados;
        private Button currentNavButton;
        private System.Windows.Forms.Timer statusUpdateTimer;

        private IServiceCommunicator _serviceCommunicator;
        private System.Windows.Forms.Timer _statusTimer;
        private IHealthCheckService _healthCheckService;
        private ServiceStatusManager _statusManager;
        private System.Windows.Forms.Timer _healthTimer;


        public interface IServiceCommunicator
        {
            Task<bool> RecarregarConfiguracaoAsync();
            Task<ServiceStatus> ObterStatusAsync();
            Task<bool> ExecutarOrganizacaoImediataAsync();
            Task<ServiceHealth> GetServiceHealthAsync(); // ✅ ADICIONAR ESTE MÉTODO
        }

        public class ServiceCommunicator : IServiceCommunicator
        {
            private readonly ServiceStatusManager _statusManager;
            private readonly IHealthCheckService _healthCheckService;

            // ✅ CONSTRUTOR MELHORADO - recebe as dependências
            public ServiceCommunicator(ServiceStatusManager statusManager, IHealthCheckService healthCheckService)
            {
                _statusManager = statusManager;
                _healthCheckService = healthCheckService;
            }

            // ✅ CONSTRUTOR ALTERNATivo para compatibilidade
            public ServiceCommunicator() : this(
                new ServiceStatusManager(),
                new BasicHealthCheckService(new ServiceStatusManager()))
            {
            }

            public async Task<bool> RecarregarConfiguracaoAsync()
            {
                return await Task.Run(() =>
                {
                    try
                    {
                        var signalPath = Path.Combine(Path.GetTempPath(), "organizador_reload.signal");
                        File.WriteAllText(signalPath, DateTime.Now.ToString());
                        return true;
                    }
                    catch
                    {
                        return false;
                    }
                });
            }

            public async Task<ServiceStatus> ObterStatusAsync()
            {
                return await Task.Run(() => _statusManager.LerStatus());
            }

            public async Task<bool> ExecutarOrganizacaoImediataAsync()
            {
                return await Task.Run(() =>
                {
                    try
                    {
                        var signalPath = Path.Combine(Path.GetTempPath(), "organizador_immediate_run.signal");
                        File.WriteAllText(signalPath, DateTime.Now.ToString());
                        return true;
                    }
                    catch
                    {
                        return false;
                    }
                });
            }

            // ✅ IMPLEMENTAR O NOVO MÉTODO
            public async Task<ServiceHealth> GetServiceHealthAsync()
            {
                try
                {
                    return await _healthCheckService.GetDetailedHealthAsync();
                }
                catch (Exception ex)
                {
                    // Fallback em caso de erro
                    Debug.WriteLine($"Erro no HealthCheck: {ex.Message}");
                    return new ServiceHealth
                    {
                        IsHealthy = false,
                        LastExecution = DateTime.MinValue,
                        NextExecution = DateTime.MinValue,
                        FilesProcessed = 0,
                        ErrorCount = 0,
                        ServiceName = "Serviço Indisponível",
                        TargetFolder = "N/A",
                        IsConfigAccessible = false,
                        ErrorMessage = ex.Message
                    };
                }
            }
        }


        public Form1()
        {
            InitializeComponent();

            try
            {
                // ✅ INICIALIZAÇÃO ROBUSTA COM TRATAMENTO DE ERROS
                _statusManager = ServiceFactory.GetStatusManager();
                _healthCheckService = ServiceFactory.GetHealthCheckService();
                _serviceCommunicator = ServiceFactory.CreateServiceCommunicator();

                Debug.WriteLine("✅ Serviços inicializados com sucesso via Factory");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"⚠ Erro na inicialização de serviços: {ex.Message}");

                // ✅ FALLBACK - inicialização manual básica
                _statusManager = new ServiceStatusManager();
                _healthCheckService = new BasicHealthCheckService(_statusManager);
                _serviceCommunicator = new ServiceCommunicator(_statusManager, _healthCheckService);

                MessageBox.Show($"Alguns serviços não puderam ser inicializados completamente:\n{ex.Message}",
                    "Aviso de Inicialização", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            CustomizeControls();
            ConfigurarDataGridView();
            InicializarTimers();
            caminhosPersonalizados = new Dictionary<string, string>();
            currentNavButton = btnNavConfig;

            IniciarMonitoramentoHealth();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _healthTimer?.Stop();
                _healthTimer?.Dispose();
                ServiceFactory.DisposeServices();
            }
            base.Dispose(disposing);
        }

        #region Inicialização e Configuração

        private async Task TestarComunicacaoServicos()
        {
            try
            {
                Debug.WriteLine("🧪 Testando comunicação com serviços...");

                var status = await _serviceCommunicator.ObterStatusAsync();
                Debug.WriteLine($"✅ Status obtido: {status.NomeServico}");

                var health = await _serviceCommunicator.GetServiceHealthAsync();
                Debug.WriteLine($"✅ Health check: {health.IsHealthy}");

                Debug.WriteLine("✅ Todos os serviços comunicando corretamente");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Erro na comunicação: {ex.Message}");
            }
        }

        private void InicializarTimers()
        {
            statusUpdateTimer = new System.Windows.Forms.Timer { Interval = 5000 };
            statusUpdateTimer.Tick += async (s, e) => await UpdateServiceStatusAsync(silent: true);

            _statusTimer = new System.Windows.Forms.Timer { Interval = 2000 };
            _statusTimer.Tick += async (s, e) => await AtualizarStatusTempoRealAsync();
        }

        private void IniciarMonitoramentoHealth()
        {
            _healthTimer = new System.Windows.Forms.Timer { Interval = 10000 }; // 10 segundos
            _healthTimer.Tick += async (s, e) => await UpdateHealthStatusAsync();
            _healthTimer.Start();
        }

        private async Task UpdateHealthStatusAsync()
        {
            try
            {
                var health = await _serviceCommunicator.GetServiceHealthAsync();

                Invoke(new Action(() =>
                {
                    // Atualiza UI com informações de saúde
                    if (health.IsHealthy)
                    {
                        //panelHealthIndicator.BackColor = Color.Green;
                        //lblHealthStatus.Text = "✅ Saudável";
                    }
                    else
                    {
                        //panelHealthIndicator.BackColor = Color.Red;
                        //lblHealthStatus.Text = "❌ Problemas";
                    }

                    // Atualiza outras informações na UI (comente se os controles não existirem)
                    /*
                    lblLastExecution.Text = health.LastExecution.ToString("dd/MM/yyyy HH:mm");
                    lblNextExecution.Text = health.NextExecution.ToString("dd/MM/yyyy HH:mm");
                    lblFilesProcessed.Text = health.FilesProcessed.ToString();
                    lblErrorCount.Text = health.ErrorCount.ToString();
                    */
                }));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao atualizar health status: {ex.Message}");
            }
        }

        private void ConfigurarDataGridView()
        {
            dgvCaminhos.Columns.Clear();
            dgvCaminhos.AllowUserToAddRows = true;
            dgvCaminhos.EditMode = DataGridViewEditMode.EditOnEnter;

            var colCategoria = new DataGridViewTextBoxColumn
            {
                Name = "Categoria",
                HeaderText = "CATEGORIA",
                Width = 200,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };

            var colCaminho = new DataGridViewTextBoxColumn
            {
                Name = "Caminho",
                HeaderText = "CAMINHO DE DESTINO",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };

            var colBrowse = new DataGridViewButtonColumn
            {
                Name = "Browse",
                HeaderText = "",
                Text = "📁",
                UseColumnTextForButtonValue = true,
                Width = 50
            };

            dgvCaminhos.Columns.AddRange(colCategoria, colCaminho, colBrowse);
            dgvCaminhos.CellContentClick += DgvCaminhos_CellContentClick;
            dgvCaminhos.CellValidating += DgvCaminhos_CellValidating;
        }

        private void DgvCaminhos_CellValidating(object sender, DataGridViewCellValidatingEventArgs e)
        {
            if (dgvCaminhos.Columns[e.ColumnIndex].Name == "Categoria")
            {
                string novaCategoria = e.FormattedValue?.ToString()?.Trim();

                if (string.IsNullOrWhiteSpace(novaCategoria))
                {
                    e.Cancel = true;
                    MessageBox.Show("A categoria não pode estar vazia.", "Validação",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                for (int i = 0; i < dgvCaminhos.Rows.Count; i++)
                {
                    if (i != e.RowIndex && !dgvCaminhos.Rows[i].IsNewRow)
                    {
                        var categoriaExistente = dgvCaminhos.Rows[i].Cells["Categoria"].Value?.ToString()?.Trim();
                        if (string.Equals(categoriaExistente, novaCategoria, StringComparison.OrdinalIgnoreCase))
                        {
                            e.Cancel = true;
                            MessageBox.Show($"A categoria '{novaCategoria}' já existe.", "Duplicata",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }
                }
            }
        }

        private void DgvCaminhos_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.ColumnIndex == dgvCaminhos.Columns["Browse"].Index && e.RowIndex >= 0)
            {
                using (var dialog = new FolderBrowserDialog())
                {
                    dialog.Description = "Selecione a pasta de destino";
                    dialog.ShowNewFolderButton = true;

                    var caminhoAtual = dgvCaminhos.Rows[e.RowIndex].Cells["Caminho"].Value?.ToString();
                    if (!string.IsNullOrWhiteSpace(caminhoAtual) && Directory.Exists(caminhoAtual))
                    {
                        dialog.SelectedPath = caminhoAtual;
                    }

                    if (dialog.ShowDialog() == DialogResult.OK)
                    {
                        dgvCaminhos.Rows[e.RowIndex].Cells["Caminho"].Value = dialog.SelectedPath;
                    }
                }
            }
        }

        private void CustomizeControls()
        {
            ArredondarCantos(txtPasta, CORNER_RADIUS);
            ArredondarCantos(btnBrowse, CORNER_RADIUS);
            ArredondarCantos(btnSalvar, CORNER_RADIUS);
            //    ArredondarCantos(btnIniciar, CORNER_RADIUS);
            // ArredondarCantos(btnParar, CORNER_RADIUS);
            //  ArredondarCantos(btnStatus, CORNER_RADIUS);
            ArredondarCantos(btnAdicionarCaminho, CORNER_RADIUS);
            ArredondarCantos(btnRemoverCaminho, CORNER_RADIUS);
            ArredondarCantos(panelStatusIndicator1, 17);
            /// ArredondarCantos(panelServiceControl, 12);

            AddMinimalHover(btnBrowse, Color.FromArgb(240, 242, 245), Color.FromArgb(250, 251, 252));
            AddMinimalHover(btnSalvar, Color.FromArgb(20, 29, 36), Color.FromArgb(30, 39, 46));
            //   AddMinimalHover(btnIniciar, Color.FromArgb(20, 29, 36), Color.FromArgb(30, 39, 46));
            //    AddMinimalHover(btnParar, Color.FromArgb(240, 242, 245), Color.White);
            //    AddMinimalHover(btnStatus, Color.FromArgb(240, 242, 245), Color.White);
            AddMinimalHover(btnAdicionarCaminho, Color.FromArgb(20, 29, 36), Color.FromArgb(30, 39, 46));
            AddMinimalHover(btnRemoverCaminho, Color.FromArgb(240, 242, 245), Color.Transparent);

            AddNavHover(btnNavConfig);
            AddNavHover(btnNavPaths);

            btnBrowse.Click += BtnBrowse_Click;
            txtPasta.Padding = new Padding(15, 10, 15, 10);
        }

        private void ArredondarCantos(Control ctrl, int radius)
        {
            using (var path = new GraphicsPath())
            {
                path.StartFigure();
                path.AddArc(new Rectangle(0, 0, radius, radius), 180, 90);
                path.AddArc(new Rectangle(ctrl.Width - radius, 0, radius, radius), 270, 90);
                path.AddArc(new Rectangle(ctrl.Width - radius, ctrl.Height - radius, radius, radius), 0, 90);
                path.AddArc(new Rectangle(0, ctrl.Height - radius, radius, radius), 90, 90);
                path.CloseFigure();
                ctrl.Region = new Region(path);
            }
        }

        private void AddMinimalHover(Button btn, Color hoverColor, Color normalColor)
        {
            btn.MouseEnter += (s, e) => btn.BackColor = hoverColor;
            btn.MouseLeave += (s, e) => btn.BackColor = normalColor;
        }

        private void AddNavHover(Button btn)
        {
            btn.MouseEnter += (s, e) =>
            {
                if (btn != currentNavButton)
                    btn.BackColor = Color.FromArgb(240, 242, 245);
            };
            btn.MouseLeave += (s, e) =>
            {
                if (btn != currentNavButton)
                    btn.BackColor = Color.Transparent;
            };
        }

        #endregion

        #region Navegação

        private void BtnNav_Click(object sender, EventArgs e)
        {
            if (!(sender is Button clickedBtn)) return;

            if (currentNavButton != null)
            {
                currentNavButton.BackColor = Color.Transparent;
                currentNavButton.ForeColor = Color.FromArgb(87, 96, 111);
            }

            currentNavButton = clickedBtn;
            clickedBtn.BackColor = Color.FromArgb(240, 242, 245);
            clickedBtn.ForeColor = Color.FromArgb(30, 39, 46);

            panelIndicator.Top = clickedBtn.Top;

            panelConfigPage.Visible = (clickedBtn == btnNavConfig);
            panelPathsPage.Visible = (clickedBtn == btnNavPaths);

            if (clickedBtn == btnNavConfig)
            {
                UpdateServiceStatus(silent: true);
            }
        }

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Selecione a pasta a ser monitorada";
                dialog.ShowNewFolderButton = true;

                if (!string.IsNullOrWhiteSpace(txtPasta.Text) && Directory.Exists(txtPasta.Text))
                {
                    dialog.SelectedPath = txtPasta.Text;
                }

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    txtPasta.Text = dialog.SelectedPath;
                }
            }
        }

        #endregion

        #region Carregamento e Salvamento



        private async void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                LoadConfig(); // Mudei para LoadConfig() sincrono já que o método async não existe

                if (!VerificarSeServicoExiste())
                {
                    var result = MessageBox.Show(
                        "⚠ SERVIÇO NÃO INSTALADO\n\nDeseja instalar agora?",
                        "Serviço Não Instalado",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning);

                    if (result == DialogResult.Yes)
                    {
                        InstalarServico(); // Mudei para sincrono
                    }
                }
                else
                {
                    VerificarCaminhoServico();
                    await UpdateServiceStatusAsync(silent: true);
                }

                await TestarComunicacaoServicos();

                BtnNav_Click(btnNavConfig, EventArgs.Empty);
                statusUpdateTimer.Start();
                _statusTimer.Start();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro na inicialização: {ex.Message}", "Erro",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ✅ ADICIONAR MÉTODO FALTANTE
        private async Task LoadConfigAsync()
        {
            await Task.Run(() => LoadConfig());
        }

        // ✅ ADICIONAR MÉTODO FALTANTE  
        private async Task InstalarServicoAsync()
        {
            await Task.Run(() => InstalarServico());
        }

       private void LoadConfig()
        {
            try
            {
                if (!File.Exists(CONFIG_PATH))
                {
                    CarregarValoresPadrao();
                    return;
                }

                string json = File.ReadAllText(CONFIG_PATH);

                if (string.IsNullOrWhiteSpace(json) || json.Trim() == "{}")
                {
                    MessageBox.Show("Arquivo de configuração vazio. Carregando valores padrão.",
                        "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    CarregarValoresPadrao();
                    return;
                }

                var config = JsonSerializer.Deserialize<OrganizadorShared.Models.ServiceConfig>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    AllowTrailingCommas = true,
                    ReadCommentHandling = JsonCommentHandling.Skip
                });

                if (config == null)
                {
                    CarregarValoresPadrao();
                    return;
                }

                // NOVA: Expandir variáveis de ambiente
                config.PastaAlvo = ExpandirCaminho(config.PastaAlvo);

                // VALIDAÇÃO das propriedades essenciais
                if (string.IsNullOrWhiteSpace(config.PastaAlvo))
                {
                    config.PastaAlvo = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                }

                if (config.IntervaloMinutos < 1)
                {
                    config.IntervaloMinutos = 5;
                }

                // NOVA: Expandir todos os caminhos personalizados
                var caminhos = new Dictionary<string, string>();
                if (config.CaminhosPersonalizados != null)
                {
                    foreach (var kvp in config.CaminhosPersonalizados)
                    {
                        string caminhoExpandido = ExpandirCaminho(kvp.Value);
                        caminhos[kvp.Key] = caminhoExpandido;
                    }
                }

                // Verificar se os caminhos existem
                var caminhosValidos = new Dictionary<string, string>();
                foreach (var kvp in caminhos)
                {
                    if (!string.IsNullOrWhiteSpace(kvp.Value) && Directory.Exists(kvp.Value))
                    {
                        caminhosValidos[kvp.Key] = kvp.Value;
                    }
                    else
                    {
                        Debug.WriteLine($"⚠ Caminho não encontrado: {kvp.Key} -> {kvp.Value}");
                        MessageBox.Show($"⚠ Caminho não encontrado e será removido:\n{kvp.Key} -> {kvp.Value}",
                            "Caminho Inválido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }

                if (caminhosValidos.Count == 0)
                {
                    MessageBox.Show("Nenhum caminho válido foi encontrado. Carregando valores padrão.",
                        "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    CarregarValoresPadrao();
                    return;
                }

                txtPasta.Text = config.PastaAlvo ?? string.Empty;
                numIntervalo.Value = Math.Max(1, Math.Min(1440, config.IntervaloMinutos));

                dgvCaminhos.Rows.Clear();
                caminhosPersonalizados = new Dictionary<string, string>(caminhosValidos);

                foreach (var caminho in caminhosValidos)
                {
                    dgvCaminhos.Rows.Add(caminho.Key, caminho.Value);
                }
            }
            catch (JsonException ex)
            {
                MessageBox.Show($"Arquivo de configuração corrompido:\n{ex.Message}\n\nCarregando valores padrão.",
                    "Erro de Configuração", MessageBoxButtons.OK, MessageBoxIcon.Warning);

                try
                {
                    File.Copy(CONFIG_PATH, CONFIG_PATH + $".corrupt.{DateTime.Now:yyyyMMdd_HHmmss}.bak", true);
                }
                catch { }

                CarregarValoresPadrao();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao carregar configuração:\n{ex.Message}", "Erro",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                CarregarValoresPadrao();
            }
        }

        // NOVO MÉTODO: Expandir variáveis de ambiente
        private string ExpandirCaminho(string caminho)
        {
            if (string.IsNullOrWhiteSpace(caminho))
                return caminho;

            // Expandir %USERPROFILE%, %TEMP%, etc.
            return Environment.ExpandEnvironmentVariables(caminho);
        }

        private void CarregarValoresPadrao()
        {
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            dgvCaminhos.Rows.Clear();
            dgvCaminhos.Rows.Add("Imagens", Path.Combine(userProfile, "Pictures"));
            dgvCaminhos.Rows.Add("Documentos", Path.Combine(userProfile, "Documents"));
            dgvCaminhos.Rows.Add("Videos", Path.Combine(userProfile, "Videos"));
            dgvCaminhos.Rows.Add("Audios", Path.Combine(userProfile, "Music"));
            dgvCaminhos.Rows.Add("Planilhas", Path.Combine(userProfile, "Documents", "Planilhas"));
            dgvCaminhos.Rows.Add("Compactados", Path.Combine(userProfile, "Downloads", "Compactados"));
            dgvCaminhos.Rows.Add("Executaveis", Path.Combine(userProfile, "Downloads", "Programas"));
            dgvCaminhos.Rows.Add("Outros", Path.Combine(userProfile, "Documents", "Outros"));
            dgvCaminhos.Rows.Add("Codigo", Path.Combine(userProfile, "Código"));
            dgvCaminhos.Rows.Add("3D", Path.Combine(userProfile, "3D"));
            dgvCaminhos.Rows.Add("Ebooks", Path.Combine(userProfile, "Ebooks"));
            dgvCaminhos.Rows.Add("Fontes", Path.Combine(userProfile, "Fontes"));
            dgvCaminhos.Rows.Add("Torrents", Path.Combine(userProfile, "Torrents"));
            dgvCaminhos.Rows.Add("legendas", Path.Combine(userProfile, "legendas"));
            dgvCaminhos.Rows.Add("Virtualizacao", Path.Combine(userProfile, "Virtualizacao"));
        }

        private async void NotificarServicoConfigAlterada()
        {
            try
            {
                // Envia sinal para o serviço recarregar a configuração
                using (var sc = new ServiceController(SERVICE_NAME))
                {
                    if (sc.Status == ServiceControllerStatus.Running)
                    {
                        // O serviço monitora mudanças no arquivo, então apenas salvamos
                        // e o FileSystemWatcher no serviço detectará a mudança
                        Debug.WriteLine("Configuração alterada - serviço será notificado automaticamente");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao notificar serviço: {ex.Message}");
            }
        }

        private async void btnSalvar_Click(object sender, EventArgs e)
        {
            if (!ValidarConfiguracao()) return;

            try
            {
                var caminhosDict = ColetarCaminhosDoGrid();
                if (caminhosDict == null) return;

                var config = new OrganizadorShared.Models.ServiceConfig()
                {
                    NomeDoServico = "Organizador de Arquivos",
                    PastaAlvo = txtPasta.Text.Trim(),
                    IntervaloMinutos = (int)numIntervalo.Value,
                    CaminhosPersonalizados = caminhosDict
                };

                var configService = new ConfigService();
                if (await configService.SalvarConfiguracaoAsync(config))
                {
                    // Notifica o serviço para recarregar a configuração
                    await _serviceCommunicator.RecarregarConfiguracaoAsync();

                    MessageBox.Show(
                        $"✓ Configurações salvas com sucesso!\n\n" +
                        $"Pasta: {config.PastaAlvo}\n" +
                        $"Intervalo: {config.IntervaloMinutos} minuto(s)\n" +
                        $"Categorias: {caminhosDict.Count}",
                        "Sucesso",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("Erro ao salvar configuração.", "Erro",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao salvar:\n\n{ex.Message}", "Erro",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Novo método para atualização assíncrona do status
        private async Task UpdateServiceStatusAsync(bool silent = false)
        {
            try
            {
                // Verificação direta do serviço Windows
                using (var sc = new ServiceController(SERVICE_NAME))
                {
                    sc.Refresh();

                    string statusPt = TraducirStatus(sc.Status);
                    Color statusColor = ObterCorStatus(sc.Status);

                    Invoke(new Action(() =>
                    {
                        panelStatusIndicator1.BackColor = statusColor;
                        lblServiceStatus.Text = statusPt;
                    }));

                    // Se o serviço estiver rodando, tenta obter status detalhado
                    if (sc.Status == ServiceControllerStatus.Running)
                    {
                        try
                        {
                            var status = await _serviceCommunicator.ObterStatusAsync();
                            if (status != null)
                            {
                                Invoke(new Action(() =>
                                {
                                    // Atualiza informações adicionais se disponíveis
                                    if (!string.IsNullOrEmpty(status.PastaAlvo))
                                    {
                                        // Atualiza UI com informações do status
                                    }
                                }));
                            }
                        }
                        catch
                        {
                            // Ignora erros na comunicação detalhada
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao obter status: {ex.Message}");
                Invoke(new Action(() =>
                {
                    panelStatusIndicator1.BackColor = Color.Orange;
                    lblServiceStatus.Text = "Erro ao verificar";
                }));
            }
        }

        private void InicializarMonitoramentoTempoReal()
        {
            var statusTimer = new System.Windows.Forms.Timer
            {
                Interval = 2000 // 2 segundos
            };

            statusTimer.Tick += async (s, e) => await AtualizarStatusTempoRealAsync();
            statusTimer.Start();
        }

        private async Task AtualizarStatusTempoRealAsync()
        {
            try
            {
                // COMENTE TODO ESTE CÓDIGO POR ENQUANTO - os campos não existem
                /*
                // Verificar se o arquivo de log do serviço foi atualizado recentemente
                var logPath = Path.Combine(_logPath, "servico.log");
                if (File.Exists(logPath))
                {
                    var lastWrite = File.GetLastWriteTime(logPath);
                    if (lastWrite > DateTime.Now.AddMinutes(-5))
                    {
                        // Serviço está ativo
                        lblStatusTempoReal.Text = "🟢 Ativo";
                        lblStatusTempoReal.ForeColor = Color.Green;
                    }
                }

                // Atualizar contadores se disponível
                await AtualizarContadoresAsync();
                */

                // APENAS DEBUG PARA VERIFICAR SE O MÉTODO ESTÁ SENDO CHAMADO
                Debug.WriteLine("AtualizarStatusTempoRealAsync chamado");
            }
            catch
            {
                // Ignora erros
            }
        }

        private bool ValidarConfiguracao()
        {
            if (string.IsNullOrWhiteSpace(txtPasta.Text))
            {
                MessageBox.Show("Por favor, informe uma pasta válida.", "Validação",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                BtnNav_Click(btnNavConfig, EventArgs.Empty);
                txtPasta.Focus();
                return false;
            }

            if (!Directory.Exists(txtPasta.Text))
            {
                var result = MessageBox.Show(
                    $"A pasta '{txtPasta.Text}' não existe.\n\nDeseja criá-la?",
                    "Pasta Não Encontrada",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    try
                    {
                        Directory.CreateDirectory(txtPasta.Text);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Erro ao criar pasta:\n{ex.Message}", "Erro",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return false;
                    }
                }
                else
                {
                    return false;
                }
            }

            return true;
        }

        private Dictionary<string, string> ColetarCaminhosDoGrid()
        {
            var caminhosDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (DataGridViewRow row in dgvCaminhos.Rows)
            {
                if (row.IsNewRow) continue;

                var categoria = row.Cells["Categoria"].Value?.ToString()?.Trim();
                var caminho = row.Cells["Caminho"].Value?.ToString()?.Trim();

                if (string.IsNullOrWhiteSpace(categoria))
                {
                    MessageBox.Show("Todas as categorias devem ter um nome.", "Validação",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return null;
                }

                if (string.IsNullOrWhiteSpace(caminho))
                {
                    MessageBox.Show($"A categoria '{categoria}' não tem um caminho definido.", "Validação",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return null;
                }

                if (caminhosDict.ContainsKey(categoria))
                {
                    MessageBox.Show($"Categoria '{categoria}' está duplicada.", "Duplicata",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return null;
                }

                caminhosDict[categoria] = caminho;
            }

            if (caminhosDict.Count == 0)
            {
                MessageBox.Show("Adicione pelo menos uma categoria.", "Validação",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }

            return caminhosDict;
        }

        private void SalvarConfiguracao(OrganizadorShared.Models.ServiceConfig config)
        {
            string directory = Path.GetDirectoryName(CONFIG_PATH);
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            // VALIDAÇÃO ANTES DE SALVAR
            if (config.CaminhosPersonalizados == null)
            {
                config.CaminhosPersonalizados = new Dictionary<string, string>();
            }

            string json = JsonSerializer.Serialize(config, options);

            // VALIDAR se o JSON é válido
            try
            {
                var tempConfig = JsonSerializer.Deserialize<OrganizadorShared.Models.ServiceConfig>(json, options);
                if (tempConfig == null)
                {
                    throw new Exception("JSON gerado é inválido");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao validar configuração:\n\n{ex.Message}", "Erro de Validação",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            for (int i = 0; i < 3; i++)
            {
                try
                {
                    // Backup seguro
                    if (File.Exists(CONFIG_PATH))
                    {
                        string backupPath = CONFIG_PATH + $".{DateTime.Now:yyyyMMdd_HHmmss}.bak";
                        File.Copy(CONFIG_PATH, backupPath, true);
                    }

                    // Escrever em arquivo temporário primeiro
                    string tempPath = CONFIG_PATH + ".tmp";
                    File.WriteAllText(tempPath, json);

                    // Substituir o arquivo original
                    if (File.Exists(CONFIG_PATH))
                    {
                        File.Delete(CONFIG_PATH);
                    }
                    File.Move(tempPath, CONFIG_PATH);

                    // Log para debug (opcional)
                    System.Diagnostics.Debug.WriteLine("✓ Configuração salva com sucesso em: " + CONFIG_PATH);
                    break;
                }
                catch (IOException) when (i < 2)
                {
                    System.Threading.Thread.Sleep(500);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Erro ao salvar configuração:\n\n{ex.Message}", "Erro",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    throw;
                }
            }
        }

        #endregion

        #region Gerenciamento de Caminhos

        private void btnAdicionarCaminho_Click(object sender, EventArgs e)
        {
            int index = dgvCaminhos.Rows.Add("Nova Categoria", "");
            dgvCaminhos.CurrentCell = dgvCaminhos.Rows[index].Cells["Categoria"];
            dgvCaminhos.BeginEdit(true);
        }

        private void btnRemoverCaminho_Click(object sender, EventArgs e)
        {
            if (dgvCaminhos.SelectedRows.Count == 0)
            {
                MessageBox.Show("Selecione uma ou mais linhas para remover.", "Atenção",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var result = MessageBox.Show(
                $"Remover {dgvCaminhos.SelectedRows.Count} categoria(s) selecionada(s)?",
                "Confirmar Remoção",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                var rowsToRemove = dgvCaminhos.SelectedRows.Cast<DataGridViewRow>()
                    .Where(r => !r.IsNewRow)
                    .ToList();

                foreach (var row in rowsToRemove)
                {
                    dgvCaminhos.Rows.Remove(row);
                }
            }
        }

        #endregion

        #region Controle do Serviço

        private void btnIniciar_Click(object sender, EventArgs e)
        {
            if (!VerificarConfiguracaoSalva()) return;

            ExecutarComandoServico("start", "Serviço iniciado com sucesso!", "iniciar");
        }

        private void btnParar_Click(object sender, EventArgs e)
        {
            ExecutarComandoServico("stop", "Serviço parado com sucesso!", "parar");
        }

        private void btnStatus_Click(object sender, EventArgs e)
        {
            UpdateServiceStatus(silent: false);
        }

        private bool VerificarConfiguracaoSalva()
        {
            if (!File.Exists(CONFIG_PATH))
            {
                var result = MessageBox.Show(
                    "Configuração não encontrada.\n\nDeseja salvar as configurações atuais antes de iniciar o serviço?",
                    "Configuração Necessária",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    btnSalvar_Click(this, EventArgs.Empty);
                    return File.Exists(CONFIG_PATH);
                }
                return false;
            }
            return true;
        }

        private void ExecutarComandoServico(string comando, string mensagemSucesso, string acaoNome)
        {
            try
            {
                //btnIniciar.Enabled = false;
                // btnParar.Enabled = false;
                //btnStatus.Enabled = false;

                // ✅ CORREÇÃO: Executar SC.EXE diretamente com elevação
                var psi = new ProcessStartInfo
                {
                    FileName = "sc.exe",
                    Arguments = $"{comando} \"{SERVICE_NAME}\"",
                    UseShellExecute = true,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    Verb = "runas"  // Solicita elevação de privilégios
                };

                using (var process = Process.Start(psi))
                {
                    if (process != null)
                    {
                        bool finalizou = process.WaitForExit(15000); // Timeout de 15 segundos

                        if (!finalizou)
                        {
                            process.Kill();
                            throw new Exception("Timeout - operação demorou muito");
                        }

                        if (process.ExitCode == 0)
                        {
                            // Aguarda o serviço processar o comando
                            System.Threading.Thread.Sleep(2000);
                            UpdateServiceStatus(silent: true);

                            MessageBox.Show(mensagemSucesso, "Sucesso",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else
                        {
                            string erroDetalhe = process.ExitCode switch
                            {
                                2 => "Serviço não encontrado. Reinstale o serviço.",
                                5 => "Acesso negado. Execute como Administrador.",
                                1060 => "Serviço não instalado.",
                                1062 => "Serviço não foi iniciado.",
                                _ => $"Erro desconhecido (código {process.ExitCode})"
                            };

                            throw new Exception(erroDetalhe);
                        }
                    }
                }
            }
            catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
            {
                MessageBox.Show(
                    "⚠ Operação cancelada pelo usuário.\n\n" +
                    "É necessário aceitar a elevação de privilégios para controlar o serviço.",
                    "Cancelado",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                string mensagemErro = $"❌ Erro ao {acaoNome} serviço:\n\n{ex.Message}\n\n";

                if (ex.Message.Contains("Acesso negado") || ex.Message.Contains("5"))
                {
                    mensagemErro += "💡 SOLUÇÃO:\n" +
                                   "1. Feche o programa\n" +
                                   "2. Clique direito no executável\n" +
                                   "3. Selecione 'Executar como administrador'\n" +
                                   "4. Tente novamente";
                }
                else if (ex.Message.Contains("não encontrado") || ex.Message.Contains("não instalado"))
                {
                    mensagemErro += "💡 SOLUÇÃO:\n" +
                                   "Use o botão '⚙ Instalar' para instalar o serviço primeiro.";
                }
                else
                {
                    mensagemErro += "💡 Verificações:\n" +
                                   "• O serviço está instalado?\n" +
                                   "• Você está executando como Administrador?\n" +
                                   "• O arquivo do serviço existe em C:\\AutoComput\\OrganizadorArquivos?";
                }

                MessageBox.Show(mensagemErro, "Erro",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                //   btnIniciar.Enabled = true;
                // btnParar.Enabled = true;
                // btnStatus.Enabled = true;
            }
        }

        private bool VerificarServicoInstalado()
        {
            try
            {
                using (var sc = new ServiceController(SERVICE_NAME))
                {
                    var status = sc.Status; // Força verificação
                    return true;
                }
            }
            catch (InvalidOperationException)
            {
                var result = MessageBox.Show(
                    "⚠ SERVIÇO NÃO INSTALADO\n\n" +
                    "O serviço 'OrganizadorService' não foi encontrado.\n\n" +
                    "Deseja instalar agora?",
                    "Serviço Não Encontrado",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (result == DialogResult.Yes)
                {
                    InstalarServico();
                }
                return false;
            }
        }

        private void UpdateServiceStatus(bool silent = false)
        {
            try
            {
                using (var sc = new ServiceController(SERVICE_NAME))
                {
                    sc.Refresh();

                    string statusPt = TraducirStatus(sc.Status);
                    Color statusColor = ObterCorStatus(sc.Status);

                    panelStatusIndicator1.BackColor = statusColor;
                    lblServiceStatus.Text = statusPt;

                    //  btnIniciar.Enabled = (sc.Status == ServiceControllerStatus.Stopped);
                    //   btnParar.Enabled = (sc.Status == ServiceControllerStatus.Running);

                    if (!silent)
                    {
                        MessageBox.Show($"Status: {statusPt}", "Status do Serviço",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (InvalidOperationException)
            {
                panelStatusIndicator1.BackColor = Color.FromArgb(231, 76, 60);
                lblServiceStatus.Text = "Serviço não encontrado";
                //   btnIniciar.Enabled = false;
                //    btnParar.Enabled = false;

                if (!silent)
                {
                    MessageBox.Show(
                        "Serviço não encontrado.\n\nVerifique se o serviço está instalado no sistema.",
                        "Serviço Não Encontrado",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                panelStatusIndicator1.BackColor = Color.FromArgb(231, 76, 60);
                lblServiceStatus.Text = "Erro ao verificar";

                if (!silent)
                {
                    MessageBox.Show($"Erro ao verificar status:\n\n{ex.Message}", "Erro",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private Color ObterCorStatus(ServiceControllerStatus status)
        {
            return status switch
            {
                ServiceControllerStatus.Running => Color.FromArgb(39, 174, 96),
                ServiceControllerStatus.Stopped => Color.FromArgb(189, 195, 199),
                ServiceControllerStatus.Paused => Color.FromArgb(241, 196, 15),
                _ => Color.FromArgb(52, 152, 219)
            };
        }

        private string TraducirStatus(ServiceControllerStatus status)
        {
            return status switch
            {
                ServiceControllerStatus.Running => "Em Execução",
                ServiceControllerStatus.Stopped => "Parado",
                ServiceControllerStatus.Paused => "Pausado",
                ServiceControllerStatus.StartPending => "Iniciando...",
                ServiceControllerStatus.StopPending => "Parando...",
                ServiceControllerStatus.ContinuePending => "Continuando...",
                ServiceControllerStatus.PausePending => "Pausando...",
                _ => status.ToString()
            };
        }

        #endregion

        #region Validação em Tempo Real

        private void txtPasta_TextChanged(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtPasta.Text))
            {
                txtPasta.ForeColor = Color.FromArgb(87, 96, 111);
                return;
            }

            txtPasta.ForeColor = Directory.Exists(txtPasta.Text)
                ? Color.FromArgb(39, 174, 96)
                : Color.FromArgb(231, 76, 60);
        }

        #endregion

        #region Limpeza

        private void InstalarServico()
        {
            try
            {
                string serviceExePath = @"C:\AutoComput\OrganizadorArquivos\OrganizadorService.exe";

                // ✅ VERIFICAÇÃO MELHORADA DO EXECUTÁVEL
                if (!File.Exists(serviceExePath))
                {
                    // Tenta encontrar o executável em locais comuns
                    string[] possiveisCaminhos = {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "OrganizadorService.exe"),
                Path.Combine(Directory.GetCurrentDirectory(), "OrganizadorService.exe"),
                @"C:\AutoComput\OrganizadorArquivos\OrganizadorService\bin\Debug\net8.0\win-x86\OrganizadorService.exe",
                @"C:\AutoComput\OrganizadorArquivos\OrganizadorService\bin\Release\net8.0\win-x86\OrganizadorService.exe"
            };

                    serviceExePath = possiveisCaminhos.FirstOrDefault(File.Exists);

                    if (string.IsNullOrEmpty(serviceExePath))
                    {
                        MessageBox.Show(
                            "❌ Executável do serviço não encontrado.\n\n" +
                            "Compile o projeto OrganizadorService primeiro e certifique-se de que o arquivo OrganizadorService.exe existe.",
                            "Arquivo Não Encontrado",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                        return;
                    }
                }

                // ✅ VERIFICA SE JÁ ESTÁ INSTALADO
                if (VerificarSeServicoExiste())
                {
                    var result = MessageBox.Show(
                        "O serviço já está instalado. Deseja reinstalar?",
                        "Serviço Já Instalado",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);

                    if (result == DialogResult.Yes)
                    {
                        DesinstalarServico();
                        System.Threading.Thread.Sleep(2000);
                    }
                    else
                    {
                        return;
                    }
                }

                // ✅ INSTALAÇÃO SIMPLIFICADA E CONFIÁVEL
                var psi = new ProcessStartInfo
                {
                    FileName = "sc.exe",
                    Arguments = $"create \"OrganizadorService\" binPath= \"{serviceExePath}\" start= auto DisplayName= \"Organizador de Arquivos\"",
                    UseShellExecute = true,
                    Verb = "runas"
                };

                using (var process = Process.Start(psi))
                {
                    process.WaitForExit(30000); // 30 segundos timeout

                    if (process.ExitCode == 0)
                    {
                        MessageBox.Show(
                            "✅ Serviço instalado com sucesso!\n\n" +
                            "O serviço foi instalado e configurado para iniciar automaticamente.",
                            "Instalação Concluída",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                    else
                    {
                        throw new Exception($"Código de erro: {process.ExitCode}");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"❌ Erro ao instalar serviço:\n\n{ex.Message}\n\n" +
                    "Certifique-se de:\n" +
                    "• Executar como Administrador\n" +
                    "• Ter o .NET 8.0 Runtime instalado\n" +
                    "• O arquivo OrganizadorService.exe existe",
                    "Erro de Instalação",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }


        private bool VerificarSeServicoExiste()
        {
            try
            {
                using (var sc = new ServiceController("OrganizadorService"))
                {
                    var status = sc.Status;
                    return true;
                }
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        private void DesinstalarServico()
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = "/c sc stop \"OrganizadorService\" & sc delete \"OrganizadorService\"",
                    UseShellExecute = true,
                    CreateNoWindow = false,
                    Verb = "runas"
                };

                using (var process = Process.Start(psi))
                {
                    process?.WaitForExit(10000);
                }
            }
            catch (Exception ex)
            {
                // SUBSTITUA _logger.LogError por:
                Debug.WriteLine($"Erro ao desinstalar serviço: {ex.Message}");
            }
        }

        private string ObterCaminhoServico()
        {
            // Tenta encontrar o executável do serviço em vários locais possíveis
            var possiveisCaminhos = new[]
            {
        @"C:\AutoComput\OrganizadorArquivos\OrganizadorService.exe",
        Path.Combine(Application.StartupPath, "OrganizadorService.exe"),
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "OrganizadorService.exe"),
        Path.Combine(Environment.CurrentDirectory, "OrganizadorService.exe")
    };

            return possiveisCaminhos.FirstOrDefault(File.Exists);
        }

        private void btnInstalarServico_Click(object sender, EventArgs e)
        {
            var result = MessageBox.Show(
                "Deseja instalar o serviço OrganizadorService?\n\nÉ necessário executar como Administrador.",
                "Instalar Serviço",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                InstalarServico();
            }
        }

        private void VerificarStatusCompleto()
        {
            try
            {
                // Verifica se o serviço existe
                using (var sc = new ServiceController(SERVICE_NAME))
                {
                    sc.Refresh();
                    UpdateServiceStatus(silent: true);
                }
            }
            catch (InvalidOperationException)
            {
                // Serviço não existe
                panelStatusIndicator1.BackColor = Color.Orange;
                lblServiceStatus.Text = "Serviço Não Instalado";
                //  btnIniciar.Enabled = false;
                //  btnParar.Enabled = false;

                // Mostra botão de instalação
                //  btnInstalarServico.Visible = true;
            }
        }



        private bool VerificarCaminhoServico()
        {
            try
            {
                using (var process = new Process())
                {
                    process.StartInfo = new ProcessStartInfo
                    {
                        FileName = "sc",
                        Arguments = "qc OrganizadorService",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        CreateNoWindow = true
                    };

                    process.Start();
                    string output = process.StandardOutput.ReadToEnd();
                    process.WaitForExit();

                    // Extrair o caminho do binário
                    var lines = output.Split('\n');
                    var binPathLine = lines.FirstOrDefault(l => l.Contains("NOME_DO_CAMINHO_BINÁRIO"));

                    if (!string.IsNullOrEmpty(binPathLine))
                    {
                        var parts = binPathLine.Split(':');
                        if (parts.Length >= 2)
                        {
                            string currentPath = parts[1].Trim();
                            string correctPath = @"C:\AutoComput\OrganizadorArquivos\OrganizadorService.exe";

                            if (!currentPath.Equals(correctPath, StringComparison.OrdinalIgnoreCase))
                            {
                                var result = MessageBox.Show(
                                    $"O serviço está configurado com o caminho errado:\n{currentPath}\n\n" +
                                    $"Deseja corrigir para:\n{correctPath}?",
                                    "Caminho do Serviço Incorreto",
                                    MessageBoxButtons.YesNo,
                                    MessageBoxIcon.Warning);

                                if (result == DialogResult.Yes)
                                {
                                    CorrigirCaminhoServico(correctPath);
                                    return true;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao verificar caminho: {ex.Message}");
            }

            return false;
        }

        private void CorrigirCaminhoServico(string novoCaminho)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "sc",
                    Arguments = $"config OrganizadorService binPath= \"{novoCaminho}\"",
                    Verb = "runas",
                    UseShellExecute = true
                };

                using (var process = Process.Start(psi))
                {
                    process.WaitForExit();

                    if (process.ExitCode == 0)
                    {
                        MessageBox.Show("Caminho do serviço corrigido com sucesso!", "Sucesso",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        MessageBox.Show("Erro ao corrigir caminho do serviço.", "Erro",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro: {ex.Message}", "Erro",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        private void panelServiceControl_Paint(object sender, PaintEventArgs e)
        {

        }

        private void lblServiceTitle_Click(object sender, EventArgs e)
        {

        }

        private void panelContent_Paint(object sender, PaintEventArgs e)
        {

        }

        private void panelSidebar_Paint(object sender, PaintEventArgs e)
        {

        }

        private void lblTitle_Click(object sender, EventArgs e)
        {

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void lblServiceStatus_Click(object sender, EventArgs e)
        {

        }

        private void process2_Exited(object sender, EventArgs e)
        {

        }

        private void process1_Exited(object sender, EventArgs e)
        {

        }

        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {

        }
    }
}
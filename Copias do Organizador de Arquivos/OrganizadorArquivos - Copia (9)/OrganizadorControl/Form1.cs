using Microsoft.Extensions.Logging;
using OrganizadorControl;
using OrganizadorControl.Services;
using OrganizadorShared.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.ServiceProcess;
using System.Text.Json;
using System.Windows.Forms;

namespace OrganizadorControl
{
    public partial class Form1 : Form
    {
        #region Constantes

        private const string CONFIG_PATH = @"C:\AutoComput\OrganizadorArquivos\config.json";
        private const string SERVICE_NAME = "OrganizadorService";
        private const string SERVICE_EXE_PATH = @"C:\AutoComput\OrganizadorArquivos\OrganizadorService\bin\Debug\net8.0\OrganizadorService.exe";
        private const int STATUS_UPDATE_INTERVAL = 5000;
        private const int SERVICE_OPERATION_TIMEOUT = 15000;
        private const int SERVICE_START_DELAY = 2000;

        #endregion

        #region Campos Privados

        private Dictionary<string, string> caminhosPersonalizados;
        private Button currentNavButton;
        private System.Windows.Forms.Timer statusUpdateTimer;

        #endregion

        #region Construtor

        public Form1()
        {
            InitializeComponent();
            CustomizeControls();
            ConfigurarDataGridView();
            InicializarTimer();
            caminhosPersonalizados = new Dictionary<string, string>();
            currentNavButton = btnNavConfig;
        }

        #endregion

        #region Inicialização e Configuração

        private void InicializarTimer()
        {
            statusUpdateTimer = new System.Windows.Forms.Timer
            {
                Interval = STATUS_UPDATE_INTERVAL
            };
            statusUpdateTimer.Tick += (s, e) => UpdateServiceStatus(silent: true);
        }

        private void ConfigurarDataGridView()
        {
            dgvCaminhos.Columns.Clear();
            dgvCaminhos.AllowUserToAddRows = true;
            dgvCaminhos.EditMode = DataGridViewEditMode.EditOnEnter;

            dgvCaminhos.Columns.AddRange(
                CriarColunaCategoria(),
                CriarColunaCaminho(),
                CriarColunaBrowse()
            );

            dgvCaminhos.CellContentClick += DgvCaminhos_CellContentClick;
            dgvCaminhos.CellValidating += DgvCaminhos_CellValidating;
        }

        private DataGridViewTextBoxColumn CriarColunaCategoria()
        {
            return new DataGridViewTextBoxColumn
            {
                Name = "Category",
                HeaderText = "CATEGORY",
                Width = 200,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
        }

        private DataGridViewTextBoxColumn CriarColunaCaminho()
        {
            return new DataGridViewTextBoxColumn
            {
                Name = "Path",
                HeaderText = "DESTINATION PATH",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
        }

        private DataGridViewButtonColumn CriarColunaBrowse()
        {
            return new DataGridViewButtonColumn
            {
                Name = "Browse",
                HeaderText = "",
                Text = "📁",
                UseColumnTextForButtonValue = true,
                Width = 50
            };
        }

        private void DgvCaminhos_CellValidating(object sender, DataGridViewCellValidatingEventArgs e)
        {
            if (dgvCaminhos.Columns[e.ColumnIndex].Name != "Category") return;

            string novaCategoria = e.FormattedValue?.ToString()?.Trim();

            if (string.IsNullOrWhiteSpace(novaCategoria))
            {
                e.Cancel = true;
                ExibirMensagem("The category cannot be empty.", "Validation", MessageBoxIcon.Warning);
                return;
            }

            if (CategoriaJaExiste(novaCategoria, e.RowIndex))
            {
                e.Cancel = true;
                ExibirMensagem($"The category '{novaCategoria}' already exists.", "Duplicate", MessageBoxIcon.Warning);
            }
        }

        private bool CategoriaJaExiste(string categoria, int rowIndexAtual)
        {
            for (int i = 0; i < dgvCaminhos.Rows.Count; i++)
            {
                if (i == rowIndexAtual || dgvCaminhos.Rows[i].IsNewRow) continue;

                var categoriaExistente = dgvCaminhos.Rows[i].Cells["Category"].Value?.ToString()?.Trim();
                if (string.Equals(categoriaExistente, categoria, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private void DgvCaminhos_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.ColumnIndex != dgvCaminhos.Columns["Browse"].Index || e.RowIndex < 0) return;

            SelecionarPastaParaLinha(e.RowIndex);
        }

        private void SelecionarPastaParaLinha(int rowIndex)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Select the destination folder";
                dialog.ShowNewFolderButton = true;

                var caminhoAtual = dgvCaminhos.Rows[rowIndex].Cells["Path"].Value?.ToString();
                if (!string.IsNullOrWhiteSpace(caminhoAtual) && Directory.Exists(caminhoAtual))
                {
                    dialog.SelectedPath = caminhoAtual;
                }

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    dgvCaminhos.Rows[rowIndex].Cells["Path"].Value = dialog.SelectedPath;
                }
            }
        }

        private void CustomizeControls()
        {
            ConfigurarEfeitosHover();
            ConfigurarEventosControles();
        }

        private void ConfigurarEfeitosHover()
        {
            AddMinimalHover(btnBrowse, Color.FromArgb(240, 242, 245), Color.FromArgb(250, 251, 252));
            AddMinimalHover(btnSalvar, Color.FromArgb(20, 29, 36), Color.FromArgb(30, 39, 46));
            AddMinimalHover(btnIniciar, Color.FromArgb(20, 29, 36), Color.FromArgb(30, 39, 46));
            AddMinimalHover(btnParar, Color.FromArgb(240, 242, 245), Color.White);
            AddMinimalHover(btnStatus, Color.FromArgb(240, 242, 245), Color.White);

            AddNavHover(btnNavConfig);
            AddNavHover(btnNavPaths);
        }

        private void ConfigurarEventosControles()
        {
            btnBrowse.Click += BtnBrowse_Click;
            txtPasta.Padding = new Padding(15, 10, 15, 10);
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

            AtualizarNavegacao(clickedBtn);
            AlternarPaginas(clickedBtn);

            if (clickedBtn == btnNavConfig)
            {
                UpdateServiceStatus(silent: true);
            }
        }

        private void AtualizarNavegacao(Button clickedBtn)
        {
            if (currentNavButton != null)
            {
                currentNavButton.BackColor = Color.Transparent;
                currentNavButton.ForeColor = Color.FromArgb(87, 96, 111);
            }

            currentNavButton = clickedBtn;
            clickedBtn.BackColor = Color.FromArgb(240, 242, 245);
            clickedBtn.ForeColor = Color.FromArgb(30, 39, 46);

            panelIndicator.Top = clickedBtn.Top;
        }

        private void AlternarPaginas(Button clickedBtn)
        {
            panelConfigPage.Visible = (clickedBtn == btnNavConfig);
            panelPathsPage.Visible = (clickedBtn == btnNavPaths);
        }

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Select the folder to be monitored";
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

        private void Form1_Load(object sender, EventArgs e)
        {
            LoadConfig();
            VerificarEInicializarServico();
            InicializarInterface();
        }

        private void VerificarEInicializarServico()
        {
            if (!VerificarSeServicoExiste())
            {
                ExibirAvisoServicoNaoInstalado();
            }
            else
            {
                btnInstalarServico.Visible = true;
                VerificarCaminhoServico();
                UpdateServiceStatus(silent: true);
            }

            VerificarServicoInstalado();
        }

        private void ExibirAvisoServicoNaoInstalado()
        {
            btnInstalarServico.Visible = true;
            panelStatusIndicator.BackColor = Color.Orange;
            lblServiceStatus.Text = "⚠ Service not installed";

            var result = MessageBox.Show(
                "⚠ SERVICE NOT INSTALLED\n\n" +
                "The service 'OrganizadorService' was not found on Windows.\n\n" +
                "Do you want to install now?",
                "Service Not Installed",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result == DialogResult.Yes)
            {
                InstalarServico();
            }
        }

        private void InicializarInterface()
        {
            UpdateServiceStatus(silent: true);
            BtnNav_Click(btnNavConfig, EventArgs.Empty);
            statusUpdateTimer.Start();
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

                var config = CarregarArquivoConfig();
                if (config == null)
                {
                    CarregarValoresPadrao();
                    return;
                }

                ValidarEAplicarConfiguracao(config);
            }
            catch (JsonException ex)
            {
                TratarErroConfiguracao(ex);
            }
            catch (Exception ex)
            {
                ExibirMensagem($"Error loading configuration:\n{ex.Message}", "Erro", MessageBoxIcon.Error);
                CarregarValoresPadrao();
            }
        }

        private ServiceConfig CarregarArquivoConfig()
        {
            string json = File.ReadAllText(CONFIG_PATH);

            if (string.IsNullOrWhiteSpace(json) || json.Trim() == "{}")
            {
                ExibirMensagem("Empty configuration file. Loading default values.", "Warning", MessageBoxIcon.Warning);
                return null;
            }

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true,
                ReadCommentHandling = JsonCommentHandling.Skip
            };

            return JsonSerializer.Deserialize<ServiceConfig>(json, options);
        }

        private void ValidarEAplicarConfiguracao(ServiceConfig config)
        {
            config.PastaAlvo = ExpandirCaminho(config.PastaAlvo);

            if (string.IsNullOrWhiteSpace(config.PastaAlvo))
            {
                config.PastaAlvo = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            }

            if (config.IntervaloMinutos < 1)
            {
                config.IntervaloMinutos = 5;
            }

            var caminhosValidos = ProcessarCaminhosPersonalizados(config.CaminhosPersonalizados);

            if (caminhosValidos.Count == 0)
            {
                ExibirMensagem("No valid path was found. Loading default values.", "Warning", MessageBoxIcon.Warning);
                CarregarValoresPadrao();
                return;
            }

            AplicarConfiguracaoNaInterface(config, caminhosValidos);
        }

        private Dictionary<string, string> ProcessarCaminhosPersonalizados(Dictionary<string, string> caminhos)
        {
            var caminhosExpandidos = ExpandirCaminhos(caminhos);
            return ValidarECriarCaminhos(caminhosExpandidos);
        }

        private Dictionary<string, string> ExpandirCaminhos(Dictionary<string, string> caminhos)
        {
            var resultado = new Dictionary<string, string>();

            if (caminhos == null) return resultado;

            foreach (var kvp in caminhos)
            {
                string caminhoExpandido = ExpandirCaminho(kvp.Value);
                resultado[kvp.Key] = caminhoExpandido;
            }

            return resultado;
        }

        private Dictionary<string, string> ValidarECriarCaminhos(Dictionary<string, string> caminhos)
        {
            var caminhosValidos = new Dictionary<string, string>();

            foreach (var kvp in caminhos)
            {
                if (string.IsNullOrWhiteSpace(kvp.Value)) continue;

                if (!Directory.Exists(kvp.Value))
                {
                    if (!TentarCriarDiretorio(kvp.Key, kvp.Value)) continue;
                }

                caminhosValidos[kvp.Key] = kvp.Value;
            }

            return caminhosValidos;
        }

        private bool TentarCriarDiretorio(string categoria, string caminho)
        {
            try
            {
                Directory.CreateDirectory(caminho);
                Debug.WriteLine($"✓ Folder created: {categoria} -> {caminho}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"⚠ Error creating folder: {categoria} -> {caminho}: {ex.Message}");
                return false;
            }
        }

        private void AplicarConfiguracaoNaInterface(ServiceConfig config, Dictionary<string, string> caminhosValidos)
        {
            txtPasta.Text = config.PastaAlvo ?? string.Empty;
            numIntervalo.Value = Math.Max(1, Math.Min(1440, config.IntervaloMinutos));

            dgvCaminhos.Rows.Clear();
            caminhosPersonalizados = new Dictionary<string, string>(caminhosValidos);

            foreach (var caminho in caminhosValidos)
            {
                dgvCaminhos.Rows.Add(caminho.Key, caminho.Value);
            }
        }

        private void TratarErroConfiguracao(JsonException ex)
        {
            ExibirMensagem(
                $"Corrupted configuration file:\n{ex.Message}\n\nLoading default values.",
                "Configuration Error",
                MessageBoxIcon.Warning);

            CriarBackupConfiguracao();
            CarregarValoresPadrao();
        }

        private void CriarBackupConfiguracao()
        {
            try
            {
                string backupPath = $"{CONFIG_PATH}.corrupt.{DateTime.Now:yyyyMMdd_HHmmss}.bak";
                File.Copy(CONFIG_PATH, backupPath, true);
            }
            catch
            {
                // Ignora erro no backup
            }
        }

        private string ExpandirCaminho(string caminho)
        {
            if (string.IsNullOrWhiteSpace(caminho)) return caminho;
            return Environment.ExpandEnvironmentVariables(caminho);
        }

        private void CarregarValoresPadrao()
        {
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            var categoriasDefault = new[]
            {
                ("Images", Path.Combine(userProfile,"Pictures")),
                ("Documents", Path.Combine(userProfile, "Documents")),
                ("Spreadsheets", Path.Combine(userProfile, "Documents", "Spreadsheets")),
                ("Presentations", Path.Combine(userProfile, "Documents", "Presentations")),
                ("Videos", Path.Combine(userProfile, "Videos")),
                ("Audio", Path.Combine(userProfile, "Music")),
                ("Compressed", Path.Combine(userProfile, "Compressed")),
                ("Executables", Path.Combine(userProfile, "Programas")),
                ("Codes", Path.Combine(userProfile, "Codes")),
                ("3D Models", Path.Combine(userProfile, "3D Models")),
                ("Ebooks", Path.Combine(userProfile, "Documents", "Ebooks")),
                ("Font", Path.Combine(userProfile, "Documents", "Font")),
                ("Torrents", Path.Combine(userProfile, "Torrents")),
                ("Subtitles", Path.Combine(userProfile, "Documents", "Subtitles")),
                ("Virtual Machine", Path.Combine (userProfile, "Virtual Machine")),
                ("Database", Path.Combine (userProfile, "Database")),
                ("Other", Path.Combine(userProfile, "Outros"))
            };

            dgvCaminhos.Rows.Clear();
            foreach (var (categoria, caminho) in categoriasDefault)
            {
                dgvCaminhos.Rows.Add(categoria, Path.Combine(userProfile, caminho));
            }
        }

        private void NotificarServicoConfigAlterada()
        {
            try
            {
                using (var sc = new ServiceController(SERVICE_NAME))
                {
                    if (sc.Status == ServiceControllerStatus.Running)
                    {
                        Debug.WriteLine("Configuration changed - service will be automatically notified");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error notifying service: {ex.Message}");
            }
        }

        private async void btnSalvar_Click(object sender, EventArgs e)
        {
            if (!ValidarConfiguracao()) return;

            try
            {
                var caminhosDict = ColetarCaminhosDoGrid();
                if (caminhosDict == null) return;

                var config = new ServiceConfig
                {
                    NomeDoServico = "File Organizer",
                    PastaAlvo = txtPasta.Text.Trim(),
                    IntervaloMinutos = (int)numIntervalo.Value,
                    CaminhosPersonalizados = caminhosDict
                };

                if (await ConfigService.SalvarConfiguracaoAsync(config))
                {
                    NotificarServicoConfigAlterada();
                    ExibirMensagemSucesso(config, caminhosDict.Count);
                }
            }
            catch (UnauthorizedAccessException)
            {
                ExibirMensagem(
                    "Access denied when saving settings.\n\nRun as Administrator.",
                    "Permission Error",
                    MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                ExibirMensagem($"Error saving:\n\n{ex.Message}", "Erro", MessageBoxIcon.Error);
            }
        }

        private void ExibirMensagemSucesso(ServiceConfig config, int totalCategorias)
        {
            MessageBox.Show(
                $"✓ Settings saved successfully!\n\n" +
                $"Folder: {config.PastaAlvo}\n" +
                $"Interval: {config.IntervaloMinutos} minute(s)\n" +
                $"Categories: {totalCategorias}",
                "Success",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private bool ValidarConfiguracao()
        {
            if (string.IsNullOrWhiteSpace(txtPasta.Text))
            {
                ExibirMensagem("Please provide a valid folder.", "Validation", MessageBoxIcon.Warning);
                BtnNav_Click(btnNavConfig, EventArgs.Empty);
                txtPasta.Focus();
                return false;
            }

            if (!Directory.Exists(txtPasta.Text))
            {
                return VerificarECriarPasta(txtPasta.Text);
            }

            return true;
        }

        private bool VerificarECriarPasta(string caminho)
        {
            var result = MessageBox.Show(
                $"The folder '{caminho}' does not exist.\n\nDo you want to create it?",
                "Folder Not Found",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result != DialogResult.Yes) return false;

            try
            {
                Directory.CreateDirectory(caminho);
                return true;
            }
            catch (Exception ex)
            {
                ExibirMensagem($"Error creating folder:\n{ex.Message}", "Erro", MessageBoxIcon.Error);
                return false;
            }
        }

        private Dictionary<string, string> ColetarCaminhosDoGrid()
        {
            var caminhosDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (DataGridViewRow row in dgvCaminhos.Rows)
            {
                if (row.IsNewRow) continue;

                var categoria = row.Cells["Category"].Value?.ToString()?.Trim();
                var caminho = row.Cells["Path"].Value?.ToString()?.Trim();

                if (!ValidarLinhaCaminho(categoria, caminho, caminhosDict))
                {
                    return null;
                }

                caminhosDict[categoria] = caminho;
            }

            if (caminhosDict.Count == 0)
            {
                ExibirMensagem("Add at least one category.", "Validation", MessageBoxIcon.Warning);
                return null;
            }

            return caminhosDict;
        }

        private bool ValidarLinhaCaminho(string categoria, string caminho, Dictionary<string, string> caminhosExistentes)
        {
            if (string.IsNullOrWhiteSpace(categoria))
            {
                ExibirMensagem("All categories must have a name.", "Validation", MessageBoxIcon.Warning);
                return false;
            }

            if (string.IsNullOrWhiteSpace(caminho))
            {
                ExibirMensagem($"The category '{categoria}' does not have a defined path.", "Validation", MessageBoxIcon.Warning);
                return false;
            }

            if (caminhosExistentes.ContainsKey(categoria))
            {
                ExibirMensagem($"Category '{categoria}' is duplicated.", "Duplicate", MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        #endregion

        #region Controle do Serviço

        private void btnIniciar_Click(object sender, EventArgs e)
        {
            if (!VerificarConfiguracaoSalva()) return;
            ExecutarComandoServico("start", "Service started successfully!", "Start");
        }

        private void btnParar_Click(object sender, EventArgs e)
        {
            ExecutarComandoServico("stop", "Service stopped successfully!", "Stop");
        }

        private void btnStatus_Click(object sender, EventArgs e)
        {
            UpdateServiceStatus(silent: false);
        }

        private bool VerificarConfiguracaoSalva()
        {
            if (File.Exists(CONFIG_PATH)) return true;

            var result = MessageBox.Show(
                "Configuration not found.\n\nDo you want to save the current settings before starting the service?",
                "Required Configuration",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                btnSalvar_Click(this, EventArgs.Empty);
                return File.Exists(CONFIG_PATH);
            }

            return false;
        }

        private void ExecutarComandoServico(string comando, string mensagemSucesso, string acaoNome)
        {
            try
            {
                DesabilitarBotoesServico();

                var psi = CriarProcessStartInfo("sc.exe", $"{comando} \"{SERVICE_NAME}\"");

                using (var process = Process.Start(psi))
                {
                    ProcessarComandoServico(process, mensagemSucesso, acaoNome);
                }
            }
            catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
            {
                ExibirMensagemCancelamentoUsuario();
            }
            catch (Exception ex)
            {
                ExibirErroComandoServico(ex, acaoNome);
            }
            finally
            {
                HabilitarBotoesServico();
            }
        }

        private void DesabilitarBotoesServico()
        {
            btnIniciar.Enabled = false;
            btnParar.Enabled = false;
            btnStatus.Enabled = false;
        }

        private void HabilitarBotoesServico()
        {
            btnIniciar.Enabled = true;
            btnParar.Enabled = true;
            btnStatus.Enabled = true;
        }

        private ProcessStartInfo CriarProcessStartInfo(string fileName, string arguments)
        {
            return new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = true,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                Verb = "runas"
            };
        }

        private void ProcessarComandoServico(Process process, string mensagemSucesso, string acaoNome)
        {
            if (process == null) return;

            bool finalizou = process.WaitForExit(SERVICE_OPERATION_TIMEOUT);

            if (!finalizou)
            {
                process.Kill();
                throw new Exception("Timeout - The operation timed out.");
            }

            if (process.ExitCode == 0)
            {
                System.Threading.Thread.Sleep(SERVICE_START_DELAY);
                UpdateServiceStatus(silent: true);
                ExibirMensagem(mensagemSucesso, "Success", MessageBoxIcon.Information);
            }
            else
            {
                throw new Exception(ObterMensagemErroServico(process.ExitCode));
            }
        }

        private string ObterMensagemErroServico(int exitCode)
        {
            return exitCode switch
            {
                2 => "Service not found. Reinstall the service.",
                5 => "Access denied. Run as Administrator.",
                1060 => "Service not installed.",
                1062 => "Service was not started.",
                _ => $"Unknown Error (Code {exitCode})"
            };
        }

        private void ExibirMensagemCancelamentoUsuario()
        {
            MessageBox.Show(
                "⚠ Operation cancelled by user.\n\n" +
                "It is necessary to accept the privilege elevation to control the service.",
                "Cancelled",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        private void ExibirErroComandoServico(Exception ex, string acaoNome)
        {
            string mensagemErro = $"❌ Error {acaoNome} Service: \n\n{ex.Message}\n\n";
            mensagemErro += ObterSolucaoErro(ex.Message);

            ExibirMensagem(mensagemErro, "Erro", MessageBoxIcon.Error);
        }

        private string ObterSolucaoErro(string mensagemErro)
        {
            if (mensagemErro.Contains("Access Denied") || mensagemErro.Contains("5"))
            {
                return "💡 POTENTIAL SOLUTIONS:\n" +
                       "1. Close the program\n" +
                       "2. Right-click on the executable\n" +
                       "3. Select 'Run as administrator''\n" +
                       "4. Try again";
            }

            if (mensagemErro.Contains("not found") || mensagemErro.Contains("not installed"))
            {
                return "💡 POTENTIAL SOLUTIONS:\n" +
                       "Use the '⚙ Install' button to install the service first.";
            }

            return "💡 Checks:\n" +
                   "• Is the service installed?\n" +
                   "• Are you running as Administrator?\n" +
                   "• The service file exists in C:\\AutoComput\\OrganizadorArquivos?";
        }

        private bool VerificarServicoInstalado()
        {
            try
            {
                using (var sc = new ServiceController(SERVICE_NAME))
                {
                    var status = sc.Status;
                    return true;
                }
            }
            catch (InvalidOperationException)
            {
                return SolicitarInstalacaoServico();
            }
        }

        private bool SolicitarInstalacaoServico()
        {
            var result = MessageBox.Show(
                "⚠ SERVICE NOT INSTALLED\n\n" +
                "The service 'OrganizadorService' was not found.\n\n" +
                "Do you want to install now?",
                "Service Not Found",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result == DialogResult.Yes)
            {
                InstalarServico();
            }

            return false;
        }

        private void UpdateServiceStatus(bool silent = false)
        {
            try
            {
                using (var sc = new ServiceController(SERVICE_NAME))
                {
                    sc.Refresh();
                    AtualizarInterfaceStatus(sc.Status, silent);
                }
            }
            catch (InvalidOperationException)
            {
                TratarServicoNaoEncontrado(silent);
            }
            catch (Exception ex)
            {
                TratarErroVerificacaoStatus(ex, silent);
            }
        }

        private void AtualizarInterfaceStatus(ServiceControllerStatus status, bool silent)
        {
            string statusPt = TraducirStatus(status);
            Color statusColor = ObterCorStatus(status);

            panelStatusIndicator.BackColor = statusColor;
            lblServiceStatus.Text = statusPt;

            btnIniciar.Enabled = (status == ServiceControllerStatus.Stopped);
            btnParar.Enabled = (status == ServiceControllerStatus.Running);

            if (!silent)
            {
                ExibirMensagem($"Status: {statusPt}", "Service Status", MessageBoxIcon.Information);
            }
        }

        private void TratarServicoNaoEncontrado(bool silent)
        {
            panelStatusIndicator.BackColor = Color.FromArgb(231, 76, 60);
            lblServiceStatus.Text = "Service not found";
            btnIniciar.Enabled = false;
            btnParar.Enabled = false;

            if (!silent)
            {
                ExibirMensagem(
                    "Service not found.\n\nCheck if the service is installed on the system.",
                    "Service not found",
                    MessageBoxIcon.Error);
            }
        }

        private void TratarErroVerificacaoStatus(Exception ex, bool silent)
        {
            panelStatusIndicator.BackColor = Color.FromArgb(231, 76, 60);
            lblServiceStatus.Text = "Error checking";

            if (!silent)
            {
                ExibirMensagem($"Error checking status:\n\n{ex.Message}", "Erro", MessageBoxIcon.Error);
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
                ServiceControllerStatus.Running => "Running",
                ServiceControllerStatus.Stopped => "Stopped",
                ServiceControllerStatus.Paused => "Paused",
                ServiceControllerStatus.StartPending => "Starting...",
                ServiceControllerStatus.StopPending => "Stopping...",
                ServiceControllerStatus.ContinuePending => "Continuing...",
                ServiceControllerStatus.PausePending => "Pausing...",
                _ => status.ToString()
            };
        }

        #endregion

        #region Instalação e Gerenciamento do Serviço

        private void btnInstalarServico_Click(object sender, EventArgs e)
        {
            var result = MessageBox.Show(
                "Do you want to install the service OrganizadorService?\n\nMust run as Administrator.",
                "Install Service",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                InstalarServico();
            }
        }

        private void InstalarServico()
        {
            try
            {
                Debug.WriteLine($"[INSTALLATION] Checking file: {SERVICE_EXE_PATH}");
                Debug.WriteLine($"[INSTALLATION] File exists: {File.Exists(SERVICE_EXE_PATH)}");

                if (!File.Exists(SERVICE_EXE_PATH))
                {
                    if (!TentarLocalizarECopiarExecutavel()) return;
                }

                if (VerificarSeServicoExiste())
                {
                    if (!SolicitarReinstalacao()) return;
                }

                ExecutarInstalacaoServico();
            }
            catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
            {
                ExibirMensagemCancelamentoInstalacao();
            }
            catch (Exception ex)
            {
                ExibirErroInstalacao(ex);
            }
        }

        private bool TentarLocalizarECopiarExecutavel()
        {
            string[] possiveisCaminhos = ObterPossiveisCaminhosExecutavel();
            string caminhoEncontrado = possiveisCaminhos.FirstOrDefault(File.Exists);

            if (string.IsNullOrEmpty(caminhoEncontrado))
            {
                ExibirErroExecutavelNaoEncontrado();
                return false;
            }

            return SolicitarCopiaExecutavel(caminhoEncontrado);
        }

        private string[] ObterPossiveisCaminhosExecutavel()
        {
            return new[]
            {
                Path.Combine(Application.StartupPath, "OrganizadorService.exe"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "OrganizadorService.exe"),
                Path.Combine(Directory.GetCurrentDirectory(), "OrganizadorService.exe"),
                @"C:\AutoComput\OrganizadorArquivos\OrganizadorService.exe",
                Path.Combine(Directory.GetCurrentDirectory(), "bin", "Debug", "net8.0", "OrganizadorService.exe")
            };
        }

        private bool SolicitarCopiaExecutavel(string caminhoOrigem)
        {
            var resultado = MessageBox.Show(
                $"Executable found at:\n{caminhoOrigem}\n\n" +
                $"Do you want to copy to:\n{SERVICE_EXE_PATH}?",
                "Copy File",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (resultado != DialogResult.Yes) return false;

            return CopiarArquivosServico(caminhoOrigem);
        }

        private bool CopiarArquivosServico(string caminhoOrigem)
        {
            try
            {
                string diretorioDestino = Path.GetDirectoryName(SERVICE_EXE_PATH);
                CriarDiretorioSeNecessario(diretorioDestino);

                File.Copy(caminhoOrigem, SERVICE_EXE_PATH, true);

                CopiarDependencias(caminhoOrigem, diretorioDestino);
                CopiarArquivosConfiguracao(caminhoOrigem, diretorioDestino);

                ExibirMensagem("✅ Files copied successfully!", "Success", MessageBoxIcon.Information);
                return true;
            }
            catch (Exception ex)
            {
                ExibirMensagem($"❌ Error copying file:\n\n{ex.Message}", "Error", MessageBoxIcon.Error);
                return false;
            }
        }

        private void CriarDiretorioSeNecessario(string diretorio)
        {
            if (!Directory.Exists(diretorio))
            {
                Directory.CreateDirectory(diretorio);
            }
        }

        private void CopiarDependencias(string caminhoOrigem, string diretorioDestino)
        {
            string diretorioOrigem = Path.GetDirectoryName(caminhoOrigem);

            foreach (var dll in Directory.GetFiles(diretorioOrigem, "*.dll"))
            {
                string arquivoDestino = Path.Combine(diretorioDestino, Path.GetFileName(dll));
                File.Copy(dll, arquivoDestino, true);
            }
        }

        private void CopiarArquivosConfiguracao(string caminhoOrigem, string diretorioDestino)
        {
            string diretorioOrigem = Path.GetDirectoryName(caminhoOrigem);
            string[] configFiles = { "appsettings.json", "appsettings.Development.json" };

            foreach (var configFile in configFiles)
            {
                string arquivoOrigem = Path.Combine(diretorioOrigem, configFile);
                if (File.Exists(arquivoOrigem))
                {
                    string arquivoDestino = Path.Combine(diretorioDestino, configFile);
                    File.Copy(arquivoOrigem, arquivoDestino, true);
                }
            }
        }

        private void ExibirErroExecutavelNaoEncontrado()
        {
            var result = MessageBox.Show(
                $"❌ Executable not found:\n\n{SERVICE_EXE_PATH}\n\n" +
                "OPTIONS:\n" +
                "1. Compile the 'OrganizadorService' project first\n" +
                "2. Make sure the path is correct\n" +
                "3. Check if the project was compiled in Debug/net8.0\n\n" +
                "Do you want to open the destination folder to copy manually?",
                "File Not Found",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Error);

            if (result == DialogResult.Yes)
            {
                AbrirPastaDestino();
            }
        }

        private void AbrirPastaDestino()
        {
            string diretorio = Path.GetDirectoryName(SERVICE_EXE_PATH);
            CriarDiretorioSeNecessario(diretorio);
            Process.Start("explorer.exe", diretorio);
        }

        private bool SolicitarReinstalacao()
        {
            var result = MessageBox.Show(
                "⚠ The service is already installed.\n\n" +
                "Do you want to reinstall? (This will stop and remove the current service)",
                "Service Already Installed",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                Debug.WriteLine("[INSTALLATION] Uninstalling existing service...");
                DesinstalarServico();
                System.Threading.Thread.Sleep(SERVICE_START_DELAY);
                return true;
            }

            return false;
        }

        private void ExecutarInstalacaoServico()
        {
            Debug.WriteLine($"[INSTALLATION] Installing service: {SERVICE_EXE_PATH}");

            var psi = CriarProcessStartInfo(
                "sc.exe",
                $"create \"OrganizadorService\" binPath= \"{SERVICE_EXE_PATH}\" start= auto DisplayName= \"Organizador de Arquivos\"");

            using (var process = Process.Start(psi))
            {
                ProcessarInstalacao(process);
            }
        }

        private void ProcessarInstalacao(Process process)
        {
            if (process == null) return;

            bool finalizou = process.WaitForExit(SERVICE_OPERATION_TIMEOUT);

            if (!finalizou)
            {
                process.Kill();
                throw new Exception("Timeout - operation took too long");
            }

            Debug.WriteLine($"[INSTALLATION] Exit Code: {process.ExitCode}");

            if (process.ExitCode == 0)
            {
                AdicionarDescricaoServico();
                ExibirMensagemInstalacaoSucesso();
                FinalizarInstalacao();
            }
            else
            {
                throw new Exception(ObterErroInstalacao(process.ExitCode));
            }
        }

        private void AdicionarDescricaoServico()
        {
            var psiDesc = CriarProcessStartInfo(
                "sc.exe",
                "description \"OrganizadorService\" \"Automatically organizes files by category\"");

            using (var descProcess = Process.Start(psiDesc))
            {
                descProcess?.WaitForExit(5000);
            }
        }

        private void ExibirMensagemInstalacaoSucesso()
        {
            MessageBox.Show(
                "✅ Service installed successfully!\n\n" +
                "NEXT STEPS:\n" +
                "1. Configure the monitored folder\n" +
                "2. Configure the category paths\n" +
                "3. Click on 'Save All'\n" +
                "4. Click on 'Start' to activate the service\n\n" +
                "The service is configured to start automatically with Windows.",
                "Installation Complete",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void FinalizarInstalacao()
        {
            System.Threading.Thread.Sleep(1000);
            UpdateServiceStatus(silent: true);
            btnInstalarServico.Text = "⚙ Reinstall";
        }

        private string ObterErroInstalacao(int exitCode)
        {
            return exitCode switch
            {
                5 => "Access denied. Run as Administrator.",
                1073 => "Service already exists. Use the Reinstall option.",
                1072 => "The service was marked for deletion. Restart the computer.",
                _ => $"Error code: {exitCode}"
            };
        }

        private void ExibirMensagemCancelamentoInstalacao()
        {
            MessageBox.Show(
                "⚠ Installation cancelled by user.\n\n" +
                "It is necessary to accept the administrator permission request to install the service.",
                "Cancelled",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        private void ExibirErroInstalacao(Exception ex)
        {
            Debug.WriteLine($"[INSTALLATION] ERROR: {ex.Message}");
            MessageBox.Show(
                $"❌ Error installing service:\n\n{ex.Message}\n\n" +
                "CHECKS:\n" +
                "• Run the program as Administrator\n" +
                "• Compile the OrganizadorService project first\n" +
                "• Check if the path is correct\n" +
                "• Make sure there is no other service with the same name",
                "Installation Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        private bool VerificarSeServicoExiste()
        {
            try
            {
                using (var sc = new ServiceController(SERVICE_NAME))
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
                var psi = CriarProcessStartInfo(
                    "cmd.exe",
                    $"/c sc stop \"{SERVICE_NAME}\" & sc delete \"{SERVICE_NAME}\"");

                using (var process = Process.Start(psi))
                {
                    process?.WaitForExit(10000);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error uninstalling service: {ex.Message}");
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
                        Arguments = $"qc {SERVICE_NAME}",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        CreateNoWindow = true
                    };

                    process.Start();
                    string output = process.StandardOutput.ReadToEnd();
                    process.WaitForExit();

                    return VerificarECorrigirCaminho(output);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error checking path: {ex.Message}");
                return false;
            }
        }

        private bool VerificarECorrigirCaminho(string output)
        {
            var lines = output.Split('\n');
            var binPathLine = lines.FirstOrDefault(l => l.Contains("NOME_DO_CAMINHO_BINÁRIO"));

            if (string.IsNullOrEmpty(binPathLine)) return false;

            var parts = binPathLine.Split(':');
            if (parts.Length < 2) return false;

            string caminhoAtual = parts[1].Trim();

            if (!caminhoAtual.Equals(SERVICE_EXE_PATH, StringComparison.OrdinalIgnoreCase))
            {
                return SolicitarCorrecaoCaminho(caminhoAtual);
            }

            return false;
        }

        private bool SolicitarCorrecaoCaminho(string caminhoAtual)
        {
            var result = MessageBox.Show(
                $"The service is configured with the wrong path:\n{caminhoAtual}\n\n" +
                $"Do you want to correct to:\n{SERVICE_EXE_PATH}?",
                "Incorrect Service Path",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result == DialogResult.Yes)
            {
                CorrigirCaminhoServico(SERVICE_EXE_PATH);
                return true;
            }

            return false;
        }

        private void CorrigirCaminhoServico(string novoCaminho)
        {
            try
            {
                var psi = CriarProcessStartInfo(
                    "sc",
                    $"config {SERVICE_NAME} binPath= \"{novoCaminho}\"");

                using (var process = Process.Start(psi))
                {
                    process.WaitForExit();

                    if (process.ExitCode == 0)
                    {
                        ExibirMensagem("Service path corrected successfully!", "Success", MessageBoxIcon.Information);
                    }
                    else
                    {
                        ExibirMensagem("Error correcting service path.", "Error", MessageBoxIcon.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                ExibirMensagem($"Error: {ex.Message}", "Error", MessageBoxIcon.Error);
            }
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

        #region Métodos Auxiliares

        private void ExibirMensagem(string mensagem, string titulo, MessageBoxIcon icone)
        {
            MessageBox.Show(mensagem, titulo, MessageBoxButtons.OK, icone);
        }

        #endregion

        #region Eventos Não Utilizados

        private void panelServiceControl_Paint(object sender, PaintEventArgs e) { }
        private void lblServiceTitle_Click(object sender, EventArgs e) { }
        private void panelContent_Paint(object sender, PaintEventArgs e) { }
        private void panelSidebar_Paint(object sender, PaintEventArgs e) { }

        #endregion

        #region Limpeza e Dispose

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                statusUpdateTimer?.Stop();
                statusUpdateTimer?.Dispose();
                components?.Dispose();
            }
            base.Dispose(disposing);
        }

        #endregion
    }
}
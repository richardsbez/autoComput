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
        private const string SERVICE_DISPLAY_NAME = "Organizador de Arquivos";
        private const string SERVICE_EXE_PATH = @"C:\AutoComput\OrganizadorArquivos\OrganizadorService\bin\Debug\net8.0\OrganizadorService.exe";
        private const int STATUS_UPDATE_INTERVAL = 5000;
        private const int SERVICE_TIMEOUT = 15000;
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

        #endregion

        #region DataGridView - Eventos

        private void DgvCaminhos_CellValidating(object sender, DataGridViewCellValidatingEventArgs e)
        {
            if (dgvCaminhos.Columns[e.ColumnIndex].Name != "Categoria") return;

            string novaCategoria = e.FormattedValue?.ToString()?.Trim();

            if (string.IsNullOrWhiteSpace(novaCategoria))
            {
                e.Cancel = true;
                ExibirMensagem("A categoria não pode estar vazia.", "Validação", MessageBoxIcon.Warning);
                return;
            }

            if (CategoriaDuplicada(novaCategoria, e.RowIndex))
            {
                e.Cancel = true;
                ExibirMensagem($"A categoria '{novaCategoria}' já existe.", "Duplicata", MessageBoxIcon.Warning);
            }
        }

        private bool CategoriaDuplicada(string categoria, int rowIndexAtual)
        {
            for (int i = 0; i < dgvCaminhos.Rows.Count; i++)
            {
                if (i != rowIndexAtual && !dgvCaminhos.Rows[i].IsNewRow)
                {
                    var categoriaExistente = dgvCaminhos.Rows[i].Cells["Categoria"].Value?.ToString()?.Trim();
                    if (string.Equals(categoriaExistente, categoria, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            return false;
        }

        private void DgvCaminhos_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.ColumnIndex != dgvCaminhos.Columns["Browse"].Index || e.RowIndex < 0) return;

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

        private void Form1_Load(object sender, EventArgs e)
        {
            LoadConfig();

            if (!VerificarSeServicoExiste())
            {
                ExibirAvisoServicoNaoInstalado();
            }
            else
            {
                btnInstalarServico.Visible = true;
                btnInstalarServico.Text = "⚙ Reinstalar";
                VerificarCaminhoServico();
                UpdateServiceStatus(silent: true);
            }

            BtnNav_Click(btnNavConfig, EventArgs.Empty);
            statusUpdateTimer.Start();
        }

        private void ExibirAvisoServicoNaoInstalado()
        {
            btnInstalarServico.Visible = true;
            btnInstalarServico.Text = "⚙ Instalar";
            panelStatusIndicator.BackColor = Color.Orange;
            lblServiceStatus.Text = "⚠ Serviço não instalado";

            var result = MessageBox.Show(
                "⚠ SERVIÇO NÃO INSTALADO\n\n" +
                "O serviço 'OrganizadorService' não foi encontrado no Windows.\n\n" +
                "Deseja instalar agora?",
                "Serviço Não Instalado",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result == DialogResult.Yes)
            {
                InstalarServico();
            }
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
                    ExibirMensagem("Arquivo de configuração vazio. Carregando valores padrão.", "Aviso", MessageBoxIcon.Warning);
                    CarregarValoresPadrao();
                    return;
                }

                var config = DeserializarConfig(json);
                if (config == null)
                {
                    CarregarValoresPadrao();
                    return;
                }

                ProcessarConfiguracao(config);
            }
            catch (JsonException ex)
            {
                TratarErroConfigCorrupta(ex);
            }
            catch (Exception ex)
            {
                ExibirMensagem($"Erro ao carregar configuração:\n{ex.Message}", "Erro", MessageBoxIcon.Error);
                CarregarValoresPadrao();
            }
        }

        private ServiceConfig DeserializarConfig(string json)
        {
            return JsonSerializer.Deserialize<ServiceConfig>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true,
                ReadCommentHandling = JsonCommentHandling.Skip
            });
        }

        private void ProcessarConfiguracao(ServiceConfig config)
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
                ExibirMensagem("Nenhum caminho válido foi encontrado. Carregando valores padrão.", "Aviso", MessageBoxIcon.Warning);
                CarregarValoresPadrao();
                return;
            }

            AplicarConfiguracaoNaInterface(config, caminhosValidos);
        }

        private Dictionary<string, string> ProcessarCaminhosPersonalizados(Dictionary<string, string> caminhos)
        {
            var caminhosExpandidos = new Dictionary<string, string>();
            var caminhosValidos = new Dictionary<string, string>();

            if (caminhos != null)
            {
                foreach (var kvp in caminhos)
                {
                    string caminhoExpandido = ExpandirCaminho(kvp.Value);
                    caminhosExpandidos[kvp.Key] = caminhoExpandido;
                }

                foreach (var kvp in caminhosExpandidos)
                {
                    if (!string.IsNullOrWhiteSpace(kvp.Value) && Directory.Exists(kvp.Value))
                    {
                        caminhosValidos[kvp.Key] = kvp.Value;
                    }
                    else
                    {
                        Debug.WriteLine($"⚠ Caminho não encontrado: {kvp.Key} -> {kvp.Value}");
                    }
                }
            }

            return caminhosValidos;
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

        private void TratarErroConfigCorrupta(JsonException ex)
        {
            ExibirMensagem($"Arquivo de configuração corrompido:\n{ex.Message}\n\nCarregando valores padrão.", "Erro de Configuração", MessageBoxIcon.Warning);

            try
            {
                string backupPath = $"{CONFIG_PATH}.corrupt.{DateTime.Now:yyyyMMdd_HHmmss}.bak";
                File.Copy(CONFIG_PATH, backupPath, true);
            }
            catch { }

            CarregarValoresPadrao();
        }

        private string ExpandirCaminho(string caminho)
        {
            return string.IsNullOrWhiteSpace(caminho) ? caminho : Environment.ExpandEnvironmentVariables(caminho);
        }

        private void CarregarValoresPadrao()
        {
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            txtPasta.Text = Path.Combine(userProfile, "Downloads");
            numIntervalo.Value = 5;

            var categoriaPadrao = new[]
            {
                ("Imagens", Path.Combine(userProfile, "Pictures")),
                ("Documentos", Path.Combine(userProfile, "Documents")),
                ("Planilhas", Path.Combine(userProfile, "Documents", "Planilhas")),
                ("Apresentacoes", Path.Combine(userProfile, "Documents", "Apresentacoes")),
                ("Videos", Path.Combine(userProfile, "Videos")),
                ("Audios", Path.Combine(userProfile, "Music")),
                ("Compactados", Path.Combine(userProfile, "Downloads", "Compactados")),
                ("Executaveis", Path.Combine(userProfile, "Downloads", "Programas")),
                ("Codigo", Path.Combine(userProfile, "Documents", "Codigo")),
                ("3D Models", Path.Combine(userProfile, "Documents", "3D Models")),
                ("Ebooks", Path.Combine(userProfile, "Documents", "Ebooks")),
                ("Font", Path.Combine(userProfile, "Documents", "Fonts")),
                ("Torrents", Path.Combine(userProfile, "Downloads", "Torrents")),
                ("Legendas", Path.Combine(userProfile, "Videos", "Legendas")),
                ("Virtualizacao", Path.Combine(userProfile, "Documents", "Virtualizacao")),
                ("BancoDados", Path.Combine(userProfile, "Documents", "BancoDados")),
            };

            dgvCaminhos.Rows.Clear();
            foreach (var (categoria, caminho) in categoriaPadrao)
            {
                dgvCaminhos.Rows.Add(categoria, caminho);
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
                    NomeDoServico = SERVICE_DISPLAY_NAME,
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
                ExibirMensagem("Acesso negado ao salvar configurações.\n\nExecute como Administrador.", "Erro de Permissão", MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                ExibirMensagem($"Erro ao salvar:\n\n{ex.Message}", "Erro", MessageBoxIcon.Error);
            }
        }

        private void ExibirMensagemSucesso(ServiceConfig config, int totalCategorias)
        {
            MessageBox.Show(
                $"✓ Configurações salvas com sucesso!\n\n" +
                $"Pasta: {config.PastaAlvo}\n" +
                $"Intervalo: {config.IntervaloMinutos} minuto(s)\n" +
                $"Categorias: {totalCategorias}",
                "Sucesso",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void NotificarServicoConfigAlterada()
        {
            try
            {
                using (var sc = new ServiceController(SERVICE_NAME))
                {
                    if (sc.Status == ServiceControllerStatus.Running)
                    {
                        Debug.WriteLine("Configuração alterada - serviço será notificado automaticamente");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao notificar serviço: {ex.Message}");
            }
        }

        private bool ValidarConfiguracao()
        {
            if (string.IsNullOrWhiteSpace(txtPasta.Text))
            {
                ExibirMensagem("Por favor, informe uma pasta válida.", "Validação", MessageBoxIcon.Warning);
                BtnNav_Click(btnNavConfig, EventArgs.Empty);
                txtPasta.Focus();
                return false;
            }

            if (!Directory.Exists(txtPasta.Text))
            {
                return TentarCriarPasta(txtPasta.Text);
            }

            return true;
        }

        private bool TentarCriarPasta(string caminho)
        {
            var result = MessageBox.Show(
                $"A pasta '{caminho}' não existe.\n\nDeseja criá-la?",
                "Pasta Não Encontrada",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                try
                {
                    Directory.CreateDirectory(caminho);
                    return true;
                }
                catch (Exception ex)
                {
                    ExibirMensagem($"Erro ao criar pasta:\n{ex.Message}", "Erro", MessageBoxIcon.Error);
                    return false;
                }
            }
            return false;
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
                    ExibirMensagem("Todas as categorias devem ter um nome.", "Validação", MessageBoxIcon.Warning);
                    return null;
                }

                if (string.IsNullOrWhiteSpace(caminho))
                {
                    ExibirMensagem($"A categoria '{categoria}' não tem um caminho definido.", "Validação", MessageBoxIcon.Warning);
                    return null;
                }

                if (caminhosDict.ContainsKey(categoria))
                {
                    ExibirMensagem($"Categoria '{categoria}' está duplicada.", "Duplicata", MessageBoxIcon.Warning);
                    return null;
                }

                caminhosDict[categoria] = caminho;
            }

            if (caminhosDict.Count == 0)
            {
                ExibirMensagem("Adicione pelo menos uma categoria.", "Validação", MessageBoxIcon.Warning);
                return null;
            }

            return caminhosDict;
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
                DesabilitarBotoesServico();

                var psi = new ProcessStartInfo
                {
                    FileName = "sc.exe",
                    Arguments = $"{comando} \"{SERVICE_NAME}\"",
                    UseShellExecute = true,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    Verb = "runas"
                };

                using (var process = Process.Start(psi))
                {
                    if (process != null)
                    {
                        ProcessarComandoServico(process, mensagemSucesso, acaoNome);
                    }
                }
            }
            catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
            {
                ExibirMensagemOperacaoCancelada();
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

        private void ProcessarComandoServico(Process process, string mensagemSucesso, string acaoNome)
        {
            bool finalizou = process.WaitForExit(SERVICE_TIMEOUT);

            if (!finalizou)
            {
                process.Kill();
                throw new Exception("Timeout - operação demorou muito");
            }

            if (process.ExitCode == 0)
            {
                System.Threading.Thread.Sleep(2000);
                UpdateServiceStatus(silent: true);
                ExibirMensagem(mensagemSucesso, "Sucesso", MessageBoxIcon.Information);
            }
            else
            {
                string erroDetalhe = ObterMensagemErroServico(process.ExitCode);
                throw new Exception(erroDetalhe);
            }
        }

        private string ObterMensagemErroServico(int exitCode)
        {
            return exitCode switch
            {
                2 => "Serviço não encontrado. Reinstale o serviço.",
                5 => "Acesso negado. Execute como Administrador.",
                1060 => "Serviço não instalado.",
                1062 => "Serviço não foi iniciado.",
                _ => $"Erro desconhecido (código {exitCode})"
            };
        }

        private void ExibirMensagemOperacaoCancelada()
        {
            MessageBox.Show(
                "⚠ Operação cancelada pelo usuário.\n\n" +
                "É necessário aceitar a elevação de privilégios para controlar o serviço.",
                "Cancelado",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        private void ExibirErroComandoServico(Exception ex, string acaoNome)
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

            ExibirMensagem(mensagemErro, "Erro", MessageBoxIcon.Error);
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

                    panelStatusIndicator.BackColor = statusColor;
                    lblServiceStatus.Text = statusPt;

                    btnIniciar.Enabled = (sc.Status == ServiceControllerStatus.Stopped);
                    btnParar.Enabled = (sc.Status == ServiceControllerStatus.Running);

                    if (!silent)
                    {
                        ExibirMensagem($"Status: {statusPt}", "Status do Serviço", MessageBoxIcon.Information);
                    }
                }
            }
            catch (InvalidOperationException)
            {
                TratarServicoNaoEncontrado(silent);
            }
            catch (Exception ex)
            {
                panelStatusIndicator.BackColor = Color.FromArgb(231, 76, 60);
                lblServiceStatus.Text = "Erro ao verificar";

                if (!silent)
                {
                    ExibirMensagem($"Erro ao verificar status:\n\n{ex.Message}", "Erro", MessageBoxIcon.Error);
                }
            }
        }

        private void TratarServicoNaoEncontrado(bool silent)
        {
            panelStatusIndicator.BackColor = Color.FromArgb(231, 76, 60);
            lblServiceStatus.Text = "Serviço não encontrado";
            btnIniciar.Enabled = false;
            btnParar.Enabled = false;

            if (!silent)
            {
                ExibirMensagem(
                    "Serviço não encontrado.\n\nVerifique se o serviço está instalado no sistema.",
                    "Serviço Não Encontrado",
                    MessageBoxIcon.Error);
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

        #region Instalação do Serviço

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

        private void InstalarServico()
        {
            try
            {
                Debug.WriteLine($"[INSTALAÇÃO] Verificando arquivo: {SERVICE_EXE_PATH}");
                Debug.WriteLine($"[INSTALAÇÃO] Arquivo existe: {File.Exists(SERVICE_EXE_PATH)}");

                if (!File.Exists(SERVICE_EXE_PATH))
                {
                    if (!TentarLocalizarECopiarExecutavel())
                        return;
                }

                if (VerificarSeServicoExiste())
                {
                    if (!ConfirmarReinstalacao())
                        return;

                    Debug.WriteLine("[INSTALAÇÃO] Desinstalando serviço existente...");
                    DesinstalarServico();
                    System.Threading.Thread.Sleep(2000);
                }

                ExecutarInstalacaoServico();
            }
            catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
            {
                ExibirMensagem(
                    "⚠ Instalação cancelada pelo usuário.\n\n" +
                    "É necessário aceitar a solicitação de permissão de administrador para instalar o serviço.",
                    "Cancelado",
                    MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[INSTALAÇÃO] ERRO: {ex.Message}");
                ExibirErroInstalacao(ex);
            }
        }

        private bool TentarLocalizarECopiarExecutavel()
        {
            string[] possiveisCaminhos = ObterPossiveisCaminhosExecutavel();
            string caminhoEncontrado = possiveisCaminhos.FirstOrDefault(File.Exists);

            if (!string.IsNullOrEmpty(caminhoEncontrado))
            {
                return ConfirmarECopiarArquivos(caminhoEncontrado);
            }

            ExibirErroExecutavelNaoEncontrado();
            return false;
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

        private bool ConfirmarECopiarArquivos(string caminhoOrigem)
        {
            var copiar = MessageBox.Show(
                $"Executável encontrado em:\n{caminhoOrigem}\n\n" +
                $"Deseja copiar para:\n{SERVICE_EXE_PATH}?",
                "Copiar Arquivo",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (copiar == DialogResult.Yes)
            {
                try
                {
                    CopiarArquivosServico(caminhoOrigem);
                    ExibirMensagem("✅ Arquivos copiados com sucesso!", "Sucesso", MessageBoxIcon.Information);
                    return true;
                }
                catch (Exception ex)
                {
                    ExibirMensagem($"❌ Erro ao copiar arquivo:\n\n{ex.Message}", "Erro", MessageBoxIcon.Error);
                    return false;
                }
            }

            return false;
        }

        private void CopiarArquivosServico(string caminhoOrigem)
        {
            string directory = Path.GetDirectoryName(SERVICE_EXE_PATH);
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.Copy(caminhoOrigem, SERVICE_EXE_PATH, true);

            string sourceDir = Path.GetDirectoryName(caminhoOrigem);

            foreach (var dll in Directory.GetFiles(sourceDir, "*.dll"))
            {
                string destFile = Path.Combine(directory, Path.GetFileName(dll));
                File.Copy(dll, destFile, true);
            }

            string[] configFiles = { "appsettings.json", "appsettings.Development.json" };
            foreach (var configFile in configFiles)
            {
                string sourceConfig = Path.Combine(sourceDir, configFile);
                if (File.Exists(sourceConfig))
                {
                    string destConfig = Path.Combine(directory, configFile);
                    File.Copy(sourceConfig, destConfig, true);
                }
            }
        }

        private void ExibirErroExecutavelNaoEncontrado()
        {
            var result = MessageBox.Show(
                $"❌ Executável não encontrado:\n\n{SERVICE_EXE_PATH}\n\n" +
                "OPÇÕES:\n" +
                "1. Compile o projeto 'OrganizadorService' primeiro\n" +
                "2. Certifique-se que o caminho está correto\n" +
                "3. Verifique se o projeto foi compilado em Debug/net8.0\n\n" +
                "Deseja abrir a pasta de destino para copiar manualmente?",
                "Arquivo Não Encontrado",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Error);

            if (result == DialogResult.Yes)
            {
                string directory = Path.GetDirectoryName(SERVICE_EXE_PATH);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }
                Process.Start("explorer.exe", directory);
            }
        }

        private bool ConfirmarReinstalacao()
        {
            var result = MessageBox.Show(
                "⚠ O serviço já está instalado.\n\n" +
                "Deseja reinstalar? (Isso irá parar e remover o serviço atual)",
                "Serviço Já Instalado",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            return result == DialogResult.Yes;
        }

        private void ExecutarInstalacaoServico()
        {
            Debug.WriteLine($"[INSTALAÇÃO] Instalando serviço: {SERVICE_EXE_PATH}");

            var psi = new ProcessStartInfo
            {
                FileName = "sc.exe",
                Arguments = $"create \"OrganizadorService\" binPath= \"{SERVICE_EXE_PATH}\" start= auto DisplayName= \"{SERVICE_DISPLAY_NAME}\"",
                UseShellExecute = true,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                Verb = "runas"
            };

            using (var process = Process.Start(psi))
            {
                if (process != null)
                {
                    ProcessarInstalacao(process);
                }
            }
        }

        private void ProcessarInstalacao(Process process)
        {
            bool finalizou = process.WaitForExit(SERVICE_TIMEOUT);

            if (!finalizou)
            {
                process.Kill();
                throw new Exception("Timeout - operação demorou muito");
            }

            Debug.WriteLine($"[INSTALAÇÃO] Exit Code: {process.ExitCode}");

            if (process.ExitCode == 0)
            {
                AdicionarDescricaoServico();
                ExibirMensagemInstalacaoConcluida();
                System.Threading.Thread.Sleep(1000);
                UpdateServiceStatus(silent: true);
                btnInstalarServico.Text = "⚙ Reinstalar";
            }
            else
            {
                string erro = ObterErroInstalacao(process.ExitCode);
                throw new Exception(erro);
            }
        }

        private void AdicionarDescricaoServico()
        {
            try
            {
                var psiDesc = new ProcessStartInfo
                {
                    FileName = "sc.exe",
                    Arguments = "description \"OrganizadorService\" \"Organiza arquivos automaticamente por categoria\"",
                    UseShellExecute = true,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    Verb = "runas"
                };

                using (var descProcess = Process.Start(psiDesc))
                {
                    descProcess?.WaitForExit(5000);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao adicionar descrição: {ex.Message}");
            }
        }

        private void ExibirMensagemInstalacaoConcluida()
        {
            MessageBox.Show(
                "✅ Serviço instalado com sucesso!\n\n" +
                "PRÓXIMOS PASSOS:\n" +
                "1. Configure a pasta monitorada\n" +
                "2. Configure os caminhos das categorias\n" +
                "3. Clique em 'Salvar Tudo'\n" +
                "4. Clique em 'Iniciar' para ativar o serviço\n\n" +
                "O serviço está configurado para iniciar automaticamente com o Windows.",
                "Instalação Concluída",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private string ObterErroInstalacao(int exitCode)
        {
            return exitCode switch
            {
                5 => "Acesso negado. Execute como Administrador.",
                1073 => "Serviço já existe. Use a opção Reinstalar.",
                1072 => "O serviço foi marcado para exclusão. Reinicie o computador.",
                _ => $"Código de erro: {exitCode}"
            };
        }

        private void ExibirErroInstalacao(Exception ex)
        {
            MessageBox.Show(
                $"❌ Erro ao instalar serviço:\n\n{ex.Message}\n\n" +
                "VERIFICAÇÕES:\n" +
                "• Execute o programa como Administrador\n" +
                "• Compile o projeto OrganizadorService primeiro\n" +
                "• Verifique se o caminho está correto\n" +
                "• Certifique-se que não há outro serviço com o mesmo nome",
                "Erro de Instalação",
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
                var psi = new ProcessStartInfo
                {
                    FileName = "sc.exe",
                    Arguments = $"stop \"{SERVICE_NAME}\"",
                    UseShellExecute = true,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    Verb = "runas"
                };

                using (var stopProcess = Process.Start(psi))
                {
                    stopProcess?.WaitForExit(5000);
                }

                System.Threading.Thread.Sleep(1000);

                psi.Arguments = $"delete \"{SERVICE_NAME}\"";
                using (var deleteProcess = Process.Start(psi))
                {
                    deleteProcess?.WaitForExit(5000);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao desinstalar serviço: {ex.Message}");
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

                    return ValidarCaminhoServico(output);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao verificar caminho: {ex.Message}");
                return false;
            }
        }

        private bool ValidarCaminhoServico(string output)
        {
            var lines = output.Split('\n');
            var binPathLine = lines.FirstOrDefault(l => l.Contains("BINARY_PATH_NAME") || l.Contains("NOME_DO_CAMINHO_BINÁRIO"));

            if (!string.IsNullOrEmpty(binPathLine))
            {
                var parts = binPathLine.Split(':');
                if (parts.Length >= 2)
                {
                    string currentPath = parts[1].Trim();

                    if (!currentPath.Equals(SERVICE_EXE_PATH, StringComparison.OrdinalIgnoreCase))
                    {
                        return OfereceCorrecaoCaminho(currentPath);
                    }
                }
            }

            return false;
        }

        private bool OfereceCorrecaoCaminho(string caminhoAtual)
        {
            var result = MessageBox.Show(
                $"O serviço está configurado com o caminho errado:\n{caminhoAtual}\n\n" +
                $"Deseja corrigir para:\n{SERVICE_EXE_PATH}?",
                "Caminho do Serviço Incorreto",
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
                var psi = new ProcessStartInfo
                {
                    FileName = "sc",
                    Arguments = $"config OrganizadorService binPath= \"{novoCaminho}\"",
                    Verb = "runas",
                    UseShellExecute = true,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };

                using (var process = Process.Start(psi))
                {
                    process.WaitForExit(SERVICE_TIMEOUT);

                    if (process.ExitCode == 0)
                    {
                        ExibirMensagem("Caminho do serviço corrigido com sucesso!", "Sucesso", MessageBoxIcon.Information);
                    }
                    else
                    {
                        ExibirMensagem("Erro ao corrigir caminho do serviço.", "Erro", MessageBoxIcon.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                ExibirMensagem($"Erro: {ex.Message}", "Erro", MessageBoxIcon.Error);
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

        #region Utilitários

        private void ExibirMensagem(string mensagem, string titulo, MessageBoxIcon icone)
        {
            MessageBox.Show(mensagem, titulo, MessageBoxButtons.OK, icone);
        }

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
using Microsoft.Extensions.Logging;
using OrganizadorControl;
using OrganizadorShared.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.ServiceProcess;
using System.Text.Json;
using System.Windows.Forms;
using OrganizadorShared.Services;

namespace OrganizadorControl
{
    public partial class Form1 : Form
    {
        private const string CONFIG_PATH = @"C:\AutoComput\OrganizadorArquivos - Copia (4)\config.json";
        private const string SERVICE_NAME = "OrganizadorService";
        private const int CORNER_RADIUS = 8;

        private Dictionary<string, string> caminhosPersonalizados;
        private Button currentNavButton;
        private System.Windows.Forms.Timer statusUpdateTimer;

        public Form1()
        {
            InitializeComponent();
            CustomizeControls();
            ConfigurarDataGridView();
            InicializarTimer();
            caminhosPersonalizados = new Dictionary<string, string>();
            currentNavButton = btnNavConfig;
        }

        #region Inicialização e Configuração

        // ✅ MÉTODO ADICIONADO: Inicialização correta dos componentes

        private void InicializarTimer()
        {
            statusUpdateTimer = new System.Windows.Forms.Timer
            {
                Interval = 5000
            };
            statusUpdateTimer.Tick += (s, e) => UpdateServiceStatus(silent: true);
            statusUpdateTimer.Start(); // ✅ ADICIONADO: Iniciar o timer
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
            ArredondarCantos(btnIniciar, CORNER_RADIUS);
            ArredondarCantos(btnParar, CORNER_RADIUS);
            ArredondarCantos(btnStatus, CORNER_RADIUS);
            ArredondarCantos(btnAdicionarCaminho, CORNER_RADIUS);
            ArredondarCantos(btnRemoverCaminho, CORNER_RADIUS);
            ArredondarCantos(panelStatusIndicator, 17);
            ArredondarCantos(panelServiceControl, 12);

            AddMinimalHover(btnBrowse, Color.FromArgb(240, 242, 245), Color.FromArgb(250, 251, 252));
            AddMinimalHover(btnSalvar, Color.FromArgb(20, 29, 36), Color.FromArgb(30, 39, 46));
            AddMinimalHover(btnIniciar, Color.FromArgb(20, 29, 36), Color.FromArgb(30, 39, 46));
            AddMinimalHover(btnParar, Color.FromArgb(240, 242, 245), Color.White);
            AddMinimalHover(btnStatus, Color.FromArgb(240, 242, 245), Color.White);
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

        private void Form1_Load(object sender, EventArgs e)
        {
            LoadConfig();

            if (!VerificarSeServicoExiste())
            {
                btnInstalarServico.Visible = true;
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
            else
            {
                btnInstalarServico.Visible = true;
                VerificarCaminhoServico();
                UpdateServiceStatus(silent: true);
            }

            VerificarServicoInstalado();
            UpdateServiceStatus(silent: true);
            BtnNav_Click(btnNavConfig, EventArgs.Empty);

            if (statusUpdateTimer != null)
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
            try
            {
                string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

                dgvCaminhos.Rows.Clear();

                // ✅ ADICIONADO: Criar dicionário com valores padrão
                caminhosPersonalizados = new Dictionary<string, string>
                {
                    ["Imagens"] = Path.Combine(userProfile, "Pictures"),
                    ["Documentos"] = Path.Combine(userProfile, "Documents"),
                    ["Videos"] = Path.Combine(userProfile, "Videos"),
                    ["Audios"] = Path.Combine(userProfile, "Music"),
                    ["Planilhas"] = Path.Combine(userProfile, "Documents", "Planilhas"),
                    ["Compactados"] = Path.Combine(userProfile, "Downloads", "Compactados"),
                    ["Executaveis"] = Path.Combine(userProfile, "Downloads", "Programas"),
                    ["Outros"] = Path.Combine(userProfile, "Documents", "Outros")
                };

                // ✅ ADICIONADO: Adicionar linhas ao grid
                foreach (var caminho in caminhosPersonalizados)
                {
                    dgvCaminhos.Rows.Add(caminho.Key, caminho.Value);
                }

                // ✅ ADICIONADO: Configurar valores padrão nos controles
                txtPasta.Text = Path.Combine(userProfile, "Downloads");
                numIntervalo.Value = 5;

                Debug.WriteLine("✓ Valores padrão carregados com sucesso");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao carregar valores padrão:\n{ex.Message}", "Erro",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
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

                var config = new ServiceConfig()
                {
                    NomeDoServico = "Organizador de Arquivos",
                    PastaAlvo = txtPasta.Text.Trim(),
                    IntervaloMinutos = (int)numIntervalo.Value,
                    CaminhosPersonalizados = caminhosDict
                };

                // ✅ CORREÇÃO: Usar método de salvamento local em vez do serviço
                SalvarConfiguracaoLocal(config);

                NotificarServicoConfigAlterada();

                MessageBox.Show(
                    $"✓ Configurações salvas com sucesso!\n\n" +
                    $"Pasta: {config.PastaAlvo}\n" +
                    $"Intervalo: {config.IntervaloMinutos} minuto(s)\n" +
                    $"Categorias: {caminhosDict.Count}",
                    "Sucesso",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show("Acesso negado ao salvar configurações.\n\nExecute como Administrador.",
                    "Erro de Permissão", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao salvar:\n\n{ex.Message}", "Erro",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SalvarConfiguracaoLocal(ServiceConfig config)
        {
            try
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

                // ✅ CORREÇÃO: Garantir que CaminhosPersonalizados não seja nulo
                if (config.CaminhosPersonalizados == null)
                {
                    config.CaminhosPersonalizados = new Dictionary<string, string>();
                }

                string json = JsonSerializer.Serialize(config, options);

                // ✅ CORREÇÃO: Estratégia de salvamento mais robusta
                string tempPath = CONFIG_PATH + ".tmp";
                File.WriteAllText(tempPath, json);

                if (File.Exists(CONFIG_PATH))
                {
                    File.Delete(CONFIG_PATH);
                }

                File.Move(tempPath, CONFIG_PATH);

                Debug.WriteLine($"✓ Configuração salva em: {CONFIG_PATH}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Erro ao salvar configuração: {ex.Message}");
                throw;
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
            // Implementação básica - pode ser expandida depois
            Debug.WriteLine("AtualizarStatusTempoRealAsync chamado");
            await Task.CompletedTask;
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
                btnIniciar.Enabled = false;
                btnParar.Enabled = false;
                btnStatus.Enabled = false;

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
                                   "• O arquivo do serviço existe em C:\\AutoComput\\OrganizadorArquivos - Copia (4)?";
                }

                MessageBox.Show(mensagemErro, "Erro",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnIniciar.Enabled = true;
                btnParar.Enabled = true;
                btnStatus.Enabled = true;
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

                    panelStatusIndicator.BackColor = statusColor;
                    lblServiceStatus.Text = statusPt;

                    btnIniciar.Enabled = (sc.Status == ServiceControllerStatus.Stopped);
                    btnParar.Enabled = (sc.Status == ServiceControllerStatus.Running);

                    if (!silent)
                    {
                        MessageBox.Show($"Status: {statusPt}", "Status do Serviço",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (InvalidOperationException)
            {
                panelStatusIndicator.BackColor = Color.FromArgb(231, 76, 60);
                lblServiceStatus.Text = "Serviço não encontrado";
                btnIniciar.Enabled = false;
                btnParar.Enabled = false;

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
                panelStatusIndicator.BackColor = Color.FromArgb(231, 76, 60);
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

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                statusUpdateTimer?.Stop();
                statusUpdateTimer?.Dispose();
                if (components != null)
                {
                    components.Dispose();
                }
            }
            base.Dispose(disposing);
        }

        private void InstalarServico()
        {
            try
            {
                // ✅ CORREÇÃO: Adicionar o nome do executável
                string serviceExePath = @"C:\AutoComput\OrganizadorArquivos - Copia (4)\OrganizadorService\bin\Debug\net8.0\OrganizadorService.exe";

                Debug.WriteLine($"[INSTALAÇÃO] Verificando arquivo: {serviceExePath}");
                Debug.WriteLine($"[INSTALAÇÃO] Arquivo existe: {File.Exists(serviceExePath)}");

                if (!File.Exists(serviceExePath))
                {
                    // Tenta encontrar o executável em outros locais
                    string[] possiveisCaminhos = new[]
                   {
               Path.Combine(Application.StartupPath, "OrganizadorService.exe"),
               Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "OrganizadorService.exe"),
               Path.Combine(Directory.GetCurrentDirectory(), "OrganizadorService.exe"),
               @"C:\AutoComput\OrganizadorArquivos - Copia (4)\OrganizadorService.exe",
               Path.Combine(Directory.GetCurrentDirectory(), "bin", "Debug", "net8.0", "OrganizadorService.exe")
           };

                    string caminhoEncontrado = possiveisCaminhos.FirstOrDefault(File.Exists);

                    if (!string.IsNullOrEmpty(caminhoEncontrado))
                    {
                        var copiar = MessageBox.Show(
                            $"Executável encontrado em:\n{caminhoEncontrado}\n\n" +
                            $"Deseja copiar para:\n{serviceExePath}?",
                            "Copiar Arquivo",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Question);

                        if (copiar == DialogResult.Yes)
                        {
                            try
                            {
                                string directory = Path.GetDirectoryName(serviceExePath);
                                if (!Directory.Exists(directory))
                                {
                                    Directory.CreateDirectory(directory);
                                }

                                File.Copy(caminhoEncontrado, serviceExePath, true);

                                // Copiar DLLs necessárias
                                string sourceDir = Path.GetDirectoryName(caminhoEncontrado);
                                foreach (var dll in Directory.GetFiles(sourceDir, "*.dll"))
                                {
                                    string destFile = Path.Combine(directory, Path.GetFileName(dll));
                                    File.Copy(dll, destFile, true);
                                }

                                // Copiar configurações se existirem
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

                                MessageBox.Show("✅ Arquivos copiados com sucesso!", "Sucesso",
                                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                            }
                            catch (Exception ex)
                            {
                                MessageBox.Show($"❌ Erro ao copiar arquivo:\n\n{ex.Message}", "Erro",
                                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                                return;
                            }
                        }
                        else
                        {
                            return;
                        }
                    }
                    else
                    {
                        var result = MessageBox.Show(
                            $"❌ Executável não encontrado:\n\n{serviceExePath}\n\n" +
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
                            string directory = Path.GetDirectoryName(serviceExePath);
                            if (!Directory.Exists(directory))
                            {
                                Directory.CreateDirectory(directory);
                            }
                            Process.Start("explorer.exe", directory);
                        }
                        return;
                    }
                }

                // Verifica se já está instalado
                if (VerificarSeServicoExiste())
                {
                    var result = MessageBox.Show(
                        "⚠ O serviço já está instalado.\n\n" +
                        "Deseja reinstalar? (Isso irá parar e remover o serviço atual)",
                        "Serviço Já Instalado",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);

                    if (result == DialogResult.Yes)
                    {
                        Debug.WriteLine("[INSTALAÇÃO] Desinstalando serviço existente...");
                        DesinstalarServico();
                        System.Threading.Thread.Sleep(2000);
                    }
                    else
                    {
                        return;
                    }
                }

                // Instala o serviço
                Debug.WriteLine($"[INSTALAÇÃO] Instalando serviço: {serviceExePath}");

                var psi = new ProcessStartInfo
                {
                    FileName = "sc.exe",
                    Arguments = $"create \"OrganizadorService\" binPath= \"{serviceExePath}\" start= auto DisplayName= \"Organizador de Arquivos\"",
                    UseShellExecute = true,
                    CreateNoWindow = false,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    Verb = "runas"
                };

                using (var process = Process.Start(psi))
                {
                    if (process != null)
                    {
                        bool finalizou = process.WaitForExit(15000);

                        if (!finalizou)
                        {
                            process.Kill();
                            throw new Exception("Timeout - operação demorou muito");
                        }

                        Debug.WriteLine($"[INSTALAÇÃO] Exit Code: {process.ExitCode}");

                        if (process.ExitCode == 0)
                        {
                            // Adicionar descrição ao serviço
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

                            System.Threading.Thread.Sleep(1000);
                            UpdateServiceStatus(silent: true);
                            btnInstalarServico.Text = "⚙ Reinstalar";
                        }
                        else
                        {
                            string erro = process.ExitCode switch
                            {
                                5 => "Acesso negado. Execute como Administrador.",
                                1073 => "Serviço já existe. Use a opção Reinstalar.",
                                1072 => "O serviço foi marcado para exclusão. Reinicie o computador.",
                                _ => $"Código de erro: {process.ExitCode}"
                            };

                            throw new Exception(erro);
                        }
                    }
                }
            }
            catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
            {
                MessageBox.Show(
                    "⚠ Instalação cancelada pelo usuário.\n\n" +
                    "É necessário aceitar a solicitação de permissão de administrador para instalar o serviço.",
                    "Cancelado",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[INSTALAÇÃO] ERRO: {ex.Message}");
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
       @"C:\AutoComput\OrganizadorArquivos - Copia (4)\OrganizadorService.exe",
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
                panelStatusIndicator.BackColor = Color.Orange;
                lblServiceStatus.Text = "Serviço Não Instalado";
                btnIniciar.Enabled = false;
                btnParar.Enabled = false;

                // Mostra botão de instalação
                btnInstalarServico.Visible = true;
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
                            string correctPath = @"C:\AutoComput\OrganizadorArquivos - Copia (4)\OrganizadorService.exe";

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
    }
}

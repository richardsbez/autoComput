using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Encodings.Web;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace OrganizadorService
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private ServiceConfig _config;
        private readonly string _configPath = @"C:\AutoComput\OrganizadorArquivos\config.json";
        private readonly string _logPath = @"C:\AutoComput\OrganizadorArquivos\logs";
        private FileSystemWatcher _configWatcher;
        private readonly SemaphoreSlim _configLock = new(1, 1);
        private DateTime _ultimaExecucao = DateTime.MinValue;

        private static readonly Dictionary<string, HashSet<string>> _categorias = new()
        {
            ["Imagens"] = new(StringComparer.OrdinalIgnoreCase)
                { "jpg", "jpeg", "png", "gif", "bmp", "svg", "webp", "ico", "tiff", "tif", "raw", "heic", "heif" },

            ["Documentos"] = new(StringComparer.OrdinalIgnoreCase)
                { "doc", "docx", "pdf", "txt", "odt", "rtf", "tex", "wpd", "pages" },

            ["Planilhas"] = new(StringComparer.OrdinalIgnoreCase)
                { "xls", "xlsx", "csv", "ods", "xlsm", "xlsb", "numbers" },

            ["Apresentações"] = new(StringComparer.OrdinalIgnoreCase)
                { "ppt", "pptx", "odp", "key" },

            ["Videos"] = new(StringComparer.OrdinalIgnoreCase)
                { "mp4", "avi", "mkv", "mov", "wmv", "flv", "webm", "m4v", "mpg", "mpeg", "3gp", "ogv" },

            ["Audios"] = new(StringComparer.OrdinalIgnoreCase)
                { "mp3", "wav", "flac", "aac", "ogg", "wma", "m4a", "opus", "ape", "alac" },

            ["Compactados"] = new(StringComparer.OrdinalIgnoreCase)
                { "zip", "rar", "7z", "tar", "gz", "bz2", "xz", "iso", "dmg", "cab" },

            ["Executaveis"] = new(StringComparer.OrdinalIgnoreCase)
                { "exe", "msi", "bat", "sh", "cmd", "app", "deb", "rpm", "appimage" },

            ["Código"] = new(StringComparer.OrdinalIgnoreCase)
                { "cs", "java", "py", "js", "ts", "html", "css", "cpp", "c", "h", "php", "rb", "go", "rs", "json", "xml", "yaml", "yml" }
        };

        public Worker(ILogger<Worker> logger)
        {
            _logger = logger;
            GarantirDiretoriosBase();
            InicializarConfigWatcher();
            LoadConfig();
        }

        #region Inicialização

        private void GarantirDiretoriosBase()
        {
            try
            {
                var configDir = Path.GetDirectoryName(_configPath);
                if (!Directory.Exists(configDir))
                {
                    Directory.CreateDirectory(configDir);
                    _logger.LogInformation("📁 Diretório de configuração criado: {Dir}", configDir);
                }

                if (!Directory.Exists(_logPath))
                {
                    Directory.CreateDirectory(_logPath);
                    _logger.LogInformation("📁 Diretório de logs criado: {Dir}", _logPath);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erro ao criar diretórios base");
            }
        }

        private void InicializarConfigWatcher()
        {
            try
            {
                var configDir = Path.GetDirectoryName(_configPath);
                if (!Directory.Exists(configDir)) return;

                _configWatcher = new FileSystemWatcher
                {
                    Path = configDir,
                    Filter = Path.GetFileName(_configPath),
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size
                };

                _configWatcher.Changed += OnConfigChanged;
                _configWatcher.Created += OnConfigCreated;
                _configWatcher.EnableRaisingEvents = true;

                _logger.LogInformation("👁 Monitor de configuração ativado: {Path}", _configPath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Falha ao inicializar monitor de configuração");
            }
        }

        private async void OnConfigChanged(object sender, FileSystemEventArgs e)
        {
            await Task.Delay(1000); // Debounce

            _logger.LogInformation("🔄 Configuração alterada detectada...");
            await RecarregarConfigComRetry();
        }

        private void OnConfigCreated(object sender, FileSystemEventArgs e)
        {
            _logger.LogInformation("📄 Novo arquivo de configuração detectado");
            LoadConfig();
        }

        private async Task RecarregarConfigComRetry()
        {
            await _configLock.WaitAsync();
            try
            {
                for (int tentativa = 1; tentativa <= 5; tentativa++)
                {
                    try
                    {
                        LoadConfig();
                        _logger.LogInformation("✓ Configuração recarregada (tentativa {N})", tentativa);
                        return;
                    }
                    catch (IOException) when (tentativa < 5)
                    {
                        _logger.LogWarning("⏳ Arquivo em uso, tentando novamente... ({N}/5)", tentativa);
                        await Task.Delay(500);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erro ao recarregar configuração");
            }
            finally
            {
                _configLock.Release();
            }
        }

        #endregion

        #region Gerenciamento de Configuração

        private void LoadConfig()
        {
            _configLock.Wait();
            try
            {
                if (!File.Exists(_configPath))
                {
                    _logger.LogWarning("⚠ Arquivo de configuração não encontrado. Criando padrão...");
                    _config = CriarConfigPadrao();
                    SalvarConfig(_config);
                    return;
                }

                string json = File.ReadAllText(_configPath);

                // VALIDAÇÃO CRÍTICA - Verificar se o JSON está vazio ou corrompido
                if (string.IsNullOrWhiteSpace(json) || json.Trim() == "{}")
                {
                    _logger.LogWarning("⚠ Arquivo de configuração vazio ou inválido");
                    _config = CriarConfigPadrao();
                    SalvarConfig(_config);
                    return;
                }

                try
                {
                    var config = JsonSerializer.Deserialize<ServiceConfig>(json, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        AllowTrailingCommas = true,
                        ReadCommentHandling = JsonCommentHandling.Skip
                    });

                    if (config == null || !ValidarConfig(config))
                    {
                        _logger.LogError("❌ Configuração inválida. Usando valores padrão.");
                        _config = CriarConfigPadrao();
                        SalvarConfig(_config); // Recria o arquivo corrompido
                        return;
                    }

                    _config = config;
                    LogConfiguracaoCarregada();
                }
                catch (JsonException ex)
                {
                    _logger.LogError(ex, "❌ Erro JSON ao carregar configuração. Recriando arquivo...");

                    // BACKUP do arquivo corrompido
                    try
                    {
                        string backupPath = _configPath + $".corrupt.{DateTime.Now:yyyyMMdd_HHmmss}.bak";
                        File.Copy(_configPath, backupPath);
                        _logger.LogInformation("✓ Backup do arquivo corrompido criado: {Backup}", backupPath);
                    }
                    catch { }

                    _config = CriarConfigPadrao();
                    SalvarConfig(_config);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erro inesperado ao carregar configuração");
                _config ??= CriarConfigPadrao();
            }
            finally
            {
                _configLock.Release();
            }
        }

        private void LogConfiguracaoCarregada()
        {
            _logger.LogInformation("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            _logger.LogInformation("⚙ CONFIGURAÇÃO CARREGADA");
            _logger.LogInformation("📂 Pasta Alvo: {Pasta}", _config.PastaAlvo);
            _logger.LogInformation("⏱ Intervalo: {Min} minuto(s)", _config.IntervaloMinutos);
            _logger.LogInformation("📋 Categorias Personalizadas: {Count}", _config.CaminhosPersonalizados?.Count ?? 0);

            if (_config.CaminhosPersonalizados != null && _config.CaminhosPersonalizados.Any())
            {
                foreach (var cat in _config.CaminhosPersonalizados)
                {
                    _logger.LogInformation("   • {Cat} → {Path}", cat.Key, cat.Value);
                }
            }
            _logger.LogInformation("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        }

        private bool ValidarConfig(ServiceConfig config)
        {
            bool valido = true;

            if (string.IsNullOrWhiteSpace(config.PastaAlvo))
            {
                _logger.LogError("❌ PastaAlvo não definida");
                valido = false;
            }
            else if (!Path.IsPathRooted(config.PastaAlvo))
            {
                _logger.LogError("❌ PastaAlvo deve ser um caminho absoluto: {Path}", config.PastaAlvo);
                valido = false;
            }

            if (config.IntervaloMinutos < 1)
            {
                _logger.LogWarning("⚠ Intervalo muito baixo ({Min}min). Ajustando para 1 minuto.", config.IntervaloMinutos);
                config.IntervaloMinutos = 1;
            }
            else if (config.IntervaloMinutos > 1440)
            {
                _logger.LogWarning("⚠ Intervalo muito alto ({Min}min). Ajustando para 1440 minutos.", config.IntervaloMinutos);
                config.IntervaloMinutos = 1440;
            }

            return valido;
        }

        private ServiceConfig CriarConfigPadrao()
        {
            string downloads = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Downloads"
            );

            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

            return new ServiceConfig
            {
                NomeDoServico = "Organizador de Arquivos",
                PastaAlvo = downloads,
                IntervaloMinutos = 5,
                Intervalo = 300000,
                CaminhosPersonalizados = new Dictionary<string, string>
                {
                    ["Documentos"] = documents,
                    ["Outros"] = Path.Combine(documents, "Outros")
                }
            };
        }

        private void SalvarConfig(ServiceConfig config)
        {
            try
            {
                var directory = Path.GetDirectoryName(_configPath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                };

                string json = JsonSerializer.Serialize(config, options);
                File.WriteAllText(_configPath, json);
                _logger.LogInformation("✓ Configuração salva em: {Path}", _configPath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erro ao salvar configuração");
            }
        }

        #endregion

        #region Execução Principal

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            _logger.LogInformation("🚀 SERVIÇO ORGANIZADOR DE ARQUIVOS INICIADO");
            _logger.LogInformation("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");

            // Aguarda inicialização completa
            await Task.Delay(3000, stoppingToken);

            // Primeira execução imediata (se configurado)
            if (_config != null && !string.IsNullOrWhiteSpace(_config.PastaAlvo))
            {
                _logger.LogInformation("🔍 Executando primeira organização...");
                await ExecutarOrganizacaoSegura(stoppingToken);
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var proximaExecucao = _ultimaExecucao.AddMinutes(_config?.IntervaloMinutos ?? 5);
                    var tempoEspera = proximaExecucao - DateTime.Now;

                    if (tempoEspera > TimeSpan.Zero)
                    {
                        _logger.LogDebug("⏰ Próxima execução em: {Tempo}", tempoEspera.ToString(@"hh\:mm\:ss"));
                        await Task.Delay(tempoEspera, stoppingToken);
                    }

                    await ExecutarOrganizacaoSegura(stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("⏹ Operação cancelada - serviço sendo encerrado");
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Erro crítico no loop principal");
                    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                }
            }

            _logger.LogInformation("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            _logger.LogInformation("🛑 SERVIÇO ORGANIZADOR DE ARQUIVOS ENCERRADO");
            _logger.LogInformation("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        }

        private async Task ExecutarOrganizacaoSegura(CancellationToken cancellationToken)
        {
            await _configLock.WaitAsync(cancellationToken);
            try
            {
                _ultimaExecucao = DateTime.Now;
                await OrganizarArquivosAsync(cancellationToken);
            }
            finally
            {
                _configLock.Release();
            }
        }

        #endregion

        #region Organização de Arquivos

        private async Task OrganizarArquivosAsync(CancellationToken cancellationToken)
        {
            if (_config == null || string.IsNullOrWhiteSpace(_config.PastaAlvo))
            {
                _logger.LogWarning("⚠ Configuração inválida. Tentando recarregar...");
                LoadConfig();

                if (_config == null || string.IsNullOrWhiteSpace(_config.PastaAlvo))
                {
                    _logger.LogError("❌ Impossível carregar configuração válida");
                    return;
                }
            }

            if (!Directory.Exists(_config.PastaAlvo))
            {
                _logger.LogWarning("⚠ Pasta alvo não existe: {Pasta}", _config.PastaAlvo);

                try
                {
                    Directory.CreateDirectory(_config.PastaAlvo);
                    _logger.LogInformation("✓ Pasta alvo criada: {Pasta}", _config.PastaAlvo);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Não foi possível criar a pasta alvo");
                    return;
                }
            }

            var inicio = DateTime.Now;
            _logger.LogInformation("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            _logger.LogInformation("🔄 Iniciando organização: {Data}", inicio.ToString("dd/MM/yyyy HH:mm:ss"));

            try
            {
                var arquivos = Directory.GetFiles(_config.PastaAlvo)
                    .Where(f => !EhArquivoSistemaOuTemporario(f))
                    .ToList();

                if (arquivos.Count == 0)
                {
                    _logger.LogInformation("ℹ Nenhum arquivo encontrado para organizar");
                    return;
                }

                _logger.LogInformation("📁 Encontrados {Count} arquivo(s) para processar", arquivos.Count);

                var stats = new
                {
                    Movidos = 0,
                    Ignorados = 0,
                    Erros = 0
                };

                var estatisticas = new Dictionary<string, int>();

                foreach (var arquivo in arquivos)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        _logger.LogWarning("⚠ Organização interrompida por cancelamento");
                        break;
                    }

                    try
                    {
                        var resultado = await ProcessarArquivoAsync(arquivo, cancellationToken);

                        if (resultado.Sucesso)
                        {
                            stats = stats with { Movidos = stats.Movidos + 1 };

                            if (!estatisticas.ContainsKey(resultado.Categoria))
                                estatisticas[resultado.Categoria] = 0;
                            estatisticas[resultado.Categoria]++;
                        }
                        else if (resultado.Ignorado)
                        {
                            stats = stats with { Ignorados = stats.Ignorados + 1 };
                        }
                        else
                        {
                            stats = stats with { Erros = stats.Erros + 1 };
                        }
                    }
                    catch (Exception ex)
                    {
                        stats = stats with { Erros = stats.Erros + 1 };
                        _logger.LogError(ex, "❌ Erro ao processar: {Arquivo}", Path.GetFileName(arquivo));
                    }
                }

                var duracao = DateTime.Now - inicio;
                _logger.LogInformation("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
                _logger.LogInformation("✓ Organização concluída em {Seg}s", duracao.TotalSeconds.ToString("F2"));
                _logger.LogInformation("📊 Movidos: {M} | Ignorados: {I} | Erros: {E}",
                    stats.Movidos, stats.Ignorados, stats.Erros);

                if (estatisticas.Any())
                {
                    _logger.LogInformation("📈 Por categoria:");
                    foreach (var cat in estatisticas.OrderByDescending(x => x.Value))
                    {
                        _logger.LogInformation("   • {Cat}: {Count} arquivo(s)", cat.Key, cat.Value);
                    }
                }

                _logger.LogInformation("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogError(ex, "❌ Acesso negado à pasta: {Pasta}", _config.PastaAlvo);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erro ao listar arquivos");
            }
        }

        private async Task<(bool Sucesso, bool Ignorado, string Categoria)> ProcessarArquivoAsync(
            string arquivo, CancellationToken cancellationToken)
        {
            if (EhArquivoEmUso(arquivo))
            {
                _logger.LogDebug("⏸ Arquivo em uso: {Arquivo}", Path.GetFileName(arquivo));
                return (false, true, null);
            }

            string extensao = Path.GetExtension(arquivo).TrimStart('.').ToLower();
            if (string.IsNullOrEmpty(extensao))
            {
                extensao = "outros";
            }

            string categoria = ObterCategoria(extensao);
            string pastaDestino = ObterPastaDestino(categoria);

            if (!CriarDiretorioSeguro(pastaDestino))
            {
                return (false, false, categoria);
            }

            string nomeArquivo = Path.GetFileName(arquivo);
            string destino = Path.Combine(pastaDestino, nomeArquivo);
            destino = ObterCaminhoUnico(destino);

            try
            {
                await Task.Run(() => File.Move(arquivo, destino, false), cancellationToken);

                _logger.LogInformation("✓ {Arquivo} → {Categoria}",
                    nomeArquivo.Length > 40 ? nomeArquivo.Substring(0, 37) + "..." : nomeArquivo,
                    categoria);

                return (true, false, categoria);
            }
            catch (IOException ex) when (ex.Message.Contains("already exists"))
            {
                _logger.LogWarning("⚠ Arquivo já existe no destino: {Arquivo}", nomeArquivo);
                return (false, true, categoria);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Falha ao mover: {Arquivo}", nomeArquivo);
                return (false, false, categoria);
            }
        }

        #endregion

        #region Métodos Auxiliares

        private bool EhArquivoSistemaOuTemporario(string arquivo)
        {
            try
            {
                var fileInfo = new FileInfo(arquivo);
                var nome = fileInfo.Name.ToLower();

                // Arquivos do sistema
                if (fileInfo.Attributes.HasFlag(FileAttributes.System) ||
                    fileInfo.Attributes.HasFlag(FileAttributes.Hidden))
                    return true;

                // Arquivos temporários e especiais
                var ignorados = new[]
                {
                    "thumbs.db", "desktop.ini", ".ds_store", "~", ".",
                    "config.json", "config.json.bak"
                };

                return ignorados.Any(i => nome.StartsWith(i) || nome == i);
            }
            catch
            {
                return true;
            }
        }

        private bool EhArquivoEmUso(string arquivo)
        {
            try
            {
                using var stream = File.Open(arquivo, FileMode.Open, FileAccess.Read, FileShare.None);
                return false;
            }
            catch (IOException)
            {
                return true;
            }
            catch
            {
                return false;
            }
        }

        private string ObterCategoria(string extensao)
        {
            foreach (var categoria in _categorias)
            {
                if (categoria.Value.Contains(extensao))
                    return categoria.Key;
            }
            return "Outros";
        }

        private string ObterPastaDestino(string categoria)
        {
            if (_config.CaminhosPersonalizados != null &&
                _config.CaminhosPersonalizados.TryGetValue(categoria, out string caminhoCustom) &&
                !string.IsNullOrWhiteSpace(caminhoCustom))
            {
                return caminhoCustom;
            }

            return Path.Combine(_config.PastaAlvo, categoria);
        }

        private bool CriarDiretorioSeguro(string caminho)
        {
            try
            {
                if (!Directory.Exists(caminho))
                {
                    Directory.CreateDirectory(caminho);
                    _logger.LogDebug("📁 Pasta criada: {Pasta}", caminho);
                }
                return true;
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogError(ex, "❌ Sem permissão: {Pasta}", caminho);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erro ao criar pasta: {Pasta}", caminho);
                return false;
            }
        }

        private string ObterCaminhoUnico(string caminho)
        {
            if (!File.Exists(caminho))
                return caminho;

            string dir = Path.GetDirectoryName(caminho);
            string nome = Path.GetFileNameWithoutExtension(caminho);
            string ext = Path.GetExtension(caminho);

            for (int i = 1; i < 999; i++)
            {
                string novoCaminho = Path.Combine(dir, $"{nome} ({i}){ext}");
                if (!File.Exists(novoCaminho))
                    return novoCaminho;
            }

            // Fallback com timestamp
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            return Path.Combine(dir, $"{nome}_{timestamp}{ext}");
        }

        #endregion

        #region Limpeza

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("🛑 Encerrando serviço...");

            if (_configWatcher != null)
            {
                _configWatcher.EnableRaisingEvents = false;
                _configWatcher.Dispose();
            }

            await base.StopAsync(cancellationToken);
        }

        public override void Dispose()
        {
            _configWatcher?.Dispose();
            _configLock?.Dispose();
            base.Dispose();
        }

        #endregion
    }
}
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrganizadorShared.Models;
using OrganizadorShared.Services;
using OrganizadorShared.Utilities;
using System;
using System.Buffers;
using System.Collections.Frozen;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace OrganizadorService
{
    public sealed class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly IOptionsMonitor<ServiceConfig> _configMonitor;
        private readonly ILoggerService _loggerService;
        private readonly string _configPath;
        private readonly string _logPath;
        private readonly SemaphoreSlim _runLock = new(1, 1);
        private readonly SemaphoreSlim _configReloadLock = new(1, 1);

        private readonly ServiceStatusManager _statusManager;
        private FileSystemWatcher _signalWatcher;

        private int _arquivosProcessados;
        private int _arquivosComErro;
        private FileSystemWatcher? _configWatcher;
        private Timer? _configDebounceTimer;
        private FileSystemWatcher? _watcherPastaAlvo;
        private ServiceConfig _currentConfig;
        private DateTime _ultimaExecucao = DateTime.MinValue;
        private long _proximoDelayOverrideTicks = -1;

        private readonly AsyncLazy<ServiceConfig> _cachedConfig;


        // Categorias em memória imutável - sem cache dinâmico desnecessário
        private static readonly FrozenDictionary<string, FrozenSet<string>> _categorias =
            new Dictionary<string, FrozenSet<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["Imagens"] = new[] {
                    ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".svg", ".webp", ".ico", ".tiff", ".tif",
                    ".raw", ".heic", ".heif", ".avif", ".jfif", ".psd", ".ai", ".eps", ".indd", ".cr2",
                    ".nef", ".arw", ".dng"
                }.ToFrozenSet(StringComparer.OrdinalIgnoreCase),

                ["Documentos"] = new[] {
                    ".doc", ".docx", ".pdf", ".txt", ".odt", ".rtf", ".tex", ".wpd", ".pages", ".md",
                    ".markdown", ".docm", ".dot", ".dotx", ".wps", ".oxps", ".xps"
                }.ToFrozenSet(StringComparer.OrdinalIgnoreCase),

                ["Planilhas"] = new[] {
                    ".xls", ".xlsx", ".csv", ".ods", ".xlsm", ".xlsb", ".numbers", ".tsv", ".xlt", ".xltx",
                    ".xlw", ".dif"
                }.ToFrozenSet(StringComparer.OrdinalIgnoreCase),

                ["Apresentacoes"] = new[] {
                    ".ppt", ".pptx", ".odp", ".key", ".pps", ".ppsx", ".pot", ".potx"
                }.ToFrozenSet(StringComparer.OrdinalIgnoreCase),

                ["Videos"] = new[] {
                    ".mp4", ".avi", ".mkv", ".mov", ".wmv", ".flv", ".webm", ".m4v", ".mpg", ".mpeg",
                    ".3gp", ".ogv", ".mts", ".m2ts", ".vob", ".mxf", ".ts", ".m2v", ".divx", ".xvid",
                    ".rm", ".rmvb", ".asf", ".ogm"
                }.ToFrozenSet(StringComparer.OrdinalIgnoreCase),

                ["Audios"] = new[] {
                    ".mp3", ".wav", ".flac", ".aac", ".ogg", ".wma", ".m4a", ".opus", ".ape", ".alac",
                    ".aiff", ".aif", ".amr", ".mid", ".midi", ".ac3", ".dts", ".mka", ".ra", ".voc"
                }.ToFrozenSet(StringComparer.OrdinalIgnoreCase),

                ["Compactados"] = new[] {
                    ".zip", ".rar", ".7z", ".tar", ".gz", ".bz2", ".xz", ".iso", ".dmg", ".cab", ".zipx",
                    ".lzh", ".lha", ".arj", ".deb", ".rpm", ".pkg", ".msi", ".cpio", ".z", ".lz", ".lzma"
                }.ToFrozenSet(StringComparer.OrdinalIgnoreCase),

                ["Executaveis"] = new[] {
                    ".exe", ".msi", ".bat", ".sh", ".cmd", ".app", ".deb", ".rpm", ".appimage", ".apk",
                    ".com", ".scr", ".pif", ".gadget", ".jar", ".wsf", ".msc", ".msp", ".mst"
                }.ToFrozenSet(StringComparer.OrdinalIgnoreCase),

                ["Codigo"] = new[] {
                    ".cs", ".java", ".py", ".js", ".ts", ".html", ".css", ".cpp", ".c", ".h", ".php",
                    ".rb", ".go", ".rs", ".json", ".xml", ".yaml", ".yml", ".jsx", ".tsx", ".vue",
                    ".swift", ".kt", ".scala", ".r", ".sql", ".pl", ".pm", ".lua", ".asm", ".s", ".pas",
                    ".f", ".for", ".f90", ".vb", ".vbs", ".asp", ".aspx", ".jsp", ".erb", ".twig", ".mustache"
                }.ToFrozenSet(StringComparer.OrdinalIgnoreCase),

                ["3D"] = new[] {
                    ".stl", ".obj", ".fbx", ".blend", ".3ds", ".max", ".ma", ".mb", ".dae", ".gltf", ".glb",
                    ".ply", ".off", ".x3d", ".u3d", ".iv", ".vrml", ".wrl", ".lwo", ".lws", ".c4d", ".ztl"
                }.ToFrozenSet(StringComparer.OrdinalIgnoreCase),

                ["Ebooks"] = new[] {
                    ".epub", ".mobi", ".azw", ".azw3", ".fb2", ".ibooks", ".cbr", ".cbz", ".pdf", ".djvu",
                    ".djv", ".pdb", ".tr2", ".tr3", ".lit", ".chm", ".pkg", ".tpz", ".pml", ".xeb", ".ceb"
                }.ToFrozenSet(StringComparer.OrdinalIgnoreCase),

                ["Fontes"] = new[] {
                    ".ttf", ".otf", ".woff", ".woff2", ".eot", ".fon", ".fnt", ".pfb", ".pfm", ".afm",
                    ".dfont", ".pfa", ".bdf", ".ttc", ".otc"
                }.ToFrozenSet(StringComparer.OrdinalIgnoreCase),

                ["Torrents"] = new[] { ".torrent" }.ToFrozenSet(StringComparer.OrdinalIgnoreCase),

                ["Legendas"] = new[] {
                    ".srt", ".sub", ".vtt", ".ass", ".ssa", ".idx", ".smi", ".sami", ".mpl", ".usf", ".jss",
                    ".psb", ".rt", ".lrc", ".sup", ".mks"
                }.ToFrozenSet(StringComparer.OrdinalIgnoreCase),

                ["Virtualizacao"] = new[] {
                    ".vhd", ".vhdx", ".vmdk", ".ova", ".ovf", ".vmx", ".pvs", ".qcow2", ".vdi", ".vbox",
                    ".hdd", ".avhd", ".avhdx", ".vmc", ".vmcx", ".vmsd", ".vmsn", ".vmss", ".nvram"
                }.ToFrozenSet(StringComparer.OrdinalIgnoreCase),

                ["BancoDados"] = new[] {
                    ".db", ".sqlite", ".sqlite3", ".mdb", ".accdb", ".dbf", ".mdf", ".ldf", ".frm", ".myd",
                    ".myi", ".ibd", ".sql", ".backup", ".bak", ".dump", ".export"
                }.ToFrozenSet(StringComparer.OrdinalIgnoreCase)
            }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

        private static readonly FrozenSet<string> _arquivosIgnorados = new[] {
            "thumbs.db", "desktop.ini", ".ds_store", "config.json", "config.json.bak",
            ".gitignore", ".gitkeep", ".htaccess", "hosts", ".lnk", "boot.ini", "ntuser.dat",
            "ntuser.ini", "ehthumbs_vista.db", "iconcache.db"
        }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

        public Worker(
       ILogger<Worker> logger,
       IOptionsMonitor<ServiceConfig> configMonitor,
       ServiceStatusManager statusManager,
       ILoggerService loggerService)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _configMonitor = configMonitor ?? throw new ArgumentNullException(nameof(configMonitor));
            _statusManager = statusManager ?? throw new ArgumentNullException(nameof(statusManager));
            _loggerService = loggerService ?? throw new ArgumentNullException(nameof(loggerService));

            _currentConfig = _configMonitor.CurrentValue;

            // ✅ VALIDAÇÃO CRÍTICA
            if (_currentConfig == null)
            {
                _loggerService.LogCritical("Configuração inicial é nula!");
                throw new InvalidOperationException("ServiceConfig não pode ser nulo");
            }

            _configMonitor.OnChange(OnConfigurationChanged);

            _configPath = GetConfigPath(_currentConfig);
            _logPath = GetLogPath(_currentConfig);

            try
            {
                GarantirDiretoriosBase();
                InicializarConfigWatcher();
                InicializarWatcherPastaAlvo(_currentConfig.PastaAlvo);
                InicializarSignalWatcher();

                _loggerService.LogInformation("Worker inicializado com sucesso");
            }
            catch (Exception ex)
            {
                _loggerService.LogError($"Erro na inicialização: {ex.Message}", ex);
                throw;
            }

            _cachedConfig = new AsyncLazy<ServiceConfig>(() =>
        Task.FromResult(_currentConfig));
        }

        #region 🔧 Métodos Públicos  

        public static class EnumerableExtensions
        {
            public static IEnumerable<IEnumerable<T>> Batch<T>(this IEnumerable<T> source, int batchSize)
            {
                var batch = new List<T>();
                foreach (var item in source)
                {
                    batch.Add(item);
                    if (batch.Count >= batchSize)
                    {
                        yield return batch;
                        batch = new List<T>();
                    }
                }
                if (batch.Count > 0)
                    yield return batch;
            }
        }

        public async Task RecarregarConfiguracaoImediatamenteAsync()
        {
            try
            {
                _loggerService.LogInformation("Recarregamento imediato solicitado");
                await TryReloadConfigWithRetriesAsync();
                await TryRunOrganizeAsync(CancellationToken.None);
            }
            catch (Exception ex)
            {
                _loggerService.LogError("Erro no recarregamento imediato", ex);
            }
        }

        public ServiceStatus ObterStatus()
        {
            var config = _currentConfig;
            return new ServiceStatus(
                nomeServico: config?.NomeDoServico ?? "Desconhecido",
                arquivosProcessados: Volatile.Read(ref _arquivosProcessados),
                arquivosComErro: Volatile.Read(ref _arquivosComErro),
                ultimaExecucao: _ultimaExecucao,
                proximaExecucao: _ultimaExecucao.AddMinutes(config?.IntervaloMinutos ?? 5),
                pastaAlvo: config?.PastaAlvo ?? "Não configurada",
                estaExecutando: _runLock.CurrentCount == 0
            );
        }


        #endregion

        #region 🔄 Configuração

        private class AsyncLazy<T> : Lazy<Task<T>>
        {
            public AsyncLazy(Func<Task<T>> taskFactory) : base(taskFactory) { }
            public AsyncLazy(Func<T> valueFactory) : base(() => Task.Run(valueFactory)) { }
        }



        private void InicializarSignalWatcher()
        {
            try
            {
                _signalWatcher = new FileSystemWatcher(Path.GetTempPath(), "organizador_*.signal")
                {
                    NotifyFilter = NotifyFilters.LastWrite,
                    EnableRaisingEvents = true
                };

                _signalWatcher.Created += OnSignalCreated;
                _signalWatcher.Changed += OnSignalChanged;

                _loggerService.LogInformation("Signal watcher inicializado");
            }
            catch (Exception ex)
            {
                _loggerService.LogError("Falha ao inicializar signal watcher", ex);
            }
        }

        private async void OnSignalChanged(object sender, FileSystemEventArgs e)
        {
            await ProcessarSignal(e.FullPath);
        }

        private async void OnSignalCreated(object sender, FileSystemEventArgs e)
        {
            await ProcessarSignal(e.FullPath);
        }

        private async Task ProcessarSignal(string signalPath)
        {
            try
            {
                var fileName = Path.GetFileName(signalPath).ToLowerInvariant();

                if (fileName.Contains("reload"))
                {
                    _loggerService.LogInformation("Sinal de recarregamento detectado");
                    await TryReloadConfigWithRetriesAsync();
                }
                else if (fileName.Contains("immediate_run"))
                {
                    _loggerService.LogInformation("Sinal de execução imediata detectado");
                    await TryRunOrganizeAsync(CancellationToken.None);
                }

                // Limpa o arquivo de sinal
                await Task.Delay(100);
                try { File.Delete(signalPath); } catch { }
            }
            catch (Exception ex)
            {
                _loggerService.LogError("Erro ao processar sinal", ex);
            }
        }

        private void OnConfigurationChanged(ServiceConfig novoConfig, string? nome = null)
        {
            if (novoConfig == null) return;

            try
            {
                var antigo = Interlocked.Exchange(ref _currentConfig, novoConfig);
                bool reiniciarOrganizacao = false;

                if (!string.Equals(novoConfig.PastaAlvo, antigo?.PastaAlvo, StringComparison.OrdinalIgnoreCase))
                {
                    
                    _loggerService.LogInformation($"PastaAlvo alterada: {antigo?.PastaAlvo ?? "N/A"} → {novoConfig.PastaAlvo}");
                    InicializarWatcherPastaAlvo(novoConfig.PastaAlvo);
                    reiniciarOrganizacao = true;
                }

                if (novoConfig.IntervaloMinutos != antigo?.IntervaloMinutos)
                {
                    
                    _loggerService.LogInformation($"IntervaloMinutos alterado: {antigo?.IntervaloMinutos ?? 0} → {novoConfig.IntervaloMinutos}");
                    var novoDelay = TimeSpan.FromMinutes(Math.Clamp(novoConfig.IntervaloMinutos, 1, 1440));
                    Interlocked.Exchange(ref _proximoDelayOverrideTicks, novoDelay.Ticks);
                    reiniciarOrganizacao = true;
                }

                if (reiniciarOrganizacao)
                {
                    _ = Task.Run(() => TryRunOrganizeAsync(CancellationToken.None));
                }

                _loggerService.LogInformation("Configuração atualizada com sucesso");
            }
            catch (Exception ex)
            {
                _loggerService.LogError("Erro ao reagir a mudanças de configuração", ex);
            }
        }

        private static string GetConfigPath(ServiceConfig cfg)
        {
            // ✅ CORREÇÃO: Priorizar o caminho padrão do serviço
            if (!string.IsNullOrWhiteSpace(cfg?.ConfigFilePath))
                return cfg.ConfigFilePath;

            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "OrganizadorArquivos", "config.json");
        }

        private static string GetLogPath(ServiceConfig cfg)
        {
            // ✅ CORREÇÃO: Usar caminho do appsettings ou padrão
            if (!string.IsNullOrWhiteSpace(cfg?.LogDirectory))
                return cfg.LogDirectory;

            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "OrganizadorArquivos", "logs");
        }

        private void GarantirDiretoriosBase()
        {
            try
            {
                // ✅ CORREÇÃO: Garantir diretórios da configuração atual
                if (!string.IsNullOrWhiteSpace(_currentConfig.PastaAlvo) && !Directory.Exists(_currentConfig.PastaAlvo))
                {
                    Directory.CreateDirectory(_currentConfig.PastaAlvo);
                    _loggerService.LogInformation($"Pasta alvo criada: {_currentConfig.PastaAlvo}");
                }

                // Garantir diretório de logs
                if (!Directory.Exists(_logPath))
                    Directory.CreateDirectory(_logPath);

                // Garantir diretório de configuração
                var cfgDir = Path.GetDirectoryName(_configPath);
                if (!string.IsNullOrWhiteSpace(cfgDir) && !Directory.Exists(cfgDir))
                    Directory.CreateDirectory(cfgDir);

                _loggerService.LogInformation($"Diretórios garantidos - PastaAlvo: {_currentConfig.PastaAlvo}, Logs: {_logPath}");
            }
            catch (Exception ex)
            {
                _loggerService.LogError("Falha ao garantir diretórios base", ex);
                throw;
            }
        }

        #endregion

        #region 👁️ File System Watchers

        private void InicializarConfigWatcher()
        {
            try
            {
                var dir = Path.GetDirectoryName(_configPath);
                if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
                    return;

                _configWatcher?.Dispose();
                _configWatcher = new FileSystemWatcher(dir, Path.GetFileName(_configPath))
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size,
                    EnableRaisingEvents = true,
                    IncludeSubdirectories = false
                };

                _configWatcher.Changed += ConfigWatcher_OnChanged;

                _loggerService.LogInformation("Monitor de configuração ativado: {Path}", _configPath);
            }
            catch (Exception ex)
            {
                _loggerService.LogError("Não foi possível inicializar FileSystemWatcher de config", ex);
            }
        }

        private void InicializarWatcherPastaAlvo(string? pasta)
        {
            try
            {
                _watcherPastaAlvo?.Dispose();
                _watcherPastaAlvo = null;

                if (string.IsNullOrWhiteSpace(pasta) || !Directory.Exists(pasta))
                {
                    _loggerService.LogWarning("Pasta alvo não configurada ou não existe: {Pasta}", pasta ?? "N/A");
                    return;
                }

                _watcherPastaAlvo = new FileSystemWatcher(pasta)
                {
                    EnableRaisingEvents = true,
                    IncludeSubdirectories = false,
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.CreationTime,
                    InternalBufferSize = 32768 // 32KB buffer otimizado
                };

                _watcherPastaAlvo.Created += OnFileCreated;

                _loggerService.LogInformation("Watcher da pasta alvo ativo: {Pasta}", pasta);
            }
            catch (Exception ex)
            {
                _loggerService.LogError("Falha ao inicializar watcher da pasta alvo", ex);
            }
        }

        private async void OnFileCreated(object sender, FileSystemEventArgs e)
        {
            if (EhArquivoSistemaOuTemporario(e.FullPath))
                return;

            _loggerService.LogInformation("Novo arquivo detectado: {Arquivo}", Path.GetFileName(e.FullPath));
            await Task.Delay(1500); // Aguarda escrita completa
            await TryRunOrganizeAsync(CancellationToken.None);
        }

        private void ConfigWatcher_OnChanged(object sender, FileSystemEventArgs e)
        {
            _configDebounceTimer?.Dispose();
            _configDebounceTimer = new Timer(async _ =>
            {
                try
                {
                    _loggerService.LogInformation("Arquivo de configuração alterado, recarregando...");
                    await TryReloadConfigWithRetriesAsync();
                }
                catch (Exception ex)
                {
                    _loggerService.LogError("Falha ao recarregar config", ex);
                }
            }, null, 1500, Timeout.Infinite);
        }

        #endregion

        #region 🔄 Carregamento de Configuração

        private async Task TryReloadConfigWithRetriesAsync(int maxRetries = 3, int delayMs = 500)
        {
            if (!await _configReloadLock.WaitAsync(0))
            {
                _loggerService.LogDebug("Reload já em andamento");
                return;
            }

            try
            {
                _loggerService.LogInformation("Recarregando configuração do arquivo...");

                // ✅ CORREÇÃO: Usar ConfigService para carregar configuração
                var configService = new ConfigService();
                var newConfig = await configService.CarregarConfiguracaoAsync();

                if (newConfig != null)
                {
                    // Atualizar configuração atual
                    OnConfigurationChanged(newConfig, "FileChange");
                    _loggerService.LogInformation("Configuração recarregada com sucesso");
                }
                else
                {
                    _loggerService.LogWarning("Não foi possível carregar nova configuração");
                }
            }
            catch (Exception ex)
            {
                _loggerService.LogError("Erro ao recarregar configuração", ex);
            }
            finally
            {
                _configReloadLock.Release();
            }
        }

        private static async Task<ServiceConfig?> LoadConfigFromFileAsync(string path)
        {
            if (!File.Exists(path)) return null;

            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 4096, true);
            return await JsonSerializer.DeserializeAsync<ServiceConfig>(stream, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true,
                ReadCommentHandling = JsonCommentHandling.Skip
            });
        }

        #endregion

        #region 🎯 Main Loop

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _loggerService.LogInformation("🚀 Serviço Organizador iniciado");

            // ✅ CORREÇÃO: Delay inicial maior para estabilização
            await Task.Delay(5000, stoppingToken);

            // ✅ CORREÇÃO: Executar organização inicial
            await TryRunOrganizeAsync(stoppingToken);

            _loggerService.LogInformation("🔁 Iniciando loop principal de execução");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var delay = CalcularProximoDelay();
                    _loggerService.LogDebug($"⏰ Próxima execução em: {delay.TotalMinutes:F1} minutos");

                    // ✅ CORREÇÃO: Usar delay com cancellation token
                    await Task.Delay(delay, stoppingToken);

                    await TryRunOrganizeAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    _loggerService.LogInformation("👋 Operação cancelada - serviço está parando");
                    break;
                }
                catch (Exception ex)
                {
                    _loggerService.LogError("💥 Erro no loop principal", ex);

                    // ✅ CORREÇÃO: Delay de fallback em caso de erro
                    try
                    {
                        await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                }
            }

            _loggerService.LogInformation("🛑 Execução do worker encerrada");
        }

        private TimeSpan CalcularProximoDelay()
        {
            var ticks = Interlocked.Read(ref _proximoDelayOverrideTicks);
            if (ticks != -1L)
            {
                Interlocked.Exchange(ref _proximoDelayOverrideTicks, -1L);
                return TimeSpan.FromTicks(ticks);
            }

            var config = _currentConfig;
            var intervaloMinutos = Math.Clamp(config?.IntervaloMinutos ?? 5, 1, 1440);

            // ✅ CORREÇÃO: Lógica de delay mais robusta
            if (_ultimaExecucao == DateTime.MinValue)
                return TimeSpan.FromMinutes(1);

            var proximaExecucao = _ultimaExecucao.AddMinutes(intervaloMinutos);
            var tempoAteProxima = proximaExecucao - DateTime.Now;

            return tempoAteProxima <= TimeSpan.Zero
                ? TimeSpan.FromMinutes(1)
                : TimeSpan.FromMinutes(Math.Min(tempoAteProxima.TotalMinutes, 60));
        }

        private async Task TryRunOrganizeAsync(CancellationToken cancellationToken)
        {
            if (!await _runLock.WaitAsync(0, cancellationToken))
            {
                _loggerService.LogWarning("Execução já em andamento");
                return;
            }

            try
            {
                _ultimaExecucao = DateTime.Now;
                await OrganizarArquivosAsync(cancellationToken);
            }
            finally
            {
                _runLock.Release();
            }
        }

        #endregion

        #region 📁 Organização de Arquivos

        private async Task OrganizarArquivosAsync(CancellationToken cancellationToken)
        {
            var config = await _cachedConfig.Value;

            // ✅ VALIDAÇÃO ROBUSTA
            if (config == null)
            {
                _loggerService.LogError("Configuração é nula, abortando organização");
                return;
            }

            if (string.IsNullOrWhiteSpace(config.PastaAlvo))
            {
                _loggerService.LogWarning("PastaAlvo não configurada");
                return;
            }

            if (!Directory.Exists(config.PastaAlvo))
            {
                _loggerService.LogWarning($"Pasta alvo não existe: {config.PastaAlvo}");

                try
                {
                    Directory.CreateDirectory(config.PastaAlvo);
                    _loggerService.LogInformation($"Pasta alvo criada: {config.PastaAlvo}");
                }
                catch (Exception ex)
                {
                    _loggerService.LogError($"Falha ao criar pasta alvo: {ex.Message}", ex);
                    return;
                }
            }

            // Atualiza status para "Executando"
            AtualizarStatusExecucao(true);

            try
            {
                var inicio = DateTime.Now;
                _loggerService.LogInformation($"🔄 Iniciando organização: {config.PastaAlvo}");

                // Buscar arquivos
                string[] arquivos;
                try
                {
                    arquivos = Directory.EnumerateFiles(config.PastaAlvo, "*.*", SearchOption.TopDirectoryOnly)
                        .Where(f => !EhArquivoSistemaOuTemporario(f))
                        .Where(f => !config.ExtensoesIgnoradas?.Contains(Path.GetExtension(f)) != true)
                        .ToArray();
                }
                catch (Exception ex)
                {
                    _loggerService.LogError($"Erro ao enumerar arquivos: {ex.Message}", ex);
                    return;
                }

                if (arquivos.Length == 0)
                {
                    _loggerService.LogInformation("✅ Nenhum arquivo para organizar");
                    return;
                }

                // Processamento em lotes para melhor performance
                const int batchSize = 50;
                var batches = arquivos.Batch(batchSize);

                foreach (var batch in batches)
                {
                    if (cancellationToken.IsCancellationRequested) break;

                    await ProcessarLoteArquivosAsync(batch.ToArray(), config, cancellationToken);
                }

                _loggerService.LogInformation($"📁 {arquivos.Length} arquivo(s) encontrado(s)");

                // Processar arquivos
                int movidos = 0, ignorados = 0, erros = 0;
                var grauParalelismo = config.MaxDegreeOfParallelism <= 0
                    ? Environment.ProcessorCount
                    : Math.Clamp(config.MaxDegreeOfParallelism, 1, 32);

                var opcoesParalelismo = new ParallelOptions
                {
                    CancellationToken = cancellationToken,
                    MaxDegreeOfParallelism = grauParalelismo
                };

                await Parallel.ForEachAsync(arquivos, opcoesParalelismo, async (arquivo, ct) =>
                {
                    var resultado = await ProcessarArquivoAsync(arquivo, config, ct);

                    if (resultado.Sucesso)
                        Interlocked.Increment(ref movidos);
                    else if (resultado.Ignorado)
                        Interlocked.Increment(ref ignorados);
                    else if (resultado.Erro)
                    {
                        Interlocked.Increment(ref erros);
                        Interlocked.Increment(ref _arquivosComErro);
                    }
                });

                Interlocked.Add(ref _arquivosProcessados, movidos + ignorados);

                var duracao = DateTime.Now - inicio;
                _loggerService.LogInformation(
                    $"✅ Organização concluída em {duracao.TotalSeconds:F2}s — " +
                    $"Movidos: {movidos}, Ignorados: {ignorados}, Erros: {erros}"
                );

                if (config.LimparPastasVazias)
                    await LimparPastasVaziasAsync(config.PastaAlvo, cancellationToken);
            }
            finally
            {
                AtualizarStatusExecucao(false);
            }
        }

        private async Task ProcessarLoteArquivosAsync(string[] arquivos, ServiceConfig config, CancellationToken cancellationToken)
        {
            var tasks = arquivos.Select(arquivo =>
                ProcessarArquivoAsync(arquivo, config, cancellationToken));

            await Task.WhenAll(tasks);
        }

        private void AtualizarStatusExecucao(bool executando)
        {
            try
            {
                var config = _currentConfig;
                if (config == null) return;

                _statusManager.AtualizarStatus(new ServiceStatus(
                    nomeServico: config.NomeDoServico ?? "OrganizadorService",
                    arquivosProcessados: _arquivosProcessados,
                    arquivosComErro: _arquivosComErro,
                    ultimaExecucao: _ultimaExecucao,
                    proximaExecucao: _ultimaExecucao.AddMinutes(config.IntervaloMinutos),
                    pastaAlvo: config.PastaAlvo ?? "N/A",
                    estaExecutando: executando
                ));
            }
            catch (Exception ex)
            {
                _loggerService.LogError($"Erro ao atualizar status: {ex.Message}", ex);
            }
        }

        private async Task<FileProcessingResult> ProcessarArquivoAsync(
    string arquivoPath,
    ServiceConfig config,
    CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                if (EhArquivoEmUso(arquivoPath))
                    return FileProcessingResult.Ignored();

                var ext = Path.GetExtension(arquivoPath);
                if (string.IsNullOrEmpty(ext))
                    return FileProcessingResult.Ignored("SemExtensao");

                var categoria = ObterCategoria(ext);
                var destinoBase = ObterPastaDestino(categoria, config);

                if (!CriarDiretorioSeguro(destinoBase))
                {
                    _loggerService.LogError($"Falha ao criar diretório: {destinoBase}");
                    return FileProcessingResult.Error(categoria);
                }

                var nomeArquivo = Path.GetFileName(arquivoPath);
                var destino = ObterCaminhoUnico(Path.Combine(destinoBase, nomeArquivo));

                await MoveFileWithRetriesAsync(arquivoPath, destino, cancellationToken);

                _loggerService.LogInformation($"✓ {TruncateFileName(nomeArquivo, 50)} → {categoria}");

                return FileProcessingResult.Success(categoria);
            }
            catch (Exception ex)
            {
                var nomeArquivo = Path.GetFileName(arquivoPath);
                _loggerService.LogError($"❌ Falha ao mover: {nomeArquivo} - {ex.Message}", ex);
                return FileProcessingResult.Error();
            }
        }

        private static async Task MoveFileWithRetriesAsync(
            string origem,
            string destino,
            CancellationToken cancellationToken,
            int maxRetries = 3,
            int delayMs = 200)
        {
            for (int i = 1; i <= maxRetries; i++)
            {
                try
                {
                    File.Move(origem, destino, overwrite: false);
                    return;
                }
                catch (IOException) when (i < maxRetries)
                {
                    await Task.Delay(delayMs * i, cancellationToken);
                }
            }

            File.Move(origem, destino, overwrite: false);
        }

        private async Task LimparPastasVaziasAsync(string pastaBase, CancellationToken cancellationToken)
        {
            try
            {
                // Usa EnumerateDirectories para economia de memória
                var diretorios = Directory.EnumerateDirectories(pastaBase, "*", SearchOption.AllDirectories)
                    .Reverse()
                    .Where(d => !d.Equals(pastaBase, StringComparison.OrdinalIgnoreCase));

                foreach (var dir in diretorios)
                {
                    if (cancellationToken.IsCancellationRequested) break;

                    try
                    {
                        if (!Directory.EnumerateFileSystemEntries(dir).Any())
                            Directory.Delete(dir, recursive: false);
                    }
                    catch { /* Ignora erros de limpeza */ }
                }

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _loggerService.LogError("Erro durante limpeza de pastas vazias", ex);
            }
        }

        #endregion

        #region 🛠️ Utilitários

        private static bool EhArquivoSistemaOuTemporario(string arquivo)
        {
            try
            {
                var nome = Path.GetFileName(arquivo);
                if (string.IsNullOrEmpty(nome)) return true;

                var nomeLower = nome.ToLowerInvariant();

                if (_arquivosIgnorados.Contains(nomeLower)) return true;

                return nomeLower[0] is '~' or '.' ||
                       nomeLower.EndsWith(".tmp") ||
                       nomeLower.Contains(".temp") ||
                       nomeLower.Contains("~$");
            }
            catch
            {
                return true;
            }
        }

        private static bool EhArquivoEmUso(string arquivo)
        {
            try
            {
                using var stream = new FileStream(arquivo, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                return false;
            }
            catch
            {
                return true;
            }
        }

        private static string ObterCategoria(string extensao)
        {
            foreach (var (categoria, extensoes) in _categorias)
            {
                if (extensoes.Contains(extensao))
                    return categoria;
            }
            return "Outros";
        }

        private static string ObterPastaDestino(string categoria, ServiceConfig config)
        {
            if (config.CaminhosPersonalizados?.TryGetValue(categoria, out var custom) == true
                && !string.IsNullOrWhiteSpace(custom))
            {
                return custom;
            }

            return Path.Combine(
                config.PastaAlvo ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                categoria);
        }

        private static bool CriarDiretorioSeguro(string caminho)
        {
            try
            {
                if (!Directory.Exists(caminho))
                    Directory.CreateDirectory(caminho);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string ObterCaminhoUnico(string caminho)
        {
            if (!File.Exists(caminho))
                return caminho;

            var dir = Path.GetDirectoryName(caminho) ?? ".";
            var nome = Path.GetFileNameWithoutExtension(caminho);
            var ext = Path.GetExtension(caminho);

            // Busca rápida por arquivo único
            for (int i = 1; i < 1000; i++)
            {
                var candidato = Path.Combine(dir, $"{nome} ({i}){ext}");
                if (!File.Exists(candidato))
                    return candidato;
            }

            // Fallback com timestamp
            return Path.Combine(dir, $"{nome}_{DateTime.Now:yyyyMMddHHmmss}{ext}");
        }

        private static string TruncateFileName(string nome, int maxLength)
        {
            if (string.IsNullOrEmpty(nome) || nome.Length <= maxLength)
                return nome;

            var ext = Path.GetExtension(nome);
            var nomeBase = Path.GetFileNameWithoutExtension(nome);
            var espacoDisponivel = maxLength - ext.Length - 3;

            if (espacoDisponivel <= 0)
                return nome[..maxLength];

            return $"{nomeBase[..espacoDisponivel]}...{ext}";
        }

        #endregion

        #region 🛑 Shutdown / Dispose

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _loggerService.LogInformation("Encerrando serviço...");

            _configWatcher?.Dispose();
            _configDebounceTimer?.Dispose();
            _watcherPastaAlvo?.Dispose();
            _signalWatcher?.Dispose();

            await base.StopAsync(cancellationToken);

            _loggerService.LogInformation("Serviço encerrado com sucesso");
        }

        public override void Dispose()
        {
            try
            {
                _configWatcher?.Dispose();
                _configDebounceTimer?.Dispose();
                _watcherPastaAlvo?.Dispose();
                _signalWatcher?.Dispose();
                _runLock?.Dispose();
                _configReloadLock?.Dispose();
            }
            finally
            {
                base.Dispose();
            }
        }

        #endregion
    }


    /// <summary>
    /// Representa o resultado do processamento de um arquivo
    /// </summary>
    public readonly struct FileProcessingResult
    {
        public bool Sucesso { get; }
        public bool Ignorado { get; }
        public bool Erro { get; }
        public string? Categoria { get; }

        private FileProcessingResult(bool sucesso, bool ignorado, bool erro, string? categoria)
        {
            Sucesso = sucesso;
            Ignorado = ignorado;
            Erro = erro;
            Categoria = categoria;
        }

        public static FileProcessingResult Success(string? categoria) => new(true, false, false, categoria);
        public static FileProcessingResult Ignored(string? categoria = null) => new(false, true, false, categoria);
        public static FileProcessingResult Error(string? categoria = null) => new(false, false, true, categoria);
    }

}
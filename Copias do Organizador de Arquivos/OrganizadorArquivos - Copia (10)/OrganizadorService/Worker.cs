// Worker.cs
using Microsoft.Extensions.Options;
using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace OrganizadorService
{
    public sealed class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly IOptionsMonitor<OrganizadorShared.Models.ServiceConfig> _configMonitor;
        private readonly string _configPath;
        private readonly string _logPath;
        private readonly SemaphoreSlim _runLock = new(1, 1);

        private int _arquivosProcessados;
        private FileSystemWatcher _configWatcher = null!;
        private Timer? _configDebounceTimer;
        private FileSystemWatcher? _watcherPastaAlvo;
        private SemaphoreSlim _throttler = null!;
        private OrganizadorShared.Models.ServiceConfig _currentConfig;
        private DateTime _ultimaExecucao = DateTime.MinValue;
        private TimeSpan? _proximoDelayOverride;

        private static readonly ImmutableDictionary<string, ImmutableHashSet<string>> _categorias =
            new Dictionary<string, ImmutableHashSet<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["Images"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "jpg", "jpeg", "png", "gif", "bmp", "svg", "webp", "ico", "tiff", "tif",
                    "raw", "heic", "heif", "avif", "jfif", "psd", "ai", "eps", "indd", "cr2",
                    "nef", "arw", "dng"
                }.ToImmutableHashSet(),
                
                ["Documents"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "doc", "docx", "pdf", "txt", "odt", "rtf", "tex", "wpd", "pages", "md",
                    "markdown", "docm", "dot", "dotx", "wps", "oxps", "xps"
                }.ToImmutableHashSet(),

                ["Spreadsheets"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "xls", "xlsx", "csv", "ods", "xlsm", "xlsb", "numbers", "tsv", "xlt", "xltx",
                    "xlw", "dif"
                }.ToImmutableHashSet(),

                ["Presentations"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "ppt", "pptx", "odp", "key", "pps", "ppsx", "pot", "potx"
                }.ToImmutableHashSet(),

                ["Videos"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "mp4", "avi", "mkv", "mov", "wmv", "flv", "webm", "m4v", "mpg", "mpeg",
                    "3gp", "ogv", "mts", "m2ts", "vob", "mxf", "ts", "m2v", "divx", "xvid",
                    "rm", "rmvb", "asf", "ogm"
                }.ToImmutableHashSet(),

                ["Audio"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "mp3", "wav", "flac", "aac", "ogg", "wma", "m4a", "opus", "ape", "alac",
                    "aiff", "aif", "amr", "mid", "midi", "ac3", "dts", "mka", "ra", "voc"
                }.ToImmutableHashSet(),

                ["Compressed"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "zip", "rar", "7z", "tar", "gz", "bz2", "xz", "iso", "dmg", "cab", "zipx",
                    "lzh", "lha", "arj", "deb", "rpm", "pkg", "msi", "cpio", "z", "lz", "lzma"
                }.ToImmutableHashSet(),

                ["Executables"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "exe", "msi", "bat", "sh", "cmd", "app", "deb", "rpm", "appimage", "apk",
                    "com", "scr", "pif", "gadget", "jar", "wsf", "msc", "msp", "mst"
                }.ToImmutableHashSet(),

                ["Codes"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "cs", "java", "py", "js", "ts", "html", "css", "cpp", "c", "h", "php",
                    "rb", "go", "rs", "json", "xml", "yaml", "yml", "jsx", "tsx", "vue",
                    "swift", "kt", "scala", "r", "pl", "pm", "lua", "asm", "s", "pas",
                    "f", "for", "f90", "vb", "vbs", "asp", "aspx", "jsp", "erb", "twig", "mustache"
                }.ToImmutableHashSet(),

                ["3D Models"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "stl", "obj", "fbx", "blend", "3ds", "max", "ma", "mb", "dae", "gltf", "glb",
                    "ply", "off", "x3d", "u3d", "iv", "vrml", "wrl", "lwo", "lws", "c4d", "ztl"
                }.ToImmutableHashSet(),

                ["Ebooks"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "epub", "mobi", "azw", "azw3", "fb2", "ibooks", "cbr", "cbz", "djvu",
                    "djv", "pdb", "tr2", "tr3", "lit", "chm", "pkg", "tpz", "pml", "xeb", "ceb"
                }.ToImmutableHashSet(),

                ["Font"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "ttf", "otf", "woff", "woff2", "eot", "fon", "fnt", "pfb", "pfm", "afm",
                    "dfont", "pfa", "bdf", "ttc", "otc"
                }.ToImmutableHashSet(),

                ["Torrents"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "torrent"
                }.ToImmutableHashSet(),

                ["Subtitles"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "srt", "sub", "vtt", "ass", "ssa", "idx", "smi", "sami", "mpl", "usf", "jss",
                    "psb", "rt", "lrc", "sup", "mks"
                }.ToImmutableHashSet(),

                ["Virtual Machine"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "vhd", "vhdx", "vmdk", "ova", "ovf", "vmx", "pvs", "qcow2", "vdi", "vbox",
                    "hdd", "avhd", "avhdx", "vmc", "vmcx", "vmsd", "vmsn", "vmss", "nvram"
                }.ToImmutableHashSet(),

                ["Database"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "db", "sqlite", "sqlite3", "mdb", "accdb", "dbf", "mdf", "ldf", "frm", "myd",
                    "myi", "ibd", "sql", "backup", "bak", "dump", "export"
                }.ToImmutableHashSet()
            }.ToImmutableDictionary(StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<string> _arquivosIgnorados = new(StringComparer.OrdinalIgnoreCase)
        {
            "thumbs.db", "desktop.ini", ".ds_store", "config.json", "config.json.bak"
        };

        public Worker(ILogger<Worker> logger, IOptionsMonitor<OrganizadorShared.Models.ServiceConfig> configMonitor)
        {
            _logger = logger;
            _configMonitor = configMonitor;
            _currentConfig = configMonitor.CurrentValue;

            _throttler = new SemaphoreSlim(
                _currentConfig.MaxDegreeOfParallelism <= 0 ? 4 : _currentConfig.MaxDegreeOfParallelism);

            _configMonitor.OnChange(OnConfigurationChanged);

            var cfg = configMonitor.CurrentValue;
            _configPath = string.IsNullOrWhiteSpace(cfg.ConfigFilePath)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "OrganizadorArquivos", "config.json")
                : cfg.ConfigFilePath;

            _logPath = string.IsNullOrWhiteSpace(cfg.LogDirectory)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "OrganizadorArquivos", "logs")
                : cfg.LogDirectory;

            GarantirDiretoriosBase();
            InicializarConfigWatcher();
            InicializarWatcherPastaAlvo(_currentConfig.PastaAlvo);
        }

        public async Task RecarregarConfiguracaoImediatamenteAsync()
        {
            try
            {
                _logger.LogInformation("Immediate reload requested");
                await TryReloadConfigWithRetriesAsync();
                await TryRunOrganizeAsync(CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in immediate reload");
            }
        }

        public (string status, int arquivosProcessados, DateTime ultimaExecucao) ObterStatus()
        {
            return (
                _currentConfig?.NomeDoServico ?? "Unknown",
                _arquivosProcessados,
                _ultimaExecucao
            );
        }

        #region Configuration Management

        private void OnConfigurationChanged(OrganizadorShared.Models.ServiceConfig novoConfig)
        {
            try
            {
                var antigo = _currentConfig;
                _currentConfig = novoConfig;

                if (!string.Equals(novoConfig.PastaAlvo, antigo.PastaAlvo, StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogInformation("TargetFolder changed: {Old} → {New}", antigo.PastaAlvo, novoConfig.PastaAlvo);
                    Task.Run(() => TryRunOrganizeAsync(CancellationToken.None));
                    InicializarWatcherPastaAlvo(novoConfig.PastaAlvo);
                }

                if (novoConfig.MaxDegreeOfParallelism != antigo.MaxDegreeOfParallelism)
                {
                    _logger.LogInformation("MaxDegreeOfParallelism changed: {Old} → {New}",
                        antigo.MaxDegreeOfParallelism, novoConfig.MaxDegreeOfParallelism);

                    var oldThrottler = _throttler;
                    _throttler = new SemaphoreSlim(
                        novoConfig.MaxDegreeOfParallelism <= 0 ? 4 : novoConfig.MaxDegreeOfParallelism);
                    oldThrottler?.Dispose();
                }

                if (novoConfig.IntervaloMinutos != antigo.IntervaloMinutos)
                {
                    _logger.LogInformation("IntervalMinutes changed: {Old} → {New}",
                        antigo.IntervaloMinutos, novoConfig.IntervaloMinutos);
                    _proximoDelayOverride = TimeSpan.FromMinutes(
                        Math.Clamp(novoConfig.IntervaloMinutos, 1, 1440));
                    Task.Run(() => TryRunOrganizeAsync(CancellationToken.None));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reacting to configuration changes");
            }
        }

        private void InicializarWatcherPastaAlvo(string? pasta)
        {
            try
            {
                _watcherPastaAlvo?.Dispose();
                _watcherPastaAlvo = null;

                Thread.Sleep(200);

                if (string.IsNullOrWhiteSpace(pasta) || !Directory.Exists(pasta))
                {
                    _logger.LogWarning("Invalid or nonexistent target folder: {pasta}", pasta);
                    return;
                }

                _watcherPastaAlvo = new FileSystemWatcher(pasta)
                {
                    EnableRaisingEvents = true,
                    IncludeSubdirectories = false
                };

                _watcherPastaAlvo.Created += (_, e) =>
                {
                    _logger.LogInformation("New file detected in {pasta}: {arquivo}", pasta, e.Name);
                };

                _logger.LogInformation("Target folder watcher active: {pasta}", pasta);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to initialize target folder watcher");
            }
        }

        private void GarantirDiretoriosBase()
        {
            try
            {
                var cfgDir = Path.GetDirectoryName(_configPath) ?? Path.GetTempPath();
                Directory.CreateDirectory(cfgDir);
                Directory.CreateDirectory(_logPath);
                _logger.LogInformation("Guaranteed directories: config={CfgDir}, logs={LogDir}", cfgDir, _logPath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to guarantee base directories");
                throw;
            }
        }

        private void InicializarConfigWatcher()
        {
            try
            {
                var dir = Path.GetDirectoryName(_configPath);
                if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
                    return;

                _configWatcher = new FileSystemWatcher(dir, Path.GetFileName(_configPath))
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName,
                    EnableRaisingEvents = true
                };

                _configWatcher.Changed += ConfigWatcher_OnChanged;
                _configWatcher.Created += ConfigWatcher_OnChanged;
                _configWatcher.Renamed += ConfigWatcher_OnChanged;

                _logger.LogInformation("Configuration monitor activated: {Path}", _configPath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not initialize config FileSystemWatcher");
            }
        }

        private void ConfigWatcher_OnChanged(object sender, FileSystemEventArgs e)
        {
            try
            {
                _configDebounceTimer?.Dispose();
                _configDebounceTimer = new Timer(async _ =>
                {
                    try
                    {
                        _logger.LogInformation("Configuration file changed, reloading...");
                        await TryReloadConfigWithRetriesAsync();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to reload config");
                    }
                }, null, 1000, Timeout.Infinite);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in config watcher handler");
            }
        }

        private async Task TryReloadConfigWithRetriesAsync(int maxRetries = 5, int delayMs = 500)
        {
            for (int i = 1; i <= maxRetries; i++)
            {
                try
                {
                    var cfg = await LoadConfigFromFileAsync(_configPath);
                    if (cfg != null)
                    {
                        _logger.LogInformation("Config reloaded successfully (attempt {Attempt})", i);
                        return;
                    }
                }
                catch (IOException) when (i < maxRetries)
                {
                    _logger.LogWarning("File in use. Attempt {Attempt}/{Max}", i, maxRetries);
                    await Task.Delay(delayMs);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error reloading config (attempt {Attempt})", i);
                    break;
                }
            }
        }

        private static async Task<OrganizadorShared.Models.ServiceConfig?> LoadConfigFromFileAsync(string path)
        {
            if (!File.Exists(path))
                return null;

            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            return await JsonSerializer.DeserializeAsync<OrganizadorShared.Models.ServiceConfig>(stream, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true,
                ReadCommentHandling = JsonCommentHandling.Skip
            });
        }

        private static async Task SaveConfigToFileAsync(OrganizadorShared.Models.ServiceConfig config, string path, ILogger? logger = null)
        {
            try
            {
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrWhiteSpace(dir))
                    Directory.CreateDirectory(dir);

                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                };

                await using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
                await JsonSerializer.SerializeAsync(fs, config, options);
                await fs.FlushAsync();
                logger?.LogInformation("✓ Config saved to {Path}", path);
            }
            catch (Exception ex)
            {
                logger?.LogError(ex, "❌ Failed to save config to {Path}", path);
            }
        }

        #endregion

        #region Main Loop

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Service started");
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            await TryRunOrganizeAsync(stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                var config = _configMonitor.CurrentValue;
                var intervaloMinutos = Math.Clamp(config.IntervaloMinutos, 1, 1440);
                var proxima = _ultimaExecucao.AddMinutes(intervaloMinutos);

                TimeSpan delay = _proximoDelayOverride ?? (proxima - DateTime.Now);

                if (_proximoDelayOverride.HasValue)
                {
                    _logger.LogInformation("New interval applied dynamically: {Delay}", delay);
                    _proximoDelayOverride = null;
                }

                if (delay <= TimeSpan.Zero)
                    delay = TimeSpan.FromMinutes(1);

                _logger.LogDebug("Waiting  {Delay} until next execution", delay);

                try
                {
                    await Task.Delay(delay, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                await TryRunOrganizeAsync(stoppingToken);
            }

            _logger.LogInformation("Worker execution finished");
        }

        private async Task TryRunOrganizeAsync(CancellationToken cancellationToken)
        {
            if (!await _runLock.WaitAsync(0, cancellationToken))
            {
                _logger.LogWarning("Execution already in progress, skipping this time");
                return;
            }

            try
            {
                _ultimaExecucao = DateTime.Now;
                await OrganizarArquivosAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Organization canceled");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Critical error during organization");
            }
            finally
            {
                _runLock.Release();
            }
        }

        #endregion

        #region File Organization

        private async Task OrganizarArquivosAsync(CancellationToken cancellationToken)
        {
            var config = _configMonitor.CurrentValue;

            if (string.IsNullOrWhiteSpace(config.PastaAlvo))
            {
                _logger.LogWarning("Target folder not configured");
                return;
            }

            if (!Directory.Exists(config.PastaAlvo))
            {
                _logger.LogWarning("Target folder does not exist, trying to create: {Pasta}", config.PastaAlvo);
                try
                {
                    Directory.CreateDirectory(config.PastaAlvo);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Could not create target folder");
                    return;
                }
            }

            var inicio = DateTime.Now;
            _logger.LogInformation("Starting organization: {When}", inicio);

            List<string> lista;
            try
            {
                var arquivos = Directory.EnumerateFiles(config.PastaAlvo, "*", SearchOption.TopDirectoryOnly)
                    .Where(f => !EhArquivoSistemaOuTemporario(f));
                lista = arquivos.ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to enumerate files in {Pasta}", config.PastaAlvo);
                return;
            }

            if (lista.Count == 0)
            {
                _logger.LogInformation("No files to organize");
                _arquivosProcessados = 0;
                return;
            }

            _logger.LogInformation("{Count} files found", lista.Count);

            var stats = new ConcurrentDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            int movidos = 0, ignorados = 0, erros = 0;

            var tasks = lista.Select(async arquivo =>
            {
                await _throttler.WaitAsync(cancellationToken);
                try
                {
                    if (cancellationToken.IsCancellationRequested)
                        return;

                    var resultado = await ProcessarArquivoAsync(arquivo, config, cancellationToken);

                    if (resultado.Sucesso)
                    {
                        Interlocked.Increment(ref movidos);
                        stats.AddOrUpdate(resultado.Categoria ?? "Other", 1, (_, v) => v + 1);
                    }
                    else if (resultado.Ignorado)
                    {
                        Interlocked.Increment(ref ignorados);
                    }
                    else
                    {
                        Interlocked.Increment(ref erros);
                    }
                }
                catch (OperationCanceledException) { }
                catch (Exception ex)
                {
                    Interlocked.Increment(ref erros);
                    _logger.LogError(ex, "Error processing file: {Arquivo}", arquivo);
                }
                finally
                {
                    _throttler.Release();
                }
            });

            await Task.WhenAll(tasks);

            _arquivosProcessados = movidos + ignorados + erros;

            var duracao = DateTime.Now - inicio;
            _logger.LogInformation("Organization completed in {Seconds:F2}s — Moved: {M}, Ignored: {I}, Errors: {E}",
                duracao.TotalSeconds, movidos, ignorados, erros);

            if (stats.Any())
            {
                _logger.LogInformation("Statistics by category:");
                foreach (var kv in stats.OrderByDescending(k => k.Value))
                    _logger.LogInformation("   • {Cat}: {Count}", kv.Key, kv.Value);
            }
        }

        private async Task<FileProcessingResult> ProcessarArquivoAsync(
            string arquivoPath,
            OrganizadorShared.Models.ServiceConfig config,
            CancellationToken cancellationToken)
        {
            if (EhArquivoEmUso(arquivoPath))
            {
                _logger.LogDebug("File in use: {Arquivo}", Path.GetFileName(arquivoPath));
                return FileProcessingResult.Ignored();
            }

            var ext = Path.GetExtension(arquivoPath).TrimStart('.').ToLowerInvariant();
            if (string.IsNullOrEmpty(ext))
                ext = "Other";

            var categoria = ObterCategoria(ext);
            var destinoBase = ObterPastaDestino(categoria, config);

            if (!CriarDiretorioSeguro(destinoBase))
                return FileProcessingResult.Error(categoria);

            var nomeArquivo = Path.GetFileName(arquivoPath);
            var destino = ObterCaminhoUnico(Path.Combine(destinoBase, nomeArquivo));

            try
            {
                await MoveFileWithRetriesAsync(arquivoPath, destino, cancellationToken);
                _logger.LogInformation("{Name} → {Category}", Truncate(nomeArquivo, 60), categoria);
                return FileProcessingResult.Success(categoria);
            }
            catch (IOException ex) when (ex.HResult == -2147024864)
            {
                _logger.LogWarning("File already exists at destination: {Name}", nomeArquivo);
                return FileProcessingResult.Ignored(categoria);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to move: {Name}", nomeArquivo);
                return FileProcessingResult.Error(categoria);
            }
        }

        private static async Task MoveFileWithRetriesAsync(
            string origem,
            string destino,
            CancellationToken cancellationToken,
            int maxRetries = 5,
            int delayMs = 300)
        {
            for (int i = 1; i <= maxRetries; i++)
            {
                try
                {
                    File.Move(origem, destino);
                    return;
                }
                catch (IOException) when (i < maxRetries)
                {
                    await Task.Delay(delayMs, cancellationToken);
                }
            }
        }

        #endregion

        #region Utilities

        private static bool EhArquivoSistemaOuTemporario(string arquivo)
        {
            try
            {
                var fi = new FileInfo(arquivo);
                var nome = fi.Name.ToLowerInvariant();

                if ((fi.Attributes & (FileAttributes.System | FileAttributes.Hidden)) != 0)
                    return true;

                if (_arquivosIgnorados.Any(i => nome.Equals(i) || nome.StartsWith(i)))
                    return true;

                return nome.StartsWith("~") || nome.EndsWith(".tmp");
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
                using var stream = new FileStream(arquivo, FileMode.Open, FileAccess.Read, FileShare.Read);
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

        private static string ObterCategoria(string extensao)
        {
            foreach (var kv in _categorias)
            {
                if (kv.Value.Contains(extensao))
                    return kv.Key;
            }
            return "Outros";
        }

        private static string ObterPastaDestino(string categoria, OrganizadorShared.Models.ServiceConfig config)
        {
            if (config.CaminhosPersonalizados?.TryGetValue(categoria, out var custom) == true &&
                !string.IsNullOrWhiteSpace(custom))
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

            for (int i = 1; i < 10_000; i++)
            {
                var candidato = Path.Combine(dir, $"{nome} ({i}){ext}");
                if (!File.Exists(candidato))
                    return candidato;
            }

            return Path.Combine(dir, $"{nome}_{DateTime.Now:yyyyMMdd_HHmmssfff}{ext}");
        }

        private static string Truncate(string value, int max) =>
            string.IsNullOrEmpty(value) || value.Length <= max
                ? value
                : value[..max] + "...";

        #endregion

        #region Cleanup

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Shutting down service...");

            if (_configWatcher != null)
                _configWatcher.EnableRaisingEvents = false;

            await base.StopAsync(cancellationToken);
        }

        public override void Dispose()
        {
            _configWatcher?.Dispose();
            _configDebounceTimer?.Dispose();
            _watcherPastaAlvo?.Dispose();
            _throttler?.Dispose();
            _runLock.Dispose();
            base.Dispose();
        }

        #endregion
    }

    public sealed record FileProcessingResult(bool Sucesso, bool Ignorado, string? Categoria)
    {
        public static FileProcessingResult Success(string? cat) => new(true, false, cat);
        public static FileProcessingResult Ignored(string? cat = null) => new(false, true, cat);
        public static FileProcessingResult Error(string? cat = null) => new(false, false, cat);
    }
}
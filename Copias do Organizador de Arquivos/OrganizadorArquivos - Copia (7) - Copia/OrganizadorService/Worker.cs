// Worker.cs
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrganizadorShared.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;


namespace OrganizadorService
{
    public sealed class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly IOptionsMonitor<OrganizadorShared.Models.ServiceConfig> _configMonitor;
        private readonly string _configPath;
        private readonly string _logPath;
        private readonly SemaphoreSlim _runLock = new(1, 1);

        private int _arquivosProcessados = 0;

        private FileSystemWatcher _configWatcher = null!;
        private Timer? _configDebounceTimer;
        private FileSystemWatcher? _watcherPastaAlvo;
        private SemaphoreSlim _throttler;

        private OrganizadorShared.Models.ServiceConfig _currentConfig;
        private DateTime _ultimaExecucao = DateTime.MinValue;

        private TimeSpan? _proximoDelayOverride;

        // Categorias imutáveis para segurança de thread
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

                ["3D Models"] = new[] {
                    ".stl", ".obj", ".fbx", ".blend", ".3ds", ".max", ".ma", ".mb", ".dae", ".gltf", ".glb",
                    ".ply", ".off", ".x3d", ".u3d", ".iv", ".vrml", ".wrl", ".lwo", ".lws", ".c4d", ".ztl"
                }.ToFrozenSet(StringComparer.OrdinalIgnoreCase),

                ["Ebooks"] = new[] {
                    ".epub", ".mobi", ".azw", ".azw3", ".fb2", ".ibooks", ".cbr", ".cbz", ".pdf", ".djvu",
                    ".djv", ".pdb", ".tr2", ".tr3", ".lit", ".chm", ".pkg", ".tpz", ".pml", ".xeb", ".ceb"
                }.ToFrozenSet(StringComparer.OrdinalIgnoreCase),

                ["Font"] = new[] {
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

        // Método para forçar recarregamento imediato
        public async Task RecarregarConfiguracaoImediatamenteAsync()
        {
            try
            {
                _logger.LogInformation("♻ Recarregamento imediato solicitado");
                await TryReloadConfigWithRetriesAsync();
                await TryRunOrganizeAsync(CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erro no recarregamento imediato");
            }
        }

        // Método para obter status detalhado
        public (string status, int arquivosProcessados, DateTime ultimaExecucao) ObterStatus()
        {
            return (
                _currentConfig?.NomeDoServico ?? "Desconhecido",
                _arquivosProcessados, // você precisaria rastrear isso
                _ultimaExecucao
            );
        }

        public Worker(ILogger<Worker> logger, IOptionsMonitor<OrganizadorShared.Models.ServiceConfig> configMonitor)
        {
            _logger = logger;
            _configMonitor = configMonitor;
            _currentConfig = _configMonitor.CurrentValue;

            _configMonitor.OnChange(novoConfig =>
            {
                try
                {
                    var antigo = _currentConfig; // <- pega o valor anterior
                    _currentConfig = novoConfig; // <- atualiza com o novo

                    if (!string.Equals(novoConfig.PastaAlvo, antigo.PastaAlvo, StringComparison.OrdinalIgnoreCase))
                    {
                        _logger.LogInformation("📂 PastaAlvo alterada: {Old} → {New}", antigo.PastaAlvo, novoConfig.PastaAlvo);
                        Task.Run(() => TryRunOrganizeAsync(CancellationToken.None));
                        InicializarWatcherPastaAlvo(novoConfig.PastaAlvo);
                    }

                    if (novoConfig.MaxDegreeOfParallelism != antigo.MaxDegreeOfParallelism)
                    {
                        _logger.LogInformation("⚙️ MaxDegreeOfParallelism alterado: {Old} → {New}",
                            antigo.MaxDegreeOfParallelism, novoConfig.MaxDegreeOfParallelism);
                        _throttler = new SemaphoreSlim(
        _currentConfig.MaxDegreeOfParallelism <= 0 ? 4 : _currentConfig.MaxDegreeOfParallelism);
                    }

                    if (novoConfig.IntervaloMinutos != antigo.IntervaloMinutos)
                    {
                        _logger.LogInformation("⏱ IntervaloMinutos alterado: {Old} → {New}",
                            antigo.IntervaloMinutos, novoConfig.IntervaloMinutos);
                        _proximoDelayOverride = TimeSpan.FromMinutes(
                            Math.Clamp(novoConfig.IntervaloMinutos, 1, 1440));

                        Task.Run(() => TryRunOrganizeAsync(CancellationToken.None));
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Erro ao reagir a mudanças de configuração");
                }
            });

            var throttler = _throttler;

            var cfg = _configMonitor.CurrentValue;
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

        #region 🔄 Reação Automática a Mudanças de Configuração



        private void InicializarWatcherPastaAlvo(string? pasta)
        {
            try
            {
                _watcherPastaAlvo?.Dispose();
                Thread.Sleep(200);
                if (string.IsNullOrWhiteSpace(pasta) || !Directory.Exists(pasta))
                {
                    _logger.LogWarning("⚠️ Pasta alvo inválida ou inexistente: {pasta}", pasta);
                    return;
                }

                _watcherPastaAlvo = new FileSystemWatcher(pasta)
                {
                    EnableRaisingEvents = true,
                    IncludeSubdirectories = false
                };

                _watcherPastaAlvo.Created += (_, e) =>
                {
                    _logger.LogInformation("📄 Novo arquivo detectado em {pasta}: {arquivo}", pasta, e.Name);
                };

                _logger.LogInformation("👀 Watcher da pasta alvo ativo: {pasta}", pasta);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Falha ao inicializar watcher da pasta alvo");
            }
        }

        #endregion

        #region 🔧 Inicialização / Watcher de Config (já existente)

        private void GarantirDiretoriosBase()
        {
            try
            {
                var cfgDir = Path.GetDirectoryName(_configPath) ?? Path.GetTempPath();
                Directory.CreateDirectory(cfgDir);
                Directory.CreateDirectory(_logPath);
                _logger.LogInformation("📁 Diretórios garantidos: config={CfgDir}, logs={LogDir}", cfgDir, _logPath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Falha ao garantir diretórios base");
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
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName
                };

                _configWatcher.Changed += ConfigWatcher_OnChanged;
                _configWatcher.Created += ConfigWatcher_OnChanged;
                _configWatcher.Renamed += ConfigWatcher_OnChanged;
                _configWatcher.EnableRaisingEvents = true;

                _logger.LogInformation("👁 Monitor de configuração ativado: {Path}", _configPath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Não foi possível inicializar FileSystemWatcher de config");
            }
        }

        private void ConfigWatcher_OnChanged(object sender, FileSystemEventArgs e)
        {
            try
            {
                _configDebounceTimer?.Dispose();
                _configDebounceTimer = new Timer(_ =>
                {
                    try
                    {
                        _logger.LogInformation("🔔 Arquivo de configuração alterado, recarregando...");
                        TryReloadConfigWithRetriesAsync().GetAwaiter().GetResult();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "❌ Falha ao recarregar config");
                    }
                }, null, 1000, Timeout.Infinite);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erro no handler do watcher de config");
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
                        _logger.LogInformation("✓ Config recarregada com sucesso (tentativa {Attempt})", i);
                        return;
                    }
                }
                catch (IOException) when (i < maxRetries)
                {
                    _logger.LogWarning("⏳ Arquivo em uso. Tentativa {Attempt}/{Max}", i, maxRetries);
                    await Task.Delay(delayMs);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Erro ao recarregar config (tentativa {Attempt})", i);
                    break;
                }
            }
        }

        private static async Task<OrganizadorShared.Models.ServiceConfig?> LoadConfigFromFileAsync(string path)
        {
            if (!File.Exists(path)) return null;
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            return await JsonSerializer.DeserializeAsync<OrganizadorShared.Models.ServiceConfig>(stream, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true,
                ReadCommentHandling = JsonCommentHandling.Skip
            });
        }

        // Se quiser gravar um config default
        private static async Task SaveConfigToFileAsync(OrganizadorShared.Models.ServiceConfig config, string path, ILogger? logger = null)
        {
            try
            {
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);

                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                };

                await using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
                await JsonSerializer.SerializeAsync(fs, config, options);
                await fs.FlushAsync();
                logger?.LogInformation("✓ Config salva em {Path}", path);
            }
            catch (Exception ex)
            {
                logger?.LogError(ex, "❌ Falha ao salvar config em {Path}", path);
            }
        }

        #endregion

        #region Main Loop

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("🚀 Serviço iniciado");
            // pequena espera para estabilizar
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);

            // primeira execução imediata
            await TryRunOrganizeAsync(stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                var config = _configMonitor.CurrentValue;
                var intervaloMinutos = Math.Clamp(config.IntervaloMinutos, 1, 1440);
                var proxima = _ultimaExecucao.AddMinutes(intervaloMinutos);

                TimeSpan delay;

                if (_proximoDelayOverride.HasValue)
                {
                    delay = _proximoDelayOverride.Value;
                    _logger.LogInformation("⏱ Novo intervalo aplicado dinamicamente: {Delay}", delay);
                    _proximoDelayOverride = null; // usa uma vez
                }
                else
                {
                    delay = proxima - DateTime.Now;
                    if (delay <= TimeSpan.Zero) delay = TimeSpan.FromMinutes(1);
                }

                _logger.LogDebug("⏰ Aguardando {Delay} até próxima execução", delay);
                try
                {
                    await Task.Delay(delay, stoppingToken);
                }
                catch (OperationCanceledException) { break; }

                await TryRunOrganizeAsync(stoppingToken);
            }

            _logger.LogInformation("🛑 Execução do worker encerrada");
        }

        private async Task TryRunOrganizeAsync(CancellationToken cancellationToken)
        {
            if (!await _runLock.WaitAsync(0, cancellationToken))
            {
                _logger.LogWarning("⚠ Execução já em andamento, pulando esta vez");
                return;
            }

            try
            {
                _ultimaExecucao = DateTime.Now;
                await OrganizarArquivosAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("⏹ Organização cancelada");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erro crítico durante organização");
            }
            finally
            {
                _runLock.Release();
            }
        }


        #endregion

        #region Organização

        private async Task OrganizarArquivosAsync(CancellationToken cancellationToken)
        {
            var config = _configMonitor.CurrentValue;

            if (string.IsNullOrWhiteSpace(config.PastaAlvo))
            {
                _logger.LogWarning("⚠ Pasta alvo não configurada");
                return;
            }

            if (!Directory.Exists(config.PastaAlvo))
            {
                _logger.LogWarning("⚠ Pasta alvo não existe, tentando criar: {Pasta}", config.PastaAlvo);
                try
                {
                    Directory.CreateDirectory(config.PastaAlvo);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Não foi possível criar a pasta alvo");
                    return;
                }
            }

            var inicio = DateTime.Now;
            _logger.LogInformation("🔄 Iniciando organização: {When}", inicio);

            // Enumerate files with minimal overhead and skip directories
            IEnumerable<string> arquivos;
            try
            {
                arquivos = Directory.EnumerateFiles(config.PastaAlvo, "*", SearchOption.TopDirectoryOnly)
                    .Where(f => !EhArquivoSistemaOuTemporario(f));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Falha ao enumerar arquivos em {Pasta}", config.PastaAlvo);
                return;
            }

            var lista = arquivos.ToList();
            if (lista.Count == 0)
            {
                _logger.LogInformation("ℹ Nenhum arquivo para organizar");
                _arquivosProcessados = 0;
                return;
            }

            _logger.LogInformation("📁 {Count} arquivos encontrados", lista.Count);

            var stats = new ConcurrentDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            int movidos = 0, ignorados = 0, erros = 0;

            // Process in parallel with limited degree of parallelism to avoid IO thrash
            var throttler = new SemaphoreSlim(config.MaxDegreeOfParallelism <= 0 ? 4 : config.MaxDegreeOfParallelism);
            var tasks = lista.Select(async arquivo =>
            {
                await throttler.WaitAsync(cancellationToken);
                try
                {
                    if (cancellationToken.IsCancellationRequested) return;

                    var resultado = await ProcessarArquivoAsync(arquivo, config, cancellationToken);
                    if (resultado.Sucesso)
                    {
                        Interlocked.Increment(ref movidos);
                        stats.AddOrUpdate(resultado.Categoria ?? "Outros", 1, (_, v) => v + 1);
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
                    _logger.LogError(ex, "❌ Erro ao processar arquivo (paralelo): {Arquivo}", arquivo);
                }
                finally
                {
                    throttler.Release();
                }
            }).ToList();

            await Task.WhenAll(tasks);

            _arquivosProcessados = movidos + ignorados + erros;

            var duracao = DateTime.Now - inicio;
            _logger.LogInformation("✅ Organização concluída em {Seconds:F2}s — Movidos: {M}, Ignorados: {I}, Erros: {E}",
                duracao.TotalSeconds, movidos, ignorados, erros);

            if (stats.Count > 0)
            {
                _logger.LogInformation("📊 Estatísticas por categoria:");
                foreach (var kv in stats.OrderByDescending(k => k.Value))
                    _logger.LogInformation("   • {Cat}: {Count}", kv.Key, kv.Value);
            }
        }

        private async Task<FileProcessingResult> ProcessarArquivoAsync(string arquivoPath, OrganizadorShared.Models.ServiceConfig config, CancellationToken cancellationToken)
        {
            // Quick checks
            if (EhArquivoEmUso(arquivoPath))
            {
                _logger.LogDebug("⏸ Arquivo em uso: {Arquivo}", Path.GetFileName(arquivoPath));
                return FileProcessingResult.Ignored();
            }

            var ext = Path.GetExtension(arquivoPath).TrimStart('.').ToLowerInvariant();
            if (string.IsNullOrEmpty(ext)) ext = "outros";

            var categoria = ObterCategoria(ext);
            var destinoBase = ObterPastaDestino(categoria, config);
            if (!CriarDiretorioSeguro(destinoBase)) return FileProcessingResult.Error(categoria);

            var nomeArquivo = Path.GetFileName(arquivoPath);
            var destino = Path.Combine(destinoBase, nomeArquivo);
            destino = ObterCaminhoUnico(destino);

            try
            {
                // Use File.Move with retries for transient IO problems
                await MoveFileWithRetriesAsync(arquivoPath, destino, cancellationToken);

                _logger.LogInformation("✓ {Name} → {Category}", Truncate(nomeArquivo, 60), categoria);
                return FileProcessingResult.Success(categoria);
            }
            catch (IOException ex) when (ex is { HResult: int h } && h == -2147024864) // file exists sometimes
            {
                _logger.LogWarning("⚠ Arquivo já existe no destino: {Name}", nomeArquivo);
                return FileProcessingResult.Ignored(categoria);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Falha ao mover: {Name}", nomeArquivo);
                return FileProcessingResult.Error(categoria);
            }
        }

        // Small helper to retry moves (handles transient locks)
        private static async Task MoveFileWithRetriesAsync(string origem, string destino, CancellationToken cancellationToken, int maxRetries = 5, int delayMs = 300)
        {
            for (int i = 1; ; i++)
            {
                try
                {
                    // Use File.Move atomic operation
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

        #region Utilitários

        private static bool EhArquivoSistemaOuTemporario(string arquivo)
        {
            try
            {
                var fi = new FileInfo(arquivo);
                var nome = fi.Name.ToLowerInvariant();

                if (fi.Attributes.HasFlag(FileAttributes.System) || fi.Attributes.HasFlag(FileAttributes.Hidden))
                    return true;

                var ignorados = new[]
                {
                    "thumbs.db", "desktop.ini", ".ds_store", "config.json", "config.json.bak"
                };

                if (ignorados.Any(i => nome.Equals(i) || nome.StartsWith(i)))
                    return true;

                // temp file patterns like ~, .~lock, etc
                if (nome.StartsWith("~") || nome.EndsWith(".tmp")) return true;
                return false;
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
                // if open succeeds, not in exclusive use. close stream immediately.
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
                if (kv.Value.Contains(extensao)) return kv.Key;
            }
            return "Outros";
        }

        private static string ObterPastaDestino(string categoria, OrganizadorShared.Models.ServiceConfig config) // CORRIGIDO
        {
            if (config.CaminhosPersonalizados != null &&
                config.CaminhosPersonalizados.TryGetValue(categoria, out var custom) &&
                !string.IsNullOrWhiteSpace(custom))
                return custom;

            return Path.Combine(config.PastaAlvo ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), categoria);
        }

        private static bool CriarDiretorioSeguro(string caminho)
        {
            try
            {
                if (!Directory.Exists(caminho)) Directory.CreateDirectory(caminho);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string ObterCaminhoUnico(string caminho)
        {
            if (!File.Exists(caminho)) return caminho;

            var dir = Path.GetDirectoryName(caminho) ?? ".";
            var nome = Path.GetFileNameWithoutExtension(caminho);
            var ext = Path.GetExtension(caminho);

            for (int i = 1; i < 10_000; i++)
            {
                var candidato = Path.Combine(dir, $"{nome} ({i}){ext}");
                if (!File.Exists(candidato)) return candidato;
            }

            // Fallback timestamp
            return Path.Combine(dir, $"{nome}_{DateTime.Now:yyyyMMdd_HHmmssfff}{ext}");
        }

        private static string Truncate(string value, int max)
            => string.IsNullOrEmpty(value) ? value : (value.Length <= max ? value : value[..max] + "...");

        #endregion

        #region Shutdown / Dispose

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("🛑 Encerrando serviço...");
            if (_configWatcher != null)
                _configWatcher.EnableRaisingEvents = false;
            _configWatcher?.Dispose();
            _configDebounceTimer?.Dispose();

            await base.StopAsync(cancellationToken);
        }

        public override void Dispose()
        {
            _configWatcher?.Dispose();
            _configDebounceTimer?.Dispose();
            _runLock.Dispose();
            base.Dispose();
        }

        #endregion
    }

    // Resultado simplificado do processamento
    public sealed record FileProcessingResult(bool Sucesso, bool Ignorado, string? Categoria)
    {
        public static FileProcessingResult Success(string? cat) => new(true, false, cat);
        public static FileProcessingResult Ignored(string? cat = null) => new(false, true, cat);
        public static FileProcessingResult Error(string? cat = null) => new(false, false, cat);
    }
}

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
using OrganizadorShared.Models;
using OrganizadorShared.Services;

namespace OrganizadorService
{
    public sealed class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly IOptionsMonitor<ServiceConfig> _configMonitor;
        private readonly string _configPath;
        private readonly string _logPath;
        private readonly SemaphoreSlim _runLock = new(1, 1);

        private int _arquivosProcessados = 0;

        private FileSystemWatcher _configWatcher = null!;
        private Timer? _configDebounceTimer;
        private FileSystemWatcher? _watcherPastaAlvo;
        private SemaphoreSlim _throttler; // ✅ CORRIGIDO: Declarado mas será inicializado

        private ServiceConfig _currentConfig;
        private DateTime _ultimaExecucao = DateTime.MinValue;

        private TimeSpan? _proximoDelayOverride;

        // Categorias imutáveis
        private static readonly ImmutableDictionary<string, ImmutableHashSet<string>> _categorias =
            new Dictionary<string, ImmutableHashSet<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["Imagens"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    { "jpg","jpeg","png","gif","bmp","svg","webp","ico","tiff","tif","raw","heic","heif" }.ToImmutableHashSet(),
                ["Documentos"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    { "doc","docx","pdf","txt","odt","rtf","tex","wpd","pages" }.ToImmutableHashSet(),
                ["Planilhas"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    { "xls","xlsx","csv","ods","xlsm","xlsb","numbers" }.ToImmutableHashSet(),
                ["Apresentações"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    { "ppt","pptx","odp","key" }.ToImmutableHashSet(),
                ["Videos"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    { "mp4","avi","mkv","mov","wmv","flv","webm","m4v","mpg","mpeg","3gp","ogv" }.ToImmutableHashSet(),
                ["Audios"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    { "mp3","wav","flac","aac","ogg","wma","m4a","opus","ape","alac" }.ToImmutableHashSet(),
                ["Compactados"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    { "zip","rar","7z","tar","gz","bz2","xz","iso","dmg","cab" }.ToImmutableHashSet(),
                ["Executaveis"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    { "exe","msi","bat","sh","cmd","app","deb","rpm","appimage" }.ToImmutableHashSet(),
                ["Código"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    { "cs","java","py","js","ts","html","css","cpp","c","h","php","rb","go","rs","json","xml","yaml","yml" }.ToImmutableHashSet()
            }.ToImmutableDictionary(StringComparer.OrdinalIgnoreCase);

        public Worker(ILogger<Worker> logger, IOptionsMonitor<ServiceConfig> configMonitor)
        {
            _logger = logger;
            _configMonitor = configMonitor;
            _currentConfig = _configMonitor.CurrentValue;

            // ✅ CORRIGIDO: Inicializa o throttler
            int maxParallelism = _currentConfig.MaxDegreeOfParallelism <= 0 ? 4 : _currentConfig.MaxDegreeOfParallelism;
            _throttler = new SemaphoreSlim(maxParallelism);

            // ✅ CORRIGIDO:监听配置变化
            _configMonitor.OnChange(novoConfig =>
            {
                try
                {
                    var antigo = _currentConfig;
                    _currentConfig = novoConfig;

                    _logger.LogInformation("🔄 Configuração alterada detectada");

                    // Pasta alvo mudou
                    if (!string.Equals(novoConfig.PastaAlvo, antigo.PastaAlvo, StringComparison.OrdinalIgnoreCase))
                    {
                        _logger.LogInformation("📂 PastaAlvo: {Old} → {New}", antigo.PastaAlvo, novoConfig.PastaAlvo);
                        InicializarWatcherPastaAlvo(novoConfig.PastaAlvo);
                        Task.Run(() => TryRunOrganizeAsync(CancellationToken.None));
                    }

                    // Paralelismo mudou
                    if (novoConfig.MaxDegreeOfParallelism != antigo.MaxDegreeOfParallelism)
                    {
                        _logger.LogInformation("⚙️ MaxDegreeOfParallelism: {Old} → {New}",
                            antigo.MaxDegreeOfParallelism, novoConfig.MaxDegreeOfParallelism);

                        var oldThrottler = _throttler;
                        int newMax = novoConfig.MaxDegreeOfParallelism <= 0 ? 4 : novoConfig.MaxDegreeOfParallelism;
                        _throttler = new SemaphoreSlim(newMax);
                        oldThrottler?.Dispose();
                    }

                    // Intervalo mudou
                    if (novoConfig.IntervaloMinutos != antigo.IntervaloMinutos)
                    {
                        _logger.LogInformation("⏱ IntervaloMinutos: {Old} → {New}",
                            antigo.IntervaloMinutos, novoConfig.IntervaloMinutos);
                        _proximoDelayOverride = TimeSpan.FromMinutes(Math.Clamp(novoConfig.IntervaloMinutos, 1, 1440));
                    }

                    // Caminhos personalizados mudaram
                    if (CaminhosPersonalizadosMudaram(antigo.CaminhosPersonalizados, novoConfig.CaminhosPersonalizados))
                    {
                        _logger.LogInformation("📁 Caminhos personalizados alterados");
                        Task.Run(() => TryRunOrganizeAsync(CancellationToken.None));
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Erro ao processar mudança de configuração");
                }
            });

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

        // ✅ NOVO: Detecta mudanças em caminhos personalizados
        private bool CaminhosPersonalizadosMudaram(Dictionary<string, string>? antigo, Dictionary<string, string>? novo)
        {
            if (antigo == null && novo == null) return false;
            if (antigo == null || novo == null) return true;
            if (antigo.Count != novo.Count) return true;

            foreach (var kvp in antigo)
            {
                if (!novo.TryGetValue(kvp.Key, out var novoValor) ||
                    !string.Equals(kvp.Value, novoValor, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private void InicializarWatcherPastaAlvo(string? pasta)
        {
            try
            {
                _watcherPastaAlvo?.Dispose();
                Thread.Sleep(200);

                if (string.IsNullOrWhiteSpace(pasta) || !Directory.Exists(pasta))
                {
                    _logger.LogWarning("⚠️ Pasta alvo inválida: {pasta}", pasta);
                    return;
                }

                _watcherPastaAlvo = new FileSystemWatcher(pasta)
                {
                    EnableRaisingEvents = true,
                    IncludeSubdirectories = false,
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.CreationTime
                };

                _watcherPastaAlvo.Created += (_, e) =>
                {
                    _logger.LogDebug("📄 Novo arquivo: {arquivo}", e.Name);
                };

                _logger.LogInformation("👀 Monitorando pasta: {pasta}", pasta);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Falha ao monitorar pasta alvo");
            }
        }

        private void GarantirDiretoriosBase()
        {
            try
            {
                var cfgDir = Path.GetDirectoryName(_configPath) ?? Path.GetTempPath();
                Directory.CreateDirectory(cfgDir);
                Directory.CreateDirectory(_logPath);
                _logger.LogInformation("📁 Diretórios OK: config={CfgDir}, logs={LogDir}", cfgDir, _logPath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Falha ao criar diretórios");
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
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size
                };

                _configWatcher.Changed += ConfigWatcher_OnChanged;
                _configWatcher.EnableRaisingEvents = true;

                _logger.LogInformation("👁 Monitorando config: {Path}", _configPath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Falha ao monitorar config");
            }
        }

        private void ConfigWatcher_OnChanged(object sender, FileSystemEventArgs e)
        {
            _configDebounceTimer?.Dispose();
            _configDebounceTimer = new Timer(_ =>
            {
                try
                {
                    _logger.LogInformation("🔔 Config alterada, recarregando...");
                    TryReloadConfigWithRetriesAsync().GetAwaiter().GetResult();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Erro ao recarregar config");
                }
            }, null, 1000, Timeout.Infinite);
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
                        _logger.LogInformation("✓ Config recarregada (tentativa {i})", i);
                        return;
                    }
                }
                catch (IOException) when (i < maxRetries)
                {
                    _logger.LogWarning("⏳ Arquivo ocupado, aguardando... {i}/{max}", i, maxRetries);
                    await Task.Delay(delayMs);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Erro ao recarregar (tentativa {i})", i);
                    break;
                }
            }
        }

        private static async Task<ServiceConfig?> LoadConfigFromFileAsync(string path)
        {
            if (!File.Exists(path)) return null;

            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var config = await JsonSerializer.DeserializeAsync<ServiceConfig>(stream, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true,
                ReadCommentHandling = JsonCommentHandling.Skip
            });

            config?.NormalizarCaminhos();
            return config;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("🚀 Serviço iniciado");
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);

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
                    _logger.LogInformation("⏱ Novo intervalo: {Delay}", delay);
                    _proximoDelayOverride = null;
                }
                else
                {
                    delay = proxima - DateTime.Now;
                    if (delay <= TimeSpan.Zero) delay = TimeSpan.FromMinutes(1);
                }

                _logger.LogDebug("⏰ Próxima execução em: {Delay}", delay);

                try
                {
                    await Task.Delay(delay, stoppingToken);
                }
                catch (OperationCanceledException) { break; }

                await TryRunOrganizeAsync(stoppingToken);
            }

            _logger.LogInformation("🛑 Worker encerrado");
        }

        private async Task TryRunOrganizeAsync(CancellationToken cancellationToken)
        {
            if (!await _runLock.WaitAsync(0, cancellationToken))
            {
                _logger.LogWarning("⚠ Organização já em andamento");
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
                _logger.LogError(ex, "❌ Erro crítico");
            }
            finally
            {
                _runLock.Release();
            }
        }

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
                _logger.LogWarning("⚠ Criando pasta alvo: {Pasta}", config.PastaAlvo);
                try
                {
                    Directory.CreateDirectory(config.PastaAlvo);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Não foi possível criar pasta alvo");
                    return;
                }
            }

            var inicio = DateTime.Now;
            _logger.LogInformation("🔄 Organizando: {When}", inicio);

            IEnumerable<string> arquivos;
            try
            {
                arquivos = Directory.EnumerateFiles(config.PastaAlvo, "*", SearchOption.TopDirectoryOnly)
                    .Where(f => !EhArquivoSistemaOuTemporario(f));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Falha ao listar arquivos");
                return;
            }

            var lista = arquivos.ToList();
            if (lista.Count == 0)
            {
                _logger.LogInformation("ℹ Nenhum arquivo para organizar");
                return;
            }

            _logger.LogInformation("📁 {Count} arquivos encontrados", lista.Count);

            var stats = new ConcurrentDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            int movidos = 0, ignorados = 0, erros = 0;

            var tasks = lista.Select(async arquivo =>
            {
                await _throttler.WaitAsync(cancellationToken);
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
                finally
                {
                    _throttler.Release();
                }
            }).ToList();

            await Task.WhenAll(tasks);

            _arquivosProcessados = movidos;

            var duracao = DateTime.Now - inicio;
            _logger.LogInformation("✅ Concluído em {Seconds:F2}s — Movidos: {M}, Ignorados: {I}, Erros: {E}",
                duracao.TotalSeconds, movidos, ignorados, erros);

            if (stats.Count > 0)
            {
                _logger.LogInformation("📊 Por categoria:");
                foreach (var kv in stats.OrderByDescending(k => k.Value))
                    _logger.LogInformation("   • {Cat}: {Count}", kv.Key, kv.Value);
            }
        }

        private async Task<FileProcessingResult> ProcessarArquivoAsync(string arquivoPath, ServiceConfig config, CancellationToken cancellationToken)
        {
            if (EhArquivoEmUso(arquivoPath))
            {
                _logger.LogDebug("⏸ Arquivo em uso: {Arquivo}", Path.GetFileName(arquivoPath));
                return FileProcessingResult.Ignored();
            }

            var ext = Path.GetExtension(arquivoPath).TrimStart('.').ToLowerInvariant();
            if (string.IsNullOrEmpty(ext)) ext = "outros";

            var categoria = ObterCategoria(ext);
            var destinoBase = ObterPastaDestino(categoria, config);

            if (!CriarDiretorioSeguro(destinoBase))
            {
                _logger.LogError("❌ Não foi possível criar diretório: {Dir}", destinoBase);
                return FileProcessingResult.Error(categoria);
            }

            var nomeArquivo = Path.GetFileName(arquivoPath);
            var destino = Path.Combine(destinoBase, nomeArquivo);
            destino = ObterCaminhoUnico(destino);

            try
            {
                await MoveFileWithRetriesAsync(arquivoPath, destino, cancellationToken);
                _logger.LogInformation("✓ {Name} → {Category}", Truncate(nomeArquivo, 50), categoria);
                return FileProcessingResult.Success(categoria);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Falha ao mover: {Name}", nomeArquivo);
                return FileProcessingResult.Error(categoria);
            }
        }

        private static async Task MoveFileWithRetriesAsync(string origem, string destino, CancellationToken ct, int maxRetries = 3, int delayMs = 300)
        {
            for (int i = 1; ; i++)
            {
                try
                {
                    File.Move(origem, destino);
                    return;
                }
                catch (IOException) when (i < maxRetries)
                {
                    await Task.Delay(delayMs, ct);
                }
            }
        }

        private static bool EhArquivoSistemaOuTemporario(string arquivo)
        {
            try
            {
                var fi = new FileInfo(arquivo);
                var nome = fi.Name.ToLowerInvariant();

                if (fi.Attributes.HasFlag(FileAttributes.System) || fi.Attributes.HasFlag(FileAttributes.Hidden))
                    return true;

                var ignorados = new[] { "thumbs.db", "desktop.ini", ".ds_store", "config.json" };
                if (ignorados.Any(i => nome.Equals(i) || nome.StartsWith(i)))
                    return true;

                if (nome.StartsWith("~") || nome.EndsWith(".tmp"))
                    return true;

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

        private static string ObterPastaDestino(string categoria, ServiceConfig config)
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
            if (!File.Exists(caminho)) return caminho;

            var dir = Path.GetDirectoryName(caminho) ?? ".";
            var nome = Path.GetFileNameWithoutExtension(caminho);
            var ext = Path.GetExtension(caminho);

            for (int i = 1; i < 10_000; i++)
            {
                var candidato = Path.Combine(dir, $"{nome} ({i}){ext}");
                if (!File.Exists(candidato)) return candidato;
            }

            return Path.Combine(dir, $"{nome}_{DateTime.Now:yyyyMMdd_HHmmssfff}{ext}");
        }

        private static string Truncate(string value, int max)
            => string.IsNullOrEmpty(value) ? value : (value.Length <= max ? value : value[..max] + "...");

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("🛑 Encerrando...");
            if (_configWatcher != null)
                _configWatcher.EnableRaisingEvents = false;

            await base.StopAsync(cancellationToken);
        }

        public override void Dispose()
        {
            _configWatcher?.Dispose();
            _watcherPastaAlvo?.Dispose();
            _configDebounceTimer?.Dispose();
            _throttler?.Dispose();
            _runLock.Dispose();
            base.Dispose();
        }
    }

    public sealed record FileProcessingResult(bool Sucesso, bool Ignorado, string? Categoria)
    {
        public static FileProcessingResult Success(string? cat) => new(true, false, cat);
        public static FileProcessingResult Ignored(string? cat = null) => new(false, true, cat);
        public static FileProcessingResult Error(string? cat = null) => new(false, false, cat);
    }
}
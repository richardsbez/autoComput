using Microsoft.Extensions.Logging;
using OrganizadorShared.Models;
using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace OrganizadorShared.Services
{
    public class ConfigService
    {
        private readonly ILogger<ConfigService> _logger;
        private readonly AsyncLazy<string> _configDirectory;
        private readonly FileSystemWatcher _configWatcher;
        private static readonly string CONFIG_DIRECTORY = @"C:\AutoComput\OrganizadorArquivos";
        private static readonly string CONFIG_PATH = Path.Combine(CONFIG_DIRECTORY, "config.json");
        private static readonly string BACKUP_PATH = Path.Combine(CONFIG_DIRECTORY, "config.backup.json");

        // ✅ CONSTRUTOR COM LOGGER OBRIGATÓRIO (usando NullLogger como fallback)
        public ConfigService(ILogger<ConfigService> logger)
        {
            _logger = logger;
            _configDirectory = new AsyncLazy<string>(() =>
                Task.FromResult(@"C:\AutoComput\OrganizadorArquivos"));

            // Monitorar mudanças no arquivo de configuração
            _configWatcher = new FileSystemWatcher
            {
                Path = await _configDirectory.Value,
                Filter = "config.json",
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size
            };
            _configWatcher.Changed += OnConfigChanged;
            _configWatcher.EnableRaisingEvents = true;
        }

        private class AsyncLazy<T> : Lazy<Task<T>>
        {
            public AsyncLazy(Func<Task<T>> taskFactory) : base(taskFactory) { }
            public AsyncLazy(Func<T> valueFactory) : base(() => Task.Run(valueFactory)) { }
        }

        public async Task<ServiceConfig> CarregarConfiguracaoAsync()
        {
            try
            {
                // Garante que o diretório existe
                if (!Directory.Exists(CONFIG_DIRECTORY))
                {
                    _logger.LogInformation("Criando diretório de configuração: {Dir}", CONFIG_DIRECTORY);
                    Directory.CreateDirectory(CONFIG_DIRECTORY);
                }

                if (!File.Exists(CONFIG_PATH))
                {
                    _logger.LogWarning("Arquivo de configuração não encontrado. Criando padrão.");
                    return await CriarConfiguracaoPadraoAsync();
                }

                var json = await File.ReadAllTextAsync(CONFIG_PATH);

                if (string.IsNullOrWhiteSpace(json))
                {
                    _logger.LogWarning("Arquivo de configuração vazio");
                    return await CriarConfiguracaoPadraoAsync();
                }

                var config = JsonSerializer.Deserialize<ServiceConfig>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    AllowTrailingCommas = true,
                    ReadCommentHandling = JsonCommentHandling.Skip
                });

                if (config == null)
                {
                    _logger.LogWarning("Desserialização retornou null");
                    return await CriarConfiguracaoPadraoAsync();
                }

                config.NormalizarCaminhos();

                var erros = config.Validar();
                if (erros.Count > 0)
                {
                    _logger.LogWarning("Configuração com erros: {Erros}", string.Join("; ", erros));
                    // Continua com configuração, mas loga os problemas
                }

                _logger.LogInformation("✅ Configuração carregada: {PastaAlvo}", config.PastaAlvo);
                return config;
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Erro de JSON ao carregar configuração");
                return await TentarCarregarBackupAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro inesperado ao carregar configuração");
                return await CriarConfiguracaoPadraoAsync();
            }
        }

        private async void OnConfigChanged(object sender, FileSystemEventArgs e)
        {
            // Debounce para evitar múltiplas recargas
            await Task.Delay(1000);
            _logger.LogInformation("Configuração alterada, recarregando...");
            OnConfigReloaded?.Invoke(this, EventArgs.Empty);
        }

        public event EventHandler OnConfigReloaded;

        private async Task<ServiceConfig> CriarConfiguracaoPadraoAsync()
        {
            try
            {
                var config = new ServiceConfig
                {
                    NomeDoServico = "Organizador de Arquivos",
                    PastaAlvo = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                        "Downloads"),
                    IntervaloMinutos = 5,
                    MaxDegreeOfParallelism = Environment.ProcessorCount,
                    LimparPastasVazias = true,
                    VerboseLogging = true
                };

                config.PreencherCaminhosPadraoSeNecessario();
                config.NormalizarCaminhos();

                await SalvarConfiguracaoAsync(config);
                _logger.LogInformation("✅ Configuração padrão criada");

                return config;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao criar configuração padrão");
                throw;
            }
        }

        public async Task<bool> SalvarConfiguracaoAsync(ServiceConfig config)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            try
            {
                config.NormalizarCaminhos();

                var erros = config.Validar();
                if (erros.Count > 0)
                {
                    _logger?.LogWarning("Salvando configuração com avisos: {Erros}", string.Join("; ", erros));
                }

                // Criar diretório se não existir
                var directory = Path.GetDirectoryName(CONFIG_PATH);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                    _logger?.LogInformation("Diretório de configuração criado: {Diretorio}", directory);
                }

                // Criar backup da configuração atual
                await CriarBackupAsync();

                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                };

                var json = JsonSerializer.Serialize(config, options);

                // Salvar em arquivo temporário primeiro
                var tempPath = Path.GetTempFileName();
                await File.WriteAllTextAsync(tempPath, json);

                // Substituir o original
                if (File.Exists(CONFIG_PATH))
                    File.Delete(CONFIG_PATH);

                File.Move(tempPath, CONFIG_PATH);

                _logger?.LogInformation("Configuração salva com sucesso em: {Caminho}", CONFIG_PATH);
                return true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erro ao salvar configuração");
                return false;
            }
        }

        public async Task<(bool Success, string[] Errors)> ValidarESalvarConfiguracaoAsync(ServiceConfig config)
        {
            if (config == null)
                return (false, new[] { "Configuração não pode ser nula" });

            try
            {
                config.NormalizarCaminhos();
                var erros = config.Validar().ToArray();

                if (erros.Length > 0)
                {
                    _logger?.LogWarning("Configuração contém erros: {Erros}", string.Join("; ", erros));
                    return (false, erros);
                }

                var resultadoSalvamento = await SalvarConfiguracaoAsync(config);
                return (resultadoSalvamento, Array.Empty<string>());
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erro ao validar e salvar configuração");
                return (false, new[] { $"Erro durante salvamento: {ex.Message}" });
            }
        }

        public async Task<bool> VerificarAcessibilidadeConfiguracaoAsync()
        {
            try
            {
                var config = await CarregarConfiguracaoAsync();

                // Verifica se a pasta alvo é acessível
                if (!string.IsNullOrWhiteSpace(config.PastaAlvo))
                {
                    if (!Directory.Exists(config.PastaAlvo))
                    {
                        try
                        {
                            Directory.CreateDirectory(config.PastaAlvo);
                        }
                        catch
                        {
                            return false;
                        }
                    }

                    // Testa escrita na pasta
                    var testFile = Path.Combine(config.PastaAlvo, "test_write.tmp");
                    try
                    {
                        await File.WriteAllTextAsync(testFile, "test");
                        File.Delete(testFile);
                    }
                    catch
                    {
                        return false;
                    }
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        private async Task CriarBackupAsync()
        {
            try
            {
                if (File.Exists(CONFIG_PATH))
                {
                    var conteudo = await File.ReadAllTextAsync(CONFIG_PATH);
                    await File.WriteAllTextAsync(BACKUP_PATH, conteudo);
                    _logger?.LogDebug("Backup de configuração criado: {BackupPath}", BACKUP_PATH);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Não foi possível criar backup da configuração");
            }
        }

        private async Task<ServiceConfig> TentarCarregarBackupAsync()
        {
            try
            {
                if (File.Exists(BACKUP_PATH))
                {
                    _logger?.LogInformation("Tentando carregar configuração de backup");
                    var json = await File.ReadAllTextAsync(BACKUP_PATH);
                    var config = JsonSerializer.Deserialize<ServiceConfig>(json, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                    config?.NormalizarCaminhos();
                    return config ?? await CriarConfiguracaoPadraoAsync();
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erro ao carregar backup da configuração");
            }

            return await CriarConfiguracaoPadraoAsync();
        }



        public bool ConfiguracaoExiste()
        {
            return File.Exists(CONFIG_PATH);
        }

        public DateTime? ObterUltimaModificacao()
        {
            try
            {
                return File.Exists(CONFIG_PATH) ? File.GetLastWriteTime(CONFIG_PATH) : null;
            }
            catch
            {
                return null;
            }
        }
    }
}
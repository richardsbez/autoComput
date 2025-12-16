using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.EventLog;
using System;
using System.Diagnostics;
using System.IO;

namespace OrganizadorService
{
    public class Program
    {
        private const string SERVICE_NAME = "OrganizadorService";
        private const string LOG_PATH = @"C:\AutoComput\OrganizadorArquivos\logs";

        public static void Main(string[] args)
        {
            try
            {
                GarantirDiretorioLogs();
                CreateHostBuilder(args).Build().Run();
            }
            catch (Exception ex)
            {
                // Log crítico para Event Viewer
                try
                {
                    var logger = new EventLog("Application")
                    {
                        Source = SERVICE_NAME
                    };
                    logger.WriteEntry(
                        $"Erro fatal ao iniciar serviço: {ex.Message}\n\nStack Trace:\n{ex.StackTrace}",
                        EventLogEntryType.Error,
                        1000);
                }
                catch
                {
                    // Se falhar ao logar, não há mais o que fazer
                }

                throw;
            }
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .UseWindowsService(config =>
                {
                    config.ServiceName = SERVICE_NAME;
                })
                .ConfigureServices((hostContext, services) =>
                {
                    services.AddHostedService<Worker>();
                })
                .ConfigureLogging((context, logging) =>
                {
                    logging.ClearProviders();

                    // Define o nível mínimo de log
                    logging.SetMinimumLevel(LogLevel.Information);

                    // Console (útil para debug)
                    if (Environment.UserInteractive)
                    {
                        logging.AddConsole();
                        logging.AddDebug();
                    }

                    // Event Log do Windows
                    logging.AddEventLog(settings =>
                    {
                        settings.SourceName = SERVICE_NAME;
                        settings.LogName = "Application";
                        settings.Filter = (category, level) =>
                        {
                            // Log apenas Warning+ no Event Viewer
                            return level >= LogLevel.Warning;
                        };
                    });

                    // Arquivo de log personalizado
                    AdicionarLogArquivo(logging);

                    // Filtros por categoria
                    logging.AddFilter("Microsoft", LogLevel.Warning);
                    logging.AddFilter("System", LogLevel.Warning);
                    logging.AddFilter("Microsoft.Hosting.Lifetime", LogLevel.Information);
                });

        private static void GarantirDiretorioLogs()
        {
            try
            {
                if (!Directory.Exists(LOG_PATH))
                {
                    Directory.CreateDirectory(LOG_PATH);
                }

                // Limpeza de logs antigos (mantém últimos 30 dias)
                LimparLogsAntigos();
            }
            catch
            {
                // Ignora erros ao criar diretório
            }
        }

        private static void LimparLogsAntigos()
        {
            try
            {
                if (!Directory.Exists(LOG_PATH)) return;

                var dataLimite = DateTime.Now.AddDays(-30);
                var arquivosLog = Directory.GetFiles(LOG_PATH, "*.log");

                foreach (var arquivo in arquivosLog)
                {
                    var fileInfo = new FileInfo(arquivo);
                    if (fileInfo.LastWriteTime < dataLimite)
                    {
                        File.Delete(arquivo);
                    }
                }
            }
            catch
            {
                // Ignora erros na limpeza
            }
        }

        private static void AdicionarLogArquivo(ILoggingBuilder logging)
        {
            try
            {
                // Adiciona provider customizado de arquivo
                logging.AddProvider(new FileLoggerProvider(LOG_PATH));
            }
            catch
            {
                // Se falhar, continua sem log de arquivo
            }
        }
    }

    #region Provider de Log em Arquivo

    public class FileLoggerProvider : ILoggerProvider
    {
        private readonly string _logPath;
        private readonly object _lock = new();

        public FileLoggerProvider(string logPath)
        {
            _logPath = logPath;
        }

        public ILogger CreateLogger(string categoryName)
        {
            return new FileLogger(categoryName, _logPath, _lock);
        }

        public void Dispose() { }
    }

    public class FileLogger : ILogger
    {
        private readonly string _categoryName;
        private readonly string _logPath;
        private readonly object _lock;

        public FileLogger(string categoryName, string logPath, object lockObj)
        {
            _categoryName = categoryName;
            _logPath = logPath;
            _lock = lockObj;
        }

        public IDisposable BeginScope<TState>(TState state) => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception exception,
            Func<TState, Exception, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;

            try
            {
                lock (_lock)
                {
                    var logFile = Path.Combine(_logPath, $"organizador_{DateTime.Now:yyyyMMdd}.log");
                    var mensagem = formatter(state, exception);

                    var logLevel_str = logLevel switch
                    {
                        LogLevel.Trace => "TRACE",
                        LogLevel.Debug => "DEBUG",
                        LogLevel.Information => "INFO ",
                        LogLevel.Warning => "WARN ",
                        LogLevel.Error => "ERROR",
                        LogLevel.Critical => "CRIT ",
                        _ => "NONE "
                    };

                    var linha = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{logLevel_str}] {mensagem}";

                    if (exception != null)
                    {
                        linha += $"\nException: {exception.GetType().Name}: {exception.Message}";
                        if (!string.IsNullOrEmpty(exception.StackTrace))
                        {
                            linha += $"\nStack Trace:\n{exception.StackTrace}";
                        }
                    }

                    File.AppendAllText(logFile, linha + Environment.NewLine);
                }
            }
            catch
            {
                // Falha silenciosa no log
            }
        }
    }

    #endregion
}
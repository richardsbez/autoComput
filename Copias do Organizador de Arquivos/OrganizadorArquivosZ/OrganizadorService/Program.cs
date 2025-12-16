using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OrganizadorShared.Models;
using OrganizadorShared.Services;
using OrganizadorShared.Utilities;
using System;
using System.IO;
using System.Threading.Tasks;

namespace OrganizadorService
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            try
            {
                var host = CreateHostBuilder(args).Build();
                await host.RunAsync();
            }
            catch (Exception ex)
            {
                LogFatalError(ex);
                Environment.ExitCode = -1;
            }
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
     Host.CreateDefaultBuilder(args)
         .UseWindowsService(options =>
         {
             options.ServiceName = "Organizador de Arquivos";
         })
         .ConfigureAppConfiguration((context, config) =>
         {
             config.SetBasePath(AppContext.BaseDirectory);
             config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
             config.AddEnvironmentVariables();
         })
         .ConfigureServices((hostContext, services) =>
         {
             // Configuração principal
             services.Configure<ServiceConfig>(hostContext.Configuration.GetSection("ServiceConfig"));

             // Serviços singleton
             services.AddSingleton<ServiceStatusManager>();
             services.AddSingleton<ILoggerService, LoggerService>();
             services.AddSingleton<ConfigService>();

             services.AddSingleton<IHealthCheckService, HealthCheckService>();
             services.AddSingleton<IServiceOrchestrator, ServiceOrchestrator>();

             // Worker
             services.AddHostedService<Worker>();

             // Health check
             services.AddSingleton<IHealthCheckService, HealthCheckService>();
         })
         .ConfigureLogging((context, logging) =>
         {
             logging.ClearProviders();
             logging.AddConsole();
             logging.AddDebug();
             logging.AddEventLog(settings =>
             {
                 settings.SourceName = "OrganizadorService";
                 settings.LogName = "Application";
             });

             if (context.HostingEnvironment.IsDevelopment())
             {
                 logging.AddFilter("Microsoft", LogLevel.Warning);
                 logging.AddFilter("System", LogLevel.Warning);
                 logging.SetMinimumLevel(LogLevel.Debug);
             }
         })
         .UseContentRoot(AppContext.BaseDirectory);

        private static void LogFatalError(Exception ex)
        {
            try
            {
                var logDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "OrganizadorArquivos",
                    "Logs");

                Directory.CreateDirectory(logDir);

                var logFile = Path.Combine(logDir, $"crash_{DateTime.Now:yyyyMMdd_HHmmss}.log");

                var errorMessage = $"""
                    CRASH REPORT - {DateTime.Now:yyyy-MM-dd HH:mm:ss}
                    ==========================================
                    
                    Message: {ex.Message}
                    Type: {ex.GetType().FullName}
                    
                    StackTrace:
                    {ex.StackTrace}
                    
                    Inner Exception:
                    {ex.InnerException?.Message}
                    """;

                File.WriteAllText(logFile, errorMessage);
                Console.WriteLine($"❌ Erro fatal registrado em: {logFile}");
            }
            catch
            {
                Console.WriteLine($"❌ ERRO FATAL NÃO REGISTRADO: {ex.Message}");
            }
        }
    }
}
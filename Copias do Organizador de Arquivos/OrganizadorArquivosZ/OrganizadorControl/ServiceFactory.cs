using Microsoft.Extensions.Logging;
using OrganizadorShared.Models;
using OrganizadorShared.Services;
using OrganizadorShared.Utilities;
using System;
using static OrganizadorControl.Form1;

namespace OrganizadorControl
{
    public static class ServiceFactory
    {
        private static ILoggerFactory _loggerFactory;
        private static ServiceStatusManager _statusManager;
        private static ConfigService _configService;
        private static IHealthCheckService _healthCheckService;
        private static bool _initialized = false;

        static ServiceFactory()
        {
            InitializeServices();
        }

        private static void InitializeServices()
        {
            if (_initialized) return;

            try
            {
                // Configurar LoggerFactory
                _loggerFactory = LoggerFactory.Create(builder =>
                {
                    builder.AddDebug();
                    builder.AddEventLog(settings =>
                    {
                        settings.SourceName = "OrganizadorControl";
                        settings.LogName = "Application";
                    });
                    builder.SetMinimumLevel(LogLevel.Information);
                });

                // Inicializar serviços na ordem correta
                _statusManager = new ServiceStatusManager();

                var configLogger = _loggerFactory.CreateLogger<ConfigService>();
                _configService = new ConfigService(configLogger);

                var healthLogger = _loggerFactory.CreateLogger<HealthCheckService>();
                _healthCheckService = new HealthCheckService(_statusManager, healthLogger, _configService);

                _initialized = true;
            }
            catch (Exception ex)
            {
                // Fallback para serviços básicos se houver erro
                _statusManager = new ServiceStatusManager();
                _configService = new ConfigService();
                _healthCheckService = new BasicHealthCheckService(_statusManager);
            }
        }

        public static IServiceCommunicator CreateServiceCommunicator()
        {
            return new ServiceCommunicator(_statusManager, _healthCheckService);
        }

        public static IHealthCheckService GetHealthCheckService()
        {
            return _healthCheckService;
        }

        public static ServiceStatusManager GetStatusManager()
        {
            return _statusManager;
        }

        public static ConfigService GetConfigService()
        {
            return _configService;
        }

        public static void DisposeServices()
        {
            _loggerFactory?.Dispose();
            _initialized = false;
        }
    }

    // ✅ Fallback básico se HealthCheckService falhar
    public class BasicHealthCheckService : IHealthCheckService
    {
        private readonly ServiceStatusManager _statusManager;

        public BasicHealthCheckService(ServiceStatusManager statusManager)
        {
            _statusManager = statusManager;
        }

        public async Task<bool> IsServiceHealthyAsync()
        {
            var status = _statusManager.LerStatus();
            return await Task.FromResult(status.EstaExecutando);
        }

        public async Task<ServiceHealth> GetDetailedHealthAsync()
        {
            var status = _statusManager.LerStatus();
            return await Task.FromResult(new ServiceHealth
            {
                IsHealthy = status.EstaExecutando,
                LastExecution = status.UltimaExecucao,
                FilesProcessed = status.ArquivosProcessados,
                ErrorCount = status.ArquivosComErro,
                NextExecution = status.ProximaExecucao,
                ServiceName = status.NomeServico,
                TargetFolder = status.PastaAlvo,
                IsConfigAccessible = true
            });
        }

        public async Task<ServiceHealthReport> GetFullHealthReportAsync()
        {
            var health = await GetDetailedHealthAsync();
            var status = _statusManager.LerStatus();

            return new ServiceHealthReport
            {
                Health = health,
                Status = status,
                Timestamp = DateTime.Now
            };
        }
    }
}
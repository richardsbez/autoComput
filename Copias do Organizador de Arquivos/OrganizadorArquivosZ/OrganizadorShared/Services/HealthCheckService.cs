using Microsoft.Extensions.Logging;
using OrganizadorShared.Models;
using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace OrganizadorShared.Services
{
    public interface IHealthCheckService
    {
        Task<bool> IsServiceHealthyAsync();
        Task<ServiceHealth> GetDetailedHealthAsync();
        Task<ServiceHealthReport> GetFullHealthReportAsync();
    }

    public class HealthCheckService : IHealthCheckService
    {
        private readonly ServiceStatusManager _statusManager;
        private readonly ILogger<HealthCheckService> _logger;
        private readonly ConfigService _configService;

        public HealthCheckService(
            ServiceStatusManager statusManager,
            ILogger<HealthCheckService> logger,
            ConfigService configService)
        {
            _statusManager = statusManager;
            _logger = logger;
            _configService = configService;
        }

        public async Task<bool> IsServiceHealthyAsync()
        {
            try
            {
                var status = _statusManager.LerStatus();
                var isConfigAccessible = await _configService.VerificarAcessibilidadeConfiguracaoAsync();

                return status.EstaExecutando &&
                       status.UltimaExecucao > DateTime.Now.AddHours(-1) &&
                       isConfigAccessible;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao verificar saúde do serviço");
                return false;
            }
        }

        public async Task<ServiceHealth> GetDetailedHealthAsync()
        {
            try
            {
                var status = _statusManager.LerStatus();
                var isConfigAccessible = await _configService.VerificarAcessibilidadeConfiguracaoAsync();

                return new ServiceHealth
                {
                    IsHealthy = status.EstaExecutando &&
                               status.UltimaExecucao > DateTime.Now.AddHours(-1),
                    LastExecution = status.UltimaExecucao,
                    FilesProcessed = status.ArquivosProcessados,
                    ErrorCount = status.ArquivosComErro,
                    NextExecution = status.ProximaExecucao,
                    IsConfigAccessible = isConfigAccessible,
                    ServiceName = status.NomeServico,
                    TargetFolder = status.PastaAlvo
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao obter saúde detalhada do serviço");
                return ServiceHealth.Unhealthy(ex.Message);
            }
        }

        public async Task<ServiceHealthReport> GetFullHealthReportAsync()
        {
            var health = await GetDetailedHealthAsync();
            var status = _statusManager.LerStatus();

            return new ServiceHealthReport
            {
                Health = health,
                Status = status,
                Timestamp = DateTime.Now,
                SystemInfo = new SystemHealthInfo
                {
                    MemoryUsageMB = GC.GetTotalMemory(false) / 1024 / 1024,
                    ProcessUpTime = DateTime.Now - Process.GetCurrentProcess().StartTime,
                    ThreadCount = Process.GetCurrentProcess().Threads.Count
                }
            };
        }
    }

    public class ServiceHealth
    {
        public bool IsHealthy { get; set; }
        public DateTime LastExecution { get; set; }
        public int FilesProcessed { get; set; }
        public int ErrorCount { get; set; }
        public DateTime NextExecution { get; set; }
        public bool IsConfigAccessible { get; set; }
        public string ServiceName { get; set; }
        public string TargetFolder { get; set; }
        public string ErrorMessage { get; set; }

        public static ServiceHealth Unhealthy(string errorMessage)
        {
            return new ServiceHealth
            {
                IsHealthy = false,
                ErrorMessage = errorMessage,
                LastExecution = DateTime.MinValue,
                NextExecution = DateTime.MinValue
            };
        }
    }

    public class ServiceHealthReport
    {
        public ServiceHealth Health { get; set; }
        public ServiceStatus Status { get; set; }
        public DateTime Timestamp { get; set; }
        public SystemHealthInfo SystemInfo { get; set; }
    }

    public class SystemHealthInfo
    {
        public long MemoryUsageMB { get; set; }
        public TimeSpan ProcessUpTime { get; set; }
        public int ThreadCount { get; set; }
    }
}
using OrganizadorShared.Models;
using System;
using System.ServiceProcess;
using System.Threading.Tasks;

namespace OrganizadorShared.Services
{
    public interface IServiceOrchestrator
    {
        Task<bool> StartServiceAsync();
        Task<bool> StopServiceAsync();
        Task<ServiceStatus> GetServiceStatusAsync();
        Task<bool> ReloadConfigurationAsync();
        Task<bool> ExecuteImmediateOrganizationAsync();
        Task<ServiceHealth> GetServiceHealthAsync();
        Task<ServiceHealthReport> GetFullHealthReportAsync();
    }

    public class ServiceOrchestrator : IServiceOrchestrator
    {
        private readonly IServiceCommunicator _communicator;
        private readonly IHealthCheckService _healthCheck;
        private readonly ServiceStatusManager _statusManager;

        public ServiceOrchestrator(
            IServiceCommunicator communicator,
            IHealthCheckService healthCheck,
            ServiceStatusManager statusManager)
        {
            _communicator = communicator;
            _healthCheck = healthCheck;
            _statusManager = statusManager;
        }

        public ServiceOrchestrator(IServiceCommunicator communicator, IHealthCheckService healthCheck)
            : this(communicator, healthCheck, null) // Chama o construtor principal
        {
        }

        public async Task<bool> StartServiceAsync()
        {
            try
            {
                // Verifica se o serviço já está saudável
                var health = await _healthCheck.GetDetailedHealthAsync();
                if (health.IsHealthy)
                {
                    return true; // Já está rodando
                }

                // Lógica para iniciar o serviço Windows
                using (var sc = new ServiceController("OrganizadorService"))
                {
                    if (sc.Status == ServiceControllerStatus.Stopped)
                    {
                        sc.Start();
                        await Task.Delay(5000); // Aguarda inicialização
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                // Log do erro (adicionar implementação de logging aqui)
                Console.WriteLine($"Erro ao iniciar serviço: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> StopServiceAsync()
        {
            try
            {
                using (var sc = new ServiceController("OrganizadorService"))
                {
                    if (sc.Status == ServiceControllerStatus.Running)
                    {
                        sc.Stop();
                        await Task.Delay(3000); // Aguarda parada
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                // Log do erro
                Console.WriteLine($"Erro ao parar serviço: {ex.Message}");
                return false;
            }
        }

        public async Task<ServiceStatus> GetServiceStatusAsync()
        {
            return await _healthCheck.GetDetailedHealthAsync();
        }

        public async Task<bool> ReloadConfigurationAsync()
        {
            return await _communicator.RecarregarConfiguracaoAsync();
        }

        public async Task<bool> ExecuteImmediateOrganizationAsync()
        {
            return await _communicator.ExecutarOrganizacaoImediataAsync();
        }

        public async Task<ServiceHealth> GetServiceHealthAsync()
        {
            return await _healthCheck.GetDetailedHealthAsync();
        }

        public async Task<ServiceHealthReport> GetFullHealthReportAsync()
        {
            return await _healthCheck.GetFullHealthReportAsync();
        }
    }
}
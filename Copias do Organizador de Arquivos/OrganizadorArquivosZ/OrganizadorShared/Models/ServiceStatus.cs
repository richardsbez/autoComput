using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace OrganizadorShared.Models
{
    public readonly struct ServiceStatus : IEquatable<ServiceStatus>
    {
        public string NomeServico { get; }
        public int ArquivosProcessados { get; }
        public int ArquivosComErro { get; }
        public DateTime UltimaExecucao { get; }
        public DateTime ProximaExecucao { get; }
        public string PastaAlvo { get; }
        public bool EstaExecutando { get; }

        public ServiceStatus() { }

        [JsonConstructor]
        public ServiceStatus(
            string nomeServico,
            int arquivosProcessados,
            int arquivosComErro,
            DateTime ultimaExecucao,
            DateTime proximaExecucao,
            string pastaAlvo,
            bool estaExecutando)
        {
            NomeServico = nomeServico;
            ArquivosProcessados = arquivosProcessados;
            ArquivosComErro = arquivosComErro;
            UltimaExecucao = ultimaExecucao;
            ProximaExecucao = proximaExecucao;
            PastaAlvo = pastaAlvo;
            EstaExecutando = estaExecutando;
        }

        // ✅ IMPLEMENTAÇÃO DE IGUALDADE
        public bool Equals(ServiceStatus other)
        {
            return NomeServico == other.NomeServico &&
                   ArquivosProcessados == other.ArquivosProcessados &&
                   ArquivosComErro == other.ArquivosComErro &&
                   UltimaExecucao == other.UltimaExecucao &&
                   ProximaExecucao == other.ProximaExecucao &&
                   PastaAlvo == other.PastaAlvo &&
                   EstaExecutando == other.EstaExecutando;
        }

        public override bool Equals(object obj)
        {
            return obj is ServiceStatus other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(
                NomeServico,
                ArquivosProcessados,
                ArquivosComErro,
                UltimaExecucao,
                ProximaExecucao,
                PastaAlvo,
                EstaExecutando);
        }

        // ✅ OPERADORES == e !=
        public static bool operator ==(ServiceStatus left, ServiceStatus right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(ServiceStatus left, ServiceStatus right)
        {
            return !left.Equals(right);
        }

        // ✅ MÉTODO ESTÁTICO PARA STATUS PADRÃO
        public static ServiceStatus Default()
        {
            return new ServiceStatus(
                nomeServico: "Serviço não disponível",
                arquivosProcessados: 0,
                arquivosComErro: 0,
                ultimaExecucao: DateTime.MinValue,
                proximaExecucao: DateTime.MinValue,
                pastaAlvo: "Não configurada",
                estaExecutando: false
            );
        }

        // ✅ MÉTODO PARA VERIFICAR SE É STATUS VÁLIDO
        public bool EhValido()
        {
            return !string.IsNullOrEmpty(NomeServico) &&
                   UltimaExecucao != DateTime.MinValue;
        }
    }

    // ✅ CLASSE MANAGER SEPARADA
    public class ServiceStatusManager
    {
        private readonly string _statusFilePath;
        private ServiceStatus _currentStatus;

        public ServiceStatusManager()
        {
            _statusFilePath = Path.Combine(Path.GetTempPath(), "organizador_status.json");
            _currentStatus = ServiceStatus.Default();
        }

        public void AtualizarStatus(ServiceStatus status)
        {
            try
            {
                _currentStatus = status;

                var json = JsonSerializer.Serialize(status, new JsonSerializerOptions
                {
                    WriteIndented = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                File.WriteAllText(_statusFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao atualizar status: {ex.Message}");
            }
        }

        public ServiceStatus LerStatus()
        {
            try
            {
                if (File.Exists(_statusFilePath))
                {
                    var json = File.ReadAllText(_statusFilePath);
                    var options = new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    };

                    var status = JsonSerializer.Deserialize<ServiceStatus>(json, options);

                    // Verifica se o status desserializado é válido
                    if (status.EhValido())
                    {
                        _currentStatus = status;
                        return status;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao ler status: {ex.Message}");
            }

            return _currentStatus;
        }
    }
}
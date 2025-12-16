using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace OrganizadorService
{
    public class ServiceConfig
    {
        [JsonPropertyName("nomeDoServico")]
        public string NomeDoServico { get; set; }

        [JsonPropertyName("pastaAlvo")]
        public string PastaAlvo { get; set; }

        [JsonPropertyName("intervaloMinutos")]
        public int IntervaloMinutos { get; set; }

        [JsonPropertyName("intervalo")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public int Intervalo { get; set; }

        [JsonPropertyName("caminhosPersonalizados")]
        public Dictionary<string, string> CaminhosPersonalizados { get; set; }

        public ServiceConfig()
        {
            NomeDoServico = "Organizador de Arquivos";
            IntervaloMinutos = 5;
            Intervalo = 300000;
            CaminhosPersonalizados = new Dictionary<string, string>();
        }

        public bool EhValida()
        {
            return !string.IsNullOrWhiteSpace(NomeDoServico) &&
                   !string.IsNullOrWhiteSpace(PastaAlvo) &&
                   IntervaloMinutos > 0 &&
                   CaminhosPersonalizados != null;
        }

        public override string ToString()
        {
            return $"ServiceConfig [Serviço: {NomeDoServico}, " +
                   $"Pasta: {PastaAlvo}, " +
                   $"Intervalo: {IntervaloMinutos}min, " +
                   $"Caminhos: {CaminhosPersonalizados?.Count ?? 0}]";
        }
    }
}
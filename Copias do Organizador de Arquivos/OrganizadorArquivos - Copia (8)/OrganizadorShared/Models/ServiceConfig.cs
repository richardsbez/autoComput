using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Serialization;

namespace OrganizadorShared.Models
{
    public class ServiceConfig
    {
        [JsonPropertyName("nomeDoServico")]
        public string NomeDoServico { get; set; } = "Organizador de Arquivos";

        [JsonPropertyName("pastaAlvo")]
        public string PastaAlvo { get; set; } = "";

        [JsonPropertyName("intervaloMinutos")]
        public int IntervaloMinutos { get; set; } = 5;

        [JsonPropertyName("caminhosPersonalizados")]
        public Dictionary<string, string> CaminhosPersonalizados { get; set; } = new();

        [JsonPropertyName("maxDegreeOfParallelism")]
        public int MaxDegreeOfParallelism { get; set; } = 0;

        [JsonPropertyName("logDirectory")]
        public string LogDirectory { get; set; } = "";

        [JsonPropertyName("limparPastasVazias")]
        public bool LimparPastasVazias { get; set; } = false;

        [JsonPropertyName("verboseLogging")]
        public bool VerboseLogging { get; set; } = false;

        [JsonIgnore]
        public string ConfigFilePath { get; set; } = @"C:\AutoComput\OrganizadorArquivos\config.json";

        // MÉTODO ADICIONADO: Para compatibilidade com o código que chama Normalizar()
        public void Normalizar()
        {
            NormalizarCaminhos();
        }

        public string ExpandirCaminho(string caminho)
        {
            return string.IsNullOrWhiteSpace(caminho) ?
                caminho : Environment.ExpandEnvironmentVariables(caminho);
        }

        public void NormalizarCaminhos()
        {
            // Normaliza PastaAlvo
            if (!string.IsNullOrWhiteSpace(PastaAlvo))
            {
                PastaAlvo = ExpandirCaminho(PastaAlvo);
            }

            // Normaliza caminhos personalizados
            if (CaminhosPersonalizados != null)
            {
                var caminhosNormalizados = new Dictionary<string, string>();
                foreach (var kvp in CaminhosPersonalizados)
                {
                    if (!string.IsNullOrWhiteSpace(kvp.Value))
                    {
                        caminhosNormalizados[kvp.Key] = ExpandirCaminho(kvp.Value);
                    }
                }
                CaminhosPersonalizados = caminhosNormalizados;
            }

            // Normaliza LogDirectory
            if (!string.IsNullOrWhiteSpace(LogDirectory))
            {
                LogDirectory = ExpandirCaminho(LogDirectory);
            }
            else
            {
                LogDirectory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "OrganizadorArquivos",
                    "Logs");
            }

            // Garante valores padrão razoáveis
            if (IntervaloMinutos <= 0)
                IntervaloMinutos = 5;

            if (MaxDegreeOfParallelism < 0)
                MaxDegreeOfParallelism = 0;

            if (string.IsNullOrWhiteSpace(NomeDoServico))
                NomeDoServico = "Organizador de Arquivos";
        }

        // MÉTODO CORRIGIDO: Validação mais flexível
        public List<string> Validar()
        {
            var erros = new List<string>();

            // Validações obrigatórias
            if (string.IsNullOrWhiteSpace(PastaAlvo))
                erros.Add("PastaAlvo não pode estar vazia");

            if (IntervaloMinutos <= 0)
                erros.Add("IntervaloMinutos deve ser maior que zero");

            // Validações de formato/valor
            if (IntervaloMinutos > 1440) // 24 horas
                erros.Add("IntervaloMinutos não pode ser maior que 1440 (24 horas)");

            if (MaxDegreeOfParallelism < -1 || MaxDegreeOfParallelism > 128)
                erros.Add("MaxDegreeOfParallelism deve estar entre -1 e 128");

            // Validações de caminhos (se especificados)
            if (CaminhosPersonalizados != null)
            {
                foreach (var kvp in CaminhosPersonalizados)
                {
                    if (string.IsNullOrWhiteSpace(kvp.Key))
                        erros.Add("Categoria não pode ter nome vazio");

                    if (string.IsNullOrWhiteSpace(kvp.Value))
                        erros.Add($"Categoria '{kvp.Key}' não pode ter caminho vazio");
                }
            }

            // Valida se a pasta alvo existe (apenas aviso, não erro)
            try
            {
                if (!string.IsNullOrWhiteSpace(PastaAlvo) && !Directory.Exists(PastaAlvo))
                {
                    // Isso é apenas um aviso, não um erro que impede execução
                    // A pasta será criada automaticamente se necessário
                }
            }
            catch (Exception)
            {
                erros.Add("PastaAlvo contém um caminho inválido");
            }

            return erros;
        }

        // Método simplificado para verificações rápidas
        public bool EhValida()
        {
            return Validar().Count == 0;
        }

        public static Dictionary<string, string> ObterCaminhosPadrao()
        {
            var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return new Dictionary<string, string>
            {
                ["Imagens"] = Path.Combine(userProfile, "Pictures"),
                ["Documentos"] = Path.Combine(userProfile, "Documents"),
                ["Planilhas"] = Path.Combine(userProfile, "Documents", "Planilhas"),
                ["Apresentações"] = Path.Combine(userProfile, "Documents", "Apresentações"),
                ["Videos"] = Path.Combine(userProfile, "Videos"),
                ["Audios"] = Path.Combine(userProfile, "Music"),
                ["Compactados"] = Path.Combine(userProfile, "Downloads", "Compactados"),
                ["Executaveis"] = Path.Combine(userProfile, "Downloads", "Programas"),
                ["Codes"] = Path.Combine(userProfile, "Codes"),
                ["3D Models"] = Path.Combine(userProfile, "3D Models"),
                ["Ebooks"] = Path.Combine(userProfile, "Documents", "Ebooks"),
                ["Font"] = Path.Combine(userProfile, "Documents", "Font"),
                ["Torrents"] = Path.Combine(userProfile, "Torrents"),
                ["Legendas"] = Path.Combine(userProfile, "Documents", "Legendas"),
                ["Virtual Machine"] = Path.Combine(userProfile, "Virtual Machine"),
                ["BancoDados"] = Path.Combine(userProfile, "BancoDados"),
                ["Outros"] = Path.Combine(userProfile, "Documents", "Outros")
            };
        }

        // MÉTODO ADICIONADO: Para preencher caminhos padrão se estiverem vazios
        public void PreencherCaminhosPadraoSeNecessario()
        {
            if (CaminhosPersonalizados == null || CaminhosPersonalizados.Count == 0)
            {
                CaminhosPersonalizados = ObterCaminhosPadrao();
            }
        }
    }
}
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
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

        [JsonPropertyName("extensoesIgnoradas")]
        public HashSet<string> ExtensoesIgnoradas { get; set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".tmp", ".temp", ".log", ".db"
        };

        [JsonIgnore]
        public string ConfigFilePath { get; set; } = @"C:\AutoComput\OrganizadorArquivos\config.json";

        public ServiceConfig()
        {
            PreencherCaminhosPadraoSeNecessario();
        }

        public void Normalizar()
        {
            NormalizarCaminhos();
        }

        public string ExpandirCaminho(string caminho)
        {
            return string.IsNullOrWhiteSpace(caminho) ?
                caminho : Environment.ExpandEnvironmentVariables(caminho.Trim());
        }

        public List<string> ValidarCaminhos()
        {
            var erros = new List<string>();

            if (CaminhosPersonalizados != null)
            {
                foreach (var kvp in CaminhosPersonalizados)
                {
                    if (string.IsNullOrWhiteSpace(kvp.Key))
                        erros.Add("Nome da categoria não pode estar vazio");

                    if (string.IsNullOrWhiteSpace(kvp.Value))
                    {
                        erros.Add($"Categoria '{kvp.Key}' não pode ter caminho vazio");
                        continue;
                    }

                    try
                    {
                        var caminhoExpandido = ExpandirCaminho(kvp.Value);
                        var fullPath = Path.GetFullPath(caminhoExpandido);

                        // Verifica caracteres inválidos no caminho
                        if (caminhoExpandido.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
                            erros.Add($"Caminho contém caracteres inválidos: {kvp.Value}");
                    }
                    catch (Exception ex)
                    {
                        erros.Add($"Caminho inválido para categoria '{kvp.Key}': {ex.Message}");
                    }
                }
            }

            return erros;
        }

        public bool TentarCriarPastasAusentes()
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(PastaAlvo) && !Directory.Exists(PastaAlvo))
                    Directory.CreateDirectory(PastaAlvo);

                if (CaminhosPersonalizados != null)
                {
                    foreach (var caminho in CaminhosPersonalizados.Values)
                    {
                        if (!string.IsNullOrWhiteSpace(caminho) && !Directory.Exists(caminho))
                            Directory.CreateDirectory(caminho);
                    }
                }

                return true;
            }
            catch
            {
                return false;
            }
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
                    if (!string.IsNullOrWhiteSpace(kvp.Key) && !string.IsNullOrWhiteSpace(kvp.Value))
                    {
                        var chaveNormalizada = kvp.Key.Trim();
                        caminhosNormalizados[chaveNormalizada] = ExpandirCaminho(kvp.Value);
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

        public List<string> Validar()
        {
            var erros = new List<string>();

            // Validações obrigatórias
            if (string.IsNullOrWhiteSpace(PastaAlvo))
                erros.Add("PastaAlvo não pode estar vazia");
            else if (!EhCaminhoValido(PastaAlvo))
                erros.Add("PastaAlvo contém um caminho inválido");

            if (IntervaloMinutos <= 0)
                erros.Add("IntervaloMinutos deve ser maior que zero");

            // Validações de formato/valor
            if (IntervaloMinutos > 1440)
                erros.Add("IntervaloMinutos não pode ser maior que 1440 (24 horas)");

            if (MaxDegreeOfParallelism < -1 || MaxDegreeOfParallelism > 128)
                erros.Add("MaxDegreeOfParallelism deve estar entre -1 e 128");


            // Validações de caminhos personalizados
            if (CaminhosPersonalizados != null)
            {
                foreach (var kvp in CaminhosPersonalizados)
                {
                    if (string.IsNullOrWhiteSpace(kvp.Key))
                        erros.Add("Categoria não pode ter nome vazio");

                    if (string.IsNullOrWhiteSpace(kvp.Value))
                        erros.Add($"Categoria '{kvp.Key}' não pode ter caminho vazio");
                    else if (!EhCaminhoValido(kvp.Value))
                        erros.Add($"Caminho para categoria '{kvp.Key}' é inválido");
                }
            }

            return erros;
        }

        public void ValidateAndThrow()
        {
            var errors = Validar();
            if (errors.Count > 0)
            {
                throw new InvalidOperationException(
                    $"Configuração inválida: {string.Join("; ", errors)}");
            }
        }

        public async Task<bool> TryCreateDirectoriesAsync()
        {
            try
            {
                var tasks = new List<Task>();

                if (!string.IsNullOrWhiteSpace(PastaAlvo) && !Directory.Exists(PastaAlvo))
                    tasks.Add(Task.Run(() => Directory.CreateDirectory(PastaAlvo)));

                if (CaminhosPersonalizados != null)
                {
                    foreach (var caminho in CaminhosPersonalizados.Values)
                    {
                        if (!string.IsNullOrWhiteSpace(caminho) && !Directory.Exists(caminho))
                            tasks.Add(Task.Run(() => Directory.CreateDirectory(caminho)));
                    }
                }

                await Task.WhenAll(tasks);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private bool EhCaminhoValido(string caminho)
        {
            try
            {
                var caminhoExpandido = ExpandirCaminho(caminho);
                var fullPath = Path.GetFullPath(caminhoExpandido);
                return !string.IsNullOrWhiteSpace(fullPath);
            }
            catch
            {
                return false;
            }
        }

        public bool EhValida()
        {
            return Validar().Count == 0;
        }

        public static Dictionary<string, string> ObterCaminhosPadrao()
        {
            var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var downloads = Path.Combine(userProfile, "Downloads");

            return new Dictionary<string, string>
            {
                ["Imagens"] = Path.Combine(userProfile, "Pictures"),
                ["Documentos"] = Path.Combine(userProfile, "Documents"),
                ["Videos"] = Path.Combine(userProfile, "Videos"),
                ["Audios"] = Path.Combine(userProfile, "Music"),
                ["Planilhas"] = Path.Combine(userProfile, "Documents", "Planilhas"),
                ["Compactados"] = Path.Combine(downloads, "Compactados"),
                ["Executaveis"] = Path.Combine(downloads, "Programas"),
                ["Outros"] = Path.Combine(userProfile, "Documents", "Outros"),
                ["Codigo"] = Path.Combine(userProfile, "Source", "Repos"),
                ["3D"] = Path.Combine(userProfile, "3D Models"),
                ["Ebooks"] = Path.Combine(userProfile, "Documents", "Ebooks"),
                ["Fontes"] = Path.Combine(userProfile, "Fonts"),
                ["Torrents"] = Path.Combine(downloads, "Torrents"),
                ["Legendas"] = Path.Combine(downloads, "Legendas"),
                ["Virtualizacao"] = Path.Combine(userProfile, "Virtual Machines")
            };
        }

        public void PreencherCaminhosPadraoSeNecessario()
        {
            if (CaminhosPersonalizados == null || CaminhosPersonalizados.Count == 0)
            {
                CaminhosPersonalizados = ObterCaminhosPadrao();
            }
        }

        public ServiceConfig Clone()
        {
            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                WriteIndented = true
            });
            return JsonSerializer.Deserialize<ServiceConfig>(json);
        }
    }
}
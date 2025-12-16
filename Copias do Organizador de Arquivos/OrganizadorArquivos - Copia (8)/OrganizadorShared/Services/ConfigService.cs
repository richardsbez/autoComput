// Arquivo: Services/ConfigService.cs
using OrganizadorShared.Models;
using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace OrganizadorControl.Services
{
    public class ConfigService
    {
        private const string CONFIG_PATH = @"C:\AutoComput\OrganizadorArquivos\config.json";

        public static async Task<ServiceConfig> CarregarConfiguracaoAsync()
        {
            try
            {
                if (!File.Exists(CONFIG_PATH))
                    return await CriarConfiguracaoPadraoAsync();

                var json = await File.ReadAllTextAsync(CONFIG_PATH);
                var config = JsonSerializer.Deserialize<ServiceConfig>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                config?.NormalizarCaminhos();
                return config ?? new ServiceConfig();
            }
            catch (Exception ex)
            {
                // Log do erro
                return await CriarConfiguracaoPadraoAsync();
            }
        }

        public static async Task<bool> SalvarConfiguracaoAsync(ServiceConfig config)
        {
            try
            {
                config.NormalizarCaminhos();

                var directory = Path.GetDirectoryName(CONFIG_PATH);
                if (!Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };

                var json = JsonSerializer.Serialize(config, options);

                // Salvar em arquivo temporário primeiro
                var tempPath = CONFIG_PATH + ".tmp";
                await File.WriteAllTextAsync(tempPath, json);

                // Substituir o original
                if (File.Exists(CONFIG_PATH))
                    File.Delete(CONFIG_PATH);

                File.Move(tempPath, CONFIG_PATH);

                return true;
            }
            catch (Exception ex)
            {
                // Log do erro
                return false;
            }
        }

        private static async Task<ServiceConfig> CriarConfiguracaoPadraoAsync()
        {
            var config = new ServiceConfig
            {
                PastaAlvo = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"),
                IntervaloMinutos = 5,
                CaminhosPersonalizados = ObterCaminhosPadrao()
            };

            await SalvarConfiguracaoAsync(config);
            return config;
        }

        private static Dictionary<string, string> ObterCaminhosPadrao()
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
    }
}
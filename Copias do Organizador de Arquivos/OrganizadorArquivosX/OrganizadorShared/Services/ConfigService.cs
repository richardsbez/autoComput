// Arquivo: Services/ConfigService.cs
using OrganizadorShared.Models;
using System;
using System.Collections.Generic;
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

                if (string.IsNullOrWhiteSpace(json))
                    return await CriarConfiguracaoPadraoAsync();

                var config = JsonSerializer.Deserialize<ServiceConfig>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (config == null)
                    return await CriarConfiguracaoPadraoAsync();

                config.NormalizarCaminhos();
                return config;
            }
            catch (JsonException)
            {
                // Arquivo JSON corrompido, recriar configuração padrão
                return await CriarConfiguracaoPadraoAsync();
            }
            catch (IOException)
            {
                // Erro de I/O, retornar configuração padrão sem salvar
                return new ServiceConfig
                {
                    PastaAlvo = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"),
                    IntervaloMinutos = 5,
                    CaminhosPersonalizados = ObterCaminhosPadrao()
                };
            }
            catch (UnauthorizedAccessException)
            {
                // Sem permissão de acesso
                throw new InvalidOperationException("Sem permissão para acessar o arquivo de configuração.", null);
            }
        }

        public static async Task<bool> SalvarConfiguracaoAsync(ServiceConfig config)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            try
            {
                config.NormalizarCaminhos();

                var directory = Path.GetDirectoryName(CONFIG_PATH);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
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

                // Substituir o original atomicamente
                File.Replace(tempPath, CONFIG_PATH, null);

                return true;
            }
            catch (Exception)
            {
                // Limpar arquivo temporário se existir
                var tempPath = CONFIG_PATH + ".tmp";
                if (File.Exists(tempPath))
                {
                    try { File.Delete(tempPath); } catch { /* Ignorar erro de limpeza */ }
                }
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
                ["Apresentacoes"] = Path.Combine(userProfile, "Documents", "Apresentacoes"),
                ["Videos"] = Path.Combine(userProfile, "Videos"),
                ["Audios"] = Path.Combine(userProfile, "Music"),
                ["Compactados"] = Path.Combine(userProfile, "Downloads", "Compactados"),
                ["Executaveis"] = Path.Combine(userProfile, "Downloads", "Programas"),
                ["Codigo"] = Path.Combine(userProfile, "codes"),
                ["3D Models"] = Path.Combine(userProfile, "3D Models"),
                ["Ebooks"] = Path.Combine(userProfile, "Documents", "Ebooks"),
                ["Font"] = Path.Combine(userProfile, "Documents", "Font"),
                ["Torrents"] = Path.Combine(userProfile, "Torrents"),
                ["Legendas"] = Path.Combine(userProfile, "Documents", "Legendas"),
                ["Virtualizacao"] = Path.Combine(userProfile, "Virtualizacao"),
                ["BancoDados"] = Path.Combine(userProfile, "BancoDados"),
            };
        }
    }
}
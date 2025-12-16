// ConfigService.cs - Melhorado com locks e retry
using OrganizadorShared.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace OrganizadorShared.Services
{
    public static class ConfigService
    {
        public const string CONFIG_PATH = @"C:\AutoComput\OrganizadorArquivos\config.json"; //
        private static readonly SemaphoreSlim _fileLock = new(1, 1);

        public static async Task<ServiceConfig> CarregarConfiguracaoAsync()
        {
            await _fileLock.WaitAsync();
            try
            {
                if (!File.Exists(CONFIG_PATH))
                {
                    Debug.WriteLine("⚠️ Config não existe, criando padrão...");
                    return await CriarConfiguracaoPadraoAsync();
                }

                // Tenta ler com retry em caso de arquivo bloqueado
                for (int i = 0; i < 3; i++)
                {
                    try
                    {
                        using var stream = new FileStream(CONFIG_PATH, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                        var config = await JsonSerializer.DeserializeAsync<ServiceConfig>(stream, new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true,
                            AllowTrailingCommas = true,
                            ReadCommentHandling = JsonCommentHandling.Skip
                        });

                        if (config == null)
                        {
                            Debug.WriteLine("⚠️ Config deserializada como null");
                            return await CriarConfiguracaoPadraoAsync();
                        }

                        config.NormalizarCaminhos();

                        // Valida
                        var erros = config.Validar();
                        if (erros.Count > 0)
                        {
                            Debug.WriteLine($"⚠️ Config inválida: {string.Join(", ", erros)}");
                            return await CriarConfiguracaoPadraoAsync();
                        }

                        Debug.WriteLine("✓ Config carregada com sucesso");
                        return config;
                    }
                    catch (IOException) when (i < 2)
                    {
                        Debug.WriteLine($"⏳ Arquivo ocupado, tentativa {i + 1}/3");
                        await Task.Delay(500);
                    }
                }

                Debug.WriteLine("❌ Falha ao carregar após 3 tentativas");
                return await CriarConfiguracaoPadraoAsync();
            }
            catch (JsonException ex)
            {
                Debug.WriteLine($"❌ JSON inválido: {ex.Message}");

                // Faz backup do arquivo corrompido
                try
                {
                    var backupPath = $"{CONFIG_PATH}.corrupt.{DateTime.Now:yyyyMMddHHmmss}.bak";
                    File.Copy(CONFIG_PATH, backupPath, true);
                    Debug.WriteLine($"💾 Backup criado: {backupPath}");
                }
                catch { }

                return await CriarConfiguracaoPadraoAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Erro inesperado: {ex.Message}");
                return await CriarConfiguracaoPadraoAsync();
            }
            finally
            {
                _fileLock.Release();
            }
        }

        public static async Task<bool> SalvarConfiguracaoAsync(ServiceConfig config)
        {
            await _fileLock.WaitAsync();
            try
            {
                // Normaliza e valida ANTES de salvar
                config.NormalizarCaminhos();

                var erros = config.Validar();
                if (erros.Count > 0)
                {
                    Debug.WriteLine($"❌ Validação falhou: {string.Join(", ", erros)}");
                    return false;
                }

                // Garante que o diretório existe
                var directory = Path.GetDirectoryName(CONFIG_PATH);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                    Debug.WriteLine($"📁 Diretório criado: {directory}");
                }

                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                };

                var json = JsonSerializer.Serialize(config, options);

                // ✅ Estratégia de salvamento seguro com arquivo temporário
                var tempPath = CONFIG_PATH + ".tmp";
                var backupPath = CONFIG_PATH + ".bak";

                // 1. Escreve no temporário
                await File.WriteAllTextAsync(tempPath, json);
                Debug.WriteLine($"💾 Temp salvo: {tempPath}");

                // 2. Faz backup do original (se existir)
                if (File.Exists(CONFIG_PATH))
                {
                    if (File.Exists(backupPath))
                        File.Delete(backupPath);

                    File.Move(CONFIG_PATH, backupPath);
                    Debug.WriteLine($"💾 Backup criado: {backupPath}");
                }

                // 3. Move o temporário para o local final
                File.Move(tempPath, CONFIG_PATH);
                Debug.WriteLine($"✓ Config salva: {CONFIG_PATH}");

                // 4. Aguarda um pouco para o FileSystemWatcher processar
                await Task.Delay(500);

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Erro ao salvar: {ex.Message}");
                return false;
            }
            finally
            {
                _fileLock.Release();
            }
        }

        private static async Task<ServiceConfig> CriarConfiguracaoPadraoAsync()
        {
            Debug.WriteLine("🔧 Criando configuração padrão...");

            var config = new ServiceConfig
            {
                NomeDoServico = "Organizador de Arquivos",
                PastaAlvo = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"),
                IntervaloMinutos = 5,
                MaxDegreeOfParallelism = 4,
                CaminhosPersonalizados = ObterCaminhosPadrao(),
                LimparPastasVazias = false,
                VerboseLogging = false
            };

            config.NormalizarCaminhos();

            // Tenta salvar
            var salvou = await SalvarConfiguracaoAsync(config);
            if (salvou)
            {
                Debug.WriteLine("✓ Config padrão criada e salva");
            }
            else
            {
                Debug.WriteLine("⚠️ Config padrão criada mas não foi salva");
            }

            return config;
        }

        private static Dictionary<string, string> ObterCaminhosPadrao()
        {
            var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return new Dictionary<string, string>
            {
                ["Imagens"] = Path.Combine(userProfile, "Pictures"),
                ["Documentos"] = Path.Combine(userProfile, "Documents"),
                ["Videos"] = Path.Combine(userProfile, "Videos"),
                ["Audios"] = Path.Combine(userProfile, "Music"),
                ["Planilhas"] = Path.Combine(userProfile, "Documents", "Planilhas"),
                ["Compactados"] = Path.Combine(userProfile, "Downloads", "Compactados"),
                ["Executaveis"] = Path.Combine(userProfile, "Downloads", "Programas"),
                ["Outros"] = Path.Combine(userProfile, "Documents", "Outros")
            };
        }

        // ✅ NOVO: Método para verificar se o serviço está respondendo
        public static async Task<bool> VerificarServicoRespondendoAsync()
        {
            try
            {
                if (!File.Exists(CONFIG_PATH))
                    return false;

                // Verifica a data de última modificação do arquivo de log
                var logPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "OrganizadorArquivos", "Logs");

                if (!Directory.Exists(logPath))
                    return false;

                var logFiles = Directory.GetFiles(logPath, "*.log");
                if (logFiles.Length == 0)
                    return false;

                var ultimoLog = new FileInfo(logFiles[0]);
                var minutosDesdeUltimaEscrita = (DateTime.Now - ultimoLog.LastWriteTime).TotalMinutes;

                // Se o log foi atualizado nos últimos 10 minutos, o serviço está ativo
                return minutosDesdeUltimaEscrita <= 10;
            }
            catch
            {
                return false;
            }
        }

        // ✅ NOVO: Força o serviço a recarregar criando um arquivo de sinalização
        public static async Task SinalizarRecarregamentoAsync()
        {
            try
            {
                var signalPath = Path.Combine(
                    Path.GetDirectoryName(CONFIG_PATH) ?? "",
                    ".reload_signal");

                await File.WriteAllTextAsync(signalPath, DateTime.Now.ToString("O"));
                Debug.WriteLine($"📡 Sinal de reload enviado: {signalPath}");

                // Aguarda um pouco
                await Task.Delay(1000);

                // Remove o arquivo de sinal
                if (File.Exists(signalPath))
                    File.Delete(signalPath);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"⚠️ Não foi possível sinalizar reload: {ex.Message}");
            }
        }
    }
}
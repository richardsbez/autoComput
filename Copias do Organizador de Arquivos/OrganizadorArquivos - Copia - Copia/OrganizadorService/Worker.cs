using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace OrganizadorService
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private ServiceConfig _config;
        private readonly string _configPath = @"C:\OrganizadorDeArquivos\config.json";

        public Worker(ILogger<Worker> logger)
        {
            _logger = logger;
            LoadConfig();
        }

        private void LoadConfig()
        {
            if (File.Exists(_configPath))
            {
                string json = File.ReadAllText(_configPath);
                _config = JsonSerializer.Deserialize<ServiceConfig>(json);
            }
            else
            {
                _config = new ServiceConfig { PastaAlvo = @"C:\Users\senna\Downloads", IntervaloMinutos = 5 };
                File.WriteAllText(_configPath, JsonSerializer.Serialize(_config));
            }
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    OrganizarArquivos();
                    _logger.LogInformation("Arquivos organizados em: {time}", DateTimeOffset.Now);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erro ao organizar arquivos");
                }

                // Recarrega configuração antes de esperar
                LoadConfig();

                await Task.Delay(TimeSpan.FromMinutes(_config.IntervaloMinutos), stoppingToken);
            }
        }

        private void OrganizarArquivos()
        {
            if (!Directory.Exists(_config.PastaAlvo)) return;

            var arquivos = Directory.GetFiles(_config.PastaAlvo);
            foreach (var arquivo in arquivos)
            {
                string extensao = Path.GetExtension(arquivo).TrimStart('.').ToLower();
                if (string.IsNullOrEmpty(extensao)) extensao = "outros";

                string categoria = ObterCategoria(extensao);

                // Usa caminho personalizado se existir, senão cria subpasta na PastaAlvo
                string pastaDestino;
                if (_config.CaminhosPersonalizados != null &&
                    _config.CaminhosPersonalizados.ContainsKey(categoria))
                {
                    pastaDestino = _config.CaminhosPersonalizados[categoria];
                }
                else
                {
                    pastaDestino = Path.Combine(_config.PastaAlvo, categoria);
                }

                Directory.CreateDirectory(pastaDestino);

                string nomeArquivo = Path.GetFileName(arquivo);
                string destino = Path.Combine(pastaDestino, nomeArquivo);

                if (!File.Exists(destino))
                    File.Move(arquivo, destino);
            }
        }
        private string ObterCategoria(string extensao)
        {
            if (new[] { "jpg", "jpeg", "png", "gif", "bmp", "svg", "webp", "ico" }.Contains(extensao))
                return "Imagens";

            if (new[] { "doc", "docx", "pdf", "txt", "odt", "rtf" }.Contains(extensao))
                return "Documentos";

            if (new[] { "xls", "xlsx", "csv", "ods" }.Contains(extensao))
                return "Planilhas";

            if (new[] { "mp4", "avi", "mkv", "mov", "wmv", "flv", "webm" }.Contains(extensao))
                return "Videos";

            if (new[] { "mp3", "wav", "flac", "aac", "ogg", "wma" }.Contains(extensao))
                return "Audios";

            if (new[] { "zip", "rar", "7z", "tar", "gz" }.Contains(extensao))
                return "Compactados";

            if (new[] { "exe", "msi", "bat", "sh" }.Contains(extensao))
                return "Executaveis";

            return "Outros";
        }

    }

    public class ServiceConfig
    {
        public string PastaAlvo { get; set; }
        public int IntervaloMinutos { get; set; }
        public Dictionary<string, string> CaminhosPersonalizados { get; set; }

    }
}

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OrganizadorService;
using System.IO;
using System.ComponentModel.DataAnnotations;
using OrganizadorShared.Models; // ✅ Adicionar
using OrganizadorShared.Services;
try
{
    var builder = Host.CreateApplicationBuilder(args);

    // 🔧 Caminho do config.json
    string configPath = Path.Combine(
        "C:\\AutoComput\\OrganizadorArquivos",
        "config.json"
    );

    // 📁 Garante que o diretório exists
    var configDir = Path.GetDirectoryName(configPath);
    if (!Directory.Exists(configDir))
    {
        Directory.CreateDirectory(configDir);
        Console.WriteLine($"✓ Diretório criado: {configDir}");
    }

    // ⚠️ Validar e criar config padrão se não existir
    if (!File.Exists(configPath))
    {
        Console.WriteLine($"⚠️ Arquivo de configuração não encontrado: {configPath}");
        Console.WriteLine("📝 Criando configuração padrão...");

        var defaultConfig = new OrganizadorShared.Models.ServiceConfig
        {
            NomeDoServico = "Organizador de Arquivos",
            PastaAlvo = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + "\\Downloads",
            IntervaloMinutos = 5,
            MaxDegreeOfParallelism = 0,
            LogDirectory = Path.Combine(configDir, "Logs"),
            ConfigFilePath = configPath,
            LimparPastasVazias = false,
            VerboseLogging = false
        };

        defaultConfig.Normalizar();
        var errors = defaultConfig.Validar();

        if (errors.Count > 0)
        {
            Console.Error.WriteLine("❌ Erros na configuração padrão:");
            foreach (var erro in errors)
                Console.Error.WriteLine($"  • {erro}");
            throw new InvalidOperationException("Não foi possível criar configuração padrão válida");
        }

        await SaveConfigToFileAsync(defaultConfig, configPath);
    }

    // 📊 Configura o carregamento do JSON com reload automático
    builder.Configuration
        .AddJsonFile(configPath, optional: false, reloadOnChange: true);

    // @ Injeta o ServiceConfig com validação  
    builder.Services.Configure<OrganizadorShared.Models.ServiceConfig>(options =>
    {
        // Carrega diretamente da seção raiz (sem namespace)  
        builder.Configuration.Bind(options);

        // Normaliza valores  
        options.NormalizarCaminhos();

        // Valida  
        var validationErrors = options.Validar();
        if (validationErrors.Count > 0)
        {
            throw new System.ComponentModel.DataAnnotations.ValidationException(
                $"Configuração inválida:\n" +
                string.Join("\n", validationErrors.Select(e => $"  • {e}"))
            );
        }
    });

    // 🪟 Registra como Windows Service
    builder.Services.AddWindowsService(options =>
    {
        options.ServiceName = "OrganizadorArquivos";
    });

    // 👷 Registra o Worker
    builder.Services.AddHostedService<Worker>();

    // 🏗️ Build e executa
    IHost host = builder.Build();

    var logger = host.Services.GetRequiredService<ILogger<Program>>();
    logger.LogInformation("🚀 Aplicação iniciando...");

    await host.RunAsync();
}
catch (ValidationException vex)
{
    Console.Error.WriteLine($"❌ Erro de validação:\n{vex.Message}");
    Environment.Exit(1);
}
catch (Exception ex)
{
    Console.Error.WriteLine($"❌ Erro crítico: {ex.Message}");
    Console.Error.WriteLine($"Stack: {ex.StackTrace}");
    Environment.Exit(1);
}

// Função auxiliar para salvar config padrão
static async Task SaveConfigToFileAsync(OrganizadorShared.Models.ServiceConfig config, string path)
{
    try
    {
        var options = new System.Text.Json.JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
        };

        await using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        await System.Text.Json.JsonSerializer.SerializeAsync(fs, config, options);
        await fs.FlushAsync();
        Console.WriteLine($"✓ Configuração padrão salva em: {path}");
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"❌ Falha ao salvar configuração: {ex.Message}");
        throw;
    }
}
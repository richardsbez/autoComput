// Arquivo: Shared/LoggerService.cs
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace OrganizadorShared
{
    public static class LoggerService
    {
        private static ILogger _logger;

        public static void Initialize(ILogger logger)
        {
            _logger = logger;
        }

        public static void LogInformation(string message)
        {
            _logger?.LogInformation(message);
            Debug.WriteLine($"[INFO] {message}");
        }

        public static void LogError(string message, Exception ex = null)
        {
            _logger?.LogError(ex, message);
            Debug.WriteLine($"[ERROR] {message}");
        }
    }
}
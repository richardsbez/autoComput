using Microsoft.Extensions.Logging;
using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace OrganizadorShared.Utilities
{
    public interface ILoggerService
    {
        void LogInformation(string message, [CallerMemberName] string caller = "");
        void LogWarning(string message, [CallerMemberName] string caller = "");
        void LogError(string message, Exception ex = null, [CallerMemberName] string caller = "");
        void LogDebug(string message, [CallerMemberName] string caller = "");
        void LogCritical(string message, Exception ex = null, [CallerMemberName] string caller = "");
    }

    public class LoggerService : ILoggerService
    {
        private readonly ILogger _logger;
        private readonly string _categoryName;

        public LoggerService(ILogger logger, string categoryName = "OrganizadorArquivos")
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _categoryName = categoryName;
        }

        public void LogInformation(string message, [CallerMemberName] string caller = "")
        {
            var formattedMessage = FormatMessage(message, caller);
            _logger.LogInformation(formattedMessage);
            Debug.WriteLine($"[INFO] {formattedMessage}");
        }

        public void LogWarning(string message, [CallerMemberName] string caller = "")
        {
            var formattedMessage = FormatMessage(message, caller);
            _logger.LogWarning(formattedMessage);
            Debug.WriteLine($"[WARN] {formattedMessage}");
        }

        public void LogError(string message, Exception ex = null, [CallerMemberName] string caller = "")
        {
            var formattedMessage = FormatMessage(message, caller);
            _logger.LogError(ex, formattedMessage);
            Debug.WriteLine($"[ERROR] {formattedMessage}{(ex != null ? $"\n{ex}" : "")}");
        }

        public void LogDebug(string message, [CallerMemberName] string caller = "")
        {
            var formattedMessage = FormatMessage(message, caller);
            _logger.LogDebug(formattedMessage);
            Debug.WriteLine($"[DEBUG] {formattedMessage}");
        }

        public void LogCritical(string message, Exception ex = null, [CallerMemberName] string caller = "")
        {
            var formattedMessage = FormatMessage(message, caller);
            _logger.LogCritical(ex, formattedMessage);
            Debug.WriteLine($"[CRITICAL] {formattedMessage}{(ex != null ? $"\n{ex}" : "")}");
        }

        private string FormatMessage(string message, string caller)
        {
            return $"[{_categoryName}.{caller}] {message}";
        }
    }
}
using Microsoft.Extensions.Logging;

namespace CatDot.Core
{
    public static class Log
    {
        private static ILoggerFactory _factory;
        private static ILogger _logger;

        public static void Initialize(ILoggerFactory factory = null)
        {
            _factory = factory ?? Microsoft.Extensions.Logging.LoggerFactory.Create(builder =>
            {
                builder.AddConsole();
                builder.SetMinimumLevel(LogLevel.Information);
            });
            _logger = _factory.CreateLogger("CatDot");
        }

        public static ILogger<T> GetLogger<T>() where T : class
        {
            if (_factory == null) throw new System.InvalidOperationException("Logger not initialized");
            return _factory.CreateLogger<T>();
        }

        public static ILogger GetLogger(string category)
        {
            if (_factory == null) throw new System.InvalidOperationException("Logger not initialized");
            return _factory.CreateLogger(category);
        }

        public static void Information(string message)
        {
            if (_logger != null) _logger.LogInformation(message);
        }

        public static void Warning(string message)
        {
            if (_logger != null) _logger.LogWarning(message);
        }

        public static void Error(string message, System.Exception ex = null)
        {
            if (_logger != null)
            {
                if (ex != null)
                    _logger.LogError(ex, message);
                else
                    _logger.LogError(message);
            }
        }

        public static void Debug(string message)
        {
            if (_logger != null) _logger.LogDebug(message);
        }

        public static void Trace(string message)
        {
            if (_logger != null) _logger.LogTrace(message);
        }
    }
}

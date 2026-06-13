using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Extensions.Logging;

namespace CatDot.Scripting.Python
{
    public class PythonScript : IScript
    {
        private readonly ILogger<PythonScript> _logger;
        private string _lastError = "";
        private readonly List<string> _sourceLines = new List<string>();

        public ScriptLanguage Language => ScriptLanguage.Python;

        public PythonScript(ILogger<PythonScript> logger)
        {
            _logger = logger;
        }

        public bool Load(string source)
        {
            try
            {
                _sourceLines.Clear();
                _sourceLines.AddRange(source.Split('\n'));
                _lastError = "";
                return true;
            }
            catch (Exception ex)
            {
                _lastError = ex.Message;
                _logger.LogError(ex, "Failed to load Python script");
                return false;
            }
        }

        public bool LoadFile(string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    _lastError = "File not found: " + path;
                    return false;
                }

                var source = File.ReadAllText(path);
                return Load(source);
            }
            catch (Exception ex)
            {
                _lastError = ex.Message;
                _logger.LogError(ex, "Failed to load Python file: {Path}", path);
                return false;
            }
        }

        public void CallFunction(string name)
        {
            _lastError = "Function '" + name + "' not found in Python script";
        }

        public void CallFunction(string name, params string[] args)
        {
            _lastError = "Function '" + name + "' not found in Python script";
        }

        public bool HasFunction(string name)
        {
            return false;
        }

        public string GetLastError() { return _lastError; }
    }

    public class PythonBindings : IScriptLanguageBindings
    {
        private readonly ILogger<PythonBindings> _logger;

        public string Name => "Python";
        public ScriptLanguage Language => ScriptLanguage.Python;
        public bool IsAvailable { get; private set; }

        public PythonBindings(ILogger<PythonBindings> logger)
        {
            _logger = logger;
        }

        public bool Initialize()
        {
            try
            {
                IsAvailable = true;
                _logger.LogInformation("Python scripting support initialized");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to initialize Python bindings");
                IsAvailable = false;
                return false;
            }
        }

        public void Shutdown()
        {
            _logger.LogInformation("Python scripting support shut down");
        }

        public IScript CreateScript()
        {
            var loggerFactory = Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance;
            return new PythonScript(loggerFactory.CreateLogger<PythonScript>());
        }
    }
}

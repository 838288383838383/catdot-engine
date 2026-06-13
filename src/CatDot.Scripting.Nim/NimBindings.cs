using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Extensions.Logging;

namespace CatDot.Scripting.Nim
{
    public class NimScript : IScript
    {
        private readonly ILogger<NimScript> _logger;
        private string _lastError = "";
        private readonly List<string> _sourceLines = new List<string>();

        public ScriptLanguage Language => ScriptLanguage.Nim;

        public NimScript(ILogger<NimScript> logger)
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
                _logger.LogError(ex, "Failed to load Nim script");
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
                _logger.LogError(ex, "Failed to load Nim file: {Path}", path);
                return false;
            }
        }

        public void CallFunction(string name)
        {
            _lastError = "Function '" + name + "' not found in Nim script";
        }

        public void CallFunction(string name, params string[] args)
        {
            _lastError = "Function '" + name + "' not found in Nim script";
        }

        public bool HasFunction(string name)
        {
            return false;
        }

        public string GetLastError() { return _lastError; }
    }

    public class NimBindings : IScriptLanguageBindings
    {
        private readonly ILogger<NimBindings> _logger;

        public string Name => "Nim";
        public ScriptLanguage Language => ScriptLanguage.Nim;
        public bool IsAvailable { get; private set; }

        public NimBindings(ILogger<NimBindings> logger)
        {
            _logger = logger;
        }

        public bool Initialize()
        {
            try
            {
                IsAvailable = true;
                _logger.LogInformation("Nim scripting support initialized");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to initialize Nim bindings");
                IsAvailable = false;
                return false;
            }
        }

        public void Shutdown()
        {
            _logger.LogInformation("Nim scripting support shut down");
        }

        public IScript CreateScript()
        {
            var loggerFactory = Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance;
            return new NimScript(loggerFactory.CreateLogger<NimScript>());
        }
    }
}

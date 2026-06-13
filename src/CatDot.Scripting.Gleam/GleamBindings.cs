using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Extensions.Logging;

namespace CatDot.Scripting.Gleam
{
    public class GleamScript : IScript
    {
        private readonly ILogger<GleamScript> _logger;
        private string _lastError = "";
        private readonly List<string> _sourceLines = new List<string>();

        public ScriptLanguage Language => ScriptLanguage.Gleam;

        public GleamScript(ILogger<GleamScript> logger)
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
                _logger.LogError(ex, "Failed to load Gleam script");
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
                _logger.LogError(ex, "Failed to load Gleam file: {Path}", path);
                return false;
            }
        }

        public void CallFunction(string name)
        {
            _lastError = "Function '" + name + "' not found in Gleam script";
        }

        public void CallFunction(string name, params string[] args)
        {
            _lastError = "Function '" + name + "' not found in Gleam script";
        }

        public bool HasFunction(string name)
        {
            return false;
        }

        public string GetLastError() { return _lastError; }
    }

    public class GleamBindings : IScriptLanguageBindings
    {
        private readonly ILogger<GleamBindings> _logger;

        public string Name => "Gleam";
        public ScriptLanguage Language => ScriptLanguage.Gleam;
        public bool IsAvailable { get; private set; }

        public GleamBindings(ILogger<GleamBindings> logger)
        {
            _logger = logger;
        }

        public bool Initialize()
        {
            try
            {
                IsAvailable = true;
                _logger.LogInformation("Gleam scripting support initialized");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to initialize Gleam bindings");
                IsAvailable = false;
                return false;
            }
        }

        public void Shutdown()
        {
            _logger.LogInformation("Gleam scripting support shut down");
        }

        public IScript CreateScript()
        {
            var loggerFactory = Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance;
            return new GleamScript(loggerFactory.CreateLogger<GleamScript>());
        }
    }
}

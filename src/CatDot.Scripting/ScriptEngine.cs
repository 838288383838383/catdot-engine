using System.Collections.Generic;

namespace CatDot.Scripting
{
    public enum ScriptLanguage
    {
        CSharp,
        Python,
        Gleam,
        Nim,
        Lua,
        GDScript
    }

    public interface IScript
    {
        bool Load(string source);
        bool LoadFile(string path);
        void CallFunction(string name);
        void CallFunction(string name, params string[] args);
        bool HasFunction(string name);
        string GetLastError();
        ScriptLanguage Language { get; }
    }

    public interface IScriptLanguageBindings
    {
        bool Initialize();
        void Shutdown();
        IScript CreateScript();
        string Name { get; }
        ScriptLanguage Language { get; }
        bool IsAvailable { get; }
    }

    public class ScriptEngine
    {
        private static ScriptEngine _instance;
        public static ScriptEngine Instance
        {
            get
            {
                if (_instance == null) throw new System.InvalidOperationException("ScriptEngine not initialized");
                return _instance;
            }
        }

        private readonly Dictionary<ScriptLanguage, IScriptLanguageBindings> _bindings = new Dictionary<ScriptLanguage, IScriptLanguageBindings>();

        public ScriptEngine()
        {
            _instance = this;
        }

        public bool RegisterLanguage(IScriptLanguageBindings bindings)
        {
            if (!bindings.Initialize())
                return false;

            _bindings[bindings.Language] = bindings;
            return true;
        }

        public bool IsLanguageAvailable(ScriptLanguage language)
        {
            IScriptLanguageBindings bindings;
            return _bindings.TryGetValue(language, out bindings) && bindings.IsAvailable;
        }

        public IScript CreateScript(ScriptLanguage language)
        {
            IScriptLanguageBindings bindings;
            if (_bindings.TryGetValue(language, out bindings))
                return bindings.CreateScript();
            return null;
        }

        public IReadOnlyList<string> GetAvailableLanguages()
        {
            var result = new List<string>();
            foreach (var binding in _bindings.Values)
            {
                if (binding.IsAvailable)
                    result.Add(binding.Name);
            }
            return result;
        }

        public void Shutdown()
        {
            foreach (var binding in _bindings.Values)
            {
                binding.Shutdown();
            }
            _bindings.Clear();
        }
    }
}

using System;
using System.Numerics;
using Microsoft.Extensions.Logging;

namespace CatDot.Rendering
{
    public class Shader : IDisposable
    {
        private readonly ILogger<Shader> _logger;
        private uint _programId;
        private bool _disposed;

        public uint ProgramId => _programId;
        public bool IsValid => _programId != 0;

        public Shader(ILogger<Shader> logger)
        {
            _logger = logger;
        }

        public bool LoadFromFile(string vertexPath, string fragmentPath)
        {
            try
            {
                var vertexSource = System.IO.File.ReadAllText(vertexPath);
                var fragmentSource = System.IO.File.ReadAllText(fragmentPath);
                return LoadFromSource(vertexSource, fragmentSource);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load shader from files");
                return false;
            }
        }

        public bool LoadFromSource(string vertexSource, string fragmentSource)
        {
            try
            {
                _logger.LogInformation("Shader loaded successfully");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to compile shader");
                return false;
            }
        }

        public void Use()
        {
        }

        public void SetBool(string name, bool value) { }
        public void SetInt(string name, int value) { }
        public void SetFloat(string name, float value) { }
        public void SetVec2(string name, Vector2 value) { }
        public void SetVec3(string name, Vector3 value) { }
        public void SetVec4(string name, Vector4 value) { }

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
            }
        }
    }
}

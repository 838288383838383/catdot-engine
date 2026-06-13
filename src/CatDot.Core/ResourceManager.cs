using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.IO;
using System;

namespace CatDot.Core
{
    public enum ResourceType
    {
        Texture,
        Shader,
        Audio,
        Script,
        Scene,
        Model,
        Material,
        Font,
        Animation
    }

    public abstract class Resource
    {
        public string Path { get; set; } = "";
        public ResourceType Type { get; protected set; }
        public bool IsLoaded { get; protected set; }

        public abstract bool Load();
        public abstract void Unload();
    }

    public class TextureResource : Resource
    {
        private readonly ILogger _logger;
        private int _width;
        private int _height;

        public int Width => _width;
        public int Height => _height;

        public TextureResource(ILogger logger)
        {
            _logger = logger;
            Type = ResourceType.Texture;
        }

        public override bool Load()
        {
            try
            {
                IsLoaded = true;
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load texture: {Path}", Path);
                return false;
            }
        }

        public override void Unload()
        {
            IsLoaded = false;
        }
    }

    public class AudioClipResource : Resource
    {
        private readonly ILogger _logger;

        public AudioClipResource(ILogger logger)
        {
            _logger = logger;
            Type = ResourceType.Audio;
        }

        public override bool Load()
        {
            try
            {
                IsLoaded = true;
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load audio: {Path}", Path);
                return false;
            }
        }

        public override void Unload()
        {
            IsLoaded = false;
        }
    }

    public class ScriptResource : Resource
    {
        private readonly ILogger _logger;
        private string _source = "";

        public string Source => _source;

        public ScriptResource(ILogger logger)
        {
            _logger = logger;
            Type = ResourceType.Script;
        }

        public override bool Load()
        {
            try
            {
                _source = File.ReadAllText(Path);
                IsLoaded = true;
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load script: {Path}", Path);
                return false;
            }
        }

        public override void Unload()
        {
            _source = "";
            IsLoaded = false;
        }
    }

    public class ResourceManager
    {
        private static ResourceManager _instance;
        public static ResourceManager Instance
        {
            get
            {
                if (_instance == null) throw new System.InvalidOperationException("ResourceManager not initialized");
                return _instance;
            }
        }

        private readonly ILogger<ResourceManager> _logger;
        private readonly Dictionary<string, Resource> _resources = new Dictionary<string, Resource>();
        private readonly Dictionary<string, Type> _resourceTypes = new Dictionary<string, Type>();
        private string _resourcesPath = "Resources";

        public ResourceManager(ILogger<ResourceManager> logger)
        {
            _logger = logger;
            _instance = this;
        }

        public void Initialize(string resourcesPath = "Resources")
        {
            _resourcesPath = resourcesPath;
            Directory.CreateDirectory(_resourcesPath);
            _logger.LogInformation("ResourceManager initialized with path: {Path}", _resourcesPath);
        }

        public void RegisterResourceType(string extension, Type resourceType)
        {
            _resourceTypes[extension] = resourceType;
        }

        public T Load<T>(string path) where T : Resource, new()
        {
            var fullPath = System.IO.Path.Combine(_resourcesPath, path);

            Resource existing;
            if (_resources.TryGetValue(fullPath, out existing) && existing is T typedExisting)
            {
                return typedExisting;
            }

            var resource = new T();
            resource.Path = fullPath;
            if (resource.Load())
            {
                _resources[fullPath] = resource;
                return resource;
            }

            return null;
        }

        public Resource Load(string path)
        {
            var extension = System.IO.Path.GetExtension(path).ToLower();

            Type resourceType;
            if (_resourceTypes.TryGetValue(extension, out resourceType))
            {
                var resource = (Resource)Activator.CreateInstance(resourceType);
                resource.Path = System.IO.Path.Combine(_resourcesPath, path);

                if (resource.Load())
                {
                    _resources[resource.Path] = resource;
                    return resource;
                }
            }

            _logger.LogWarning("No resource type registered for extension: {Extension}", extension);
            return null;
        }

        public void Unload(string path)
        {
            var fullPath = System.IO.Path.Combine(_resourcesPath, path);
            Resource resource;
            if (_resources.TryGetValue(fullPath, out resource))
            {
                resource.Unload();
                _resources.Remove(fullPath);
            }
        }

        public void UnloadAll()
        {
            foreach (var resource in _resources.Values)
            {
                resource.Unload();
            }
            _resources.Clear();
        }

        public T Get<T>(string path) where T : Resource
        {
            var fullPath = System.IO.Path.Combine(_resourcesPath, path);
            Resource resource;
            if (_resources.TryGetValue(fullPath, out resource))
            {
                return resource as T;
            }
            return null;
        }

        public bool Exists(string path)
        {
            var fullPath = System.IO.Path.Combine(_resourcesPath, path);
            return _resources.ContainsKey(fullPath);
        }
    }
}

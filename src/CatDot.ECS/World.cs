using System;
using System.Collections.Generic;
using System.Linq;

namespace CatDot.ECS
{
    public class World
    {
        private uint _nextEntityId = 1;
        private readonly HashSet<uint> _entities = new HashSet<uint>();
        private readonly Dictionary<Type, Dictionary<uint, Component>> _components = new Dictionary<Type, Dictionary<uint, Component>>();

        public uint EntityCount => (uint)_entities.Count;

        public Entity CreateEntity()
        {
            var entity = new Entity(_nextEntityId++, this);
            _entities.Add(entity.Id);
            return entity;
        }

        public void DestroyEntity(Entity entity)
        {
            if (!entity.IsValid || !_entities.Contains(entity.Id))
                return;

            foreach (var componentDict in _components.Values)
            {
                Component component;
                if (componentDict.TryGetValue(entity.Id, out component))
                {
                    component.OnDestroy();
                    componentDict.Remove(entity.Id);
                }
            }

            _entities.Remove(entity.Id);
        }

        public T AddComponent<T>(Entity entity, params object[] args) where T : Component, new()
        {
            var type = typeof(T);
            if (!_components.ContainsKey(type))
                _components[type] = new Dictionary<uint, Component>();

            var component = (T)Activator.CreateInstance(type, args);
            component.Entity = entity;
            component.World = this;
            component.Initialize();

            _components[type][entity.Id] = component;
            return component;
        }

        public T GetComponent<T>(Entity entity) where T : Component
        {
            var type = typeof(T);
            Dictionary<uint, Component> componentDict;
            if (_components.TryGetValue(type, out componentDict))
            {
                Component component;
                if (componentDict.TryGetValue(entity.Id, out component))
                    return (T)component;
            }
            return null;
        }

        public bool HasComponent<T>(Entity entity) where T : Component
        {
            var type = typeof(T);
            Dictionary<uint, Component> componentDict;
            if (_components.TryGetValue(type, out componentDict))
            {
                return componentDict.ContainsKey(entity.Id);
            }
            return false;
        }

        public void RemoveComponent<T>(Entity entity) where T : Component
        {
            var type = typeof(T);
            Dictionary<uint, Component> componentDict;
            if (_components.TryGetValue(type, out componentDict))
            {
                Component component;
                if (componentDict.TryGetValue(entity.Id, out component))
                {
                    component.OnDestroy();
                    componentDict.Remove(entity.Id);
                }
            }
        }

        public IEnumerable<Entity> GetEntitiesWith<T>() where T : Component
        {
            var type = typeof(T);
            Dictionary<uint, Component> componentDict;
            if (!_components.TryGetValue(type, out componentDict))
                return Enumerable.Empty<Entity>();

            return componentDict.Keys.Select(id => new Entity(id, this));
        }

        public void Update(float deltaTime)
        {
            foreach (var componentDict in _components.Values)
            {
                foreach (var component in componentDict.Values)
                {
                    component.Update(deltaTime);
                }
            }
        }

        public void Render()
        {
            foreach (var componentDict in _components.Values)
            {
                foreach (var component in componentDict.Values)
                {
                    component.Render();
                }
            }
        }

        public void Clear()
        {
            var entities = _entities.Select(id => new Entity(id, this)).ToList();
            foreach (var entity in entities)
            {
                DestroyEntity(entity);
            }
            _entities.Clear();
            _components.Clear();
        }
    }
}

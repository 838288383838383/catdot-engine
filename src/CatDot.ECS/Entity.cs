namespace CatDot.ECS
{
    public abstract class Component
    {
        public Entity Entity { get; internal set; } = Entity.Invalid;
        public World World { get; internal set; }

        public virtual void Initialize() { }
        public virtual void Update(float deltaTime) { }
        public virtual void Render() { }
        public virtual void OnDestroy() { }
    }

    public class Entity : System.IEquatable<Entity>
    {
        public static readonly Entity Invalid = new Entity(0, null);

        public uint Id { get; }
        public World World { get; }
        public bool IsValid => Id != 0 && World != null;

        internal Entity(uint id, World world)
        {
            Id = id;
            World = world;
        }

        public T AddComponent<T>(params object[] args) where T : Component, new()
        {
            return World.AddComponent<T>(this, args);
        }

        public T GetComponent<T>() where T : Component
        {
            return World.GetComponent<T>(this);
        }

        public bool HasComponent<T>() where T : Component
        {
            return World.HasComponent<T>(this);
        }

        public void RemoveComponent<T>() where T : Component
        {
            World.RemoveComponent<T>(this);
        }

        public void Destroy()
        {
            World.DestroyEntity(this);
        }

        public bool Equals(Entity other)
        {
            if (other == null) return false;
            return Id == other.Id && World == other.World;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as Entity);
        }

        public override int GetHashCode()
        {
            return System.HashCode.Combine(Id, World);
        }

        public static bool operator ==(Entity left, Entity right)
        {
            if (left is null && right is null) return true;
            if (left is null || right is null) return false;
            return left.Id == right.Id;
        }

        public static bool operator !=(Entity left, Entity right)
        {
            return !(left == right);
        }
    }
}

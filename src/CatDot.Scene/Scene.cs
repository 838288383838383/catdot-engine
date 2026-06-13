using CatDot.ECS;

namespace CatDot.Scene
{
    public class Scene
    {
        private string _name;
        private readonly Node _root;
        private readonly World _world;

        public string Name
        {
            get => _name;
            set => _name = value;
        }

        public Node Root => _root;
        public World World => _world;

        public Scene(string name = "Untitled")
        {
            _name = name;
            _world = new World();
            _root = new Node("Root");
        }

        public Node CreateNode(string name = "Node")
        {
            var node = new Node(name);
            node.Entity = _world.CreateEntity();
            _root.AddChild(node);
            return node;
        }

        public Node FindNode(string name)
        {
            return _root.FindChildRecursive(name);
        }

        public void RemoveNode(Node node)
        {
            if (node == _root) return;

            node.Parent?.RemoveChild(node);

            if (node.Entity.IsValid)
                node.Entity.Destroy();
        }

        public void Update(float deltaTime)
        {
            _world.Update(deltaTime);
            _root.Update(deltaTime);
        }

        public void Render()
        {
            _world.Render();
            _root.Render();
        }

        public void Clear()
        {
            _world.Clear();
        }
    }
}

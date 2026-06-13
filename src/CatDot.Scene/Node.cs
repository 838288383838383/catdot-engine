using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using CatDot.ECS;

namespace CatDot.Scene
{
    public class Node
    {
        private string _name;
        private Node _parent;
        private readonly List<Node> _children = new List<Node>();
        private bool _active = true;

        public string Name
        {
            get => _name;
            set => _name = value;
        }

        public Node Parent => _parent;
        public IReadOnlyList<Node> Children => _children;
        public bool Active
        {
            get => _active && (_parent == null || _parent.Active);
            set => _active = value;
        }

        public Entity Entity { get; internal set; }

        public Vector3 LocalPosition { get; set; } = Vector3.Zero;
        public Vector3 LocalRotation { get; set; } = Vector3.Zero;
        public Vector3 LocalScale { get; set; } = Vector3.One;

        public Vector3 WorldPosition
        {
            get
            {
                var position = LocalPosition;
                var current = _parent;
                while (current != null)
                {
                    position += current.LocalPosition;
                    current = current._parent;
                }
                return position;
            }
        }

        public Matrix4x4 LocalMatrix
        {
            get
            {
                var matrix = Matrix4x4.Identity;
                matrix *= Matrix4x4.CreateScale(LocalScale);
                matrix *= Matrix4x4.CreateRotationX(LocalRotation.X);
                matrix *= Matrix4x4.CreateRotationY(LocalRotation.Y);
                matrix *= Matrix4x4.CreateRotationZ(LocalRotation.Z);
                matrix *= Matrix4x4.CreateTranslation(LocalPosition);
                return matrix;
            }
        }

        public Matrix4x4 WorldMatrix
        {
            get
            {
                var local = LocalMatrix;
                return _parent != null ? local * _parent.WorldMatrix : local;
            }
        }

        public Node(string name = "Node")
        {
            _name = name;
            Entity = Entity.Invalid;
        }

        public Node AddChild(Node child)
        {
            if (child._parent != null)
                child._parent.RemoveChild(child);

            child._parent = this;
            _children.Add(child);
            return child;
        }

        public void RemoveChild(Node child)
        {
            if (child._parent == this)
            {
                child._parent = null;
                _children.Remove(child);
            }
        }

        public Node FindChild(string name)
        {
            return _children.FirstOrDefault(c => c.Name == name);
        }

        public Node FindChildRecursive(string name)
        {
            var result = FindChild(name);
            if (result != null) return result;

            foreach (var child in _children)
            {
                result = child.FindChildRecursive(name);
                if (result != null) return result;
            }
            return null;
        }

        public void Update(float deltaTime)
        {
            if (!Active) return;

            foreach (var child in _children)
            {
                child.Update(deltaTime);
            }
        }

        public void Render()
        {
            if (!Active) return;

            foreach (var child in _children)
            {
                child.Render();
            }
        }
    }
}

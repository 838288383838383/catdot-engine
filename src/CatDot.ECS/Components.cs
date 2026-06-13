using System.Numerics;

namespace CatDot.ECS
{
    public class TransformComponent : Component
    {
        public Vector3 Position { get; set; } = Vector3.Zero;
        public Vector3 Rotation { get; set; } = Vector3.Zero;
        public Vector3 Scale { get; set; } = Vector3.One;

        public Matrix4x4 LocalMatrix
        {
            get
            {
                var matrix = Matrix4x4.Identity;
                matrix *= Matrix4x4.CreateScale(Scale);
                matrix *= Matrix4x4.CreateRotationX(Rotation.X);
                matrix *= Matrix4x4.CreateRotationY(Rotation.Y);
                matrix *= Matrix4x4.CreateRotationZ(Rotation.Z);
                matrix *= Matrix4x4.CreateTranslation(Position);
                return matrix;
            }
        }

        public void Translate(Vector3 translation)
        {
            Position += translation;
        }

        public void Rotate(Vector3 rotation)
        {
            Rotation = new Vector3(
                Rotation.X + rotation.X,
                Rotation.Y + rotation.Y,
                Rotation.Z + rotation.Z
            );
        }

        public void LookAt(Vector3 target)
        {
            var direction = Vector3.Normalize(target - Position);
            var yaw = (float)System.Math.Atan2(direction.X, direction.Z);
            var pitch = (float)System.Math.Asin(-direction.Y);
            Rotation = new Vector3(pitch, yaw, Rotation.Z);
        }
    }

    public class SpriteComponent : Component
    {
        public string TexturePath { get; set; } = "";
        public Vector4 Color { get; set; } = Vector4.One;
        public float Width { get; set; } = 1.0f;
        public float Height { get; set; } = 1.0f;
        public int SortingOrder { get; set; } = 0;
        public bool Visible { get; set; } = true;

        public override void Render()
        {
        }
    }

    public class CameraComponent : Component
    {
        public enum ProjectionType
        {
            Perspective,
            Orthographic
        }

        public ProjectionType Projection { get; set; } = ProjectionType.Perspective;
        public float FieldOfView { get; set; } = 60.0f;
        public float NearPlane { get; set; } = 0.1f;
        public float FarPlane { get; set; } = 1000.0f;
        public float Size { get; set; } = 5.0f;
        public bool IsMainCamera { get; set; } = true;
        public Vector4 ClearColor { get; set; } = new Vector4(0.1f, 0.1f, 0.15f, 1.0f);

        public Matrix4x4 ViewMatrix => Matrix4x4.Identity;
    }

    public class RigidbodyComponent : Component
    {
        public enum BodyType
        {
            Dynamic,
            Static,
            Kinematic
        }

        public BodyType Type { get; set; } = BodyType.Dynamic;
        public float Mass { get; set; } = 1.0f;
        public float GravityScale { get; set; } = 1.0f;
        public Vector3 Velocity { get; set; } = Vector3.Zero;
        public Vector3 AngularVelocity { get; set; } = Vector3.Zero;
        public float Drag { get; set; } = 0.0f;
        public float AngularDrag { get; set; } = 0.05f;
        public bool UseGravity { get; set; } = true;
        public bool IsKinematic { get; set; } = false;

        public override void Update(float deltaTime)
        {
            if (Type == BodyType.Dynamic && !IsKinematic)
            {
                if (UseGravity)
                    Velocity += new Vector3(0, -9.81f * GravityScale, 0) * deltaTime;

                Velocity *= (1 - Drag * deltaTime);
                AngularVelocity *= (1 - AngularDrag * deltaTime);

                var transform = Entity.GetComponent<TransformComponent>();
                if (transform != null)
                {
                    transform.Translate(Velocity * deltaTime);
                    transform.Rotate(AngularVelocity * deltaTime);
                }
            }
        }

        public void ApplyForce(Vector3 force)
        {
            if (Type == BodyType.Dynamic && !IsKinematic)
                Velocity += force / Mass;
        }

        public void ApplyImpulse(Vector3 impulse)
        {
            if (Type == BodyType.Dynamic && !IsKinematic)
                Velocity += impulse / Mass;
        }
    }
}

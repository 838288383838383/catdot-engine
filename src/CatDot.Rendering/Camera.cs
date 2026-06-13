using System;
using System.Numerics;

namespace CatDot.Rendering
{
    public static class MathHelper
    {
        public static float DegreesToRadians(float degrees)
        {
            return degrees * MathF.PI / 180.0f;
        }

        public static float RadiansToDegrees(float radians)
        {
            return radians * 180.0f / MathF.PI;
        }
    }

    public class Camera
    {
        public enum ProjectionType
        {
            Perspective,
            Orthographic
        }

        public ProjectionType Projection { get; set; } = ProjectionType.Perspective;
        public Vector3 Position { get; set; } = new Vector3(0, 0, 5);
        public Vector3 Target { get; set; } = Vector3.Zero;
        public Vector3 Up { get; set; } = Vector3.UnitY;

        public float FieldOfView { get; set; } = 60.0f;
        public float NearPlane { get; set; } = 0.1f;
        public float FarPlane { get; set; } = 1000.0f;
        public float Size { get; set; } = 5.0f;

        public float AspectRatio { get; set; } = 16.0f / 9.0f;

        public Matrix4x4 ViewMatrix
        {
            get
            {
                return Matrix4x4.CreateLookAt(Position, Target, Up);
            }
        }

        public Matrix4x4 ProjectionMatrix
        {
            get
            {
                if (Projection == ProjectionType.Perspective)
                {
                    return Matrix4x4.CreatePerspectiveFieldOfView(
                        MathHelper.DegreesToRadians(FieldOfView),
                        AspectRatio,
                        NearPlane,
                        FarPlane);
                }
                else
                {
                    var halfWidth = Size * AspectRatio;
                    var halfHeight = Size;
                    return Matrix4x4.CreateOrthographic(halfWidth * 2, halfHeight * 2, NearPlane, FarPlane);
                }
            }
        }

        public Matrix4x4 ViewProjectionMatrix => ViewMatrix * ProjectionMatrix;

        public void LookAt(Vector3 target)
        {
            Target = target;
        }

        public void Move(Vector3 offset)
        {
            Position += offset;
            Target += offset;
        }
    }
}

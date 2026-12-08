using System.Numerics;

namespace RobotArm.Core.Kinematics
{
    public readonly struct EndEffectorPose
    {
        public Vector3 Position { get; }
        public Quaternion Rotation { get; }
        public Matrix4x4 WorldTransform { get; }

        public EndEffectorPose(Matrix4x4 worldTransform)
        {
            WorldTransform = worldTransform;
            Position = worldTransform.Translation;
            Rotation = Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(worldTransform));
        }
    }
}

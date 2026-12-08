using System.Numerics;

namespace RobotArm.Core.Model
{
    /// <summary>Slides linearly along its local axis. Value is stored in meters.</summary>
    public class PrismaticJoint : JointBase
    {
        public PrismaticJoint(
            string id,
            Vector3 axis,
            float minMeters,
            float maxMeters,
            float initialMeters = 0f)
            : base(id, axis, minMeters, maxMeters, initialMeters)
        {
        }

        public override Matrix4x4 GetLocalTransform()
        {
            return Matrix4x4.CreateTranslation(Axis * CurrentValue);
        }

        public override bool IsRotational => false;

        public override bool TryGetStep(
            Vector3 pivot, Vector3 worldAxis, Vector3 currentPoint, Vector3 desiredPoint, out float step)
        {
            step = Vector3.Dot(desiredPoint - currentPoint, worldAxis);
            return true;
        }
    }
}

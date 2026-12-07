using System;
using System.Numerics;

namespace RobotArm.Core.Model
{
    /// <summary>Rotates around its local axis. Value is stored in degrees.</summary>
    public class RevoluteJoint : JointBase
    {
        private const float DegToRad = MathF.PI / 180f;

        public RevoluteJoint(
            string id,
            Vector3 axis,
            float minDegrees,
            float maxDegrees,
            float initialDegrees = 0f)
            : base(id, axis, minDegrees, maxDegrees, initialDegrees)
        {
        }

        public override Matrix4x4 GetLocalTransform()
        {
            return Matrix4x4.CreateFromAxisAngle(Axis, CurrentValue * DegToRad);
        }
    }
}

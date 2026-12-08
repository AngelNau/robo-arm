using System;
using System.Numerics;

namespace RobotArm.Core.Model
{
    /// <summary>Rotates around its local axis. Value is stored in degrees.</summary>
    public class RevoluteJoint : JointBase
    {
        private const float DegToRad = MathF.PI / 180f;
        private const float RadToDeg = 180f / MathF.PI;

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

        public override bool IsRotational => true;

        public override bool TryGetStep(
            Vector3 pivot, Vector3 worldAxis, Vector3 currentPoint, Vector3 desiredPoint, out float step)
        {
            Vector3 toCurrent = currentPoint - pivot;
            Vector3 toDesired = desiredPoint - pivot;

            // Only the parts perpendicular to the axis can be changed by rotating.
            Vector3 u = toCurrent - Vector3.Dot(toCurrent, worldAxis) * worldAxis;
            Vector3 v = toDesired - Vector3.Dot(toDesired, worldAxis) * worldAxis;

            if (u.LengthSquared() < 1e-8f || v.LengthSquared() < 1e-8f)
            {
                step = 0f;
                return false;
            }

            u = Vector3.Normalize(u);
            v = Vector3.Normalize(v);

            float cosAngle = Vector3.Dot(u, v);
            float sinAngle = Vector3.Dot(Vector3.Cross(u, v), worldAxis);

            step = MathF.Atan2(sinAngle, cosAngle) * RadToDeg;
            return true;
        }
    }
}

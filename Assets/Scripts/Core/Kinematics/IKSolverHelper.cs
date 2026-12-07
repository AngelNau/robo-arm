using System;
using System.Collections.Generic;
using System.Numerics;
using RobotArm.Core.Interfaces;
using RobotArm.Core.Model;

namespace RobotArm.Core.Kinematics
{
    internal static class IKSolverHelper
    {
        private const float RadToDeg = 180f / MathF.PI;

        public static Vector3 GetWorldAxis(IJoint joint, Matrix4x4 parentWorld)
        {
            return Vector3.Normalize(Vector3.TransformNormal(joint.Axis, parentWorld));
        }

        public static bool TryComputeRevoluteDeltaDegrees(
            Vector3 pivot,
            Vector3 worldAxis,
            Vector3 currentPoint,
            Vector3 desiredPoint,
            out float deltaDegrees)
        {
            Vector3 toCurrent = currentPoint - pivot;
            Vector3 toDesired = desiredPoint - pivot;

            Vector3 u = toCurrent - Vector3.Dot(toCurrent, worldAxis) * worldAxis;
            Vector3 v = toDesired - Vector3.Dot(toDesired, worldAxis) * worldAxis;

            float uLenSq = u.LengthSquared();
            float vLenSq = v.LengthSquared();
            if (uLenSq < 1e-8f || vLenSq < 1e-8f)
            {
                deltaDegrees = 0f;
                return false;
            }

            u /= MathF.Sqrt(uLenSq);
            v /= MathF.Sqrt(vLenSq);

            float cosAngle = Clamp(Vector3.Dot(u, v), -1f, 1f);
            float sinAngle = Vector3.Dot(Vector3.Cross(u, v), worldAxis);

            deltaDegrees = MathF.Atan2(sinAngle, cosAngle) * RadToDeg;
            return true;
        }

        public static float ApplyJointUpdate(
            IArmComponent node,
            Matrix4x4 parentWorld,
            float delta,
            float maxStep = float.MaxValue)
        {
            IJoint joint = node.Joint;
            float before = joint.CurrentValue;
            float clampedDelta = Clamp(delta, -maxStep, maxStep);
            joint.SetValue(before + clampedDelta);

            float applied = MathF.Abs(joint.CurrentValue - before);
            if (applied > 1e-7f)
                node.UpdateWorldTransform(parentWorld);

            return applied;
        }

        public static float[] SnapshotJointValues(IReadOnlyList<IArmComponent> chain)
        {
            var values = new float[chain.Count];
            for (int i = 0; i < chain.Count; i++)
                values[i] = chain[i].Joint != null ? chain[i].Joint.CurrentValue : 0f;
            return values;
        }

        public static void RestoreJointValues(
            IReadOnlyList<IArmComponent> chain,
            float[] values,
            Matrix4x4 baseTransform)
        {
            for (int i = 0; i < chain.Count; i++)
                chain[i].Joint?.SetValue(values[i]);

            chain[0].UpdateWorldTransform(baseTransform);
        }

        /// <summary>Breaks out of straight-arm/plane-perpendicular kinematic singularities.</summary>
        public static bool TryNudgeSingularity(
            IReadOnlyList<IArmComponent> chain,
            Matrix4x4 baseTransform,
            float nudgeDegrees = 5f)
        {
            for (int i = 0; i < chain.Count; i++)
            {
                if (chain[i].Joint is RevoluteJoint revolute)
                {
                    float before = revolute.CurrentValue;
                    float candidate = before + nudgeDegrees <= revolute.MaxLimit
                        ? before + nudgeDegrees
                        : before - nudgeDegrees;

                    revolute.SetValue(candidate);
                    if (MathF.Abs(revolute.CurrentValue - before) > 1e-4f)
                    {
                        chain[0].UpdateWorldTransform(baseTransform);
                        return true;
                    }
                }
            }
            return false;
        }

        public static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}

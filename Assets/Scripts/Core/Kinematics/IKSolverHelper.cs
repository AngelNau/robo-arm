using System;
using System.Collections.Generic;
using System.Numerics;
using RobotArm.Core.Interfaces;
using RobotArm.Core.Model;

namespace RobotArm.Core.Kinematics
{
    internal static class IKSolverHelper
    {
        public static Vector3 GetWorldAxis(IJoint joint, Matrix4x4 parentWorld)
        {
            return Vector3.Normalize(Vector3.TransformNormal(joint.Axis, parentWorld));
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
                IJoint joint = chain[i].Joint;
                if (joint != null && joint.IsRotational)
                {
                    float before = joint.CurrentValue;
                    float candidate = before + nudgeDegrees <= joint.MaxLimit
                        ? before + nudgeDegrees
                        : before - nudgeDegrees;

                    joint.SetValue(candidate);
                    if (MathF.Abs(joint.CurrentValue - before) > 1e-4f)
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

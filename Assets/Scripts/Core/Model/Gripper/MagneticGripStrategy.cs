using System;

namespace RobotArm.Core.Model.Gripper
{
    public class MagneticGripStrategy : IGripStrategy
    {
        public string Name => "Magnetic";
        public float MaxPayloadKg { get; }
        public float CloseDuration { get; }
        public float OpenDuration { get; }
        public float MaxOpeningMeters => 0f;

        public MagneticGripStrategy(
            float maxPayloadKg = 8f,
            float closeDuration = 0.05f,
            float openDuration = 0.05f)
        {
            if (maxPayloadKg <= 0f)
                throw new ArgumentOutOfRangeException(nameof(maxPayloadKg));

            MaxPayloadKg = maxPayloadKg;
            CloseDuration = MathF.Max(0f, closeDuration);
            OpenDuration = MathF.Max(0f, openDuration);
        }

        public bool CanGrip(GrippableObject target, out string failureReason)
        {
            if (target == null)
            {
                failureReason = "No target object detected.";
                return false;
            }
            if (!target.IsFerromagnetic)
            {
                failureReason = $"Magnetic gripper cannot hold non-ferromagnetic object '{target.Id}'.";
                return false;
            }
            if (target.MassKg > MaxPayloadKg)
            {
                failureReason = $"Object '{target.Id}' ({target.MassKg:F2}kg) exceeds magnetic holding force ({MaxPayloadKg:F2}kg).";
                return false;
            }

            failureReason = null;
            return true;
        }
    }
}
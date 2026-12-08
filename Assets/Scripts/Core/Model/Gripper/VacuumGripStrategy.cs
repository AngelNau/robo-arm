using System;

namespace RobotArm.Core.Model.Gripper
{
    public class VacuumGripStrategy : IGripStrategy
    {
        public string Name => "Vacuum";
        public float MaxPayloadKg { get; }
        public float CloseDuration { get; }
        public float OpenDuration { get; }
        public float MaxOpeningMeters => 0f;

        public VacuumGripStrategy(
            float maxPayloadKg = 3f,
            float closeDuration = 0.25f,
            float openDuration = 0.15f)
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
            if (!target.HasSmoothSurface)
            {
                failureReason = $"Vacuum gripper cannot seal on porous/rough object '{target.Id}'.";
                return false;
            }
            if (target.MassKg > MaxPayloadKg)
            {
                failureReason = $"Object '{target.Id}' ({target.MassKg:F2}kg) exceeds vacuum suction limit ({MaxPayloadKg:F2}kg).";
                return false;
            }

            failureReason = null;
            return true;
        }
    }
}

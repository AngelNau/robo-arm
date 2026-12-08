using System;

namespace RobotArm.Core.Model.Gripper
{
    public class ParallelGripStrategy : IGripStrategy
    {
        public string Name => "Parallel";
        public float MaxPayloadKg { get; }
        public float MinWidthMeters { get; }
        public float MaxWidthMeters { get; }
        public float CloseDuration { get; }
        public float OpenDuration { get; }
        public float MaxOpeningMeters => MaxWidthMeters;

        public ParallelGripStrategy(
            float maxPayloadKg = 5f,
            float minWidthMeters = 0.02f,
            float maxWidthMeters = 0.35f,
            float closeDuration = 0.4f,
            float openDuration = 0.4f)
        {
            if (maxPayloadKg <= 0f)
                throw new ArgumentOutOfRangeException(nameof(maxPayloadKg));
            if (minWidthMeters < 0f || maxWidthMeters < minWidthMeters)
                throw new ArgumentException("Invalid jaw width range.");

            MaxPayloadKg = maxPayloadKg;
            MinWidthMeters = minWidthMeters;
            MaxWidthMeters = maxWidthMeters;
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
            if (target.MassKg > MaxPayloadKg)
            {
                failureReason = $"Object '{target.Id}' ({target.MassKg:F2}kg) exceeds max payload ({MaxPayloadKg:F2}kg).";
                return false;
            }
            if (target.WidthMeters < MinWidthMeters || target.WidthMeters > MaxWidthMeters)
            {
                failureReason = $"Object '{target.Id}' width ({target.WidthMeters:F2}m) is outside jaw range [{MinWidthMeters:F2}m, {MaxWidthMeters:F2}m].";
                return false;
            }

            failureReason = null;
            return true;
        }
    }
}

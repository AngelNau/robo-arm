namespace RobotArm.Core.Model.Gripper
{
    public interface IGripStrategy
    {
        string Name { get; }
        float MaxPayloadKg { get; }
        float CloseDuration { get; }
        float OpenDuration { get; }

        /// <summary>Widest distance between the jaws in meters, or 0 if the gripper has no jaws.</summary>
        float MaxOpeningMeters { get; }

        bool CanGrip(GrippableObject target, out string failureReason);
    }
}
namespace RobotArm.Core.Model.Gripper
{
    public interface IGripStrategy
    {
        string Name { get; }
        float MaxPayloadKg { get; }
        float CloseDuration { get; }
        float OpenDuration { get; }

        bool CanGrip(GrippableObject target, out string failureReason);
    }
}
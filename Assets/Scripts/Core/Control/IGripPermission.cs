namespace RobotArm.Core.Control
{
    /// <summary>Decides whether the gripper may close right now.</summary>
    public interface IGripPermission
    {
        bool IsGripAllowed { get; }
    }
}

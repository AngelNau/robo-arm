namespace RobotArm.Core.Interfaces
{
    public enum GripperState
    {
        Open,
        Closing,
        Holding,
        Opening
    }

    public interface IGripper
    {
        string Id { get; }
        GripperState State { get; }
        bool IsHoldingObject { get; }

        void Open();
        void Close();
        void Update(float dt);
    }
}

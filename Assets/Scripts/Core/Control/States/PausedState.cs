namespace RobotArm.Core.Control
{
    internal class PausedState : StoppedState
    {
        public override ArmStateId Id => ArmStateId.Paused;
    }
}

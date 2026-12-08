namespace RobotArm.Core.Control
{
    internal class IdleState : StoppedState
    {
        public override ArmStateId Id => ArmStateId.Idle;
    }
}

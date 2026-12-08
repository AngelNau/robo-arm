namespace RobotArm.Core.Control
{
    /// <summary>Ignores everything until the emergency stop is reset.</summary>
    internal class EmergencyStopState : ArmState
    {
        public override ArmStateId Id => ArmStateId.EmergencyStop;
        public override bool AcceptsCommands => false;

        public override void Clear(ArmController arm) { }
        public override void ResetEmergencyStop(ArmController arm) => arm.TransitionTo(new IdleState());
    }
}

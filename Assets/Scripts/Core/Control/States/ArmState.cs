namespace RobotArm.Core.Control
{
    public enum ArmStateId
    {
        Idle,
        Executing,
        Paused,
        EmergencyStop
    }

    /// <summary>
    /// Behaviour of the arm in one state. Requests that make no sense in a state are ignored,
    /// which is the default here.
    /// </summary>
    internal abstract class ArmState
    {
        public abstract ArmStateId Id { get; }
        public virtual bool AcceptsCommands => true;
        public virtual bool AllowsManualControl => false;

        public virtual void Run(ArmController arm) { }
        public virtual void Pause(ArmController arm) { }
        public virtual void Step(ArmController arm) { }
        public virtual void Skip(ArmController arm) { }
        public virtual void Undo(ArmController arm) { }
        public virtual void ResetEmergencyStop(ArmController arm) { }
        public virtual void Update(ArmController arm, float dt) { }

        public virtual void Clear(ArmController arm)
        {
            arm.Scheduler.Clear();
            arm.TransitionTo(new IdleState());
        }
    }
}

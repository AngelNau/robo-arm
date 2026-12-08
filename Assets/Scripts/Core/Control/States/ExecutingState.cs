using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Control
{
    internal class ExecutingState : ArmState
    {
        private readonly bool _singleCommand;

        public override ArmStateId Id => ArmStateId.Executing;

        public ExecutingState(bool singleCommand)
        {
            _singleCommand = singleCommand;
        }

        public override void Pause(ArmController arm) => arm.TransitionTo(new PausedState());

        public override void Update(ArmController arm, float dt)
        {
            CommandStatus result = arm.Scheduler.Advance(dt);

            // An event published by the scheduler may already have changed the state.
            if (!arm.IsIn(this))
                return;

            if (!arm.Scheduler.HasPending)
                arm.TransitionTo(new IdleState());
            else if (result == CommandStatus.Failed || (_singleCommand && result == CommandStatus.Succeeded))
                arm.TransitionTo(new PausedState());
        }
    }
}

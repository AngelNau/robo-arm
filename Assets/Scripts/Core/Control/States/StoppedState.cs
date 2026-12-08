namespace RobotArm.Core.Control
{
    /// <summary>Shared by the states in which the arm stands still and the user may edit the queue.</summary>
    internal abstract class StoppedState : ArmState
    {
        public override bool AllowsManualControl => true;

        public override void Run(ArmController arm) => Start(arm, false);
        public override void Step(ArmController arm) => Start(arm, true);
        public override void Undo(ArmController arm) => arm.Scheduler.UndoLast();

        public override void Skip(ArmController arm)
        {
            arm.Scheduler.Skip();
            if (!arm.Scheduler.HasPending)
                arm.TransitionTo(new IdleState());
        }

        private static void Start(ArmController arm, bool singleCommand)
        {
            if (arm.Scheduler.HasPending)
                arm.TransitionTo(new ExecutingState(singleCommand));
        }
    }
}

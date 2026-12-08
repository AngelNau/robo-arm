using System;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Control
{
    /// <summary>
    /// Starts a gripper action and waits until the gripper reaches the wanted state.
    /// Fails on timeout. The command never calls IGripper.Update; whoever runs the arm does that,
    /// so the gripper is not advanced twice per frame.
    /// </summary>
    public abstract class GripperCommand : CommandBase
    {
        public const float DefaultTimeout = 2f;

        private readonly IRobotArm _arm;
        private readonly float _timeout;
        private bool _wasOpen;

        protected abstract GripperState TargetState { get; }

        protected GripperCommand(IRobotArm arm, float timeout)
        {
            _arm = arm ?? throw new ArgumentNullException(nameof(arm));
            _timeout = RequireNonNegative(timeout, nameof(timeout));
        }

        protected abstract void StartAction(IGripper gripper);

        /// <summary>Return false to make the command fail before the gripper moves.</summary>
        protected virtual bool CanStartAction() => true;

        protected override bool OnStart()
        {
            IGripper gripper = _arm.Gripper;
            if (gripper == null)
                return false;

            _wasOpen = gripper.State == GripperState.Open || gripper.State == GripperState.Opening;
            if (gripper.State == TargetState)
                return true;
            if (!CanStartAction())
                return false;

            StartAction(gripper);
            return true;
        }

        protected override CommandStatus OnTick()
        {
            if (_arm.Gripper.State == TargetState)
                return CommandStatus.Succeeded;

            return Elapsed >= _timeout ? CommandStatus.Failed : CommandStatus.Running;
        }

        protected override void OnUndo()
        {
            IGripper gripper = _arm.Gripper;
            if (gripper == null)
                return;

            bool isOpen = gripper.State == GripperState.Open || gripper.State == GripperState.Opening;
            if (isOpen == _wasOpen)
                return;

            if (_wasOpen)
                gripper.Open();
            else
                gripper.Close();
        }
    }
}

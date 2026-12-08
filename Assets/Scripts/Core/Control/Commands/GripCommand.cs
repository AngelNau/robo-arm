using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Control
{
    /// <summary>
    /// Closes the gripper. Fails if no object is held before the timeout, or immediately if a
    /// grip permission is given and refuses.
    /// </summary>
    public class GripCommand : GripperCommand
    {
        private readonly IGripPermission _permission;

        public override string Name => "Grip";
        protected override GripperState TargetState => GripperState.Holding;

        public GripCommand(IRobotArm arm, float timeout = DefaultTimeout, IGripPermission permission = null)
            : base(arm, timeout)
        {
            _permission = permission;
        }

        protected override bool CanStartAction() => _permission == null || _permission.IsGripAllowed;

        protected override void StartAction(IGripper gripper) => gripper.Close();
    }
}

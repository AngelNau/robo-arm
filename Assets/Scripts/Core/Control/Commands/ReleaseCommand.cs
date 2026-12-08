using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Control
{
    /// <summary>
    /// Opens the gripper. Undo closes it again, but that only picks the object back up
    /// if it is still between the fingers.
    /// </summary>
    public class ReleaseCommand : GripperCommand
    {
        public override string Name => "Release";
        protected override GripperState TargetState => GripperState.Open;

        public ReleaseCommand(IRobotArm arm, float timeout = DefaultTimeout)
            : base(arm, timeout)
        {
        }

        protected override void StartAction(IGripper gripper) => gripper.Open();
    }
}

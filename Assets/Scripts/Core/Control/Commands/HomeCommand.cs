using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Control
{
    /// <summary>Moves all joints back to their home values.</summary>
    public class HomeCommand : JointMotionCommand
    {
        public override string Name => "Home";

        public HomeCommand(IRobotArm arm, float duration = DefaultDuration)
            : base(arm, duration)
        {
        }

        protected override bool ApplyGoalPose()
        {
            Arm.ResetToHome();
            return true;
        }
    }
}

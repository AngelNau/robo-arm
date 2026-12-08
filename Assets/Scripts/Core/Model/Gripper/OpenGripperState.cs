using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Model.Gripper
{
    public class OpenGripperState : IGripperState
    {
        public GripperState StateType => GripperState.Open;

        public void OnEnter(IGripperContext context)
        {
            context.OpenRatio = 1f;
        }

        public void Open(IGripperContext context) { }

        public void Close(IGripperContext context)
        {
            context.TransitionTo(new ClosingGripperState());
        }

        public void Update(IGripperContext context, float dt) { }
    }
}
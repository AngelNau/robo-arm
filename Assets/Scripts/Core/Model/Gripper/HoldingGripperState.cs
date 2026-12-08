using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Model.Gripper
{
    public class HoldingGripperState : IGripperState
    {
        public GripperState StateType => GripperState.Holding;

        public void OnEnter(IGripperContext context)
        {
            context.OpenRatio = 0f;
        }

        public void Open(IGripperContext context)
        {
            context.ReleaseHeldObject();
            context.TransitionTo(new OpeningGripperState());
        }

        public void Close(IGripperContext context) { }

        public void Update(IGripperContext context, float dt) { }
    }
}
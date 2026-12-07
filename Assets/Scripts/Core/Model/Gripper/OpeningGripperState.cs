using System;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Model.Gripper
{
    public class OpeningGripperState : IGripperState
    {
        public GripperState StateType => GripperState.Opening;

        public void OnEnter(IGripperContext context) { }

        public void Open(IGripperContext context) { }

        public void Close(IGripperContext context)
        {
            context.TransitionTo(new ClosingGripperState());
        }

        public void Update(IGripperContext context, float dt)
        {
            float duration = context.Strategy.OpenDuration;
            float step = duration <= 0f ? 1f : dt / duration;
            context.OpenRatio = MathF.Min(1f, context.OpenRatio + step);

            if (context.OpenRatio >= 1f)
            {
                context.TransitionTo(new OpenGripperState());
            }
        }
    }
}
using System;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Model.Gripper
{
    public class ClosingGripperState : IGripperState
    {
        public GripperState StateType => GripperState.Closing;

        public void OnEnter(IGripperContext context) { }

        public void Open(IGripperContext context)
        {
            context.TransitionTo(new OpeningGripperState());
        }

        public void Close(IGripperContext context) { }

        public void Update(IGripperContext context, float dt)
        {
            float duration = context.Strategy.CloseDuration;
            float step = duration <= 0f ? 1f : dt / duration;
            context.OpenRatio = MathF.Max(0f, context.OpenRatio - step);

            if (context.OpenRatio > 0f)
                return;

            if (context.Strategy.CanGrip(context.CandidateObject, out string failureReason))
            {
                context.AttachCandidate();
                context.TransitionTo(new HoldingGripperState());
            }
            else
            {
                context.NotifyGripFailed(failureReason);
                context.TransitionTo(new OpenGripperState());
            }
        }
    }
}
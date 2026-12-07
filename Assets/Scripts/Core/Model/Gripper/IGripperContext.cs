using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Model.Gripper
{
    public interface IGripperContext
    {
        IGripStrategy Strategy { get; }
        GrippableObject CandidateObject { get; }
        GrippableObject HeldObject { get; }
        float OpenRatio { get; set; }

        void AttachCandidate();
        void ReleaseHeldObject();
        void NotifyGripFailed(string reason);
        void TransitionTo(IGripperState nextState);
    }

    public interface IGripperState
    {
        GripperState StateType { get; }
        void OnEnter(IGripperContext context);
        void Open(IGripperContext context);
        void Close(IGripperContext context);
        void Update(IGripperContext context, float dt);
    }
}
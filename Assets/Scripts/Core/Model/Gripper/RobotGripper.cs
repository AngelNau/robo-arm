using System;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Model.Gripper
{
    public class RobotGripper : IGripper, IGripperContext
    {
        private IGripperState _currentState;

        public string Id { get; }
        public IGripStrategy Strategy { get; private set; }
        public GripperState State => _currentState.StateType;
        public GrippableObject CandidateObject { get; private set; }
        public GrippableObject HeldObject { get; private set; }
        public bool IsHoldingObject => HeldObject != null;

        /// <summary>0 = fully closed, 1 = fully open. Used by GripperVisual to animate the jaws.</summary>
        public float OpenRatio { get; private set; } = 1f;
        public string LastFailureReason { get; private set; }

        public event Action<GrippableObject> ObjectGripped;
        public event Action<GrippableObject> ObjectReleased;
        public event Action<string> GripFailed;

        float IGripperContext.OpenRatio
        {
            get => OpenRatio;
            set => OpenRatio = MathF.Max(0f, MathF.Min(1f, value));
        }

        public RobotGripper(string id, IGripStrategy strategy)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Gripper id cannot be empty.", nameof(id));

            Id = id;
            Strategy = strategy ?? throw new ArgumentNullException(nameof(strategy));
            _currentState = new OpenGripperState();
            _currentState.OnEnter(this);
        }

        public void SetStrategy(IGripStrategy newStrategy)
        {
            if (newStrategy == null)
                throw new ArgumentNullException(nameof(newStrategy));
            if (State != GripperState.Open)
                throw new InvalidOperationException("Cannot swap grip strategy while the gripper is not open.");

            Strategy = newStrategy;
        }

        public void SetCandidateObject(GrippableObject candidate)
        {
            CandidateObject = candidate;
        }

        public void Open() => _currentState.Open(this);

        public void Close()
        {
            LastFailureReason = null;
            _currentState.Close(this);
        }

        public void Update(float dt)
        {
            if (dt < 0f)
                throw new ArgumentOutOfRangeException(nameof(dt), "Delta time cannot be negative.");

            _currentState.Update(this, dt);
        }

        void IGripperContext.AttachCandidate()
        {
            HeldObject = CandidateObject;
            LastFailureReason = null;
            ObjectGripped?.Invoke(HeldObject);
        }

        void IGripperContext.ReleaseHeldObject()
        {
            if (HeldObject == null) return;
            GrippableObject released = HeldObject;
            HeldObject = null;
            ObjectReleased?.Invoke(released);
        }

        void IGripperContext.NotifyGripFailed(string reason)
        {
            LastFailureReason = reason;
            GripFailed?.Invoke(reason);
        }

        void IGripperContext.TransitionTo(IGripperState nextState)
        {
            _currentState = nextState ?? throw new ArgumentNullException(nameof(nextState));
            _currentState.OnEnter(this);
        }
    }
}
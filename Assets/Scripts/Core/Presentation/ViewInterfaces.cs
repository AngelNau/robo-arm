using System;
using System.Collections.Generic;
using System.Numerics;
using RobotArm.Core.Control;

namespace RobotArm.Core.Presentation
{
    // The GUI implements these. Views only display data and report user input (MVP).

    public interface IJointPanelView
    {
        event Action<string, float> JointChanged;

        /// <summary>The user wants to queue a move to the joint's current value.</summary>
        event Action<string> RecordRequested;

        void AddJoint(string id, float min, float max);
        void SetJointValue(string id, float value);
        void SetManualControl(bool isAllowed);
    }

    public interface ICommandPanelView
    {
        event Action<Vector3> MoveToRequested;
        event Action<float> WaitRequested;
        event Action GripRequested;
        event Action ReleaseRequested;
        event Action HomeRequested;
        event Action DemoRequested;

        void SetAcceptsCommands(bool isAccepting);
        void SetDemoAvailable(bool isAvailable);
        void ShowError(string message);
    }

    public interface IQueuePanelView
    {
        event Action RunRequested;
        event Action PauseRequested;
        event Action StepRequested;
        event Action SkipRequested;
        event Action ClearRequested;
        event Action UndoRequested;
        event Action EmergencyStopRequested;
        event Action ResetRequested;

        void SetState(ArmStateId state);
        void SetQueue(IReadOnlyList<string> commandNames);
    }

    public interface ISensorPanelView
    {
        void AddSensor(string id, string name);
        void SetSensor(string id, string reading, bool isTriggered);
        void AppendLog(string line);
    }
}

using RobotArm.Core.Control;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Events
{
    // ToString is the text shown in the event log.

    public class CommandStarted : IArmEvent
    {
        public string CommandName { get; }
        public CommandStarted(string commandName) => CommandName = commandName;
        public override string ToString() => $"Started: {CommandName}";
    }

    public class CommandCompleted : IArmEvent
    {
        public string CommandName { get; }
        public CommandCompleted(string commandName) => CommandName = commandName;
        public override string ToString() => $"Completed: {CommandName}";
    }

    public class CommandFailed : IArmEvent
    {
        public string CommandName { get; }
        public CommandFailed(string commandName) => CommandName = commandName;
        public override string ToString() => $"Failed: {CommandName}";
    }

    public class ArmStateChanged : IArmEvent
    {
        public ArmStateId Previous { get; }
        public ArmStateId Current { get; }

        public ArmStateChanged(ArmStateId previous, ArmStateId current)
        {
            Previous = previous;
            Current = current;
        }

        public override string ToString() => $"State: {Previous} -> {Current}";
    }

    public class EmergencyStopTriggered : IArmEvent
    {
        public string Reason { get; }
        public EmergencyStopTriggered(string reason) => Reason = reason;
        public override string ToString() => $"EMERGENCY STOP: {Reason}";
    }
}

using System;
using System.Collections.Generic;
using RobotArm.Core.Events;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Control
{
    /// <summary>
    /// Entry point for controlling the arm. What each call does depends on the current
    /// <see cref="ArmState"/> (State pattern: Context).
    /// </summary>
    public class ArmController
    {
        private readonly IRobotArm _arm;
        private readonly IEventBus _events;
        private ArmState _state = new IdleState();

        internal CommandScheduler Scheduler { get; }

        public ArmStateId State => _state.Id;
        public IReadOnlyList<ICommand> Queue => Scheduler.Pending;
        public bool AcceptsCommands => _state.AcceptsCommands;

        /// <summary>
        /// False while a command is half finished, even when paused: it would jump back to its
        /// own path on resume.
        /// </summary>
        public bool AllowsManualControl => _state.AllowsManualControl && !Scheduler.IsMidCommand;

        public ArmController(IRobotArm arm, CommandScheduler scheduler, IEventBus events)
        {
            _arm = arm ?? throw new ArgumentNullException(nameof(arm));
            Scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
            _events = events ?? throw new ArgumentNullException(nameof(events));
        }

        /// <summary>Returns false if the arm does not accept commands right now.</summary>
        public bool Enqueue(ICommand command)
        {
            if (!AcceptsCommands)
                return false;

            Scheduler.Enqueue(command);
            return true;
        }

        /// <summary>Moves a joint directly. Returns false if manual control is not allowed right now.</summary>
        public bool TrySetJoint(string jointId, float value)
        {
            if (!AllowsManualControl)
                return false;

            _arm.SetJointValue(jointId, value);
            return true;
        }

        /// <summary>Starts the queue, or resumes it when paused.</summary>
        public void Run() => _state.Run(this);

        public void Pause() => _state.Pause(this);

        /// <summary>Runs a single command to its end.</summary>
        public void Step() => _state.Step(this);

        public void Skip() => _state.Skip(this);
        public void Clear() => _state.Clear(this);
        public void Undo() => _state.Undo(this);
        public void ResetEmergencyStop() => _state.ResetEmergencyStop(this);
        public void Update(float dt) => _state.Update(this, dt);

        /// <summary>Stops at once and clears the queue, whatever the arm is doing.</summary>
        public void EmergencyStop(string reason)
        {
            if (State == ArmStateId.EmergencyStop)
                return;

            Scheduler.Clear();
            TransitionTo(new EmergencyStopState());
            _events.Publish(new EmergencyStopTriggered(reason));
        }

        internal bool IsIn(ArmState state) => _state == state;

        internal void TransitionTo(ArmState next)
        {
            ArmStateId previous = State;
            _state = next;
            if (previous != next.Id)
                _events.Publish(new ArmStateChanged(previous, next.Id));
        }
    }
}

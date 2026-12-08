using System;
using System.Collections.Generic;
using RobotArm.Core.Events;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Control
{
    /// <summary>
    /// Runs queued commands one after another and remembers them for undo (Command pattern: Invoker).
    /// Whether it may run at all is decided by the arm state, see <see cref="ArmController"/>.
    /// </summary>
    public class CommandScheduler
    {
        private readonly IEventBus _events;
        private readonly List<ICommand> _pending = new List<ICommand>();
        private readonly Stack<ICommand> _history = new Stack<ICommand>();

        /// <summary>Commands still to finish. The first one is the one being executed.</summary>
        public IReadOnlyList<ICommand> Pending => _pending;

        public bool HasPending => _pending.Count > 0;

        /// <summary>True if the first command has started but not finished.</summary>
        public bool IsMidCommand => HasPending && _pending[0].Status == CommandStatus.Running;

        public CommandScheduler(IEventBus events)
        {
            _events = events ?? throw new ArgumentNullException(nameof(events));
        }

        public void Enqueue(ICommand command)
        {
            if (command == null)
                throw new ArgumentNullException(nameof(command));
            if (command.Status != CommandStatus.NotStarted || _pending.Contains(command))
                throw new ArgumentException("A command object can only be queued once.", nameof(command));

            _pending.Add(command);
        }

        /// <summary>
        /// Advances the first command by dt seconds and returns its status. A failed command is
        /// rolled back and stays first in the queue, so it can be retried or skipped.
        /// </summary>
        public CommandStatus Advance(float dt)
        {
            if (!HasPending)
                return CommandStatus.NotStarted;

            ICommand command = _pending[0];
            if (command.Status == CommandStatus.NotStarted)
            {
                _events.Publish(new CommandStarted(command.Name));

                // A subscriber may have cleared the queue in response.
                if (!HasPending || _pending[0] != command)
                    return CommandStatus.NotStarted;
            }

            if (!command.Execute(dt))
                return CommandStatus.Running;

            if (command.Status == CommandStatus.Failed)
            {
                command.Undo();
                _events.Publish(new CommandFailed(command.Name));
                return CommandStatus.Failed;
            }

            _pending.RemoveAt(0);
            _history.Push(command);
            _events.Publish(new CommandCompleted(command.Name));
            return CommandStatus.Succeeded;
        }

        /// <summary>Drops the first command. The arm stays where it is.</summary>
        public void Skip()
        {
            if (!HasPending)
                return;

            RememberIfStarted();
            _pending.RemoveAt(0);
        }

        /// <summary>Drops all commands. The arm stays where it is.</summary>
        public void Clear()
        {
            RememberIfStarted();
            _pending.Clear();
        }

        /// <summary>Reverts the command in progress, or otherwise the last one that ran.</summary>
        public void UndoLast()
        {
            if (IsMidCommand)
                _pending[0].Undo();
            else if (_history.Count > 0)
                _history.Pop().Undo();
        }

        // An interrupted command has already moved the arm, so undo must still be able to revert it.
        private void RememberIfStarted()
        {
            if (IsMidCommand)
                _history.Push(_pending[0]);
        }
    }
}

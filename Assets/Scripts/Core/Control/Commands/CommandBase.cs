using System;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Control
{
    /// <summary>
    /// Handles the lifecycle shared by all commands (Template Method).
    /// Subclasses only define what happens on start, on each tick and on undo.
    /// </summary>
    public abstract class CommandBase : ICommand
    {
        public abstract string Name { get; }
        public CommandStatus Status { get; private set; } = CommandStatus.NotStarted;

        /// <summary>Seconds executed since the command started.</summary>
        protected float Elapsed { get; private set; }

        private bool IsFinished => Status == CommandStatus.Succeeded || Status == CommandStatus.Failed;

        public bool Execute(float dt)
        {
            RequireNonNegative(dt, nameof(dt));

            if (IsFinished)
                return true;

            if (Status == CommandStatus.NotStarted)
            {
                Status = CommandStatus.Running;
                if (!OnStart())
                {
                    Status = CommandStatus.Failed;
                    return true;
                }
            }

            Elapsed += dt;
            Status = OnTick();
            return IsFinished;
        }

        public void Undo()
        {
            if (Status == CommandStatus.NotStarted)
                return;

            OnUndo();
            Reset();
        }

        public void Reset()
        {
            Status = CommandStatus.NotStarted;
            Elapsed = 0f;
        }

        /// <summary>Runs once before the first tick. Return false if the command cannot be carried out.</summary>
        protected virtual bool OnStart() => true;

        /// <summary>Runs on every Execute call until it returns Succeeded or Failed.</summary>
        protected abstract CommandStatus OnTick();

        protected virtual void OnUndo() { }

        protected static float RequireNonNegative(float value, string paramName)
        {
            if (!float.IsFinite(value) || value < 0f)
                throw new ArgumentOutOfRangeException(paramName, value, "Value must be finite and not negative.");
            return value;
        }
    }
}

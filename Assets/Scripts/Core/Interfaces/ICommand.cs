namespace RobotArm.Core.Interfaces
{
    public enum CommandStatus
    {
        NotStarted,
        Running,
        Succeeded,
        Failed
    }

    public interface ICommand
    {
        string Name { get; }
        CommandStatus Status { get; }

        /// <summary>
        /// Advances the command by dt seconds. Returns true when finished;
        /// check <see cref="Status"/> to see whether it succeeded or failed.
        /// </summary>
        bool Execute(float dt);

        /// <summary>Reverts the command's effect and resets it. Does nothing if it never started.</summary>
        void Undo();

        /// <summary>Makes the command runnable again without touching the arm.</summary>
        void Reset();
    }
}

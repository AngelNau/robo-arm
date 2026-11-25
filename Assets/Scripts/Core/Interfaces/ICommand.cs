namespace RobotArm.Core.Interfaces
{
    public interface ICommand
    {
        string Name { get; }

        /// <summary>Advances the command by dt seconds. Returns true when finished.</summary>
        bool Execute(float dt);

        void Undo();
        void Reset();
    }
}

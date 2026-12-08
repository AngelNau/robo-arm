using System.Globalization;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Control
{
    /// <summary>Does nothing for a number of seconds. There is nothing to undo.</summary>
    public class WaitCommand : CommandBase
    {
        private readonly float _seconds;

        public override string Name => string.Format(CultureInfo.InvariantCulture, "Wait {0:0.##}s", _seconds);

        public WaitCommand(float seconds)
        {
            _seconds = RequireNonNegative(seconds, nameof(seconds));
        }

        protected override CommandStatus OnTick() =>
            Elapsed >= _seconds ? CommandStatus.Succeeded : CommandStatus.Running;
    }
}

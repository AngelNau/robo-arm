using System.Collections.Generic;
using System.Numerics;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Control
{
    /// <summary>The demo: pick an object up at one position and put it down at another.</summary>
    public static class PickAndPlaceScenario
    {
        /// <param name="clearance">How far above the two positions the arm approaches and leaves.</param>
        public static IReadOnlyList<ICommand> Create(
            CommandFactory commands, Vector3 pick, Vector3 place, float clearance)
        {
            Vector3 above = Vector3.UnitY * clearance;

            return new[]
            {
                commands.Release(),
                commands.MoveTo(pick + above),
                commands.MoveTo(pick),
                commands.Grip(),
                commands.MoveTo(pick + above),
                commands.MoveTo(place + above),
                commands.MoveTo(place),
                commands.Release(),
                commands.MoveTo(place + above),
                commands.Home()
            };
        }
    }
}

using System.Numerics;
using RobotArm.Core.Model;

namespace RobotArm.Core.Kinematics
{
    public interface IIKSolver
    {
        string Name { get; }

        IKResult Solve(
            IArmComponent root,
            IArmComponent endEffector,
            Vector3 targetPosition,
            IKSettings settings = null);
    }
}

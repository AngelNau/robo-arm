using RobotArm.Core.Interfaces;
using UnityEngine;

namespace RobotArm.Engine
{
    /// <summary>Provides the arm that <see cref="ArmSystem"/> controls. Derive from this to plug in an arm.</summary>
    public abstract class RobotArmSource : MonoBehaviour
    {
        /// <summary>Called once, before the first update.</summary>
        public abstract IRobotArm CreateArm();
    }
}

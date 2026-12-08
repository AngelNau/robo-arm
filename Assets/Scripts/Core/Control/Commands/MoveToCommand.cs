using System;
using System.Globalization;
using System.Numerics;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Control
{
    /// <summary>Moves the gripper to a position. Fails without moving the arm if the position is unreachable.</summary>
    public class MoveToCommand : JointMotionCommand
    {
        private readonly Vector3 _target;

        public override string Name => string.Format(
            CultureInfo.InvariantCulture, "Move to ({0:0.##}, {1:0.##}, {2:0.##})", _target.X, _target.Y, _target.Z);

        public MoveToCommand(IRobotArm arm, Vector3 target, float duration = DefaultDuration)
            : base(arm, duration)
        {
            if (!float.IsFinite(target.X) || !float.IsFinite(target.Y) || !float.IsFinite(target.Z))
                throw new ArgumentOutOfRangeException(nameof(target), target, "Target must be finite.");

            _target = target;
        }

        protected override bool ApplyGoalPose() => Arm.MoveToTarget(_target);
    }
}

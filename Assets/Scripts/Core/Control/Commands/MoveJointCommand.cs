using System;
using System.Globalization;
using System.Linq;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Control
{
    /// <summary>Moves one joint to a value (degrees or meters). Values beyond a joint limit stop at the limit.</summary>
    public class MoveJointCommand : JointMotionCommand
    {
        private readonly string _jointId;
        private readonly float _targetValue;

        public override string Name =>
            string.Format(CultureInfo.InvariantCulture, "Move {0} to {1:0.##}", _jointId, _targetValue);

        public MoveJointCommand(IRobotArm arm, string jointId, float targetValue, float duration = DefaultDuration)
            : base(arm, duration)
        {
            if (!arm.Joints.Any(joint => joint.Id == jointId))
                throw new ArgumentException($"The arm has no joint with id '{jointId}'.", nameof(jointId));
            if (!float.IsFinite(targetValue))
                throw new ArgumentOutOfRangeException(nameof(targetValue), targetValue, "Value must be finite.");

            _jointId = jointId;
            _targetValue = targetValue;
        }

        protected override bool ApplyGoalPose()
        {
            // The return value only reports a limit hit, which is not a failure here.
            Arm.SetJointValue(_jointId, _targetValue);
            return true;
        }
    }
}

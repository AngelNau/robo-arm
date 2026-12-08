using System;
using System.Collections.Generic;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Control
{
    /// <summary>
    /// Moves joints smoothly from their current values to a goal pose.
    /// IRobotArm applies poses instantly, so the goal is found by applying it, reading the
    /// joint values back and restoring the start pose, all before the first visible movement.
    /// </summary>
    public abstract class JointMotionCommand : CommandBase
    {
        public const float DefaultDuration = 1f;

        private readonly float _duration;
        private float[] _startValues;
        private float[] _goalValues;

        protected IRobotArm Arm { get; }

        protected JointMotionCommand(IRobotArm arm, float duration)
        {
            Arm = arm ?? throw new ArgumentNullException(nameof(arm));
            _duration = RequireNonNegative(duration, nameof(duration));
        }

        /// <summary>Puts the arm into the goal pose instantly. Returns false if the pose is not possible.</summary>
        protected abstract bool ApplyGoalPose();

        protected override bool OnStart()
        {
            _startValues = ReadJointValues();
            bool isPossible = ApplyGoalPose();
            _goalValues = ReadJointValues();
            ApplyInterpolated(0f);
            return isPossible;
        }

        protected override CommandStatus OnTick()
        {
            float progress = Elapsed >= _duration ? 1f : Elapsed / _duration;
            ApplyInterpolated(progress);
            return progress >= 1f ? CommandStatus.Succeeded : CommandStatus.Running;
        }

        protected override void OnUndo() => ApplyInterpolated(0f);

        private float[] ReadJointValues()
        {
            IReadOnlyList<IJoint> joints = Arm.Joints;
            var values = new float[joints.Count];
            for (int i = 0; i < values.Length; i++)
                values[i] = joints[i].CurrentValue;
            return values;
        }

        private void ApplyInterpolated(float progress)
        {
            for (int i = 0; i < _goalValues.Length; i++)
            {
                float start = _startValues[i];
                float goal = _goalValues[i];

                // Joints that are not part of this motion stay under manual control.
                if (start == goal)
                    continue;

                float value = progress >= 1f ? goal : start + (goal - start) * progress;
                Arm.SetJointValue(Arm.Joints[i].Id, value);
            }
        }
    }
}

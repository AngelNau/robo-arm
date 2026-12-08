using System;
using System.Collections.Generic;
using RobotArm.Core.Events;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Sensors
{
    /// <summary>Watches all joints and publishes one event for each joint that arrives at a limit.</summary>
    public class JointLimitSensor : SensorBase
    {
        private const float Tolerance = 1e-3f;

        private readonly IRobotArm _arm;
        private readonly List<string> _jointsAtLimit = new List<string>();

        public override string Reading =>
            _jointsAtLimit.Count == 0 ? "within limits" : string.Join(", ", _jointsAtLimit);

        public JointLimitSensor(string id, string name, IEventBus events, IRobotArm arm)
            : base(id, name, events)
        {
            _arm = arm ?? throw new ArgumentNullException(nameof(arm));
        }

        protected override bool Measure()
        {
            foreach (IJoint joint in _arm.Joints)
            {
                bool wasAtLimit = _jointsAtLimit.Contains(joint.Id);
                bool isAtLimit = IsAtLimit(joint);

                if (isAtLimit && !wasAtLimit)
                {
                    _jointsAtLimit.Add(joint.Id);
                    Events.Publish(new JointLimitReached(joint.Id));
                }
                else if (!isAtLimit && wasAtLimit)
                {
                    _jointsAtLimit.Remove(joint.Id);
                }
            }

            return _jointsAtLimit.Count > 0;
        }

        private static bool IsAtLimit(IJoint joint)
        {
            // A fixed joint is always at its limits, which is not worth reporting.
            if (joint.MaxLimit - joint.MinLimit <= Tolerance)
                return false;

            return joint.CurrentValue <= joint.MinLimit + Tolerance
                || joint.CurrentValue >= joint.MaxLimit - Tolerance;
        }
    }
}

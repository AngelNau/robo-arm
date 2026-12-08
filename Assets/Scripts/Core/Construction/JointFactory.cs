using System;
using System.Collections.Generic;
using System.Numerics;
using RobotArm.Core.Interfaces;
using RobotArm.Core.Model;

namespace RobotArm.Core.Construction
{
    public class JointFactory
    {
        private readonly Dictionary<string, Func<JointConfig, IJoint>> _creators =
            new Dictionary<string, Func<JointConfig, IJoint>>(StringComparer.OrdinalIgnoreCase);

        public JointFactory()
        {
            Register("Revolute", cfg => new RevoluteJoint(
                cfg.Id,
                cfg.Axis.ToVector3(),
                cfg.Min,
                cfg.Max,
                cfg.Initial ?? 0f));

            Register("Prismatic", cfg => new PrismaticJoint(
                cfg.Id,
                cfg.Axis.ToVector3(),
                cfg.Min,
                cfg.Max,
                cfg.Initial ?? 0f));
        }

        public void Register(string typeKey, Func<JointConfig, IJoint> creator)
        {
            if (string.IsNullOrWhiteSpace(typeKey))
                throw new ArgumentException("Joint type key cannot be empty.", nameof(typeKey));
            _creators[typeKey] = creator ?? throw new ArgumentNullException(nameof(creator));
        }

        public IJoint Create(JointConfig config)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));
            if (string.IsNullOrWhiteSpace(config.Type))
                throw new ArgumentException($"Joint '{config.Id}' is missing a joint type.", nameof(config));
            if (config.Axis == null)
                throw new ArgumentException($"Joint '{config.Id}' is missing an axis definition.", nameof(config));

            if (!_creators.TryGetValue(config.Type, out Func<JointConfig, IJoint> creator))
                throw new NotSupportedException($"Unknown joint type '{config.Type}' on joint '{config.Id}'.");

            return creator(config);
        }
    }
}

using System;
using System.Collections.Generic;
using RobotArm.Core.Model.Gripper;

namespace RobotArm.Core.Construction
{
    public class GripperFactory
    {
        private readonly Dictionary<string, Func<GripperConfig, IGripStrategy>> _strategyCreators =
            new Dictionary<string, Func<GripperConfig, IGripStrategy>>(StringComparer.OrdinalIgnoreCase);

        public GripperFactory()
        {
            RegisterStrategy("Parallel", cfg => new ParallelGripStrategy(
                maxPayloadKg: cfg.MaxPayloadKg ?? 5f,
                minWidthMeters: cfg.MinWidthMeters ?? 0.02f,
                maxWidthMeters: cfg.MaxWidthMeters ?? 0.35f,
                closeDuration: cfg.CloseDuration ?? 0.4f,
                openDuration: cfg.OpenDuration ?? 0.4f));

            RegisterStrategy("Vacuum", cfg => new VacuumGripStrategy(
                maxPayloadKg: cfg.MaxPayloadKg ?? 3f,
                closeDuration: cfg.CloseDuration ?? 0.25f,
                openDuration: cfg.OpenDuration ?? 0.15f));

            RegisterStrategy("Magnetic", cfg => new MagneticGripStrategy(
                maxPayloadKg: cfg.MaxPayloadKg ?? 8f,
                closeDuration: cfg.CloseDuration ?? 0.05f,
                openDuration: cfg.OpenDuration ?? 0.05f));
        }

        public void RegisterStrategy(string typeKey, Func<GripperConfig, IGripStrategy> creator)
        {
            if (string.IsNullOrWhiteSpace(typeKey))
                throw new ArgumentException("Gripper type key cannot be empty.", nameof(typeKey));
            _strategyCreators[typeKey] = creator ?? throw new ArgumentNullException(nameof(creator));
        }

        public IGripStrategy CreateStrategy(GripperConfig config)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));
            if (string.IsNullOrWhiteSpace(config.Type))
                throw new ArgumentException($"Gripper '{config.Id}' is missing a strategy type.", nameof(config));

            if (!_strategyCreators.TryGetValue(config.Type, out Func<GripperConfig, IGripStrategy> creator))
                throw new NotSupportedException($"Unknown gripper type '{config.Type}' on gripper '{config.Id}'.");

            return creator(config);
        }

        public RobotGripper Create(GripperConfig config)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            IGripStrategy strategy = CreateStrategy(config);
            return new RobotGripper(config.Id, strategy);
        }

        public RobotGripper Create(string id, string strategyType)
        {
            return Create(new GripperConfig { Id = id, Type = strategyType });
        }
    }
}

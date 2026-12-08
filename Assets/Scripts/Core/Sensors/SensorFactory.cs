using System;
using System.Collections.Generic;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Sensors
{
    public static class SensorTypes
    {
        public const string Proximity = "proximity";
        public const string Contact = "contact";
        public const string Load = "load";
        public const string JointLimit = "joint-limit";
    }

    /// <summary>Creates sensors by type name. A new sensor type needs one Register call.</summary>
    public class SensorFactory
    {
        private readonly Dictionary<string, Func<SensorConfig, ISensor>> _creators =
            new Dictionary<string, Func<SensorConfig, ISensor>>();

        public SensorFactory(IRobotArm arm, IEventBus events)
        {
            Register(SensorTypes.Proximity, c =>
                new ProximitySensor(c.Id, c.Name, events, c.RequireSource<IDistanceSource>(), c.Threshold));
            Register(SensorTypes.Contact, c =>
                new ContactSensor(c.Id, c.Name, events, c.RequireSource<IContactSource>()));
            Register(SensorTypes.Load, c =>
                new LoadSensor(c.Id, c.Name, events, arm, c.RequireSource<ILoadSource>(), c.Threshold));
            Register(SensorTypes.JointLimit, c =>
                new JointLimitSensor(c.Id, c.Name, events, arm));
        }

        public void Register(string type, Func<SensorConfig, ISensor> creator) => _creators.Add(type, creator);

        public ISensor Create(SensorConfig config)
        {
            if (!_creators.TryGetValue(config.Type, out Func<SensorConfig, ISensor> creator))
                throw new ArgumentException($"Unknown sensor type '{config.Type}'.", nameof(config));

            return creator(config);
        }
    }
}

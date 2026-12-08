using System;

namespace RobotArm.Core.Sensors
{
    /// <summary>Describes a sensor to be created by <see cref="SensorFactory"/>.</summary>
    public class SensorConfig
    {
        public string Type { get; }
        public string Id { get; }
        public string Name { get; }

        /// <summary>Where the sensor gets its measurements. Null for sensors that only look at the arm.</summary>
        public ISensorSource Source { get; }

        /// <summary>Trigger value. Its meaning depends on the sensor, e.g. meters or kilograms.</summary>
        public float Threshold { get; }

        public SensorConfig(string type, string id, string name, ISensorSource source = null, float threshold = 0f)
        {
            Type = type;
            Id = id;
            Name = name;
            Source = source;
            Threshold = threshold;
        }

        public TSource RequireSource<TSource>() where TSource : class, ISensorSource
        {
            return Source as TSource
                ?? throw new ArgumentException($"Sensor '{Id}' of type '{Type}' needs a {typeof(TSource).Name}.");
        }
    }
}

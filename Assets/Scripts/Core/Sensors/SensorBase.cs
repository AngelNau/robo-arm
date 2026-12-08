using System;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Sensors
{
    /// <summary>
    /// Publishes events only when a sensor switches on or off, not on every update (Template Method).
    /// </summary>
    public abstract class SensorBase : ISensor
    {
        public string Id { get; }
        public string Name { get; }
        public bool IsTriggered { get; private set; }
        public abstract string Reading { get; }

        protected IEventBus Events { get; }

        protected SensorBase(string id, string name, IEventBus events)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Sensor id cannot be empty.", nameof(id));

            Id = id;
            Name = name;
            Events = events ?? throw new ArgumentNullException(nameof(events));
        }

        public void Update(float dt)
        {
            bool wasTriggered = IsTriggered;
            IsTriggered = Measure();

            if (IsTriggered && !wasTriggered)
                OnTriggered();
            else if (!IsTriggered && wasTriggered)
                OnCleared();
        }

        /// <summary>Takes a new measurement and returns whether it triggers the sensor.</summary>
        protected abstract bool Measure();

        protected virtual void OnTriggered() { }
        protected virtual void OnCleared() { }
    }
}

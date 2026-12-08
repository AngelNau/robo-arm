using System;
using System.Globalization;
using RobotArm.Core.Events;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Sensors
{
    /// <summary>Measures the held object and triggers when it is heavier than the limit.</summary>
    public class LoadSensor : SensorBase
    {
        private readonly IRobotArm _arm;
        private readonly ILoadSource _source;
        private readonly float _maxLoad;
        private float _load;

        public override string Reading => _load.ToString("0.0 kg", CultureInfo.InvariantCulture);

        public LoadSensor(string id, string name, IEventBus events, IRobotArm arm, ILoadSource source, float maxLoad)
            : base(id, name, events)
        {
            _arm = arm ?? throw new ArgumentNullException(nameof(arm));
            _source = source ?? throw new ArgumentNullException(nameof(source));
            _maxLoad = maxLoad;
        }

        protected override bool Measure()
        {
            bool isHolding = _arm.Gripper != null && _arm.Gripper.IsHoldingObject;
            _load = isHolding ? _source.ObjectMass : 0f;
            return _load > _maxLoad;
        }

        protected override void OnTriggered() => Events.Publish(new OverloadDetected(Id));
    }
}

using System;
using System.Globalization;
using RobotArm.Core.Events;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Sensors
{
    /// <summary>Triggers when an object is close enough to grip.</summary>
    public class ProximitySensor : SensorBase
    {
        private readonly IDistanceSource _source;
        private readonly float _range;
        private float _distance = float.PositiveInfinity;

        public override string Reading => float.IsInfinity(_distance)
            ? "nothing near"
            : _distance.ToString("0.00 m", CultureInfo.InvariantCulture);

        public ProximitySensor(string id, string name, IEventBus events, IDistanceSource source, float range)
            : base(id, name, events)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
            _range = range;
        }

        protected override bool Measure()
        {
            _distance = _source.Distance;
            return _distance <= _range;
        }

        protected override void OnTriggered() => Events.Publish(new ObjectDetected(Id));
        protected override void OnCleared() => Events.Publish(new ObjectLost(Id));
    }
}

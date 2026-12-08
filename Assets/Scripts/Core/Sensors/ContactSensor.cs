using System;
using RobotArm.Core.Events;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Sensors
{
    /// <summary>Triggers when the arm touches an obstacle.</summary>
    public class ContactSensor : SensorBase
    {
        private readonly IContactSource _source;
        private string _obstacle;

        public override string Reading => _obstacle ?? "clear";

        public ContactSensor(string id, string name, IEventBus events, IContactSource source)
            : base(id, name, events)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
        }

        protected override bool Measure()
        {
            _obstacle = _source.TouchedObstacle;
            return _obstacle != null;
        }

        protected override void OnTriggered() => Events.Publish(new CollisionDetected(Id, _obstacle));
        protected override void OnCleared() => Events.Publish(new CollisionCleared(Id));
    }
}

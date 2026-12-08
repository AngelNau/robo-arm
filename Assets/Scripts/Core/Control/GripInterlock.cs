using System.Collections.Generic;
using RobotArm.Core.Events;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Control
{
    /// <summary>Allows gripping only while a proximity sensor reports an object in reach.</summary>
    public class GripInterlock : IGripPermission
    {
        private readonly HashSet<string> _detectingSensors = new HashSet<string>();

        public bool IsGripAllowed => _detectingSensors.Count > 0;

        public GripInterlock(IEventBus events)
        {
            events.Subscribe<ObjectDetected>(e => _detectingSensors.Add(e.SensorId));
            events.Subscribe<ObjectLost>(e => _detectingSensors.Remove(e.SensorId));
        }
    }
}

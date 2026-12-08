using System.Collections.Generic;
using RobotArm.Core.Events;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Control
{
    /// <summary>
    /// Reacts to dangerous sensor events: a collision triggers an emergency stop, an overload pauses
    /// the queue. While still touching an obstacle, the arm can be moved by hand but not run the queue.
    /// </summary>
    public class SafetyMonitor
    {
        private readonly ArmController _controller;
        private readonly Dictionary<string, string> _obstacleBySensor = new Dictionary<string, string>();

        public SafetyMonitor(ArmController controller, IEventBus events)
        {
            _controller = controller;
            events.Subscribe<CollisionDetected>(OnCollisionDetected);
            events.Subscribe<CollisionCleared>(e => _obstacleBySensor.Remove(e.SensorId));
            events.Subscribe<OverloadDetected>(e => _controller.Pause());
            events.Subscribe<ArmStateChanged>(OnStateChanged);
        }

        private void OnCollisionDetected(CollisionDetected e)
        {
            _obstacleBySensor[e.SensorId] = e.ObstacleName;
            _controller.EmergencyStop($"collision with {e.ObstacleName}");
        }

        // Sensors only report a collision when it begins, so a restart during contact is caught here.
        private void OnStateChanged(ArmStateChanged e)
        {
            if (e.Current == ArmStateId.Executing && _obstacleBySensor.Count > 0)
                _controller.EmergencyStop($"still touching {string.Join(", ", _obstacleBySensor.Values)}");
        }
    }
}

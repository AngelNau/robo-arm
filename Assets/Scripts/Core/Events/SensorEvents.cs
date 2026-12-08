using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Events
{
    // ToString is the text shown in the event log.

    public class ObjectDetected : IArmEvent
    {
        public string SensorId { get; }
        public ObjectDetected(string sensorId) => SensorId = sensorId;
        public override string ToString() => $"Object in reach ({SensorId})";
    }

    public class ObjectLost : IArmEvent
    {
        public string SensorId { get; }
        public ObjectLost(string sensorId) => SensorId = sensorId;
        public override string ToString() => $"Object out of reach ({SensorId})";
    }

    public class CollisionDetected : IArmEvent
    {
        public string SensorId { get; }
        public string ObstacleName { get; }

        public CollisionDetected(string sensorId, string obstacleName)
        {
            SensorId = sensorId;
            ObstacleName = obstacleName;
        }

        public override string ToString() => $"Collision with {ObstacleName} ({SensorId})";
    }

    public class CollisionCleared : IArmEvent
    {
        public string SensorId { get; }
        public CollisionCleared(string sensorId) => SensorId = sensorId;
        public override string ToString() => $"Collision cleared ({SensorId})";
    }

    public class JointLimitReached : IArmEvent
    {
        public string JointId { get; }
        public JointLimitReached(string jointId) => JointId = jointId;
        public override string ToString() => $"Joint limit reached: {JointId}";
    }

    public class OverloadDetected : IArmEvent
    {
        public string SensorId { get; }
        public OverloadDetected(string sensorId) => SensorId = sensorId;
        public override string ToString() => $"Load too heavy ({SensorId})";
    }
}

using RobotArm.Core.Sensors;
using UnityEngine;

namespace RobotArm.Engine.Sensors
{
    /// <summary>
    /// Feeds a core sensor with physics data (Adapter). <see cref="ArmSystem"/> finds all adapters
    /// below it and creates a sensor for each.
    /// </summary>
    public abstract class SensorAdapter : MonoBehaviour, ISensorSource
    {
        [Tooltip("Must be unique.")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;

        protected abstract string SensorType { get; }
        protected virtual float Threshold => 0f;

        public SensorConfig CreateConfig() => new SensorConfig(SensorType, id, displayName, this, Threshold);

        private void Reset()
        {
            id = SensorType;
            displayName = SensorType;
        }
    }
}

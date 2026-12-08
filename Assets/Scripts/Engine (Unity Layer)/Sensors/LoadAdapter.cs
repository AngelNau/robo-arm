using RobotArm.Core.Sensors;
using UnityEngine;

namespace RobotArm.Engine.Sensors
{
    /// <summary>Reads the Rigidbody mass of the <see cref="Graspable"/> at the gripper.</summary>
    public class LoadAdapter : SensorAdapter, ILoadSource
    {
        [SerializeField] private float searchRadius = 0.2f;
        [Tooltip("Heavier objects pause the queue, in kilograms.")]
        [SerializeField] private float maxLoad = 5f;

        protected override string SensorType => SensorTypes.Load;
        protected override float Threshold => maxLoad;

        public float ObjectMass
        {
            get
            {
                Graspable held = NearbyObjects.FindClosest<Graspable>(transform.position, searchRadius, out _);
                return held != null ? held.Body.mass : 0f;
            }
        }
    }
}

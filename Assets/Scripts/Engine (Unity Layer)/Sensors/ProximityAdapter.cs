using RobotArm.Core.Sensors;
using UnityEngine;

namespace RobotArm.Engine.Sensors
{
    /// <summary>Measures the distance to the nearest <see cref="Graspable"/>.</summary>
    public class ProximityAdapter : SensorAdapter, IDistanceSource
    {
        [Tooltip("How far the sensor can see, in meters.")]
        [SerializeField] private float viewRange = 1f;
        [Tooltip("Distance at which an object counts as in reach, in meters.")]
        [SerializeField] private float gripRange = 0.1f;

        protected override string SensorType => SensorTypes.Proximity;
        protected override float Threshold => gripRange;

        public float Distance
        {
            get
            {
                NearbyObjects.FindClosest<Graspable>(transform.position, viewRange, out float distance);
                return distance;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, gripRange);
        }
    }
}

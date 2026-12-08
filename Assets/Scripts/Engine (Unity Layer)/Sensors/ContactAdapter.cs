using RobotArm.Core.Sensors;
using UnityEngine;

namespace RobotArm.Engine.Sensors
{
    /// <summary>Reports an <see cref="Obstacle"/> inside a sphere around this object.</summary>
    public class ContactAdapter : SensorAdapter, IContactSource
    {
        [SerializeField] private float radius = 0.12f;

        protected override string SensorType => SensorTypes.Contact;

        public string TouchedObstacle
        {
            get
            {
                Obstacle obstacle = NearbyObjects.FindClosest<Obstacle>(transform.position, radius, out _);
                return obstacle != null ? obstacle.name : null;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}

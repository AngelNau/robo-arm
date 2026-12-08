using UnityEngine;

namespace RobotArm.Engine.Sensors
{
    public static class NearbyObjects
    {
        /// <summary>
        /// Finds the closest object with component T whose collider is within radius.
        /// Returns null, with an infinite distance, if there is none.
        /// </summary>
        public static T FindClosest<T>(Vector3 position, float radius, out float distance) where T : Component
        {
            T closest = null;
            distance = float.PositiveInfinity;

            foreach (Collider hit in Physics.OverlapSphere(
                position, radius, Physics.AllLayers, QueryTriggerInteraction.Ignore))
            {
                T candidate = hit.GetComponentInParent<T>();
                if (candidate == null)
                    continue;

                float candidateDistance = Vector3.Distance(position, ClosestPoint(hit, position));
                if (candidateDistance < distance)
                {
                    closest = candidate;
                    distance = candidateDistance;
                }
            }

            return closest;
        }

        // Unity cannot compute the closest point on a concave mesh.
        private static Vector3 ClosestPoint(Collider hit, Vector3 position)
        {
            return hit is MeshCollider mesh && !mesh.convex
                ? hit.ClosestPointOnBounds(position)
                : hit.ClosestPoint(position);
        }
    }
}

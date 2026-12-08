using RobotArm.Core.Model.Gripper;
using UnityEngine;

namespace RobotArm.Engine.Sensors
{
    /// <summary>Marks an object the gripper can pick up, and describes it to the core.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Graspable : MonoBehaviour
    {
        [Tooltip("Size between the gripper's jaws, in meters.")]
        [SerializeField, Min(0.001f)] private float width = 0.3f;
        [Tooltip("Needed by the magnetic gripper.")]
        [SerializeField] private bool isFerromagnetic = true;
        [Tooltip("Needed by the vacuum gripper.")]
        [SerializeField] private bool hasSmoothSurface = true;

        public Rigidbody Body => GetComponent<Rigidbody>();

        public GrippableObject Describe() =>
            new GrippableObject(name, Body.mass, width, isFerromagnetic, hasSmoothSurface);
    }
}

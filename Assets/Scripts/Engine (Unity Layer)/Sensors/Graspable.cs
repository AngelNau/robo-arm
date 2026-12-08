using UnityEngine;

namespace RobotArm.Engine.Sensors
{
    /// <summary>Marks an object the gripper can pick up.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Graspable : MonoBehaviour
    {
        public Rigidbody Body => GetComponent<Rigidbody>();
    }
}

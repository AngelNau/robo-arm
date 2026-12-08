using System;
using System.IO;
using RobotArm.Core.Construction;
using RobotArm.Core.Facade;
using RobotArm.Core.Interfaces;
using RobotArm.Core.Kinematics;
using RobotArm.Core.Model.Gripper;
using RobotArm.Engine.Sensors;
using UnityEngine;

namespace RobotArm.Engine
{
    public enum IKMethod
    {
        FabrikThenCcd,
        Fabrik,
        Ccd
    }

    /// <summary>
    /// Builds the arm described by a JSON file and connects it to the scene: draws it, tells the gripper
    /// which object is in reach, and lets that object follow the tool while it is held.
    /// </summary>
    [RequireComponent(typeof(ArmVisualizer))]
    public class JsonArmSource : RobotArmSource
    {
        [Tooltip("File in StreamingAssets/ArmConfigs.")]
        [SerializeField] private string configFile = "four_dof_parallel.json";
        [SerializeField] private IKMethod ikMethod = IKMethod.FabrikThenCcd;

        [Tooltip("The same tool transform that ArmSystem moves.")]
        [SerializeField] private Transform tool;
        [Tooltip("How close an object must be to the tool to be gripped, in meters.")]
        [SerializeField] private float gripRadius = 0.1f;

        private ArmVisualizer _visualizer;
        private RobotGripper _gripper;

        private Graspable _inReach;
        private Graspable _carried;
        private Transform _carriedParent;
        private bool _carriedWasKinematic;

        public override IRobotArm CreateArm()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "ArmConfigs", configFile);
            AssembledArm arm = new ArmConfigLoader().BuildFromFile(path);

            _gripper = arm.Gripper as RobotGripper;
            _visualizer = GetComponent<ArmVisualizer>();
            _visualizer.BuildVisuals(arm);
            return new RobotArmFacade(arm, CreateSolver());
        }

        // Runs after ArmSystem has moved the arm and the tool.
        private void LateUpdate()
        {
            if (_visualizer == null)
                return;

            if (_gripper != null)
                UpdateGrip();

            _visualizer.SyncFromModel();
        }

        private IIKSolver CreateSolver()
        {
            switch (ikMethod)
            {
                case IKMethod.FabrikThenCcd: return new FallbackSolver(new FABRIKSolver(), new CCDSolver());
                case IKMethod.Fabrik: return new FABRIKSolver();
                case IKMethod.Ccd: return new CCDSolver();
                default: throw new ArgumentOutOfRangeException(nameof(ikMethod), ikMethod, "Unknown IK method.");
            }
        }

        private void UpdateGrip()
        {
            if (_gripper.IsHoldingObject)
            {
                if (_carried == null)
                    PickUp(_inReach);
                return;
            }

            if (_carried != null)
                PutDown();

            Graspable closest = NearbyObjects.FindClosest<Graspable>(tool.position, gripRadius, out _);
            if (closest == _inReach)
                return;

            _inReach = closest;
            _gripper.SetCandidateObject(closest != null ? closest.Describe() : null);
        }

        private void PickUp(Graspable target)
        {
            if (target == null)
                return;

            _carried = target;
            _carriedParent = target.transform.parent;
            _carriedWasKinematic = target.Body.isKinematic;
            target.Body.isKinematic = true;
            target.transform.SetParent(tool, true);
        }

        private void PutDown()
        {
            _carried.transform.SetParent(_carriedParent, true);
            _carried.Body.isKinematic = _carriedWasKinematic;
            _carried = null;
        }
    }
}

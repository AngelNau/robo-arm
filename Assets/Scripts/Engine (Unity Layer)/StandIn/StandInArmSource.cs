using RobotArm.Core.Interfaces;
using RobotArm.Engine.Adapters;
using RobotArm.Engine.Sensors;
using UnityEngine;

namespace RobotArm.Engine.StandIn
{
    /// <summary>TEMPORARY: provides and draws the <see cref="StandInArm"/> and carries the gripped object.</summary>
    public class StandInArmSource : RobotArmSource
    {
        private const float GripRadius = 0.1f;

        [SerializeField] private Transform tool;

        private StandInArm _arm;
        private Transform _lowerLink;
        private Transform _upperLink;
        private Graspable _carried;
        private Transform _carriedParent;
        private bool _carriedWasKinematic;

        public override IRobotArm CreateArm()
        {
            _arm = new StandInArm(new StandInGripper(() => FindGraspable() != null));

            Transform pedestal = CreateShape(PrimitiveType.Cylinder, "Base", transform);
            pedestal.localPosition = Vector3.up * StandInArm.BaseHeight / 2f;
            pedestal.localScale = new Vector3(0.4f, StandInArm.BaseHeight / 2f, 0.4f);

            _lowerLink = CreateShape(PrimitiveType.Cube, "Lower link", transform);
            _upperLink = CreateShape(PrimitiveType.Cube, "Upper link", transform);
            CreateShape(PrimitiveType.Sphere, "Gripper", tool).localScale = Vector3.one * 0.18f;
            return _arm;
        }

        private void LateUpdate()
        {
            if (_arm == null)
                return;

            Vector3 elbow = _arm.GetElbowPosition().ToUnity();
            PlaceLink(_lowerLink, Vector3.up * StandInArm.BaseHeight, elbow);
            PlaceLink(_upperLink, elbow, _arm.GetEndEffectorPosition().ToUnity());

            if (_arm.Gripper.IsHoldingObject && _carried == null)
                PickUp(FindGraspable());
            else if (!_arm.Gripper.IsHoldingObject && _carried != null)
                PutDown();
        }

        private Graspable FindGraspable() =>
            NearbyObjects.FindClosest<Graspable>(tool.position, GripRadius, out _);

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

        private static void PlaceLink(Transform link, Vector3 from, Vector3 to)
        {
            link.localPosition = (from + to) / 2f;
            link.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
            link.localScale = new Vector3(0.12f, Vector3.Distance(from, to), 0.12f);
        }

        private static Transform CreateShape(PrimitiveType type, string name, Transform parent)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            Destroy(shape.GetComponent<Collider>());
            shape.transform.SetParent(parent, false);
            return shape.transform;
        }
    }
}

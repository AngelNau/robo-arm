using RobotArm.Core.Model.Gripper;
using UnityEngine;

namespace RobotArm.Engine
{
    /// <summary>Draws a gripper as two moving jaws, or as a pad if it has no jaws.</summary>
    public class GripperVisual
    {
        private const float JawThickness = 0.03f;

        private static readonly Color JawColor = new Color(0.3f, 0.35f, 0.4f);
        private static readonly Color PadColor = new Color(0.2f, 0.55f, 0.95f);

        private readonly RobotGripper _gripper;
        private readonly Transform _leftJaw;
        private readonly Transform _rightJaw;

        public GripperVisual(RobotGripper gripper, Transform parent)
        {
            _gripper = gripper;

            if (gripper.Strategy.MaxOpeningMeters > 0f)
            {
                _leftJaw = CreateJaw("JawLeft", parent);
                _rightJaw = CreateJaw("JawRight", parent);
                Sync();
            }
            else
            {
                ArmVisualizer.CreatePrimitive(PrimitiveType.Cylinder, "Pad", parent,
                    new Vector3(0f, 0.08f, 0f), new Vector3(0.2f, 0.05f, 0.2f), PadColor);
            }
        }

        /// <summary>Moves the jaws to the gripper's current opening. They close up to the object, if there is one.</summary>
        public void Sync()
        {
            if (_leftJaw == null)
                return;

            GrippableObject target = _gripper.HeldObject ?? _gripper.CandidateObject;
            float maxOpening = _gripper.Strategy.MaxOpeningMeters;
            float closedOpening = target != null ? Mathf.Min(target.WidthMeters, maxOpening) : 0f;
            float opening = Mathf.Lerp(closedOpening, maxOpening, _gripper.OpenRatio);

            float offset = (opening + JawThickness) / 2f;
            _leftJaw.localPosition = Vector3.left * offset;
            _rightJaw.localPosition = Vector3.right * offset;
        }

        private static Transform CreateJaw(string name, Transform parent)
        {
            return ArmVisualizer.CreatePrimitive(PrimitiveType.Cube, name, parent,
                Vector3.zero, new Vector3(JawThickness, 0.2f, 0.08f), JawColor).transform;
        }
    }
}

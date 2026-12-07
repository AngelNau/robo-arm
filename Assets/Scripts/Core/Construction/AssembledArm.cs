using System;
using System.Collections.Generic;
using System.Numerics;
using RobotArm.Core.Interfaces;
using RobotArm.Core.Model;

namespace RobotArm.Core.Construction
{
    public class AssembledArm
    {
        public string Name { get; }
        public ArmSegment Root { get; }
        public EndEffectorNode EndEffector { get; }
        public IGripper Gripper => EndEffector.Gripper;
        public IReadOnlyList<IJoint> Joints { get; }
        public IReadOnlyDictionary<string, IArmComponent> ComponentsById { get; }
        public IReadOnlyDictionary<string, IJoint> JointsById { get; }

        public AssembledArm(
            string name,
            ArmSegment root,
            EndEffectorNode endEffector,
            IReadOnlyList<IJoint> joints,
            IReadOnlyDictionary<string, IArmComponent> componentsById,
            IReadOnlyDictionary<string, IJoint> jointsById)
        {
            Name = string.IsNullOrWhiteSpace(name) ? "Unnamed Arm" : name;
            Root = root ?? throw new ArgumentNullException(nameof(root));
            EndEffector = endEffector ?? throw new ArgumentNullException(nameof(endEffector));
            Joints = joints ?? throw new ArgumentNullException(nameof(joints));
            ComponentsById = componentsById ?? throw new ArgumentNullException(nameof(componentsById));
            JointsById = jointsById ?? throw new ArgumentNullException(nameof(jointsById));
        }

        public void ResetToHome()
        {
            for (int i = 0; i < Joints.Count; i++)
            {
                if (Joints[i] is JointBase jointBase)
                    jointBase.ResetToHome();
                else
                    Joints[i].SetValue(0f);
            }

            Root.UpdateWorldTransform(Matrix4x4.Identity);
        }
    }
}
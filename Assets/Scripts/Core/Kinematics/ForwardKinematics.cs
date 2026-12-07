using System;
using System.Collections.Generic;
using System.Numerics;
using RobotArm.Core.Interfaces;
using RobotArm.Core.Model;

namespace RobotArm.Core.Kinematics
{
    public class ForwardKinematics
    {
        /// <summary>Updates all world transforms from root and returns the end-effector pose.</summary>
        public EndEffectorPose ComputePose(
            IArmComponent root,
            IArmComponent endEffector = null,
            Matrix4x4? baseTransform = null)
        {
            if (root == null)
                throw new ArgumentNullException(nameof(root));

            root.UpdateWorldTransform(baseTransform ?? Matrix4x4.Identity);

            IArmComponent targetNode = endEffector ?? FindFirstEndEffector(root);
            if (targetNode == null)
                throw new InvalidOperationException("No EndEffectorNode found in the arm tree.");

            return new EndEffectorPose(targetNode.WorldTransform);
        }

        /// <summary>Extracts the ordered kinematic chain from root down to the given node.</summary>
        public IReadOnlyList<IArmComponent> GetChainTo(IArmComponent root, IArmComponent endEffector)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            if (endEffector == null) throw new ArgumentNullException(nameof(endEffector));

            var chain = new List<IArmComponent>();
            IArmComponent current = endEffector;

            while (current != null)
            {
                chain.Add(current);
                if (current == root)
                {
                    chain.Reverse();
                    return chain;
                }
                current = current.Parent;
            }

            throw new ArgumentException("End effector is not a descendant of the given root.", nameof(endEffector));
        }

        public IReadOnlyList<IJoint> GetAllJoints(IArmComponent root)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));

            var joints = new List<IJoint>();
            foreach (IArmComponent node in root.Traverse())
            {
                if (node.Joint != null)
                    joints.Add(node.Joint);
            }
            return joints;
        }

        public EndEffectorNode FindFirstEndEffector(IArmComponent root)
        {
            foreach (IArmComponent node in root.Traverse())
            {
                if (node is EndEffectorNode leaf)
                    return leaf;
            }
            return null;
        }
    }
}

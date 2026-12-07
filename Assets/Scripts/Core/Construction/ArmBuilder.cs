using System;
using System.Collections.Generic;
using System.Numerics;
using RobotArm.Core.Interfaces;
using RobotArm.Core.Model;

namespace RobotArm.Core.Construction
{
    public class ArmBuilder
    {
        private readonly string _name;
        private readonly Dictionary<string, IArmComponent> _componentsById =
            new Dictionary<string, IArmComponent>(StringComparer.Ordinal);
        private readonly Dictionary<string, IJoint> _jointsById =
            new Dictionary<string, IJoint>(StringComparer.Ordinal);
        private readonly List<IJoint> _joints = new List<IJoint>();

        private ArmSegment _root;
        private ArmSegment _tail;
        private EndEffectorNode _endEffector;
        private bool _built;

        public ArmBuilder(string name = "RobotArm")
        {
            _name = string.IsNullOrWhiteSpace(name) ? "RobotArm" : name;
        }

        public ArmBuilder WithBase(string id = "base", Vector3? localOffset = null)
        {
            EnsureMutable();
            if (_root != null)
                throw new InvalidOperationException("Base segment has already been configured.");

            var baseSegment = new ArmSegment(id, localOffset ?? Vector3.Zero);
            RegisterComponent(baseSegment);
            _root = baseSegment;
            _tail = baseSegment;
            return this;
        }

        public ArmBuilder AddSegment(string id, Vector3 localOffset, IJoint joint = null)
        {
            EnsureMutable();
            EnsureNotTerminated();
            EnsureBaseExists();

            if (joint != null)
                RegisterJoint(joint);

            var segment = new ArmSegment(id, localOffset, joint);
            RegisterComponent(segment);
            _tail.AddChild(segment);
            _tail = segment;
            return this;
        }

        public ArmBuilder AddFixedSegment(string id, Vector3 localOffset)
        {
            return AddSegment(id, localOffset, joint: null);
        }

        public ArmBuilder AddRevoluteSegment(
            string id,
            Vector3 localOffset,
            string jointId,
            Vector3 axis,
            float minDegrees,
            float maxDegrees,
            float initialDegrees = 0f)
        {
            var joint = new RevoluteJoint(jointId, axis, minDegrees, maxDegrees, initialDegrees);
            return AddSegment(id, localOffset, joint);
        }

        public ArmBuilder AddPrismaticSegment(
            string id,
            Vector3 localOffset,
            string jointId,
            Vector3 axis,
            float minMeters,
            float maxMeters,
            float initialMeters = 0f)
        {
            var joint = new PrismaticJoint(jointId, axis, minMeters, maxMeters, initialMeters);
            return AddSegment(id, localOffset, joint);
        }

        public ArmBuilder WithEndEffector(string id, Vector3 localOffset, IGripper gripper = null)
        {
            EnsureMutable();
            EnsureNotTerminated();
            EnsureBaseExists();

            var endEffector = new EndEffectorNode(id, localOffset, gripper);
            RegisterComponent(endEffector);
            _tail.AddChild(endEffector);
            _endEffector = endEffector;
            return this;
        }

        public AssembledArm Build()
        {
            EnsureMutable();
            if (_root == null)
                throw new InvalidOperationException("Cannot build arm without a base segment.");
            if (_endEffector == null)
                throw new InvalidOperationException("Cannot build arm without an end effector.");

            _built = true;
            _root.UpdateWorldTransform(Matrix4x4.Identity);

            return new AssembledArm(
                _name,
                _root,
                _endEffector,
                _joints.AsReadOnly(),
                _componentsById,
                _jointsById);
        }

        private void EnsureBaseExists()
        {
            if (_root == null)
                WithBase("base", Vector3.Zero);
        }

        private void EnsureMutable()
        {
            if (_built)
                throw new InvalidOperationException("This ArmBuilder instance has already built an arm.");
        }

        private void EnsureNotTerminated()
        {
            if (_endEffector != null)
                throw new InvalidOperationException("Cannot add components after the end effector has been attached.");
        }

        private void RegisterComponent(IArmComponent component)
        {
            if (_componentsById.ContainsKey(component.Id))
                throw new InvalidOperationException($"Duplicate arm component id '{component.Id}'.");

            _componentsById.Add(component.Id, component);
        }

        private void RegisterJoint(IJoint joint)
        {
            if (_jointsById.ContainsKey(joint.Id))
                throw new InvalidOperationException($"Duplicate joint id '{joint.Id}'.");

            _jointsById.Add(joint.Id, joint);
            _joints.Add(joint);
        }
    }
}
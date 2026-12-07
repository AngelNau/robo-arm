using System;
using System.Collections.Generic;
using System.Numerics;
using RobotArm.Core.Construction;
using RobotArm.Core.Interfaces;
using RobotArm.Core.Kinematics;

namespace RobotArm.Core.Facade
{
    public class RobotArmFacade : IRobotArm
    {
        private readonly AssembledArm _arm;
        private readonly ForwardKinematics _fk;
        private IIKSolver _ikSolver;

        public string Name => _arm.Name;
        public AssembledArm Arm => _arm;
        public IReadOnlyList<IJoint> Joints => _arm.Joints;
        public IGripper Gripper => _arm.Gripper;
        public IIKSolver ActiveSolver => _ikSolver;
        public IKSettings IKSettings { get; }
        public IKResult? LastIKResult { get; private set; }

        public RobotArmFacade(
            AssembledArm arm,
            IIKSolver ikSolver = null,
            ForwardKinematics fk = null,
            IKSettings ikSettings = null)
        {
            _arm = arm ?? throw new ArgumentNullException(nameof(arm));
            _fk = fk ?? new ForwardKinematics();
            _ikSolver = ikSolver ?? new FABRIKSolver(_fk);
            IKSettings = ikSettings ?? new IKSettings();

            _arm.Root.UpdateWorldTransform(IKSettings.BaseTransform);
        }

        public void SetIKSolver(IIKSolver solver)
        {
            _ikSolver = solver ?? throw new ArgumentNullException(nameof(solver));
            LastIKResult = null;
        }

        public Vector3 GetEndEffectorPosition()
        {
            return _fk.ComputePose(_arm.Root, _arm.EndEffector, IKSettings.BaseTransform).Position;
        }

        public Quaternion GetEndEffectorRotation()
        {
            return _fk.ComputePose(_arm.Root, _arm.EndEffector, IKSettings.BaseTransform).Rotation;
        }

        public bool TryGetJoint(string jointId, out IJoint joint)
        {
            if (string.IsNullOrWhiteSpace(jointId))
            {
                joint = null;
                return false;
            }
            return _arm.JointsById.TryGetValue(jointId, out joint);
        }

        /// <summary>Sets a joint value (clamped to limits), refreshes FK, and returns true if a limit was hit.</summary>
        public bool SetJointValue(string jointId, float value)
        {
            if (!_arm.JointsById.TryGetValue(jointId, out IJoint joint))
                throw new KeyNotFoundException($"Joint '{jointId}' does not exist on arm '{_arm.Name}'.");

            bool hitLimit = joint.SetValue(value);
            _arm.Root.UpdateWorldTransform(IKSettings.BaseTransform);
            return hitLimit;
        }

        /// <summary>Solves IK for the target position using the active IIKSolver strategy.</summary>
        public bool MoveToTarget(Vector3 targetPosition)
        {
            IKResult result = _ikSolver.Solve(_arm.Root, _arm.EndEffector, targetPosition, IKSettings);
            LastIKResult = result;
            return result.ReachedTarget;
        }

        public void ResetToHome()
        {
            _arm.ResetToHome();
            if (IKSettings.BaseTransform != Matrix4x4.Identity)
                _arm.Root.UpdateWorldTransform(IKSettings.BaseTransform);

            LastIKResult = null;
        }

        /// <summary>Ticks time-based subsystems such as the gripper state machine.</summary>
        public void Update(float dt)
        {
            Gripper?.Update(dt);
        }

        /// <summary>Captures all joint values (useful for Person B's Command Undo support).</summary>
        public Dictionary<string, float> CaptureJointState()
        {
            var snapshot = new Dictionary<string, float>(_arm.Joints.Count, StringComparer.Ordinal);
            for (int i = 0; i < _arm.Joints.Count; i++)
            {
                IJoint joint = _arm.Joints[i];
                snapshot[joint.Id] = joint.CurrentValue;
            }
            return snapshot;
        }

        /// <summary>Restores a previously captured joint state and refreshes FK.</summary>
        public void RestoreJointState(IReadOnlyDictionary<string, float> state)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            foreach (KeyValuePair<string, float> entry in state)
            {
                if (_arm.JointsById.TryGetValue(entry.Key, out IJoint joint))
                    joint.SetValue(entry.Value);
            }

            _arm.Root.UpdateWorldTransform(IKSettings.BaseTransform);
        }
    }
}
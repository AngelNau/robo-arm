using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using RobotArm.Core.Interfaces;

namespace RobotArm.Engine.StandIn
{
    /// <summary>
    /// TEMPORARY: a fixed three-joint arm, so control, sensors and GUI can be used before the real arm
    /// exists. Delete the StandIn folder once RobotArmFacade is available.
    /// </summary>
    public class StandInArm : IRobotArm
    {
        public const float BaseHeight = 0.5f;
        public const float LinkLength = 1f;

        private const float RadToDeg = 180f / MathF.PI;

        private readonly StandInJoint _yaw = new StandInJoint("base", Vector3.UnitY, -180f, 180f, 0f);
        private readonly StandInJoint _shoulder = new StandInJoint("shoulder", Vector3.UnitX, -90f, 100f, 0f);
        private readonly StandInJoint _elbow = new StandInJoint("elbow", Vector3.UnitX, 0f, 150f, 90f);

        public IReadOnlyList<IJoint> Joints { get; }
        public IGripper Gripper { get; }

        public StandInArm(IGripper gripper)
        {
            Gripper = gripper;
            Joints = new IJoint[] { _yaw, _shoulder, _elbow };
        }

        public Vector3 GetElbowPosition() =>
            Vector3.UnitY * BaseHeight + Vector3.Transform(Vector3.UnitY * LinkLength, ShoulderRotation);

        public Vector3 GetEndEffectorPosition() =>
            GetElbowPosition() + Vector3.Transform(Vector3.UnitY * LinkLength, GetEndEffectorRotation());

        public Quaternion GetEndEffectorRotation() => ShoulderRotation * _elbow.Rotation;

        private Quaternion ShoulderRotation => _yaw.Rotation * _shoulder.Rotation;

        public bool SetJointValue(string jointId, float value) =>
            Joints.First(joint => joint.Id == jointId).SetValue(value);

        public bool MoveToTarget(Vector3 target)
        {
            // Two-link arm solved with the law of cosines, in the vertical plane through the target.
            float forward = MathF.Sqrt(target.X * target.X + target.Z * target.Z);
            float up = target.Y - BaseHeight;
            float cosElbow = (forward * forward + up * up) / (2f * LinkLength * LinkLength) - 1f;
            if (cosElbow < -1f || cosElbow > 1f)
                return false;

            float elbow = MathF.Acos(cosElbow);
            float shoulder = MathF.Atan2(forward, up) - elbow / 2f;
            float yaw = MathF.Atan2(target.X, target.Z);

            return TrySetPose(yaw * RadToDeg, shoulder * RadToDeg, elbow * RadToDeg);
        }

        public void ResetToHome()
        {
            foreach (StandInJoint joint in Joints)
                joint.SetValue(joint.HomeValue);
        }

        private bool TrySetPose(float yaw, float shoulder, float elbow)
        {
            if (!_yaw.Allows(yaw) || !_shoulder.Allows(shoulder) || !_elbow.Allows(elbow))
                return false;

            _yaw.SetValue(yaw);
            _shoulder.SetValue(shoulder);
            _elbow.SetValue(elbow);
            return true;
        }
    }

    public class StandInJoint : IJoint
    {
        public string Id { get; }
        public float CurrentValue { get; private set; }
        public float MinLimit { get; }
        public float MaxLimit { get; }
        public float HomeValue { get; }
        public Vector3 Axis { get; }

        public Quaternion Rotation => Quaternion.CreateFromAxisAngle(Axis, CurrentValue * MathF.PI / 180f);

        public StandInJoint(string id, Vector3 axis, float min, float max, float home)
        {
            Id = id;
            Axis = axis;
            MinLimit = min;
            MaxLimit = max;
            HomeValue = home;
            CurrentValue = home;
        }

        public bool Allows(float value) => value >= MinLimit && value <= MaxLimit;

        public bool SetValue(float value)
        {
            CurrentValue = Math.Clamp(value, MinLimit, MaxLimit);
            return CurrentValue != value;
        }

        public Matrix4x4 GetLocalTransform() => Matrix4x4.CreateFromQuaternion(Rotation);
    }

    public class StandInGripper : IGripper
    {
        private const float MoveSeconds = 0.3f;

        private readonly Func<bool> _isObjectInReach;
        private float _elapsed;

        public string Id => "gripper";
        public GripperState State { get; private set; } = GripperState.Open;
        public bool IsHoldingObject => State == GripperState.Holding;

        public StandInGripper(Func<bool> isObjectInReach) => _isObjectInReach = isObjectInReach;

        public void Open() => Begin(GripperState.Opening);
        public void Close() => Begin(GripperState.Closing);

        public void Update(float dt)
        {
            _elapsed += dt;
            if (_elapsed < MoveSeconds)
                return;

            if (State == GripperState.Opening)
                State = GripperState.Open;
            else if (State == GripperState.Closing && _isObjectInReach())
                State = GripperState.Holding;
        }

        private void Begin(GripperState state)
        {
            State = state;
            _elapsed = 0f;
        }
    }
}

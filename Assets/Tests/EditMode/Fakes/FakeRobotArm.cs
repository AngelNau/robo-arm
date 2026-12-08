using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using RobotArm.Core.Interfaces;

namespace RobotArm.Tests.Fakes
{
    public class FakeJoint : IJoint
    {
        public string Id { get; }
        public float CurrentValue { get; private set; }
        public float MinLimit => -90f;
        public float MaxLimit => 90f;
        public float HomeValue => 0f;
        public Vector3 Axis => Vector3.UnitY;

        public FakeJoint(string id) => Id = id;

        public bool SetValue(float value)
        {
            CurrentValue = Math.Max(MinLimit, Math.Min(MaxLimit, value));
            return CurrentValue != value;
        }

        public Matrix4x4 GetLocalTransform() => Matrix4x4.Identity;

        public bool IsRotational => true;

        public bool TryGetStep(
            Vector3 pivot, Vector3 worldAxis, Vector3 currentPoint, Vector3 desiredPoint, out float step)
        {
            step = 0f;
            return false;
        }
    }

    /// <summary>Opens and closes in one Update. Only holds something if ObjectInReach is set.</summary>
    public class FakeGripper : IGripper
    {
        public string Id => "gripper";
        public GripperState State { get; set; } = GripperState.Open;
        public bool IsHoldingObject => State == GripperState.Holding;
        public bool ObjectInReach { get; set; } = true;

        public void Open() => State = GripperState.Opening;
        public void Close() => State = GripperState.Closing;

        public void Update(float dt)
        {
            if (State == GripperState.Opening)
                State = GripperState.Open;
            else if (State == GripperState.Closing && ObjectInReach)
                State = GripperState.Holding;
        }
    }

    /// <summary>Two joints, "a" and "b". A target's X and Y are used directly as their values.</summary>
    public class FakeRobotArm : IRobotArm
    {
        public FakeGripper FakeGripper { get; } = new FakeGripper();
        public bool TargetReachable { get; set; } = true;

        public IReadOnlyList<IJoint> Joints { get; } = new IJoint[] { new FakeJoint("a"), new FakeJoint("b") };
        public IGripper Gripper => FakeGripper;

        public float A => Joints[0].CurrentValue;
        public float B => Joints[1].CurrentValue;

        public Vector3 GetEndEffectorPosition() => new Vector3(A, B, 0f);
        public Quaternion GetEndEffectorRotation() => Quaternion.Identity;

        public bool SetJointValue(string jointId, float value) =>
            Joints.First(joint => joint.Id == jointId).SetValue(value);

        // Moves even when unreachable, like an IK solver that stops at its closest attempt.
        public bool MoveToTarget(Vector3 targetPosition)
        {
            Joints[0].SetValue(targetPosition.X);
            Joints[1].SetValue(targetPosition.Y);
            return TargetReachable;
        }

        public void ResetToHome()
        {
            foreach (IJoint joint in Joints)
                joint.SetValue(0f);
        }
    }
}

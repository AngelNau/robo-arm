using System;
using System.Numerics;
using NUnit.Framework;
using RobotArm.Core.Control;
using RobotArm.Core.Interfaces;
using RobotArm.Tests.Fakes;

namespace RobotArm.Tests
{
    public class CommandTests
    {
        private const float Tolerance = 1e-4f;
        private FakeRobotArm _arm;

        [SetUp]
        public void SetUp() => _arm = new FakeRobotArm();

        private void AssertPose(float a, float b)
        {
            Assert.AreEqual(a, _arm.A, Tolerance, "joint a");
            Assert.AreEqual(b, _arm.B, Tolerance, "joint b");
        }

        // --- Lifecycle ---

        [Test]
        public void Wait_FinishesOnceDurationHasPassed()
        {
            var wait = new WaitCommand(1f);
            Assert.AreEqual(CommandStatus.NotStarted, wait.Status);

            Assert.IsFalse(wait.Execute(0.5f));
            Assert.AreEqual(CommandStatus.Running, wait.Status);

            Assert.IsTrue(wait.Execute(0.5f));
            Assert.AreEqual(CommandStatus.Succeeded, wait.Status);
        }

        [Test]
        public void Reset_MakesCommandRunnableAgain()
        {
            var wait = new WaitCommand(1f);
            wait.Execute(1f);
            wait.Reset();

            Assert.AreEqual(CommandStatus.NotStarted, wait.Status);
            Assert.IsFalse(wait.Execute(0.5f));
        }

        [Test]
        public void Execute_AfterFinish_DoesNotMoveArmAgain()
        {
            var move = new MoveJointCommand(_arm, "a", 40f);
            move.Execute(1f);
            _arm.SetJointValue("a", 10f);

            Assert.IsTrue(move.Execute(1f));
            AssertPose(10f, 0f);
        }

        [Test]
        public void InvalidArguments_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WaitCommand(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WaitCommand(1f).Execute(-0.1f));
            Assert.Throws<ArgumentNullException>(() => new HomeCommand(null));
            Assert.Throws<ArgumentException>(() => new MoveJointCommand(_arm, "missing", 10f));
        }

        // --- Joint motion ---

        [Test]
        public void MoveJoint_InterpolatesOverDuration()
        {
            var move = new MoveJointCommand(_arm, "a", 40f, 2f);

            Assert.IsFalse(move.Execute(0f));
            AssertPose(0f, 0f);
            Assert.IsFalse(move.Execute(0.5f));
            AssertPose(10f, 0f);
            Assert.IsTrue(move.Execute(1.5f));
            AssertPose(40f, 0f);
        }

        [Test]
        public void MoveJoint_LeavesOtherJointsAlone()
        {
            var move = new MoveJointCommand(_arm, "a", 40f);
            move.Execute(0.5f);
            _arm.SetJointValue("b", 25f);
            move.Execute(0.5f);

            AssertPose(40f, 25f);
        }

        [Test]
        public void MoveJoint_BeyondLimit_StopsAtLimit()
        {
            var move = new MoveJointCommand(_arm, "a", 500f);
            move.Execute(0.5f);
            AssertPose(45f, 0f);

            move.Execute(0.5f);
            AssertPose(90f, 0f);
            Assert.AreEqual(CommandStatus.Succeeded, move.Status);
        }

        [Test]
        public void MoveTo_MovesAllJointsTogether()
        {
            var move = new MoveToCommand(_arm, new Vector3(20f, -40f, 0f));

            move.Execute(0.5f);
            AssertPose(10f, -20f);
            Assert.IsTrue(move.Execute(0.5f));
            AssertPose(20f, -40f);
        }

        [Test]
        public void MoveTo_Unreachable_FailsWithoutMoving()
        {
            _arm.SetJointValue("a", 5f);
            _arm.TargetReachable = false;
            var move = new MoveToCommand(_arm, new Vector3(20f, -40f, 0f));

            Assert.IsTrue(move.Execute(0.5f));
            Assert.AreEqual(CommandStatus.Failed, move.Status);
            AssertPose(5f, 0f);
        }

        [Test]
        public void Home_ReturnsGraduallyToHomePose()
        {
            _arm.SetJointValue("a", 30f);
            _arm.SetJointValue("b", -60f);
            var home = new HomeCommand(_arm);

            home.Execute(0.5f);
            AssertPose(15f, -30f);
            Assert.IsTrue(home.Execute(0.5f));
            AssertPose(0f, 0f);
        }

        [TestCase(0.5f)]
        [TestCase(1f)]
        public void Motion_Undo_RestoresStartPose(float executedSeconds)
        {
            _arm.SetJointValue("a", 5f);
            var move = new MoveToCommand(_arm, new Vector3(20f, -40f, 0f));
            move.Execute(executedSeconds);
            move.Undo();

            AssertPose(5f, 0f);
            Assert.AreEqual(CommandStatus.NotStarted, move.Status);
        }

        [Test]
        public void Undo_BeforeStart_DoesNothing()
        {
            _arm.SetJointValue("a", 5f);
            new HomeCommand(_arm).Undo();
            new ReleaseCommand(_arm).Undo();

            AssertPose(5f, 0f);
            Assert.AreEqual(GripperState.Open, _arm.Gripper.State);
        }

        // --- Gripper ---

        [Test]
        public void Grip_WaitsUntilObjectIsHeld()
        {
            var grip = new GripCommand(_arm);

            Assert.IsFalse(grip.Execute(0.1f));
            Assert.AreEqual(GripperState.Closing, _arm.Gripper.State);

            _arm.Gripper.Update(0.1f);
            Assert.IsTrue(grip.Execute(0.1f));
            Assert.AreEqual(CommandStatus.Succeeded, grip.Status);
        }

        [Test]
        public void Grip_WithNothingToHold_FailsAfterTimeout()
        {
            _arm.FakeGripper.ObjectInReach = false;
            var grip = new GripCommand(_arm, 1f);

            Assert.IsFalse(grip.Execute(0.5f));
            _arm.Gripper.Update(0.5f);
            Assert.IsTrue(grip.Execute(0.5f));
            Assert.AreEqual(CommandStatus.Failed, grip.Status);
        }

        [Test]
        public void Release_WaitsUntilGripperIsOpen()
        {
            _arm.FakeGripper.State = GripperState.Holding;
            var release = new ReleaseCommand(_arm);

            Assert.IsFalse(release.Execute(0.1f));
            _arm.Gripper.Update(0.1f);
            Assert.IsTrue(release.Execute(0.1f));
            Assert.AreEqual(CommandStatus.Succeeded, release.Status);
        }

        [Test]
        public void Grip_Undo_OpensGripper()
        {
            var grip = new GripCommand(_arm);
            grip.Execute(0.1f);
            _arm.Gripper.Update(0.1f);
            grip.Undo();

            Assert.AreEqual(GripperState.Opening, _arm.Gripper.State);
        }

        [Test]
        public void Grip_Undo_WhenAlreadyHolding_KeepsHolding()
        {
            _arm.FakeGripper.State = GripperState.Holding;
            var grip = new GripCommand(_arm);
            Assert.IsTrue(grip.Execute(0.1f));
            grip.Undo();

            Assert.AreEqual(GripperState.Holding, _arm.Gripper.State);
        }

        [Test]
        public void Release_Undo_ClosesGripperAgain()
        {
            _arm.FakeGripper.State = GripperState.Holding;
            var release = new ReleaseCommand(_arm);
            release.Execute(0.1f);
            _arm.Gripper.Update(0.1f);
            release.Undo();

            Assert.AreEqual(GripperState.Closing, _arm.Gripper.State);
        }
    }
}

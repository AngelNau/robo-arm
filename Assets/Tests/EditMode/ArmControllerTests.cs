using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using RobotArm.Core.Control;
using RobotArm.Core.Events;
using RobotArm.Core.Interfaces;
using RobotArm.Tests.Fakes;

namespace RobotArm.Tests
{
    /// <summary>Queue order and state transitions.</summary>
    public class ArmControllerTests
    {
        private FakeRobotArm _arm;
        private ArmController _controller;
        private List<string> _log;

        [SetUp]
        public void SetUp()
        {
            var events = new EventBus();
            _log = new List<string>();
            events.Subscribe<CommandCompleted>(e => _log.Add(e.CommandName));
            events.Subscribe<CommandFailed>(e => _log.Add("failed " + e.CommandName));

            _arm = new FakeRobotArm();
            _controller = new ArmController(_arm, new CommandScheduler(events), events);
        }

        private void EnqueueWaits(params float[] seconds)
        {
            foreach (float s in seconds)
                _controller.Enqueue(new WaitCommand(s));
        }

        private void AssertState(ArmStateId expected) => Assert.AreEqual(expected, _controller.State);

        [Test]
        public void Queue_WaitsForRun_ThenExecutesInOrder()
        {
            EnqueueWaits(1f, 2f, 3f);
            _controller.Update(10f);
            Assert.AreEqual(3, _controller.Queue.Count);
            AssertState(ArmStateId.Idle);

            _controller.Run();
            AssertState(ArmStateId.Executing);
            for (int i = 0; i < 3; i++)
                _controller.Update(3f);

            Assert.AreEqual(new[] { "Wait 1s", "Wait 2s", "Wait 3s" }, _log);
            AssertState(ArmStateId.Idle);
        }

        [Test]
        public void Run_WithEmptyQueue_StaysIdle()
        {
            _controller.Run();
            AssertState(ArmStateId.Idle);
        }

        [Test]
        public void Pause_FreezesCommand_AndRunResumesIt()
        {
            _controller.Enqueue(new MoveJointCommand(_arm, "a", 40f));
            _controller.Run();
            _controller.Update(0.5f);
            _controller.Pause();
            _controller.Update(5f);
            AssertState(ArmStateId.Paused);
            Assert.AreEqual(20f, _arm.A, 1e-4f);

            _controller.Run();
            _controller.Update(0.5f);
            Assert.AreEqual(40f, _arm.A, 1e-4f);
            AssertState(ArmStateId.Idle);
        }

        [Test]
        public void Step_RunsOneCommandAndPauses()
        {
            EnqueueWaits(1f, 2f);
            _controller.Step();
            _controller.Update(0.5f);
            AssertState(ArmStateId.Executing);
            _controller.Update(0.5f);

            AssertState(ArmStateId.Paused);
            Assert.AreEqual(1, _controller.Queue.Count);

            _controller.Step();
            _controller.Update(2f);
            AssertState(ArmStateId.Idle);
        }

        [Test]
        public void FailedCommand_PausesAndCanBeRetried()
        {
            _arm.TargetReachable = false;
            _controller.Enqueue(new MoveToCommand(_arm, new Vector3(1f, 2f, 0f)));
            EnqueueWaits(1f);
            _controller.Run();
            _controller.Update(1f);

            AssertState(ArmStateId.Paused);
            Assert.AreEqual(2, _controller.Queue.Count);
            Assert.AreEqual(new[] { "failed Move to (1, 2, 0)" }, _log);

            _arm.TargetReachable = true;
            _controller.Run();
            _controller.Update(1f);
            Assert.AreEqual("Move to (1, 2, 0)", _log.Last());
        }

        [Test]
        public void FailedGrip_ReopensGripper()
        {
            _arm.FakeGripper.ObjectInReach = false;
            _controller.Enqueue(new GripCommand(_arm, 1f));
            _controller.Run();
            _controller.Update(1f);

            AssertState(ArmStateId.Paused);
            Assert.AreEqual(GripperState.Opening, _arm.Gripper.State);
        }

        [Test]
        public void Skip_DropsFirstCommand()
        {
            EnqueueWaits(1f, 2f);
            _controller.Skip();
            Assert.AreEqual("Wait 2s", _controller.Queue.Single().Name);
        }

        [Test]
        public void Clear_StopsAndEmptiesQueue()
        {
            EnqueueWaits(1f, 2f);
            _controller.Run();
            _controller.Update(0.5f);
            _controller.Clear();

            AssertState(ArmStateId.Idle);
            Assert.IsEmpty(_controller.Queue);
        }

        [Test]
        public void Undo_RevertsCommandsInReverseOrder()
        {
            _controller.Enqueue(new MoveJointCommand(_arm, "a", 10f));
            _controller.Enqueue(new MoveJointCommand(_arm, "a", 20f));
            _controller.Run();
            _controller.Update(1f);
            _controller.Update(1f);

            _controller.Undo();
            Assert.AreEqual(10f, _arm.A, 1e-4f);
            _controller.Undo();
            Assert.AreEqual(0f, _arm.A, 1e-4f);
            Assert.DoesNotThrow(() => _controller.Undo());
        }

        [Test]
        public void Undo_AfterClear_RevertsInterruptedCommand()
        {
            _controller.Enqueue(new MoveJointCommand(_arm, "a", 40f));
            _controller.Run();
            _controller.Update(0.5f);
            _controller.Clear();
            _controller.Undo();

            Assert.AreEqual(0f, _arm.A, 1e-4f);
        }

        [Test]
        public void Undo_WhilePausedMidCommand_KeepsCommandQueued()
        {
            _controller.Enqueue(new MoveJointCommand(_arm, "a", 40f));
            _controller.Run();
            _controller.Update(0.5f);
            _controller.Pause();
            _controller.Undo();

            Assert.AreEqual(0f, _arm.A, 1e-4f);
            Assert.AreEqual(1, _controller.Queue.Count);
        }

        [Test]
        public void EmergencyStop_ClearsQueueAndBlocksUntilReset()
        {
            EnqueueWaits(1f, 2f);
            _controller.Run();
            _controller.EmergencyStop("test");

            AssertState(ArmStateId.EmergencyStop);
            Assert.IsEmpty(_controller.Queue);
            Assert.IsFalse(_controller.Enqueue(new WaitCommand(1f)));
            Assert.IsFalse(_controller.TrySetJoint("a", 10f));
            _controller.Run();
            _controller.Clear();
            AssertState(ArmStateId.EmergencyStop);

            _controller.ResetEmergencyStop();
            AssertState(ArmStateId.Idle);
            Assert.IsTrue(_controller.Enqueue(new WaitCommand(1f)));
        }

        [Test]
        public void ManualControl_IsBlockedWhileACommandIsUnfinished()
        {
            Assert.IsTrue(_controller.TrySetJoint("b", 5f));

            EnqueueWaits(1f, 1f);
            _controller.Run();
            Assert.IsFalse(_controller.TrySetJoint("b", 10f));

            _controller.Update(0.5f);
            _controller.Pause();
            Assert.IsFalse(_controller.TrySetJoint("b", 10f));

            _controller.Step();
            _controller.Update(0.5f);
            Assert.IsTrue(_controller.TrySetJoint("b", 10f));
        }

        [Test]
        public void SameCommandObject_CannotBeQueuedTwice()
        {
            var wait = new WaitCommand(1f);
            _controller.Enqueue(wait);
            Assert.Throws<ArgumentException>(() => _controller.Enqueue(wait));
        }
    }
}

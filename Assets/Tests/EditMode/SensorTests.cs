using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using RobotArm.Core.Control;
using RobotArm.Core.Events;
using RobotArm.Core.Interfaces;
using RobotArm.Core.Sensors;
using RobotArm.Tests.Fakes;

namespace RobotArm.Tests
{
    /// <summary>Sensors against a fake arm, and the reactions to their events.</summary>
    public class SensorTests
    {
        private class FakeSource : IDistanceSource, IContactSource, ILoadSource
        {
            public float Distance { get; set; } = float.PositiveInfinity;
            public string TouchedObstacle { get; set; }
            public float ObjectMass { get; set; }
        }

        private FakeRobotArm _arm;
        private FakeSource _source;
        private EventBus _events;
        private SensorFactory _factory;
        private ArmController _controller;
        private List<Type> _received;

        [SetUp]
        public void SetUp()
        {
            _arm = new FakeRobotArm();
            _source = new FakeSource();
            _events = new EventBus();
            _factory = new SensorFactory(_arm, _events);
            _controller = new ArmController(_arm, new CommandScheduler(_events), _events);
            _received = new List<Type>();
            _events.Subscribe<IArmEvent>(e => _received.Add(e.GetType()));
        }

        private ISensor Create(string type, float threshold = 0f) =>
            _factory.Create(new SensorConfig(type, type, type, _source, threshold));

        [Test]
        public void Proximity_PublishesOnlyOnChange()
        {
            ISensor sensor = Create(SensorTypes.Proximity, 0.1f);
            sensor.Update(0f);
            _source.Distance = 0.05f;
            sensor.Update(0f);
            sensor.Update(0f);
            Assert.IsTrue(sensor.IsTriggered);
            Assert.AreEqual("0.05 m", sensor.Reading);

            _source.Distance = 0.5f;
            sensor.Update(0f);
            Assert.IsFalse(sensor.IsTriggered);
            Assert.AreEqual(new[] { typeof(ObjectDetected), typeof(ObjectLost) }, _received);
        }

        [Test]
        public void JointLimit_PublishesOncePerJoint()
        {
            ISensor sensor = Create(SensorTypes.JointLimit);
            sensor.Update(0f);
            Assert.IsFalse(sensor.IsTriggered);

            _arm.SetJointValue("a", 90f);
            sensor.Update(0f);
            _arm.SetJointValue("b", -90f);
            sensor.Update(0f);
            sensor.Update(0f);

            Assert.AreEqual("a, b", sensor.Reading);
            Assert.AreEqual(new[] { typeof(JointLimitReached), typeof(JointLimitReached) }, _received);
        }

        [Test]
        public void Load_OnlyCountsHeldObjects()
        {
            ISensor sensor = Create(SensorTypes.Load, 5f);
            _source.ObjectMass = 8f;
            sensor.Update(0f);
            Assert.IsFalse(sensor.IsTriggered);

            _arm.FakeGripper.State = GripperState.Holding;
            sensor.Update(0f);
            Assert.IsTrue(sensor.IsTriggered);
            Assert.AreEqual(new[] { typeof(OverloadDetected) }, _received);
        }

        [Test]
        public void Factory_RejectsUnknownTypeAndWrongSource()
        {
            Assert.Throws<ArgumentException>(() => Create("unknown"));
            Assert.Throws<ArgumentException>(() =>
                _factory.Create(new SensorConfig(SensorTypes.Contact, "c", "c")));
        }

        [Test]
        public void Collision_StopsArmMidCommandAndClearsQueue()
        {
            new SafetyMonitor(_controller, _events);
            ISensor sensor = Create(SensorTypes.Contact);
            _controller.Enqueue(new MoveJointCommand(_arm, "a", 40f));
            _controller.Run();
            _controller.Update(0.5f);

            _source.TouchedObstacle = "Wall";
            sensor.Update(0f);
            _controller.Update(0.5f);

            Assert.AreEqual(ArmStateId.EmergencyStop, _controller.State);
            Assert.IsEmpty(_controller.Queue);
            Assert.AreEqual(20f, _arm.A, 1e-4f);
        }

        [Test]
        public void WhileStillTouching_ManualControlWorksButRunStopsAgain()
        {
            new SafetyMonitor(_controller, _events);
            ISensor sensor = Create(SensorTypes.Contact);
            _source.TouchedObstacle = "Wall";
            sensor.Update(0f);
            _controller.ResetEmergencyStop();
            Assert.IsTrue(_controller.TrySetJoint("a", 5f));

            _controller.Enqueue(new WaitCommand(1f));
            _controller.Run();
            Assert.AreEqual(ArmStateId.EmergencyStop, _controller.State);

            _source.TouchedObstacle = null;
            sensor.Update(0f);
            _controller.ResetEmergencyStop();
            _controller.Enqueue(new WaitCommand(1f));
            _controller.Run();
            Assert.AreEqual(ArmStateId.Executing, _controller.State);
        }

        [Test]
        public void Overload_PausesQueue()
        {
            new SafetyMonitor(_controller, _events);
            _controller.Enqueue(new WaitCommand(1f));
            _controller.Run();
            _events.Publish(new OverloadDetected("load"));

            Assert.AreEqual(ArmStateId.Paused, _controller.State);
            Assert.AreEqual(1, _controller.Queue.Count);
        }

        [Test]
        public void Grip_IsOnlyAllowedWhileObjectIsDetected()
        {
            var commands = new CommandFactory(_arm, new GripInterlock(_events));
            ICommand refused = commands.Grip();
            Assert.IsTrue(refused.Execute(0.1f));
            Assert.AreEqual(CommandStatus.Failed, refused.Status);
            refused.Undo();
            Assert.AreEqual(GripperState.Open, _arm.Gripper.State);

            _events.Publish(new ObjectDetected("p"));
            Assert.IsFalse(commands.Grip().Execute(0.1f));
            Assert.AreEqual(GripperState.Closing, _arm.Gripper.State);
        }

        [Test]
        public void PickAndPlace_RunsToTheEnd()
        {
            foreach (ICommand command in PickAndPlaceScenario.Create(
                new CommandFactory(_arm), new Vector3(10f, 0f, 0f), new Vector3(-10f, 0f, 0f), 5f))
                _controller.Enqueue(command);

            _controller.Run();
            bool wasHolding = false;
            for (int i = 0; i < 200 && _controller.State == ArmStateId.Executing; i++)
            {
                _controller.Update(0.1f);
                _arm.Gripper.Update(0.1f);
                wasHolding |= _arm.Gripper.IsHoldingObject;
            }

            Assert.AreEqual(ArmStateId.Idle, _controller.State);
            Assert.IsTrue(wasHolding);
            Assert.AreEqual(GripperState.Open, _arm.Gripper.State);
        }
    }
}

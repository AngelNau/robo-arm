using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using RobotArm.Core.Control;
using RobotArm.Core.Events;
using RobotArm.Core.Interfaces;
using RobotArm.Core.Presentation;
using RobotArm.Core.Sensors;
using RobotArm.Tests.Fakes;

namespace RobotArm.Tests
{
    public class PresenterTests
    {
        private class FakeJointView : IJointPanelView
        {
            public event Action<string, float> JointChanged;
            public event Action<string> RecordRequested;

            public readonly Dictionary<string, float> Values = new Dictionary<string, float>();
            public bool ManualControl;

            public void AddJoint(string id, float min, float max) => Values.Add(id, float.NaN);
            public void SetJointValue(string id, float value) => Values[id] = value;
            public void SetManualControl(bool isAllowed) => ManualControl = isAllowed;
            public void Drag(string id, float value) => JointChanged?.Invoke(id, value);
            public void Record(string id) => RecordRequested?.Invoke(id);
        }

        private class FakeCommandView : ICommandPanelView
        {
            public event Action<Vector3> MoveToRequested;
            public event Action<float> WaitRequested;
            public event Action GripRequested;
            public event Action ReleaseRequested;
            public event Action HomeRequested;
            public event Action DemoRequested;

            public string Error;
            public bool DemoAvailable;

            public void SetAcceptsCommands(bool isAccepting) { }
            public void SetDemoAvailable(bool isAvailable) => DemoAvailable = isAvailable;
            public void ShowError(string message) => Error = message;
            public void Wait(float seconds) => WaitRequested?.Invoke(seconds);

            public void RequestAll()
            {
                MoveToRequested?.Invoke(new Vector3(1f, 2f, 3f));
                WaitRequested?.Invoke(1f);
                GripRequested?.Invoke();
                ReleaseRequested?.Invoke();
                HomeRequested?.Invoke();
                DemoRequested?.Invoke();
            }
        }

        private class FakeSensorView : ISensorPanelView
        {
            public readonly List<string> Log = new List<string>();
            public string Reading;

            public void AddSensor(string id, string name) { }
            public void SetSensor(string id, string reading, bool isTriggered) => Reading = reading;
            public void AppendLog(string line) => Log.Add(line);
        }

        private FakeRobotArm _arm;
        private EventBus _events;
        private ArmController _controller;
        private CommandFactory _commands;

        [SetUp]
        public void SetUp()
        {
            _arm = new FakeRobotArm();
            _events = new EventBus();
            _controller = new ArmController(_arm, new CommandScheduler(_events), _events);
            _commands = new CommandFactory(_arm);
        }

        [Test]
        public void Joints_SliderMovesArm_AndRecordQueuesCurrentValue()
        {
            var view = new FakeJointView();
            var presenter = new JointPresenter(view, _arm, _controller, _commands);
            view.Drag("a", 30f);
            view.Record("a");
            presenter.Refresh();

            Assert.AreEqual(30f, view.Values["a"]);
            Assert.IsTrue(view.ManualControl);
            Assert.AreEqual("Move a to 30", _controller.Queue.Single().Name);
        }

        [Test]
        public void Commands_AreQueuedInOrder()
        {
            var view = new FakeCommandView();
            new CommandPresenter(view, _controller, _commands, () => new[] { _commands.Wait(9f) });
            view.RequestAll();

            Assert.IsTrue(view.DemoAvailable);
            Assert.AreEqual(
                new[] { "Move to (1, 2, 3)", "Wait 1s", "Grip", "Release", "Home", "Wait 9s" },
                _controller.Queue.Select(command => command.Name));
        }

        [Test]
        public void Commands_InvalidInput_ShowsErrorUntilNextValidInput()
        {
            var view = new FakeCommandView();
            new CommandPresenter(view, _controller, _commands);
            view.Wait(-1f);
            Assert.IsNotEmpty(view.Error);
            Assert.IsEmpty(_controller.Queue);

            view.Wait(1f);
            Assert.IsEmpty(view.Error);
        }

        [Test]
        public void Sensors_ShowReadingsAndLogAllEvents()
        {
            var view = new FakeSensorView();
            var sensors = new ISensor[] { new JointLimitSensor("limits", "Limits", _events, _arm) };
            var presenter = new SensorPresenter(view, sensors, _events);
            _arm.SetJointValue("a", 90f);
            sensors[0].Update(0f);
            presenter.Refresh();

            Assert.AreEqual("a", view.Reading);
            Assert.AreEqual(new[] { "Joint limit reached: a" }, view.Log);
        }
    }
}

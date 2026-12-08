using System;
using System.Collections.Generic;
using System.Linq;
using RobotArm.Core.Control;
using RobotArm.Core.Events;
using RobotArm.Core.Interfaces;
using RobotArm.Core.Presentation;
using RobotArm.Core.Sensors;
using RobotArm.Engine.Adapters;
using RobotArm.Engine.Sensors;
using RobotArm.Engine.UI;
using UnityEngine;

namespace RobotArm.Engine
{
    /// <summary>
    /// Creates all core objects, connects them and updates them once per frame (composition root).
    /// Arm coordinates are relative to this object's transform.
    /// </summary>
    public class ArmSystem : MonoBehaviour
    {
        [SerializeField] private RobotArmSource armSource;
        [SerializeField] private ArmGui gui;

        [Tooltip("Follows the arm's end effector. Put sensor adapters below it.")]
        [SerializeField] private Transform tool;

        [Header("Demo (optional)")]
        [Tooltip("The object to pick up. Its position is read when the demo is queued.")]
        [SerializeField] private Transform pickObject;
        [Tooltip("Where the center of the object should end up.")]
        [SerializeField] private Transform placePoint;
        [SerializeField] private float clearance = 0.5f;

        private IRobotArm _arm;
        private ArmController _controller;
        private CommandFactory _commands;
        private List<ISensor> _sensors;

        private JointPresenter _jointPresenter;
        private CommandPresenter _commandPresenter;
        private QueuePresenter _queuePresenter;
        private SensorPresenter _sensorPresenter;

        private void Start()
        {
            var events = new EventBus();
            _arm = armSource.CreateArm();
            _controller = new ArmController(_arm, new CommandScheduler(events), events);
            _sensors = CreateSensors(new SensorFactory(_arm, events));

            // Without a proximity sensor nothing could ever allow a grip.
            bool hasProximitySensor = _sensors.Any(sensor => sensor is ProximitySensor);
            _commands = new CommandFactory(_arm, hasProximitySensor ? new GripInterlock(events) : null);
            new SafetyMonitor(_controller, events);

            CreatePresenters(events);
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            _controller.Update(dt);
            _arm.Gripper?.Update(dt);
            MoveTool();

            // Sensors run after the movement, so a collision stops the arm in the same frame.
            Physics.SyncTransforms();
            foreach (ISensor sensor in _sensors)
                sensor.Update(dt);

            _jointPresenter.Refresh();
            _commandPresenter.Refresh();
            _queuePresenter.Refresh();
            _sensorPresenter.Refresh();
        }

        private List<ISensor> CreateSensors(SensorFactory factory)
        {
            var sensors = new List<ISensor>
            {
                factory.Create(new SensorConfig(SensorTypes.JointLimit, "joint-limits", "Joint limits"))
            };

            foreach (SensorAdapter adapter in GetComponentsInChildren<SensorAdapter>())
                sensors.Add(factory.Create(adapter.CreateConfig()));

            return sensors;
        }

        private void CreatePresenters(IEventBus events)
        {
            gui.Build();
            Func<IReadOnlyList<ICommand>> createDemo = null;
            if (pickObject != null && placePoint != null)
                createDemo = CreateDemo;

            _jointPresenter = new JointPresenter(gui.Joints, _arm, _controller, _commands);
            _commandPresenter = new CommandPresenter(gui.Commands, _controller, _commands, createDemo);
            _queuePresenter = new QueuePresenter(gui.Queue, _controller);
            _sensorPresenter = new SensorPresenter(gui.Sensors, _sensors, events);
        }

        private IReadOnlyList<ICommand> CreateDemo()
        {
            return PickAndPlaceScenario.Create(
                _commands,
                transform.InverseTransformPoint(pickObject.position).ToNumerics(),
                transform.InverseTransformPoint(placePoint.position).ToNumerics(),
                clearance);
        }

        private void MoveTool()
        {
            tool.SetPositionAndRotation(
                transform.TransformPoint(_arm.GetEndEffectorPosition().ToUnity()),
                transform.rotation * _arm.GetEndEffectorRotation().ToUnity());
        }
    }
}

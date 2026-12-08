using RobotArm.Core.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

namespace RobotArm.Engine.UI
{
    /// <summary>Lays out the panels. Contains no control logic; see the presenters in the core.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class ArmGui : MonoBehaviour
    {
        public IJointPanelView Joints { get; private set; }
        public ICommandPanelView Commands { get; private set; }
        public IQueuePanelView Queue { get; private set; }
        public ISensorPanelView Sensors { get; private set; }

        public void Build()
        {
            var joints = new JointPanel();
            var commands = new CommandPanel();
            var queue = new QueuePanel();
            var sensors = new SensorPanel();

            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            root.AddToClassList("arm-root");
            root.pickingMode = PickingMode.Ignore;
            root.Add(CreateColumn(joints, commands, queue));
            root.Add(CreateColumn(sensors));

            Joints = joints;
            Commands = commands;
            Queue = queue;
            Sensors = sensors;
        }

        private static VisualElement CreateColumn(params VisualElement[] panels)
        {
            var column = new VisualElement { pickingMode = PickingMode.Ignore };
            column.AddToClassList("arm-column");
            foreach (VisualElement panel in panels)
                column.Add(panel);
            return column;
        }
    }
}

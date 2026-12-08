using System;
using RobotArm.Core.Presentation;
using RobotArm.Engine.Adapters;
using UnityEngine;
using UnityEngine.UIElements;
using NumVector3 = System.Numerics.Vector3;

namespace RobotArm.Engine.UI
{
    public class CommandPanel : Panel, ICommandPanelView
    {
        public event Action<NumVector3> MoveToRequested;
        public event Action<float> WaitRequested;
        public event Action GripRequested;
        public event Action ReleaseRequested;
        public event Action HomeRequested;
        public event Action DemoRequested;

        private readonly VisualElement _content = new VisualElement();
        private readonly Button _demoButton;
        private readonly Label _error = new Label();

        public CommandPanel() : base("Add to queue")
        {
            Add(_content);

            VisualElement moveRow = AddRow(_content);
            var target = new Vector3Field { value = new Vector3(0f, 1f, 1f) };
            target.AddToClassList("arm-grow");
            moveRow.Add(target);
            AddButton(moveRow, "Move to", () => MoveToRequested?.Invoke(target.value.ToNumerics()));

            VisualElement waitRow = AddRow(_content);
            var seconds = new FloatField("Seconds") { value = 1f };
            seconds.AddToClassList("arm-grow");
            waitRow.Add(seconds);
            AddButton(waitRow, "Wait", () => WaitRequested?.Invoke(seconds.value));

            VisualElement actionRow = AddRow(_content);
            AddButton(actionRow, "Grip", () => GripRequested?.Invoke());
            AddButton(actionRow, "Release", () => ReleaseRequested?.Invoke());
            AddButton(actionRow, "Home", () => HomeRequested?.Invoke());
            _demoButton = AddButton(actionRow, "Pick & place demo", () => DemoRequested?.Invoke());

            _error.AddToClassList("arm-error");
            Add(_error);
        }

        public void SetAcceptsCommands(bool isAccepting) => _content.SetEnabled(isAccepting);
        public void SetDemoAvailable(bool isAvailable) => _demoButton.SetEnabled(isAvailable);
        public void ShowError(string message) => _error.text = message;
    }
}

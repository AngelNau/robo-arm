using System;
using System.Collections.Generic;
using RobotArm.Core.Control;
using RobotArm.Core.Presentation;
using UnityEngine.UIElements;

namespace RobotArm.Engine.UI
{
    public class QueuePanel : Panel, IQueuePanelView
    {
        public event Action RunRequested;
        public event Action PauseRequested;
        public event Action StepRequested;
        public event Action SkipRequested;
        public event Action ClearRequested;
        public event Action UndoRequested;
        public event Action EmergencyStopRequested;
        public event Action ResetRequested;

        private readonly Label _state = new Label();
        private readonly ScrollView _queue = new ScrollView();

        public QueuePanel() : base("Queue")
        {
            AddToClassList("arm-fill");
            Add(_state);

            VisualElement runRow = AddRow(this);
            AddButton(runRow, "Run / Resume", () => RunRequested?.Invoke());
            AddButton(runRow, "Pause", () => PauseRequested?.Invoke());
            AddButton(runRow, "Step", () => StepRequested?.Invoke());

            VisualElement editRow = AddRow(this);
            AddButton(editRow, "Skip", () => SkipRequested?.Invoke());
            AddButton(editRow, "Clear", () => ClearRequested?.Invoke());
            AddButton(editRow, "Undo", () => UndoRequested?.Invoke());

            VisualElement stopRow = AddRow(this);
            AddButton(stopRow, "EMERGENCY STOP", () => EmergencyStopRequested?.Invoke())
                .AddToClassList("arm-stop");
            AddButton(stopRow, "Reset", () => ResetRequested?.Invoke());

            _queue.AddToClassList("arm-list");
            Add(_queue);
        }

        public void SetState(ArmStateId state)
        {
            _state.text = $"State: {state}";
            _state.EnableInClassList("arm-alert", state == ArmStateId.EmergencyStop);
        }

        public void SetQueue(IReadOnlyList<string> commandNames)
        {
            _queue.Clear();
            for (int i = 0; i < commandNames.Count; i++)
                _queue.Add(new Label($"{i + 1}. {commandNames[i]}"));
        }
    }
}

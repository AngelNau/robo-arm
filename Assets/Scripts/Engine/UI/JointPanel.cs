using System;
using System.Collections.Generic;
using RobotArm.Core.Presentation;
using UnityEngine.UIElements;

namespace RobotArm.Engine.UI
{
    public class JointPanel : Panel, IJointPanelView
    {
        public event Action<string, float> JointChanged;
        public event Action<string> RecordRequested;

        private readonly Dictionary<string, Slider> _sliders = new Dictionary<string, Slider>();

        public JointPanel() : base("Joints")
        {
        }

        public void AddJoint(string id, float min, float max)
        {
            VisualElement row = AddRow(this);

            var slider = new Slider(id, min, max) { showInputField = true };
            slider.AddToClassList("arm-slider");
            slider.RegisterValueChangedCallback(change => JointChanged?.Invoke(id, change.newValue));
            row.Add(slider);
            _sliders.Add(id, slider);

            Button record = AddButton(row, "Queue", () => RecordRequested?.Invoke(id));
            record.tooltip = "Queue a move of this joint to its current value";
        }

        public void SetJointValue(string id, float value) => _sliders[id].SetValueWithoutNotify(value);

        public void SetManualControl(bool isAllowed)
        {
            foreach (Slider slider in _sliders.Values)
                slider.SetEnabled(isAllowed);
        }
    }
}

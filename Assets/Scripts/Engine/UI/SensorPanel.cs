using System.Collections.Generic;
using RobotArm.Core.Presentation;
using UnityEngine.UIElements;

namespace RobotArm.Engine.UI
{
    public class SensorPanel : Panel, ISensorPanelView
    {
        private const int MaxLogLines = 100;

        private readonly Dictionary<string, Label> _readings = new Dictionary<string, Label>();
        private readonly VisualElement _sensors = new VisualElement();
        private readonly ScrollView _log = new ScrollView();

        public SensorPanel() : base("Sensors")
        {
            AddToClassList("arm-fill");
            Add(_sensors);

            var logTitle = new Label("Events (newest first)");
            logTitle.AddToClassList("arm-title");
            Add(logTitle);

            _log.AddToClassList("arm-list");
            Add(_log);
        }

        public void AddSensor(string id, string name)
        {
            VisualElement row = AddRow(_sensors);
            var label = new Label(name);
            label.AddToClassList("arm-grow");
            row.Add(label);

            var reading = new Label();
            row.Add(reading);
            _readings.Add(id, reading);
        }

        public void SetSensor(string id, string reading, bool isTriggered)
        {
            _readings[id].text = reading;
            _readings[id].EnableInClassList("arm-active", isTriggered);
        }

        public void AppendLog(string line)
        {
            _log.Insert(0, new Label(line));
            if (_log.childCount > MaxLogLines)
                _log.RemoveAt(_log.childCount - 1);
        }
    }
}

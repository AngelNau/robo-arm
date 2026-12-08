using System.Collections.Generic;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Presentation
{
    /// <summary>Shows live sensor readings and logs every event on the bus.</summary>
    public class SensorPresenter
    {
        private readonly ISensorPanelView _view;
        private readonly IReadOnlyList<ISensor> _sensors;

        public SensorPresenter(ISensorPanelView view, IReadOnlyList<ISensor> sensors, IEventBus events)
        {
            _view = view;
            _sensors = sensors;

            foreach (ISensor sensor in sensors)
                _view.AddSensor(sensor.Id, sensor.Name);

            events.Subscribe<IArmEvent>(armEvent => _view.AppendLog(armEvent.ToString()));
        }

        public void Refresh()
        {
            foreach (ISensor sensor in _sensors)
                _view.SetSensor(sensor.Id, sensor.Reading, sensor.IsTriggered);
        }
    }
}

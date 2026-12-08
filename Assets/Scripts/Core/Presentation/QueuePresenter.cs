using System.Collections.Generic;
using System.Linq;
using RobotArm.Core.Control;

namespace RobotArm.Core.Presentation
{
    public class QueuePresenter
    {
        private readonly IQueuePanelView _view;
        private readonly ArmController _controller;
        private List<string> _shownQueue;

        public QueuePresenter(IQueuePanelView view, ArmController controller)
        {
            _view = view;
            _controller = controller;

            _view.RunRequested += _controller.Run;
            _view.PauseRequested += _controller.Pause;
            _view.StepRequested += _controller.Step;
            _view.SkipRequested += _controller.Skip;
            _view.ClearRequested += _controller.Clear;
            _view.UndoRequested += _controller.Undo;
            _view.EmergencyStopRequested += () => _controller.EmergencyStop("stopped by user");
            _view.ResetRequested += _controller.ResetEmergencyStop;
        }

        public void Refresh()
        {
            _view.SetState(_controller.State);

            List<string> queue = _controller.Queue.Select(command => command.Name).ToList();
            if (_shownQueue != null && _shownQueue.SequenceEqual(queue))
                return;

            _shownQueue = queue;
            _view.SetQueue(queue);
        }
    }
}

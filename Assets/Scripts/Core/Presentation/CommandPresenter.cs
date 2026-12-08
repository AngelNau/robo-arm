using System;
using System.Collections.Generic;
using RobotArm.Core.Control;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Presentation
{
    public class CommandPresenter
    {
        private readonly ICommandPanelView _view;
        private readonly ArmController _controller;

        /// <param name="createDemo">Creates the demo's commands, or null if no demo is set up.</param>
        public CommandPresenter(
            ICommandPanelView view,
            ArmController controller,
            CommandFactory commands,
            Func<IReadOnlyList<ICommand>> createDemo = null)
        {
            _view = view;
            _controller = controller;

            _view.MoveToRequested += target => Enqueue(() => commands.MoveTo(target));
            _view.WaitRequested += seconds => Enqueue(() => commands.Wait(seconds));
            _view.GripRequested += () => Enqueue(commands.Grip);
            _view.ReleaseRequested += () => Enqueue(commands.Release);
            _view.HomeRequested += () => Enqueue(commands.Home);

            _view.SetDemoAvailable(createDemo != null);
            if (createDemo != null)
                _view.DemoRequested += () => EnqueueAll(createDemo);
        }

        public void Refresh() => _view.SetAcceptsCommands(_controller.AcceptsCommands);

        private void Enqueue(Func<ICommand> create) => EnqueueAll(() => new[] { create() });

        private void EnqueueAll(Func<IReadOnlyList<ICommand>> create)
        {
            try
            {
                foreach (ICommand command in create())
                    _controller.Enqueue(command);
                _view.ShowError("");
            }
            catch (ArgumentException e)
            {
                // Commands validate their own input, e.g. a negative waiting time.
                _view.ShowError(e.Message);
            }
        }
    }
}

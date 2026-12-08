using System.Linq;
using RobotArm.Core.Control;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Presentation
{
    public class JointPresenter
    {
        private readonly IJointPanelView _view;
        private readonly IRobotArm _arm;
        private readonly ArmController _controller;

        public JointPresenter(IJointPanelView view, IRobotArm arm, ArmController controller, CommandFactory commands)
        {
            _view = view;
            _arm = arm;
            _controller = controller;

            foreach (IJoint joint in arm.Joints)
                _view.AddJoint(joint.Id, joint.MinLimit, joint.MaxLimit);

            _view.RecordRequested += id =>
                _controller.Enqueue(commands.MoveJoint(id, _arm.Joints.First(j => j.Id == id).CurrentValue));
            _view.JointChanged += (id, value) => _controller.TrySetJoint(id, value);
        }

        public void Refresh()
        {
            _view.SetManualControl(_controller.AllowsManualControl);
            foreach (IJoint joint in _arm.Joints)
                _view.SetJointValue(joint.Id, joint.CurrentValue);
        }
    }
}

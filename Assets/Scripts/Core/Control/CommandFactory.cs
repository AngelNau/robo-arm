using System;
using System.Numerics;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Control
{
    /// <summary>Creates commands for one arm, so callers do not need the arm or the grip permission.</summary>
    public class CommandFactory
    {
        private readonly IRobotArm _arm;
        private readonly IGripPermission _gripPermission;

        /// <param name="gripPermission">Optional. Without it, gripping is always allowed.</param>
        public CommandFactory(IRobotArm arm, IGripPermission gripPermission = null)
        {
            _arm = arm ?? throw new ArgumentNullException(nameof(arm));
            _gripPermission = gripPermission;
        }

        public ICommand MoveJoint(string jointId, float value) => new MoveJointCommand(_arm, jointId, value);
        public ICommand MoveTo(Vector3 target) => new MoveToCommand(_arm, target);
        public ICommand Home() => new HomeCommand(_arm);
        public ICommand Grip() => new GripCommand(_arm, permission: _gripPermission);
        public ICommand Release() => new ReleaseCommand(_arm);
        public ICommand Wait(float seconds) => new WaitCommand(seconds);
    }
}

using System.Collections.Generic;
using System.Numerics;

namespace RobotArm.Core.Interfaces
{
    public interface IRobotArm
    {
        IReadOnlyList<IJoint> Joints { get; }
        IGripper Gripper { get; }

        Vector3 GetEndEffectorPosition();
        Quaternion GetEndEffectorRotation();

        bool SetJointValue(string jointId, float value);
        bool MoveToTarget(Vector3 targetPosition);
        void ResetToHome();
    }
}
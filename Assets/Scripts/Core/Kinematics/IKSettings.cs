using System.Numerics;

namespace RobotArm.Core.Kinematics
{
    public class IKSettings
    {
        public int MaxIterations { get; set; } = 100;
        public float Tolerance { get; set; } = 0.005f;
        public float MaxStepDegrees { get; set; } = 180f;
        public Matrix4x4 BaseTransform { get; set; } = Matrix4x4.Identity;
    }
}

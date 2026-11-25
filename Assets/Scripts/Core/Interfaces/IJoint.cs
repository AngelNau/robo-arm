using System.Numerics;

namespace RobotArm.Core.Interfaces
{
    public interface IJoint
    {
        string Id { get; }
        float CurrentValue { get; }
        float MinLimit { get; }
        float MaxLimit { get; }
        Vector3 Axis { get; }

        /// <summary>Sets the joint angle (degrees) or offset (meters), clamped to limits.</summary>
        /// <returns>True if the requested value hit a joint limit.</returns>
        bool SetValue(float value);

        /// <summary>Returns the local transform matrix contributed by this joint.</summary>
        Matrix4x4 GetLocalTransform();
    }
}

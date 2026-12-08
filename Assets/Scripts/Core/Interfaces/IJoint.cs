using System.Numerics;

namespace RobotArm.Core.Interfaces
{
    public interface IJoint
    {
        string Id { get; }
        float CurrentValue { get; }
        float MinLimit { get; }
        float MaxLimit { get; }
        float HomeValue { get; }
        Vector3 Axis { get; }

        /// <summary>Sets the joint angle (degrees) or offset (meters), clamped to limits.</summary>
        /// <returns>True if the requested value hit a joint limit.</returns>
        bool SetValue(float value);

        /// <summary>Returns the local transform matrix contributed by this joint.</summary>
        Matrix4x4 GetLocalTransform();

        /// <summary>True if the joint turns the links after it, false if it only shifts them.</summary>
        bool IsRotational { get; }

        /// <summary>
        /// Calculates the change in value that brings a point moved by this joint as close as possible
        /// to the desired point. Limits are not considered.
        /// </summary>
        /// <returns>False if the joint cannot influence the distance, e.g. because the point is on its axis.</returns>
        bool TryGetStep(Vector3 pivot, Vector3 worldAxis, Vector3 currentPoint, Vector3 desiredPoint, out float step);
    }
}

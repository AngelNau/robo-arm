using System.Collections.Generic;
using System.Numerics;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Model
{
    public interface IArmComponent
    {
        string Id { get; }
        IArmComponent Parent { get; }
        IJoint Joint { get; }
        Vector3 LocalOffset { get; }
        Matrix4x4 LocalTransform { get; }
        Matrix4x4 WorldTransform { get; }
        Vector3 WorldPosition { get; }
        IReadOnlyList<IArmComponent> Children { get; }

        void UpdateWorldTransform(Matrix4x4 parentWorldTransform);
        IEnumerable<IArmComponent> Traverse();
    }
}

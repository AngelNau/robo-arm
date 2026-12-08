using System;
using System.Collections.Generic;
using System.Numerics;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Model
{
    public abstract class ArmComponentBase : IArmComponent
    {
        public string Id { get; }
        public IArmComponent Parent { get; private set; }
        public virtual IJoint Joint => null;
        public Vector3 LocalOffset { get; }
        public Matrix4x4 WorldTransform { get; protected set; } = Matrix4x4.Identity;
        public Vector3 WorldPosition => WorldTransform.Translation;

        public abstract Matrix4x4 LocalTransform { get; }
        public abstract IReadOnlyList<IArmComponent> Children { get; }

        protected ArmComponentBase(string id, Vector3 localOffset)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Component id cannot be empty.", nameof(id));

            Id = id;
            LocalOffset = localOffset;
        }

        internal void SetParent(IArmComponent parent)
        {
            Parent = parent;
        }

        public virtual void UpdateWorldTransform(Matrix4x4 parentWorldTransform)
        {
            WorldTransform = LocalTransform * parentWorldTransform;
        }

        public abstract IEnumerable<IArmComponent> Traverse();
    }
}

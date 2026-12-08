using System;
using System.Collections.Generic;
using System.Numerics;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Model
{
    public class ArmSegment : ArmComponentBase
    {
        private readonly List<IArmComponent> _children = new List<IArmComponent>();

        public override IJoint Joint { get; }
        public override IReadOnlyList<IArmComponent> Children => _children;

        public override Matrix4x4 LocalTransform
        {
            get
            {
                Matrix4x4 jointMatrix = Joint != null ? Joint.GetLocalTransform() : Matrix4x4.Identity;
                return jointMatrix * Matrix4x4.CreateTranslation(LocalOffset);
            }
        }

        public ArmSegment(string id, Vector3 localOffset, IJoint joint = null)
            : base(id, localOffset)
        {
            Joint = joint;
        }

        public void AddChild(ArmComponentBase child)
        {
            if (child == null)
                throw new ArgumentNullException(nameof(child));
            if (child == this || IsAncestor(child))
                throw new InvalidOperationException("Cannot add self or ancestor as a child (cycle detected).");

            child.SetParent(this);
            _children.Add(child);
        }

        public bool RemoveChild(ArmComponentBase child)
        {
            if (child == null || !_children.Remove(child))
                return false;

            child.SetParent(null);
            return true;
        }

        public override void UpdateWorldTransform(Matrix4x4 parentWorldTransform)
        {
            base.UpdateWorldTransform(parentWorldTransform);

            for (int i = 0; i < _children.Count; i++)
            {
                _children[i].UpdateWorldTransform(WorldTransform);
            }
        }

        public override IEnumerable<IArmComponent> Traverse()
        {
            yield return this;

            for (int i = 0; i < _children.Count; i++)
            {
                foreach (IArmComponent descendant in _children[i].Traverse())
                {
                    yield return descendant;
                }
            }
        }

        private bool IsAncestor(IArmComponent candidate)
        {
            IArmComponent current = Parent;
            while (current != null)
            {
                if (current == candidate) return true;
                current = current.Parent;
            }
            return false;
        }
    }
}

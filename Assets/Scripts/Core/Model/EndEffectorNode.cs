using System;
using System.Collections.Generic;
using System.Numerics;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Model
{
    public class EndEffectorNode : ArmComponentBase
    {
        public IGripper Gripper { get; }

        public override Matrix4x4 LocalTransform => Matrix4x4.CreateTranslation(LocalOffset);
        public override IReadOnlyList<IArmComponent> Children => Array.Empty<IArmComponent>();

        public EndEffectorNode(string id, Vector3 localOffset, IGripper gripper = null)
            : base(id, localOffset)
        {
            Gripper = gripper;
        }

        public override IEnumerable<IArmComponent> Traverse()
        {
            yield return this;
        }
    }
}

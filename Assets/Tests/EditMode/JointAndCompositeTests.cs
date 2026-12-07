using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using RobotArm.Core.Model;

namespace RobotArm.Tests
{
    public class JointAndCompositeTests
    {
        private const float Tolerance = 1e-4f;

        [Test]
        public void RevoluteJoint_ClampsLimits_AndReportsLimitHit()
        {
            var joint = new RevoluteJoint("shoulder", Vector3.UnitZ, -90f, 90f);

            Assert.IsFalse(joint.SetValue(45f));
            Assert.AreEqual(45f, joint.CurrentValue, Tolerance);

            Assert.IsTrue(joint.SetValue(120f));
            Assert.AreEqual(90f, joint.CurrentValue, Tolerance);

            Assert.IsTrue(joint.SetValue(-150f));
            Assert.AreEqual(-90f, joint.CurrentValue, Tolerance);
        }

        [Test]
        public void PrismaticJoint_TranslatesAlongNormalizedAxis()
        {
            var joint = new PrismaticJoint("extender", new Vector3(0f, 2f, 0f), 0f, 1.5f);
            joint.SetValue(0.75f);

            Vector3 translation = joint.GetLocalTransform().Translation;
            Assert.AreEqual(0f, translation.X, Tolerance);
            Assert.AreEqual(0.75f, translation.Y, Tolerance);
            Assert.AreEqual(0f, translation.Z, Tolerance);
        }

        [Test]
        public void JointBase_InvalidConfig_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() =>
                new RevoluteJoint("bad", Vector3.Zero, -10f, 10f));
            Assert.Throws<ArgumentException>(() =>
                new PrismaticJoint("bad", Vector3.UnitY, 5f, 1f));
        }

        [Test]
        public void CompositeTree_PropagatesRevoluteAndPrismaticTransforms()
        {
            var baseSeg = new ArmSegment("base", Vector3.Zero);
            var shoulderJoint = new RevoluteJoint("shoulder_j", Vector3.UnitZ, -180f, 180f);
            var shoulder = new ArmSegment("shoulder", new Vector3(0f, 1f, 0f), shoulderJoint);
            var elbowJoint = new PrismaticJoint("elbow_j", Vector3.UnitY, 0f, 1f);
            var elbow = new ArmSegment("elbow", new Vector3(0f, 2f, 0f), elbowJoint);
            var gripper = new EndEffectorNode("gripper", new Vector3(0f, 1f, 0f));

            baseSeg.AddChild(shoulder);
            shoulder.AddChild(elbow);
            elbow.AddChild(gripper);

            // At rest: (0, 1 + 2 + 1, 0) = (0, 4, 0)
            baseSeg.UpdateWorldTransform(Matrix4x4.Identity);
            AssertVectorEqual(new Vector3(0f, 4f, 0f), gripper.WorldPosition);

            // Rotate shoulder +90 deg around +Z (points along -X) and extend elbow by +0.5m
            shoulderJoint.SetValue(90f);
            elbowJoint.SetValue(0.5f);
            baseSeg.UpdateWorldTransform(Matrix4x4.Identity);

            AssertVectorEqual(new Vector3(0f, 1f, 0f), shoulder.WorldPosition);
            AssertVectorEqual(new Vector3(-2.5f, 1f, 0f), elbow.WorldPosition);
            AssertVectorEqual(new Vector3(-3.5f, 1f, 0f), gripper.WorldPosition);
        }

        [Test]
        public void CompositeTree_Traverse_ReturnsAllNodesInOrder()
        {
            var root = new ArmSegment("base", Vector3.Zero);
            var seg1 = new ArmSegment("seg1", Vector3.UnitY);
            var leaf = new EndEffectorNode("tip", Vector3.UnitY);

            root.AddChild(seg1);
            seg1.AddChild(leaf);

            string[] ids = root.Traverse().Select(n => n.Id).ToArray();
            Assert.AreEqual(new[] { "base", "seg1", "tip" }, ids);
        }

        [Test]
        public void ArmSegment_PreventCycles()
        {
            var root = new ArmSegment("base", Vector3.Zero);
            var child = new ArmSegment("child", Vector3.UnitY);
            root.AddChild(child);

            Assert.Throws<InvalidOperationException>(() => child.AddChild(root));
        }

        private static void AssertVectorEqual(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.X, actual.X, Tolerance, "X mismatch");
            Assert.AreEqual(expected.Y, actual.Y, Tolerance, "Y mismatch");
            Assert.AreEqual(expected.Z, actual.Z, Tolerance, "Z mismatch");
        }
    }
}

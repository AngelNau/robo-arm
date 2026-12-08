using System.Numerics;
using NUnit.Framework;
using RobotArm.Core.Construction;
using RobotArm.Core.Kinematics;
using RobotArm.Core.Model;

namespace RobotArm.Tests
{
    /// <summary>Shows that a joint type the core does not know works with the factory and both solvers.</summary>
    public class ExtensionTests
    {
        /// <summary>A hinge behind a gearbox: the value is the motor angle, which is a multiple of the hinge angle.</summary>
        private class GearedJoint : JointBase
        {
            private const float Ratio = 10f;

            public GearedJoint(string id, Vector3 axis, float min, float max)
                : base(id, axis, min, max)
            {
            }

            public override bool IsRotational => true;

            public override Matrix4x4 GetLocalTransform() => Hinge.GetLocalTransform();

            public override bool TryGetStep(
                Vector3 pivot, Vector3 worldAxis, Vector3 currentPoint, Vector3 desiredPoint, out float step)
            {
                bool canMove = Hinge.TryGetStep(pivot, worldAxis, currentPoint, desiredPoint, out float hingeStep);
                step = hingeStep * Ratio;
                return canMove;
            }

            private RevoluteJoint Hinge =>
                new RevoluteJoint(Id, Axis, MinLimit / Ratio, MaxLimit / Ratio, CurrentValue / Ratio);
        }

        [TestCase("CCD")]
        [TestCase("FABRIK")]
        public void NewJointType_WorksWithFactoryAndSolver(string solverName)
        {
            var joints = new JointFactory();
            joints.Register("Geared", c => new GearedJoint(c.Id, c.Axis.ToVector3(), c.Min, c.Max));

            AssembledArm arm = new ArmConfigLoader(joints).BuildFromJson(@"{
                ""segments"": [
                    { ""id"": ""lower"", ""joint"": { ""id"": ""a"", ""type"": ""Geared"",
                      ""axis"": { ""x"": 0, ""y"": 0, ""z"": 1 }, ""min"": -1700, ""max"": 1700 } },
                    { ""id"": ""upper"", ""offset"": { ""x"": 0, ""y"": 1, ""z"": 0 }, ""joint"": { ""id"": ""b"", ""type"": ""Geared"",
                      ""axis"": { ""x"": 0, ""y"": 0, ""z"": 1 }, ""min"": -1500, ""max"": 1500 } }
                ],
                ""endEffector"": { ""id"": ""tcp"", ""offset"": { ""x"": 0, ""y"": 1, ""z"": 0 } }
            }");

            IIKSolver solver = solverName == "CCD" ? new CCDSolver() : (IIKSolver)new FABRIKSolver();
            IKResult result = solver.Solve(arm.Root, arm.EndEffector, new Vector3(1.2f, 0.7f, 0f));

            Assert.IsTrue(result.ReachedTarget, $"Final error: {result.FinalError}");
        }
    }
}

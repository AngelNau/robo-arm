using System;
using System.Numerics;
using NUnit.Framework;
using RobotArm.Core.Construction;
using RobotArm.Core.Interfaces;
using RobotArm.Core.Kinematics;

namespace RobotArm.Tests
{
    public class FallbackSolverTests
    {
        private const int TargetCount = 1000;

        private static AssembledArm BuildArm()
        {
            return new ArmBuilder("TestArm")
                .AddRevoluteSegment("turret", new Vector3(0f, 0.5f, 0f), "turret", Vector3.UnitY, -180f, 180f)
                .AddRevoluteSegment("shoulder", Vector3.Zero, "shoulder", Vector3.UnitZ, -120f, 120f)
                .AddRevoluteSegment("elbow", Vector3.UnitY, "elbow", Vector3.UnitZ, -135f, 135f)
                .AddRevoluteSegment("wrist", Vector3.UnitY, "wrist", Vector3.UnitZ, -90f, 90f)
                .WithEndEffector("tcp", new Vector3(0f, 0.5f, 0f))
                .Build();
        }

        private static IIKSolver CreateFallback() => new FallbackSolver(new FABRIKSolver(), new CCDSolver());

        [Test]
        public void NeedsAtLeastOneSolver()
        {
            Assert.Throws<ArgumentException>(() => new FallbackSolver());
        }

        [Test]
        public void UnreachableTarget_LeavesArmInClosestPose()
        {
            AssembledArm arm = BuildArm();

            IKResult result = CreateFallback().Solve(arm.Root, arm.EndEffector, new Vector3(10f, 0.5f, 0f));

            Assert.IsFalse(result.ReachedTarget);
            Assert.AreEqual(7.5f, result.FinalError, 0.05f);
            Assert.AreEqual(
                result.FinalError, Vector3.Distance(arm.EndEffector.WorldPosition, result.TargetPosition), 1e-3f);
        }

        /// <summary>The numbers in docs/arm-and-kinematics.md come from this test's output.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void Benchmark_FallbackSolvesMoreTargetsThanEitherSolver(bool startFromRandomPose)
        {
            int fabrik = Measure(new FABRIKSolver(), startFromRandomPose);
            int ccd = Measure(new CCDSolver(), startFromRandomPose);
            int fallback = Measure(CreateFallback(), startFromRandomPose);

            Assert.Greater(fallback, fabrik);
            Assert.Greater(fallback, ccd);
            Assert.GreaterOrEqual(fallback, TargetCount * 0.99f);
        }

        // Every target is the position of a random valid pose, so it is certainly reachable.
        private static int Measure(IIKSolver solver, bool startFromRandomPose)
        {
            var random = new Random(1);
            AssembledArm arm = BuildArm();
            int solved = 0;
            int iterations = 0;
            double error = 0;
            double milliseconds = 0;

            for (int i = 0; i < TargetCount; i++)
            {
                SetRandomPose(arm, random);
                Vector3 target = arm.EndEffector.WorldPosition;

                if (startFromRandomPose)
                    SetRandomPose(arm, random);
                else
                    arm.ResetToHome();

                IKResult result = solver.Solve(arm.Root, arm.EndEffector, target);
                solved += result.ReachedTarget ? 1 : 0;
                iterations += result.Iterations;
                error += result.FinalError;
                milliseconds += result.ElapsedMilliseconds;
            }

            TestContext.WriteLine(
                $"{solver.Name}, start: {(startFromRandomPose ? "random" : "home")} | solved {solved}/{TargetCount} | " +
                $"error {error / TargetCount * 1000:F1} mm | {(float)iterations / TargetCount:F1} iterations | " +
                $"{milliseconds / TargetCount:F3} ms");
            return solved;
        }

        private static void SetRandomPose(AssembledArm arm, Random random)
        {
            foreach (IJoint joint in arm.Joints)
                joint.SetValue(joint.MinLimit + (float)random.NextDouble() * (joint.MaxLimit - joint.MinLimit));
            arm.Root.UpdateWorldTransform(Matrix4x4.Identity);
        }
    }
}

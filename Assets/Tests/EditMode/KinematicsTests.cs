using System;
using System.Numerics;
using NUnit.Framework;
using RobotArm.Core.Interfaces;
using RobotArm.Core.Kinematics;
using RobotArm.Core.Model;

namespace RobotArm.Tests
{
    public class KinematicsTests
    {
        private const float Tolerance = 1e-3f;

        private static (ArmSegment root, EndEffectorNode tip) BuildFourDofArm()
        {
            var baseSeg = new ArmSegment("base", Vector3.Zero);
            var turret = new ArmSegment("turret", new Vector3(0f, 0.5f, 0f),
                new RevoluteJoint("base_yaw", Vector3.UnitY, -180f, 180f));
            var shoulder = new ArmSegment("shoulder", Vector3.Zero,
                new RevoluteJoint("shoulder_pitch", Vector3.UnitZ, -120f, 120f));
            var elbow = new ArmSegment("elbow", new Vector3(0f, 1.0f, 0f),
                new RevoluteJoint("elbow_pitch", Vector3.UnitZ, -135f, 135f));
            var wrist = new ArmSegment("wrist", new Vector3(0f, 1.0f, 0f),
                new RevoluteJoint("wrist_pitch", Vector3.UnitZ, -90f, 90f));
            var tip = new EndEffectorNode("gripper", new Vector3(0f, 0.5f, 0f));

            baseSeg.AddChild(turret);
            turret.AddChild(shoulder);
            shoulder.AddChild(elbow);
            elbow.AddChild(wrist);
            wrist.AddChild(tip);

            return (baseSeg, tip);
        }

        private static IIKSolver CreateSolver(string solverType) => solverType switch
        {
            "CCD" => new CCDSolver(),
            "FABRIK" => new FABRIKSolver(),
            _ => throw new ArgumentOutOfRangeException(nameof(solverType))
        };

        [Test]
        public void ForwardKinematics_ComputesPoseAndExtractsChain()
        {
            var (root, tip) = BuildFourDofArm();
            var fk = new ForwardKinematics();

            var chain = fk.GetChainTo(root, tip);
            Assert.AreEqual(6, chain.Count);
            Assert.AreEqual("base", chain[0].Id);
            Assert.AreEqual("gripper", chain[5].Id);

            EndEffectorPose pose = fk.ComputePose(root, tip);
            Assert.AreEqual(0f, pose.Position.X, Tolerance);
            Assert.AreEqual(3.0f, pose.Position.Y, Tolerance);
            Assert.AreEqual(0f, pose.Position.Z, Tolerance);
        }

        [TestCase("CCD", 1.2f, 1.5f, 0.8f)]
        [TestCase("FABRIK", 1.2f, 1.5f, 0.8f)]
        [TestCase("CCD", -1.0f, 1.2f, -0.9f)]
        [TestCase("FABRIK", -1.0f, 1.2f, -0.9f)]
        [TestCase("CCD", 0.0f, 1.8f, 1.2f)]     // YZ plane singularity escape
        [TestCase("FABRIK", 0.0f, 1.8f, 1.2f)]  // YZ plane singularity escape
        public void IKSolver_ConvergesOnReachable3DTargets(string solverType, float x, float y, float z)
        {
            var (root, tip) = BuildFourDofArm();
            IIKSolver solver = CreateSolver(solverType);
            var target = new Vector3(x, y, z);

            IKResult result = solver.Solve(root, tip, target, new IKSettings
            {
                MaxIterations = 120,
                Tolerance = 0.01f
            });

            Assert.IsTrue(result.ReachedTarget,
                $"{solverType} failed to reach {target}. Final error: {result.FinalError:F4}m in {result.Iterations} iters.");
            Assert.LessOrEqual(Vector3.Distance(tip.WorldPosition, target), 0.01f);
        }

        [TestCase("CCD")]
        [TestCase("FABRIK")]
        public void IKSolver_RespectsJointLimits(string solverType)
        {
            var baseSeg = new ArmSegment("base", Vector3.Zero);
            var shoulderJoint = new RevoluteJoint("shoulder", Vector3.UnitZ, -45f, 45f);
            var shoulder = new ArmSegment("shoulder_seg", Vector3.Zero, shoulderJoint);
            var elbowJoint = new RevoluteJoint("elbow", Vector3.UnitZ, -30f, 30f);
            var elbow = new ArmSegment("elbow_seg", new Vector3(0f, 1f, 0f), elbowJoint);
            var tip = new EndEffectorNode("tip", new Vector3(0f, 1f, 0f));

            baseSeg.AddChild(shoulder);
            shoulder.AddChild(elbow);
            elbow.AddChild(tip);

            IIKSolver solver = CreateSolver(solverType);
            solver.Solve(baseSeg, tip, new Vector3(0f, -2f, 0f));

            Assert.GreaterOrEqual(shoulderJoint.CurrentValue, -45f - Tolerance);
            Assert.LessOrEqual(shoulderJoint.CurrentValue, 45f + Tolerance);
            Assert.GreaterOrEqual(elbowJoint.CurrentValue, -30f - Tolerance);
            Assert.LessOrEqual(elbowJoint.CurrentValue, 30f + Tolerance);
        }

        [TestCase("CCD")]
        [TestCase("FABRIK")]
        public void IKSolver_UnreachableTarget_StopsGracefullyWithClosestPose(string solverType)
        {
            var (root, tip) = BuildFourDofArm();
            IIKSolver solver = CreateSolver(solverType);
            var unreachable = new Vector3(10f, 0.5f, 0f);

            IKResult result = solver.Solve(root, tip, unreachable);

            Assert.IsFalse(result.ReachedTarget);
            Assert.IsFalse(float.IsNaN(result.FinalError));
            // Max horizontal reach from shoulder at (0,0.5,0) is 2.5m -> closest error ~7.5m
            Assert.AreEqual(7.5f, result.FinalError, 0.05f);
        }

        [TestCase("CCD")]
        [TestCase("FABRIK")]
        public void IKSolver_SupportsMixedRevoluteAndPrismaticArm(string solverType)
        {
            var root = new ArmSegment("base", Vector3.Zero);
            var shoulder = new ArmSegment("shoulder", Vector3.Zero,
                new RevoluteJoint("shoulder_j", Vector3.UnitZ, -180f, 180f));
            var telescope = new ArmSegment("telescope", new Vector3(0f, 1f, 0f),
                new PrismaticJoint("slide_j", Vector3.UnitY, 0f, 1.5f));
            var tip = new EndEffectorNode("tip", new Vector3(0f, 0.5f, 0f));

            root.AddChild(shoulder);
            shoulder.AddChild(telescope);
            telescope.AddChild(tip);

            // At (-2.2, 0, 0), the arm must rotate +90 deg AND extend the prismatic joint by 0.7m
            var target = new Vector3(-2.2f, 0f, 0f);
            IKResult result = CreateSolver(solverType).Solve(root, tip, target, new IKSettings
            {
                MaxIterations = 100,
                Tolerance = 0.01f
            });

            Assert.IsTrue(result.ReachedTarget, $"{solverType} error: {result.FinalError:F4}");
            Assert.AreEqual(0.7f, telescope.Joint.CurrentValue, 0.02f);
        }

        [Test]
        public void Benchmark_CompareCCDAndFABRIK_AccuracyAndSpeed()
        {
            Vector3[] targets =
            {
                new Vector3(1.5f, 1.5f, 0.0f),
                new Vector3(1.0f, 1.2f, 1.0f),
                new Vector3(-1.2f, 1.0f, 0.9f),
                new Vector3(0.4f, 2.2f, -0.8f),
                new Vector3(-0.7f, 0.8f, -1.4f),
                new Vector3(0.0f, 1.6f, 1.3f)
            };

            foreach (string name in new[] { "CCD", "FABRIK" })
            {
                IIKSolver solver = CreateSolver(name);
                float totalError = 0f;
                int totalIters = 0;
                double totalMs = 0;
                int solvedCount = 0;

                foreach (Vector3 target in targets)
                {
                    var (root, tip) = BuildFourDofArm();
                    IKResult res = solver.Solve(root, tip, target, new IKSettings
                    {
                        MaxIterations = 150,
                        Tolerance = 0.005f
                    });

                    totalError += res.FinalError;
                    totalIters += res.Iterations;
                    totalMs += res.ElapsedMilliseconds;
                    if (res.ReachedTarget) solvedCount++;
                }

                TestContext.WriteLine(
                    $"[{name}] Solved: {solvedCount}/{targets.Length} | " +
                    $"Avg Error: {totalError / targets.Length:F5}m | " +
                    $"Avg Iters: {(float)totalIters / targets.Length:F1} | " +
                    $"Avg Time: {totalMs / targets.Length:F3}ms");

                Assert.AreEqual(targets.Length, solvedCount, $"{name} did not solve all benchmark targets.");
            }
        }
    }
}

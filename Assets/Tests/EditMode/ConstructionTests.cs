using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using NUnit.Framework;
using RobotArm.Core.Construction;
using RobotArm.Core.Kinematics;
using RobotArm.Core.Model;
using RobotArm.Core.Model.Gripper;

namespace RobotArm.Tests
{
    public class ConstructionTests
    {
        private const float Tolerance = 1e-4f;

        private const string FourDofJson = @"{
            ""name"": ""4-DOF Industrial Arm"",
            ""baseId"": ""base"",
            ""baseOffset"": { ""x"": 0, ""y"": 0, ""z"": 0 },
            ""segments"": [
                {
                    ""id"": ""turret"",
                    ""offset"": { ""x"": 0, ""y"": 0.5, ""z"": 0 },
                    ""joint"": { ""id"": ""j_turret"", ""type"": ""Revolute"", ""axis"": { ""x"": 0, ""y"": 1, ""z"": 0 }, ""min"": -180, ""max"": 180, ""initial"": 0 }
                },
                {
                    ""id"": ""shoulder"",
                    ""offset"": { ""x"": 0, ""y"": 0, ""z"": 0 },
                    ""joint"": { ""id"": ""j_shoulder"", ""type"": ""Revolute"", ""axis"": { ""x"": 0, ""y"": 0, ""z"": 1 }, ""min"": -120, ""max"": 120, ""initial"": 0 }
                },
                {
                    ""id"": ""elbow"",
                    ""offset"": { ""x"": 0, ""y"": 1.0, ""z"": 0 },
                    ""joint"": { ""id"": ""j_elbow"", ""type"": ""Revolute"", ""axis"": { ""x"": 0, ""y"": 0, ""z"": 1 }, ""min"": -135, ""max"": 135, ""initial"": 0 }
                },
                {
                    ""id"": ""wrist"",
                    ""offset"": { ""x"": 0, ""y"": 1.0, ""z"": 0 },
                    ""joint"": { ""id"": ""j_wrist"", ""type"": ""Revolute"", ""axis"": { ""x"": 0, ""y"": 0, ""z"": 1 }, ""min"": -90, ""max"": 90, ""initial"": 0 }
                }
            ],
            ""endEffector"": {
                ""id"": ""tcp"",
                ""offset"": { ""x"": 0, ""y"": 0.5, ""z"": 0 },
                ""gripper"": {
                    ""id"": ""parallel_jaw"",
                    ""type"": ""Parallel"",
                    ""maxPayloadKg"": 6.5,
                    ""minWidthMeters"": 0.05,
                    ""maxWidthMeters"": 0.3
                }
            }
        }";

        private const string MixedTelescopicJson = @"{
            ""name"": ""Telescopic Magnetic Arm"",
            ""segments"": [
                {
                    ""id"": ""shoulder"",
                    ""offset"": { ""x"": 0, ""y"": 0, ""z"": 0 },
                    ""joint"": { ""id"": ""j_shoulder"", ""type"": ""Revolute"", ""axis"": { ""x"": 0, ""y"": 0, ""z"": 1 }, ""min"": -180, ""max"": 180 }
                },
                {
                    ""id"": ""telescope"",
                    ""offset"": { ""x"": 0, ""y"": 1.0, ""z"": 0 },
                    ""joint"": { ""id"": ""j_telescope"", ""type"": ""Prismatic"", ""axis"": { ""x"": 0, ""y"": 1, ""z"": 0 }, ""min"": 0, ""max"": 1.5 }
                }
            ],
            ""endEffector"": {
                ""id"": ""tip"",
                ""offset"": { ""x"": 0, ""y"": 0.5, ""z"": 0 },
                ""gripper"": {
                    ""id"": ""mag_head"",
                    ""type"": ""Magnetic""
                }
            }
        }";

        [Test]
        public void ArmBuilder_FluentApi_BuildsHierarchyAndInitializesWorldTransforms()
        {
            var gripper = new GripperFactory().Create("g1", "Vacuum");

            AssembledArm arm = new ArmBuilder("TestArm")
                .WithBase("base")
                .AddRevoluteSegment("shoulder", Vector3.Zero, "j1", Vector3.UnitZ, -120f, 120f, initialDegrees: 90f)
                .AddPrismaticSegment("boom", new Vector3(0f, 1f, 0f), "j2", Vector3.UnitY, 0f, 1f, initialMeters: 0.5f)
                .WithEndEffector("tip", new Vector3(0f, 0.5f, 0f), gripper)
                .Build();

            Assert.AreEqual("TestArm", arm.Name);
            Assert.AreEqual(2, arm.Joints.Count);
            Assert.IsTrue(arm.ComponentsById.ContainsKey("boom"));
            Assert.IsTrue(arm.JointsById.ContainsKey("j1"));
            Assert.AreSame(gripper, arm.Gripper);

            // At 90 deg around +Z, +Y maps to -X; total length = 1.0 + 0.5 + 0.5 = 2.0
            Assert.AreEqual(-2.0f, arm.EndEffector.WorldPosition.X, Tolerance);
            Assert.AreEqual(0.0f, arm.EndEffector.WorldPosition.Y, Tolerance);
            Assert.AreEqual(0.0f, arm.EndEffector.WorldPosition.Z, Tolerance);

            // ResetToHome keeps home values (90 deg and 0.5m)
            arm.Joints[0].SetValue(0f);
            arm.ResetToHome();
            Assert.AreEqual(90f, arm.Joints[0].CurrentValue, Tolerance);
            Assert.AreEqual(-2.0f, arm.EndEffector.WorldPosition.X, Tolerance);
        }

        [Test]
        public void ArmBuilder_RejectsInvalidConstruction()
        {
            // Missing end effector
            Assert.Throws<InvalidOperationException>(() =>
                new ArmBuilder().WithBase("base").AddFixedSegment("link1", Vector3.UnitY).Build());

            // Duplicate component id
            Assert.Throws<InvalidOperationException>(() =>
                new ArmBuilder().WithBase("dup").AddFixedSegment("dup", Vector3.UnitY));

            // Duplicate joint id
            Assert.Throws<InvalidOperationException>(() =>
                new ArmBuilder()
                    .WithBase("base")
                    .AddRevoluteSegment("s1", Vector3.Zero, "j_dup", Vector3.UnitZ, -90f, 90f)
                    .AddRevoluteSegment("s2", Vector3.UnitY, "j_dup", Vector3.UnitZ, -90f, 90f));

            // Adding segment after end effector
            Assert.Throws<InvalidOperationException>(() =>
                new ArmBuilder()
                    .WithBase("base")
                    .WithEndEffector("tip", Vector3.UnitY)
                    .AddFixedSegment("late", Vector3.UnitY));
        }

        [Test]
        public void GripperFactory_CreatesAllBuiltInTypes_AndSupportsCustomRegistration()
        {
            var factory = new GripperFactory();

            RobotGripper parallel = factory.Create("g_p", "parallel");
            RobotGripper vacuum = factory.Create("g_v", "VACUUM");
            RobotGripper magnetic = factory.Create("g_m", "Magnetic");

            Assert.IsInstanceOf<ParallelGripStrategy>(parallel.Strategy);
            Assert.IsInstanceOf<VacuumGripStrategy>(vacuum.Strategy);
            Assert.IsInstanceOf<MagneticGripStrategy>(magnetic.Strategy);

            Assert.Throws<NotSupportedException>(() => factory.Create("g_bad", "LaserClaw"));

            // Extensibility check (OCP)
            factory.RegisterStrategy("HeavyMagnet", cfg => new MagneticGripStrategy(maxPayloadKg: 25f));
            RobotGripper heavy = factory.Create("g_h", "HeavyMagnet");
            Assert.AreEqual(25f, heavy.Strategy.MaxPayloadKg, Tolerance);
        }

        [Test]
        public void ArmConfigLoader_BuildsFourDofArmFromJson_AndSolvesWithIK()
        {
            var loader = new ArmConfigLoader();
            AssembledArm arm = loader.BuildFromJson(FourDofJson);

            Assert.AreEqual("4-DOF Industrial Arm", arm.Name);
            Assert.AreEqual(4, arm.Joints.Count);
            Assert.AreEqual(3.0f, arm.EndEffector.WorldPosition.Y, Tolerance);

            var gripper = arm.Gripper as RobotGripper;
            Assert.IsNotNull(gripper);
            Assert.AreEqual("Parallel", gripper.Strategy.Name);
            Assert.AreEqual(6.5f, gripper.Strategy.MaxPayloadKg, Tolerance);

            // End-to-end verification with FABRIKSolver
            var solver = new FABRIKSolver();
            var target = new Vector3(1.2f, 1.5f, 0.8f);
            IKResult result = solver.Solve(arm.Root, arm.EndEffector, target, new IKSettings { Tolerance = 0.01f });

            Assert.IsTrue(result.ReachedTarget, $"Expected convergence, got error={result.FinalError:F4}");
            Assert.LessOrEqual(result.FinalError, 0.01f);
        }

        [Test]
        public void ArmConfigLoader_BuildsMixedRevolutePrismaticArmFromJson_AndSolvesWithIK()
        {
            var loader = new ArmConfigLoader();
            AssembledArm arm = loader.BuildFromJson(MixedTelescopicJson);

            Assert.AreEqual(2, arm.Joints.Count);
            Assert.IsInstanceOf<RevoluteJoint>(arm.Joints[0]);
            Assert.IsInstanceOf<PrismaticJoint>(arm.Joints[1]);

            var gripper = arm.Gripper as RobotGripper;
            Assert.IsNotNull(gripper);
            Assert.IsInstanceOf<MagneticGripStrategy>(gripper.Strategy);

            var solver = new FABRIKSolver();
            var target = new Vector3(-2.2f, 0f, 0f);
            IKResult result = solver.Solve(arm.Root, arm.EndEffector, target, new IKSettings { Tolerance = 0.01f });

            Assert.IsTrue(result.ReachedTarget, $"Expected convergence, got error={result.FinalError:F4}");
            Assert.AreEqual(0.7f, arm.Joints[1].CurrentValue, 0.02f);
        }

        [Test]
        public void ArmConfigLoader_SerializeDeserializeRoundTrip_AndLoadFromFile()
        {
            var loader = new ArmConfigLoader();
            var original = new ArmConfig
            {
                Name = "RoundTrip Arm",
                BaseId = "root_base",
                BaseOffset = Vector3Dto.FromVector3(new Vector3(0f, 0.25f, 0f)),
                Segments = new List<SegmentConfig>
                {
                    new SegmentConfig
                    {
                        Id = "arm_1",
                        Offset = Vector3Dto.FromVector3(new Vector3(0f, 1.0f, 0f)),
                        Joint = new JointConfig
                        {
                            Id = "j_1",
                            Type = "Revolute",
                            Axis = Vector3Dto.FromVector3(Vector3.UnitZ),
                            Min = -90f,
                            Max = 90f,
                            Initial = 15f
                        }
                    }
                },
                EndEffector = new EndEffectorConfig
                {
                    Id = "ee",
                    Offset = Vector3Dto.FromVector3(new Vector3(0f, 0.5f, 0f)),
                    Gripper = new GripperConfig
                    {
                        Id = "vac_1",
                        Type = "Vacuum",
                        MaxPayloadKg = 2.5f
                    }
                }
            };

            string tempPath = Path.Combine(Path.GetTempPath(), $"robot_arm_test_{Guid.NewGuid():N}.json");
            try
            {
                File.WriteAllText(tempPath, loader.Serialize(original));
                AssembledArm rebuilt = loader.BuildFromFile(tempPath);

                Assert.AreEqual("RoundTrip Arm", rebuilt.Name);
                Assert.AreEqual("root_base", rebuilt.Root.Id);
                Assert.AreEqual(15f, rebuilt.Joints[0].CurrentValue, Tolerance);
                Assert.AreEqual(2.5f, ((RobotGripper)rebuilt.Gripper).Strategy.MaxPayloadKg, Tolerance);
            }
            finally
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
            }
        }
    }
}
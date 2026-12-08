using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using RobotArm.Core.Construction;
using RobotArm.Core.Facade;
using RobotArm.Core.Interfaces;
using RobotArm.Core.Kinematics;
using RobotArm.Core.Model.Gripper;

namespace RobotArm.Tests
{
    public class RobotArmFacadeTests
    {
        private const float Tolerance = 1e-3f;

        private static RobotArmFacade CreateFourDofFacade()
        {
            var gripper = new GripperFactory().Create("g1", "Parallel");
            AssembledArm arm = new ArmBuilder("FacadeTestArm")
                .WithBase("base")
                .AddRevoluteSegment("turret", new Vector3(0f, 0.5f, 0f), "j_turret", Vector3.UnitY, -180f, 180f)
                .AddRevoluteSegment("shoulder", Vector3.Zero, "j_shoulder", Vector3.UnitZ, -120f, 120f)
                .AddRevoluteSegment("elbow", new Vector3(0f, 1.0f, 0f), "j_elbow", Vector3.UnitZ, -135f, 135f)
                .AddRevoluteSegment("wrist", new Vector3(0f, 1.0f, 0f), "j_wrist", Vector3.UnitZ, -90f, 90f)
                .WithEndEffector("tcp", new Vector3(0f, 0.5f, 0f), gripper)
                .Build();

            return new RobotArmFacade(arm, new FABRIKSolver(), ikSettings: new IKSettings
            {
                MaxIterations = 120,
                Tolerance = 0.01f
            });
        }

        [Test]
        public void SetJointValue_UpdatesFKPose_ReportsLimitHit_AndThrowsOnUnknownId()
        {
            IRobotArm arm = CreateFourDofFacade();

            Assert.AreEqual(3.0f, arm.GetEndEffectorPosition().Y, Tolerance);

            bool hitLimit = arm.SetJointValue("j_shoulder", 90f);
            Assert.IsFalse(hitLimit);
            Assert.AreEqual(-2.5f, arm.GetEndEffectorPosition().X, Tolerance);
            Assert.AreEqual(0.5f, arm.GetEndEffectorPosition().Y, Tolerance);

            bool clamped = arm.SetJointValue("j_shoulder", 200f);
            Assert.IsTrue(clamped);

            Assert.Throws<KeyNotFoundException>(() => arm.SetJointValue("nonexistent_joint", 10f));
        }

        [Test]
        public void MoveToTarget_ConvergesWithBothSwappedIKStrategies()
        {
            RobotArmFacade facade = CreateFourDofFacade();
            var target = new Vector3(1.2f, 1.5f, 0.8f);

            // Default: FABRIK
            Assert.IsTrue(facade.MoveToTarget(target));
            Assert.IsTrue(facade.LastIKResult.HasValue);
            Assert.AreEqual("FABRIK", facade.LastIKResult.Value.SolverName);
            Assert.LessOrEqual(Vector3.Distance(facade.GetEndEffectorPosition(), target), 0.01f);

            // Swap to CCD at runtime
            facade.ResetToHome();
            facade.SetIKSolver(new CCDSolver());
            Assert.IsTrue(facade.MoveToTarget(target));
            Assert.AreEqual("CCD", facade.LastIKResult.Value.SolverName);
            Assert.LessOrEqual(Vector3.Distance(facade.GetEndEffectorPosition(), target), 0.01f);
        }

        [Test]
        public void CaptureAndRestoreJointState_RestoresExactPose()
        {
            RobotArmFacade facade = CreateFourDofFacade();
            facade.SetJointValue("j_turret", 45f);
            facade.SetJointValue("j_shoulder", 30f);
            facade.SetJointValue("j_elbow", -40f);

            Vector3 savedPos = facade.GetEndEffectorPosition();
            Dictionary<string, float> snapshot = facade.CaptureJointState();

            facade.ResetToHome();
            Assert.AreEqual(3.0f, facade.GetEndEffectorPosition().Y, Tolerance);

            facade.RestoreJointState(snapshot);
            Vector3 restoredPos = facade.GetEndEffectorPosition();
            Assert.AreEqual(savedPos.X, restoredPos.X, Tolerance);
            Assert.AreEqual(savedPos.Y, restoredPos.Y, Tolerance);
            Assert.AreEqual(savedPos.Z, restoredPos.Z, Tolerance);
        }

        [Test]
        public void Update_TicksGripperStateMachine()
        {
            RobotArmFacade facade = CreateFourDofFacade();
            var gripper = (RobotGripper)facade.Gripper;
            gripper.SetCandidateObject(new GrippableObject("cube", massKg: 1.0f, widthMeters: 0.15f));

            gripper.Close();
            Assert.AreEqual(GripperState.Closing, facade.Gripper.State);

            facade.Update(0.5f);
            Assert.AreEqual(GripperState.Holding, facade.Gripper.State);
            Assert.IsTrue(facade.Gripper.IsHoldingObject);
        }
    }
}

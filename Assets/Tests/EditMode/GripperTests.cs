using System;
using NUnit.Framework;
using RobotArm.Core.Interfaces;
using RobotArm.Core.Model.Gripper;

namespace RobotArm.Tests
{
    public class GripperTests
    {
        private const float Tolerance = 1e-4f;

        [Test]
        public void ParallelGripper_FullPickAndReleaseStateLifecycle()
        {
            var strategy = new ParallelGripStrategy(maxPayloadKg: 5f, minWidthMeters: 0.05f, maxWidthMeters: 0.3f, closeDuration: 0.4f, openDuration: 0.4f);
            var gripper = new RobotGripper("main_gripper", strategy);
            var cube = new GrippableObject("cube_A", massKg: 1.5f, widthMeters: 0.2f);

            GrippableObject gripped = null;
            GrippableObject released = null;
            gripper.ObjectGripped += obj => gripped = obj;
            gripper.ObjectReleased += obj => released = obj;

            Assert.AreEqual(GripperState.Open, gripper.State);
            Assert.AreEqual(1f, gripper.OpenRatio, Tolerance);

            gripper.SetCandidateObject(cube);
            gripper.Close();
            Assert.AreEqual(GripperState.Closing, gripper.State);

            // Halfway closed
            gripper.Update(0.2f);
            Assert.AreEqual(GripperState.Closing, gripper.State);
            Assert.AreEqual(0.5f, gripper.OpenRatio, Tolerance);
            Assert.IsFalse(gripper.IsHoldingObject);

            // Finish closing -> Holding
            gripper.Update(0.2f);
            Assert.AreEqual(GripperState.Holding, gripper.State);
            Assert.AreEqual(0f, gripper.OpenRatio, Tolerance);
            Assert.IsTrue(gripper.IsHoldingObject);
            Assert.AreSame(cube, gripped);

            // Release -> Opening -> Open
            gripper.Open();
            Assert.AreEqual(GripperState.Opening, gripper.State);
            Assert.IsFalse(gripper.IsHoldingObject);
            Assert.AreSame(cube, released);

            gripper.Update(0.4f);
            Assert.AreEqual(GripperState.Open, gripper.State);
            Assert.AreEqual(1f, gripper.OpenRatio, Tolerance);
        }

        [Test]
        public void Strategies_EnforceDistinctPhysicalRules()
        {
            var steelBlock = new GrippableObject("steel", massKg: 4f, widthMeters: 0.5f, isFerromagnetic: true, hasSmoothSurface: false);
            var glassPane = new GrippableObject("glass", massKg: 2f, widthMeters: 0.5f, isFerromagnetic: false, hasSmoothSurface: true);
            var heavyCrate = new GrippableObject("crate", massKg: 12f, widthMeters: 0.2f, isFerromagnetic: true, hasSmoothSurface: true);

            var parallel = new ParallelGripStrategy(maxPayloadKg: 5f, minWidthMeters: 0.05f, maxWidthMeters: 0.35f);
            var vacuum = new VacuumGripStrategy(maxPayloadKg: 3f);
            var magnetic = new MagneticGripStrategy(maxPayloadKg: 8f);

            // Steel: too wide for parallel, too rough for vacuum, valid for magnetic
            Assert.IsFalse(parallel.CanGrip(steelBlock, out _));
            Assert.IsFalse(vacuum.CanGrip(steelBlock, out _));
            Assert.IsTrue(magnetic.CanGrip(steelBlock, out _));

            // Glass: too wide for parallel, valid for vacuum, non-ferromagnetic for magnetic
            Assert.IsFalse(parallel.CanGrip(glassPane, out _));
            Assert.IsTrue(vacuum.CanGrip(glassPane, out _));
            Assert.IsFalse(magnetic.CanGrip(glassPane, out _));

            // Heavy crate exceeds all payload limits
            Assert.IsFalse(parallel.CanGrip(heavyCrate, out _));
            Assert.IsFalse(vacuum.CanGrip(heavyCrate, out _));
            Assert.IsFalse(magnetic.CanGrip(heavyCrate, out _));
        }

        [Test]
        public void Closing_WithoutValidCandidate_FailsAndReturnsToOpen()
        {
            var gripper = new RobotGripper("mag", new MagneticGripStrategy(closeDuration: 0.1f));
            var plasticCube = new GrippableObject("plastic", massKg: 1f, widthMeters: 0.1f, isFerromagnetic: false);

            string failureMessage = null;
            gripper.GripFailed += msg => failureMessage = msg;

            gripper.SetCandidateObject(plasticCube);
            gripper.Close();
            gripper.Update(0.1f);

            Assert.AreEqual(GripperState.Open, gripper.State);
            Assert.IsFalse(gripper.IsHoldingObject);
            Assert.IsNotNull(failureMessage);
            Assert.AreEqual(failureMessage, gripper.LastFailureReason);
        }

        [Test]
        public void CancellingMidClose_TransitionsSmoothlyToOpening()
        {
            var gripper = new RobotGripper("g1", new ParallelGripStrategy(closeDuration: 1.0f, openDuration: 1.0f));
            gripper.Close();
            gripper.Update(0.5f);
            Assert.AreEqual(0.5f, gripper.OpenRatio, Tolerance);

            gripper.Open();
            Assert.AreEqual(GripperState.Opening, gripper.State);

            gripper.Update(0.25f);
            Assert.AreEqual(0.75f, gripper.OpenRatio, Tolerance);

            gripper.Update(0.25f);
            Assert.AreEqual(GripperState.Open, gripper.State);
            Assert.AreEqual(1f, gripper.OpenRatio, Tolerance);
        }

        [Test]
        public void SetStrategy_AllowedWhenOpen_ThrowsWhenHolding()
        {
            var gripper = new RobotGripper("g1", new VacuumGripStrategy(closeDuration: 0.1f));
            var steelCube = new GrippableObject("steel", massKg: 1f, widthMeters: 0.1f, isFerromagnetic: true, hasSmoothSurface: false);

            // Swap to magnetic while open -> succeeds
            gripper.SetStrategy(new MagneticGripStrategy(closeDuration: 0.1f));
            Assert.AreEqual("Magnetic", gripper.Strategy.Name);

            gripper.SetCandidateObject(steelCube);
            gripper.Close();
            gripper.Update(0.1f);
            Assert.AreEqual(GripperState.Holding, gripper.State);

            // Cannot hot-swap strategy while holding an object
            Assert.Throws<InvalidOperationException>(() =>
                gripper.SetStrategy(new ParallelGripStrategy()));
        }
    }
}

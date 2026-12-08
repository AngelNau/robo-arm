using System.Numerics;
using NUnit.Framework;
using RobotArm.Core.Construction;
using RobotArm.Core.Control;
using RobotArm.Core.Events;
using RobotArm.Core.Facade;
using RobotArm.Core.Interfaces;
using RobotArm.Core.Kinematics;
using RobotArm.Core.Model.Gripper;

namespace RobotArm.Tests
{
    /// <summary>Runs the demo with the real arm model instead of a fake, without Unity.</summary>
    public class DemoScenarioTests
    {
        private const float FrameTime = 1f / 60f;

        private static readonly Vector3 Pick = new Vector3(1f, 0.15f, 0.8f);
        private static readonly Vector3 Place = new Vector3(-1f, 0.15f, 0.8f);

        private RobotArmFacade _arm;
        private RobotGripper _gripper;
        private ArmController _controller;

        [SetUp]
        public void SetUp()
        {
            _gripper = new GripperFactory().Create("gripper", "Parallel");
            AssembledArm assembled = new ArmBuilder("DemoArm")
                .AddRevoluteSegment("turret", new Vector3(0f, 0.5f, 0f), "turret", Vector3.UnitY, -180f, 180f)
                .AddRevoluteSegment("shoulder", Vector3.Zero, "shoulder", Vector3.UnitZ, -120f, 120f)
                .AddRevoluteSegment("elbow", Vector3.UnitY, "elbow", Vector3.UnitZ, -135f, 135f)
                .AddRevoluteSegment("wrist", Vector3.UnitY, "wrist", Vector3.UnitZ, -90f, 90f)
                .WithEndEffector("tcp", new Vector3(0f, 0.5f, 0f), _gripper)
                .Build();
            _arm = new RobotArmFacade(assembled, new FallbackSolver(new FABRIKSolver(), new CCDSolver()));

            var events = new EventBus();
            _controller = new ArmController(_arm, new CommandScheduler(events), events);
            foreach (ICommand command in PickAndPlaceScenario.Create(new CommandFactory(_arm), Pick, Place, 0.5f))
                _controller.Enqueue(command);
        }

        [Test]
        public void PicksUpAndReleasesObjectAtTheRightPositions()
        {
            Vector3 grippedAt = Vector3.Zero;
            Vector3 releasedAt = Vector3.Zero;
            _gripper.ObjectGripped += _ => grippedAt = _arm.GetEndEffectorPosition();
            _gripper.ObjectReleased += _ => releasedAt = _arm.GetEndEffectorPosition();
            _gripper.SetCandidateObject(new GrippableObject("cube", massKg: 1f, widthMeters: 0.3f));

            RunUntilStopped();

            Assert.AreEqual(ArmStateId.Idle, _controller.State);
            Assert.IsEmpty(_controller.Queue);
            Assert.Less(Vector3.Distance(grippedAt, Pick), 0.01f);
            Assert.Less(Vector3.Distance(releasedAt, Place), 0.01f);
        }

        [Test]
        public void PausesAtGrip_WhenNoObjectIsThere()
        {
            RunUntilStopped();

            Assert.AreEqual(ArmStateId.Paused, _controller.State);
            Assert.AreEqual("Grip", _controller.Queue[0].Name);
        }

        private void RunUntilStopped()
        {
            _controller.Run();
            for (int frame = 0; frame < 3600 && _controller.State == ArmStateId.Executing; frame++)
            {
                _controller.Update(FrameTime);
                _arm.Gripper.Update(FrameTime);
            }
        }
    }
}

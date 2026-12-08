using System.Collections.Generic;
using NUnit.Framework;
using RobotArm.Core.Events;
using RobotArm.Core.Interfaces;

namespace RobotArm.Tests
{
    public class EventBusTests
    {
        private EventBus _bus;
        private List<string> _received;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _received = new List<string>();
        }

        private void OnStarted(CommandStarted e) => _received.Add(e.CommandName);

        [Test]
        public void Publish_ReachesOnlySubscribersOfThatType()
        {
            _bus.Subscribe<CommandStarted>(OnStarted);
            _bus.Publish(new CommandStarted("a"));
            _bus.Publish(new CommandCompleted("a"));

            Assert.AreEqual(new[] { "a" }, _received);
        }

        [Test]
        public void SubscribingToIArmEvent_ReceivesEverything()
        {
            _bus.Subscribe<IArmEvent>(e => _received.Add(e.GetType().Name));
            _bus.Publish(new CommandStarted("a"));
            _bus.Publish<IArmEvent>(new ObjectLost("s"));

            Assert.AreEqual(new[] { "CommandStarted", "ObjectLost" }, _received);
        }

        [Test]
        public void Unsubscribe_StopsDelivery()
        {
            _bus.Subscribe<CommandStarted>(OnStarted);
            _bus.Unsubscribe<CommandStarted>(OnStarted);
            _bus.Publish(new CommandStarted("a"));

            Assert.IsEmpty(_received);
        }

        [Test]
        public void EventPublishedByHandler_IsDeliveredAfterTheCurrentOne()
        {
            _bus.Subscribe<CommandStarted>(e => _bus.Publish(new CommandCompleted("a")));
            _bus.Subscribe<IArmEvent>(e => _received.Add(e.GetType().Name));
            _bus.Publish(new CommandStarted("a"));

            Assert.AreEqual(new[] { "CommandStarted", "CommandCompleted" }, _received);
        }

        [Test]
        public void ThrowingHandler_DoesNotBlockLaterEvents()
        {
            _bus.Subscribe<CommandCompleted>(e => throw new System.InvalidOperationException());
            _bus.Subscribe<CommandStarted>(OnStarted);

            Assert.Throws<System.InvalidOperationException>(() => _bus.Publish(new CommandCompleted("a")));
            _bus.Publish(new CommandStarted("b"));
            Assert.AreEqual(new[] { "b" }, _received);
        }
    }
}

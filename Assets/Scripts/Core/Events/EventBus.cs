using System;
using System.Collections.Generic;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Events
{
    /// <summary>
    /// Delivers events to subscribers of their exact type and to subscribers of <see cref="IArmEvent"/>,
    /// who receive everything. Events published from inside a handler are delivered afterwards, so
    /// every subscriber sees events in the same order.
    /// </summary>
    public class EventBus : IEventBus
    {
        private readonly Dictionary<Type, List<Subscription>> _subscriptions =
            new Dictionary<Type, List<Subscription>>();
        private readonly Queue<IArmEvent> _undelivered = new Queue<IArmEvent>();
        private bool _isDelivering;

        public void Subscribe<TEvent>(Action<TEvent> handler) where TEvent : IArmEvent
        {
            if (handler == null)
                throw new ArgumentNullException(nameof(handler));

            if (!_subscriptions.TryGetValue(typeof(TEvent), out List<Subscription> list))
                _subscriptions[typeof(TEvent)] = list = new List<Subscription>();

            list.Add(new Subscription(handler, armEvent => handler((TEvent)armEvent)));
        }

        public void Unsubscribe<TEvent>(Action<TEvent> handler) where TEvent : IArmEvent
        {
            if (!_subscriptions.TryGetValue(typeof(TEvent), out List<Subscription> list))
                return;

            int index = list.FindIndex(subscription => subscription.Handler.Equals(handler));
            if (index >= 0)
                list.RemoveAt(index);
        }

        public void Publish<TEvent>(TEvent armEvent) where TEvent : IArmEvent
        {
            if (armEvent == null)
                throw new ArgumentNullException(nameof(armEvent));

            _undelivered.Enqueue(armEvent);
            if (_isDelivering)
                return;

            _isDelivering = true;
            try
            {
                while (_undelivered.Count > 0)
                {
                    IArmEvent next = _undelivered.Dequeue();
                    Deliver(next, next.GetType());
                    Deliver(next, typeof(IArmEvent));
                }
            }
            finally
            {
                _undelivered.Clear();
                _isDelivering = false;
            }
        }

        private void Deliver(IArmEvent armEvent, Type subscribedType)
        {
            if (!_subscriptions.TryGetValue(subscribedType, out List<Subscription> list))
                return;

            // Copied because handlers may subscribe or unsubscribe.
            foreach (Subscription subscription in list.ToArray())
                subscription.Invoke(armEvent);
        }

        private class Subscription
        {
            public Delegate Handler { get; }
            public Action<IArmEvent> Invoke { get; }

            public Subscription(Delegate handler, Action<IArmEvent> invoke)
            {
                Handler = handler;
                Invoke = invoke;
            }
        }
    }
}

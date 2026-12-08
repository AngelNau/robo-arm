using System;

namespace RobotArm.Core.Interfaces
{
    public interface ISensor
    {
        string Id { get; }
        string Name { get; }
        bool IsTriggered { get; }

        /// <summary>The latest measurement as short text for display, e.g. "0.12 m".</summary>
        string Reading { get; }

        void Update(float dt);
    }

    public interface IArmEvent { }

    public interface IEventBus
    {
        void Subscribe<TEvent>(Action<TEvent> handler) where TEvent : IArmEvent;
        void Unsubscribe<TEvent>(Action<TEvent> handler) where TEvent : IArmEvent;
        void Publish<TEvent>(TEvent armEvent) where TEvent : IArmEvent;
    }
}

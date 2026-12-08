namespace RobotArm.Core.Sensors
{
    /// <summary>Raw measurements a sensor is based on. The engine layer implements these with physics queries.</summary>
    public interface ISensorSource { }

    public interface IDistanceSource : ISensorSource
    {
        /// <summary>Meters to the nearest graspable object, or infinity if there is none in range.</summary>
        float Distance { get; }
    }

    public interface IContactSource : ISensorSource
    {
        /// <summary>Name of the obstacle being touched, or null.</summary>
        string TouchedObstacle { get; }
    }

    public interface ILoadSource : ISensorSource
    {
        /// <summary>Mass in kilograms of the object at the gripper, or 0 if there is none.</summary>
        float ObjectMass { get; }
    }
}

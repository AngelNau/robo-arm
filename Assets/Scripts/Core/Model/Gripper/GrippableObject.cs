using System;

namespace RobotArm.Core.Model.Gripper
{
    public class GrippableObject
    {
        public string Id { get; }
        public float MassKg { get; }
        public float WidthMeters { get; }
        public bool IsFerromagnetic { get; }
        public bool HasSmoothSurface { get; }

        public GrippableObject(
            string id,
            float massKg,
            float widthMeters,
            bool isFerromagnetic = false,
            bool hasSmoothSurface = true)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Object id cannot be empty.", nameof(id));
            if (massKg < 0f)
                throw new ArgumentOutOfRangeException(nameof(massKg), "Mass cannot be negative.");
            if (widthMeters <= 0f)
                throw new ArgumentOutOfRangeException(nameof(widthMeters), "Width must be positive.");

            Id = id;
            MassKg = massKg;
            WidthMeters = widthMeters;
            IsFerromagnetic = isFerromagnetic;
            HasSmoothSurface = hasSmoothSurface;
        }
    }
}
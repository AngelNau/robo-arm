using System;
using System.Numerics;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Model
{
    public abstract class JointBase : IJoint
    {
        public string Id { get; }
        public float CurrentValue { get; private set; }
        public float MinLimit { get; }
        public float MaxLimit { get; }
        public float HomeValue { get; }
        public Vector3 Axis { get; }

        protected JointBase(
            string id,
            Vector3 axis,
            float minLimit,
            float maxLimit,
            float initialValue = 0f)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Joint id cannot be empty.", nameof(id));
            if (minLimit > maxLimit)
                throw new ArgumentException("MinLimit cannot exceed MaxLimit.", nameof(minLimit));
            if (axis.LengthSquared() < 1e-6f)
                throw new ArgumentException("Joint axis cannot be zero.", nameof(axis));

            Id = id;
            Axis = Vector3.Normalize(axis);
            MinLimit = minLimit;
            MaxLimit = maxLimit;
            HomeValue = Clamp(initialValue, minLimit, maxLimit);
            CurrentValue = HomeValue;
        }

        public bool SetValue(float value)
        {
            float clamped = Clamp(value, MinLimit, MaxLimit);
            bool hitLimit = clamped != value;
            CurrentValue = clamped;
            return hitLimit;
        }

        public abstract Matrix4x4 GetLocalTransform();

        public abstract bool IsRotational { get; }

        public abstract bool TryGetStep(
            Vector3 pivot, Vector3 worldAxis, Vector3 currentPoint, Vector3 desiredPoint, out float step);

        private static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
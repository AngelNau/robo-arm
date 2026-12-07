using System.Numerics;

namespace RobotArm.Core.Kinematics
{
    public readonly struct IKResult
    {
        public string SolverName { get; }
        public bool ReachedTarget { get; }
        public float FinalError { get; }
        public int Iterations { get; }
        public double ElapsedMilliseconds { get; }
        public Vector3 EndEffectorPosition { get; }
        public Vector3 TargetPosition { get; }

        public IKResult(
            string solverName,
            bool reachedTarget,
            float finalError,
            int iterations,
            double elapsedMilliseconds,
            Vector3 endEffectorPosition,
            Vector3 targetPosition)
        {
            SolverName = solverName;
            ReachedTarget = reachedTarget;
            FinalError = finalError;
            Iterations = iterations;
            ElapsedMilliseconds = elapsedMilliseconds;
            EndEffectorPosition = endEffectorPosition;
            TargetPosition = targetPosition;
        }
    }
}

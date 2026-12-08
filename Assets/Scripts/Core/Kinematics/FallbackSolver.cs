using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using RobotArm.Core.Model;

namespace RobotArm.Core.Kinematics
{
    /// <summary>
    /// Tries several solvers until one reaches the target, first from the current pose and then from the
    /// home pose. If none does, the arm is left in the closest pose found. Useful because solvers get
    /// stuck on different targets, and more often when they start from an awkward pose.
    /// </summary>
    public class FallbackSolver : IIKSolver
    {
        private readonly IIKSolver[] _solvers;
        private readonly ForwardKinematics _fk = new ForwardKinematics();

        public string Name { get; }

        public FallbackSolver(params IIKSolver[] solvers)
        {
            if (solvers == null || solvers.Length == 0)
                throw new ArgumentException("At least one solver is needed.", nameof(solvers));

            _solvers = solvers;
            Name = string.Join(" > ", solvers.Select(solver => solver.Name));
        }

        public IKResult Solve(
            IArmComponent root,
            IArmComponent endEffector,
            Vector3 targetPosition,
            IKSettings settings = null)
        {
            settings ??= new IKSettings();
            IReadOnlyList<IArmComponent> chain = _fk.GetChainTo(root, endEffector);
            float[] currentPose = IKSolverHelper.SnapshotJointValues(chain);
            float[] homePose = chain.Select(node => node.Joint?.HomeValue ?? 0f).ToArray();

            IKResult best = default;
            float[] bestPose = null;
            int iterations = 0;
            double milliseconds = 0;

            var attempts =
                from startPose in new[] { currentPose, homePose }
                from solver in _solvers
                select (startPose, solver);

            foreach ((float[] startPose, IIKSolver solver) in attempts)
            {
                IKSolverHelper.RestoreJointValues(chain, startPose, settings.BaseTransform);
                IKResult result = solver.Solve(root, endEffector, targetPosition, settings);
                iterations += result.Iterations;
                milliseconds += result.ElapsedMilliseconds;

                if (bestPose == null || result.FinalError < best.FinalError)
                {
                    best = result;
                    bestPose = IKSolverHelper.SnapshotJointValues(chain);
                }

                if (result.ReachedTarget)
                    break;
            }

            IKSolverHelper.RestoreJointValues(chain, bestPose, settings.BaseTransform);

            return new IKResult(
                Name,
                best.ReachedTarget,
                best.FinalError,
                iterations,
                milliseconds,
                best.EndEffectorPosition,
                targetPosition);
        }
    }
}

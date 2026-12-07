using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using RobotArm.Core.Model;

namespace RobotArm.Core.Kinematics
{
    public class CCDSolver : IIKSolver
    {
        private readonly ForwardKinematics _fk;

        public string Name => "CCD";

        public CCDSolver(ForwardKinematics fk = null)
        {
            _fk = fk ?? new ForwardKinematics();
        }

        public IKResult Solve(
            IArmComponent root,
            IArmComponent endEffector,
            Vector3 targetPosition,
            IKSettings settings = null)
        {
            settings ??= new IKSettings();
            var stopwatch = Stopwatch.StartNew();

            IReadOnlyList<IArmComponent> chain = _fk.GetChainTo(root, endEffector);
            root.UpdateWorldTransform(settings.BaseTransform);

            float bestError = Vector3.Distance(endEffector.WorldPosition, targetPosition);
            float[] bestJoints = IKSolverHelper.SnapshotJointValues(chain);

            int iterations = 0;
            int nudgesUsed = 0;

            for (int iter = 0; iter < settings.MaxIterations && bestError > settings.Tolerance; iter++)
            {
                iterations = iter + 1;
                float totalMovement = 0f;

                for (int i = chain.Count - 2; i >= 0; i--)
                {
                    IArmComponent node = chain[i];
                    if (node.Joint == null) continue;

                    Matrix4x4 parentWorld = i == 0 ? settings.BaseTransform : chain[i - 1].WorldTransform;
                    Vector3 worldAxis = IKSolverHelper.GetWorldAxis(node.Joint, parentWorld);

                    if (node.Joint is RevoluteJoint)
                    {
                        if (IKSolverHelper.TryComputeRevoluteDeltaDegrees(
                            node.WorldPosition,
                            worldAxis,
                            endEffector.WorldPosition,
                            targetPosition,
                            out float deltaDeg))
                        {
                            totalMovement += IKSolverHelper.ApplyJointUpdate(
                                node, parentWorld, deltaDeg, settings.MaxStepDegrees);
                        }
                    }
                    else if (node.Joint is PrismaticJoint)
                    {
                        float deltaDist = Vector3.Dot(targetPosition - endEffector.WorldPosition, worldAxis);
                        totalMovement += IKSolverHelper.ApplyJointUpdate(node, parentWorld, deltaDist);
                    }
                }

                float error = Vector3.Distance(endEffector.WorldPosition, targetPosition);
                if (error < bestError)
                {
                    bestError = error;
                    bestJoints = IKSolverHelper.SnapshotJointValues(chain);
                }

                if (totalMovement < 1e-4f)
                {
                    if (nudgesUsed < 2 && IKSolverHelper.TryNudgeSingularity(chain, settings.BaseTransform))
                        nudgesUsed++;
                    else
                        break;
                }
            }

            IKSolverHelper.RestoreJointValues(chain, bestJoints, settings.BaseTransform);
            stopwatch.Stop();

            return new IKResult(
                Name,
                bestError <= settings.Tolerance,
                bestError,
                iterations,
                stopwatch.Elapsed.TotalMilliseconds,
                endEffector.WorldPosition,
                targetPosition);
        }
    }
}

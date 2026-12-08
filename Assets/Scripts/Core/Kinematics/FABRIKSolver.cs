using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using RobotArm.Core.Model;

namespace RobotArm.Core.Kinematics
{
    public class FABRIKSolver : IIKSolver
    {
        private readonly ForwardKinematics _fk;

        public string Name => "FABRIK";

        public FABRIKSolver(ForwardKinematics fk = null)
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
            int count = chain.Count;
            root.UpdateWorldTransform(settings.BaseTransform);

            // FABRIK virtual chain: only bend at root, rotational joints, and end effector.
            // Sliding and fixed segments stay rigid in orientation and slide during the forward pass.
            var bendIndices = new List<int> { 0 };
            for (int i = 1; i < count - 1; i++)
            {
                if (chain[i].Joint != null && chain[i].Joint.IsRotational)
                    bendIndices.Add(i);
            }
            if (bendIndices[bendIndices.Count - 1] != count - 1)
                bendIndices.Add(count - 1);

            int bendCount = bendIndices.Count;
            var positions = new Vector3[bendCount];
            var lengths = new float[bendCount - 1];

            float bestError = Vector3.Distance(endEffector.WorldPosition, targetPosition);
            float[] bestJoints = IKSolverHelper.SnapshotJointValues(chain);

            int iterations = 0;
            int nudgesUsed = 0;

            for (int iter = 0; iter < settings.MaxIterations && bestError > settings.Tolerance; iter++)
            {
                iterations = iter + 1;

                // 1. Sample current bend positions and segment lengths
                for (int k = 0; k < bendCount; k++)
                    positions[k] = chain[bendIndices[k]].WorldPosition;

                for (int k = 0; k < bendCount - 1; k++)
                    lengths[k] = Vector3.Distance(positions[k], positions[k + 1]);

                Vector3 rootOrigin = positions[0];

                // 2. Backward pass: pull bend chain from target toward root
                positions[bendCount - 1] = targetPosition;
                for (int k = bendCount - 2; k >= 0; k--)
                {
                    if (lengths[k] < 1e-6f)
                    {
                        positions[k] = positions[k + 1];
                        continue;
                    }

                    Vector3 dir = positions[k] - positions[k + 1];
                    float len = dir.Length();
                    Vector3 unitDir = len > 1e-6f ? dir / len : Vector3.UnitX;
                    positions[k] = positions[k + 1] + unitDir * lengths[k];
                }

                // 3. Forward pass: pin root and project onto the physical joints
                positions[0] = rootOrigin;
                float totalMovement = 0f;

                for (int k = 0; k < bendCount - 1; k++)
                {
                    int ci = bendIndices[k];
                    int nextCi = bendIndices[k + 1];
                    IArmComponent node = chain[ci];
                    Vector3 currentPivot = node.WorldPosition;

                    Vector3 desiredNext;
                    if (lengths[k] < 1e-6f)
                    {
                        desiredNext = currentPivot;
                    }
                    else
                    {
                        Vector3 dir = positions[k + 1] - currentPivot;
                        float len = dir.Length();
                        Vector3 unitDir = len > 1e-6f ? dir / len : Vector3.UnitY;
                        desiredNext = currentPivot + unitDir * lengths[k];
                    }

                    if (node.Joint != null && node.Joint.IsRotational)
                    {
                        Matrix4x4 parentWorld = ci == 0 ? settings.BaseTransform : chain[ci - 1].WorldTransform;
                        Vector3 worldAxis = IKSolverHelper.GetWorldAxis(node.Joint, parentWorld);
                        float deltaDeg = 0f;

                        // Hinge/pitch joint: align next bend point toward desiredNext;
                        // Co-located or axial yaw joint: align end effector toward target.
                        bool alignedNext = lengths[k] > 1e-5f &&
                            node.Joint.TryGetStep(
                                currentPivot, worldAxis, chain[nextCi].WorldPosition, desiredNext, out deltaDeg);

                        if (!alignedNext)
                        {
                            alignedNext = node.Joint.TryGetStep(
                                currentPivot, worldAxis, endEffector.WorldPosition, targetPosition, out deltaDeg);
                        }

                        if (alignedNext)
                        {
                            totalMovement += IKSolverHelper.ApplyJointUpdate(
                                node, parentWorld, deltaDeg, settings.MaxStepDegrees);
                        }
                    }

                    // Move any sliding joints between ci and nextCi along their world axis
                    for (int pj = ci; pj < nextCi; pj++)
                    {
                        IArmComponent pNode = chain[pj];
                        if (pNode.Joint != null && !pNode.Joint.IsRotational)
                        {
                            Matrix4x4 pParentWorld = pj == 0 ? settings.BaseTransform : chain[pj - 1].WorldTransform;
                            Vector3 pWorldAxis = IKSolverHelper.GetWorldAxis(pNode.Joint, pParentWorld);
                            Vector3 goal = nextCi == count - 1 ? targetPosition : positions[k + 1];

                            if (pNode.Joint.TryGetStep(
                                pNode.WorldPosition, pWorldAxis, chain[nextCi].WorldPosition, goal, out float deltaDist))
                            {
                                totalMovement += IKSolverHelper.ApplyJointUpdate(pNode, pParentWorld, deltaDist);
                            }
                        }
                    }

                    positions[k] = node.WorldPosition;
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
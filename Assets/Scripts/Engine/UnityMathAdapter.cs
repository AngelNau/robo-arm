using UnityEngine;
using NumVec3 = System.Numerics.Vector3;
using NumQuat = System.Numerics.Quaternion;
using NumMat4 = System.Numerics.Matrix4x4;

namespace RobotArm.Engine
{
    public static class UnityMathAdapter
    {
        public static Vector3 ToUnity(NumVec3 v) => new Vector3(v.X, v.Y, v.Z);

        public static NumVec3 ToNumerics(Vector3 v) => new NumVec3(v.x, v.y, v.z);

        public static Quaternion ToUnity(NumQuat q) => new Quaternion(q.X, q.Y, q.Z, q.W);

        public static NumQuat ToNumerics(Quaternion q) => new NumQuat(q.x, q.y, q.z, q.w);

        public static void ExtractPose(NumMat4 matrix, out Vector3 position, out Quaternion rotation)
        {
            if (NumMat4.Decompose(matrix, out _, out NumQuat numRot, out NumVec3 numPos))
            {
                position = ToUnity(numPos);
                rotation = ToUnity(numRot);
            }
            else
            {
                position = new Vector3(matrix.M41, matrix.M42, matrix.M43);
                rotation = Quaternion.identity;
            }
        }
    }
}
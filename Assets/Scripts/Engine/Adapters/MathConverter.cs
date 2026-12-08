using NumVector3 = System.Numerics.Vector3;
using NumQuaternion = System.Numerics.Quaternion;
using NumMatrix4x4 = System.Numerics.Matrix4x4;

using UnityVector3 = UnityEngine.Vector3;
using UnityQuaternion = UnityEngine.Quaternion;
using UnityMatrix4x4 = UnityEngine.Matrix4x4;

namespace RobotArm.Engine.Adapters
{
    public static class MathConverter
    {
        // --- Vector3 ---

        public static UnityVector3 ToUnity(this NumVector3 v)
        {
            return new UnityVector3(v.X, v.Y, v.Z);
        }

        public static NumVector3 ToNumerics(this UnityVector3 v)
        {
            return new NumVector3(v.x, v.y, v.z);
        }

        // --- Quaternion ---

        public static UnityQuaternion ToUnity(this NumQuaternion q)
        {
            return new UnityQuaternion(q.X, q.Y, q.Z, q.W);
        }

        public static NumQuaternion ToNumerics(this UnityQuaternion q)
        {
            return new NumQuaternion(q.x, q.y, q.z, q.w);
        }

        // --- Matrix4x4 (transposed: System.Numerics is row-major, Unity is column-major) ---

        public static UnityMatrix4x4 ToUnity(this NumMatrix4x4 m)
        {
            return new UnityMatrix4x4
            {
                m00 = m.M11, m01 = m.M21, m02 = m.M31, m03 = m.M41,
                m10 = m.M12, m11 = m.M22, m12 = m.M32, m13 = m.M42,
                m20 = m.M13, m21 = m.M23, m22 = m.M33, m23 = m.M43,
                m30 = m.M14, m31 = m.M24, m32 = m.M34, m33 = m.M44
            };
        }

        public static NumMatrix4x4 ToNumerics(this UnityMatrix4x4 m)
        {
            return new NumMatrix4x4(
                m.m00, m.m10, m.m20, m.m30,
                m.m01, m.m11, m.m21, m.m31,
                m.m02, m.m12, m.m22, m.m32,
                m.m03, m.m13, m.m23, m.m33
            );
        }

        /// <summary>Splits a rigid transform into a position and a rotation.</summary>
        public static void ToUnityPose(
            this NumMatrix4x4 m, out UnityVector3 position, out UnityQuaternion rotation)
        {
            position = m.Translation.ToUnity();
            rotation = NumMatrix4x4.Decompose(m, out _, out NumQuaternion q, out _)
                ? q.ToUnity()
                : UnityQuaternion.identity;
        }
    }
}

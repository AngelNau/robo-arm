using NUnit.Framework;
using System.Numerics;

namespace RobotArm.Tests.EditMode
{
    public class SetupSmokeTests
    {
        [Test]
        public void CoreTestRunner_WorksWithoutUnityEngine()
        {
            var v = new Vector3(1f, 2f, 3f);
            Assert.AreEqual(6f, v.X + v.Y + v.Z);
        }
    }
}

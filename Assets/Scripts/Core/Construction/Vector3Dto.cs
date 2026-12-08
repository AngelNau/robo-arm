using System.Collections.Generic;
using System.Numerics;
using System.Runtime.Serialization;

namespace RobotArm.Core.Construction
{
    [DataContract]
    public class Vector3Dto
    {
        [DataMember(Name = "x")] public float X { get; set; }
        [DataMember(Name = "y")] public float Y { get; set; }
        [DataMember(Name = "z")] public float Z { get; set; }

        public Vector3 ToVector3() => new Vector3(X, Y, Z);

        public static Vector3Dto FromVector3(Vector3 v) => new Vector3Dto
        {
            X = v.X,
            Y = v.Y,
            Z = v.Z
        };
    }

    [DataContract]
    public class JointConfig
    {
        [DataMember(Name = "id", IsRequired = true)] public string Id { get; set; }
        [DataMember(Name = "type", IsRequired = true)] public string Type { get; set; }
        [DataMember(Name = "axis", IsRequired = true)] public Vector3Dto Axis { get; set; }
        [DataMember(Name = "min")] public float Min { get; set; }
        [DataMember(Name = "max")] public float Max { get; set; }
        [DataMember(Name = "initial")] public float? Initial { get; set; }
    }

    [DataContract]
    public class SegmentConfig
    {
        [DataMember(Name = "id", IsRequired = true)] public string Id { get; set; }
        [DataMember(Name = "offset")] public Vector3Dto Offset { get; set; }
        [DataMember(Name = "joint")] public JointConfig Joint { get; set; }
    }

    [DataContract]
    public class GripperConfig
    {
        [DataMember(Name = "id", IsRequired = true)] public string Id { get; set; }
        [DataMember(Name = "type", IsRequired = true)] public string Type { get; set; }
        [DataMember(Name = "maxPayloadKg")] public float? MaxPayloadKg { get; set; }
        [DataMember(Name = "minWidthMeters")] public float? MinWidthMeters { get; set; }
        [DataMember(Name = "maxWidthMeters")] public float? MaxWidthMeters { get; set; }
        [DataMember(Name = "closeDuration")] public float? CloseDuration { get; set; }
        [DataMember(Name = "openDuration")] public float? OpenDuration { get; set; }
    }

    [DataContract]
    public class EndEffectorConfig
    {
        [DataMember(Name = "id", IsRequired = true)] public string Id { get; set; }
        [DataMember(Name = "offset")] public Vector3Dto Offset { get; set; }
        [DataMember(Name = "gripper")] public GripperConfig Gripper { get; set; }
    }

    [DataContract]
    public class ArmConfig
    {
        [DataMember(Name = "name")] public string Name { get; set; }
        [DataMember(Name = "baseId")] public string BaseId { get; set; }
        [DataMember(Name = "baseOffset")] public Vector3Dto BaseOffset { get; set; }
        [DataMember(Name = "segments")] public List<SegmentConfig> Segments { get; set; }
        [DataMember(Name = "endEffector", IsRequired = true)] public EndEffectorConfig EndEffector { get; set; }
    }
}

using System;
using System.IO;
using System.Numerics;
using System.Runtime.Serialization.Json;
using System.Text;
using RobotArm.Core.Interfaces;

namespace RobotArm.Core.Construction
{
    public class ArmConfigLoader
    {
        private static readonly DataContractJsonSerializer Serializer =
            new DataContractJsonSerializer(typeof(ArmConfig));

        private readonly JointFactory _jointFactory;
        private readonly GripperFactory _gripperFactory;

        public ArmConfigLoader(JointFactory jointFactory = null, GripperFactory gripperFactory = null)
        {
            _jointFactory = jointFactory ?? new JointFactory();
            _gripperFactory = gripperFactory ?? new GripperFactory();
        }

        public ArmConfig Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException("JSON content cannot be empty.", nameof(json));

            byte[] bytes = Encoding.UTF8.GetBytes(json);
            using (var stream = new MemoryStream(bytes))
            {
                var config = Serializer.ReadObject(stream) as ArmConfig;
                if (config == null)
                    throw new InvalidDataException("Failed to deserialize ArmConfig from JSON.");

                return config;
            }
        }

        public string Serialize(ArmConfig config)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            using (var stream = new MemoryStream())
            {
                Serializer.WriteObject(stream, config);
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        public ArmConfig LoadConfigFromFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("File path cannot be empty.", nameof(filePath));
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"Arm configuration file not found: '{filePath}'.", filePath);

            return Deserialize(File.ReadAllText(filePath, Encoding.UTF8));
        }

        public AssembledArm BuildFromConfig(ArmConfig config)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));
            if (config.EndEffector == null)
                throw new InvalidDataException("ArmConfig must define an 'endEffector'.");

            string baseId = string.IsNullOrWhiteSpace(config.BaseId) ? "base" : config.BaseId;
            Vector3 baseOffset = config.BaseOffset?.ToVector3() ?? Vector3.Zero;

            var builder = new ArmBuilder(config.Name)
                .WithBase(baseId, baseOffset);

            if (config.Segments != null)
            {
                for (int i = 0; i < config.Segments.Count; i++)
                {
                    SegmentConfig seg = config.Segments[i];
                    if (seg == null) continue;

                    Vector3 offset = seg.Offset?.ToVector3() ?? Vector3.Zero;
                    IJoint joint = seg.Joint != null ? _jointFactory.Create(seg.Joint) : null;
                    builder.AddSegment(seg.Id, offset, joint);
                }
            }

            IGripper gripper = config.EndEffector.Gripper != null
                ? _gripperFactory.Create(config.EndEffector.Gripper)
                : null;

            Vector3 eeOffset = config.EndEffector.Offset?.ToVector3() ?? Vector3.Zero;
            builder.WithEndEffector(config.EndEffector.Id, eeOffset, gripper);

            return builder.Build();
        }

        public AssembledArm BuildFromJson(string json) => BuildFromConfig(Deserialize(json));

        public AssembledArm BuildFromFile(string filePath) => BuildFromConfig(LoadConfigFromFile(filePath));
    }
}

using System.Collections.Generic;
using UnityEngine;
using RobotArm.Core.Construction;
using RobotArm.Core.Model;
using RobotArm.Core.Model.Gripper;
using RobotArm.Engine.Adapters;

namespace RobotArm.Engine
{
    /// <summary>Draws any arm from simple shapes and keeps them in sync with the model.</summary>
    public class ArmVisualizer : MonoBehaviour
    {
        [Header("Visual Proportions")]
        [SerializeField] private float linkRadius = 0.06f;
        [SerializeField] private float jointSize = 0.18f;

        private readonly List<NodeBinding> _nodes = new List<NodeBinding>();
        private readonly List<LinkBinding> _links = new List<LinkBinding>();
        private GameObject _visualRoot;
        private GripperVisual _gripper;

        private struct NodeBinding
        {
            public IArmComponent Component;
            public Transform Transform;
        }

        private struct LinkBinding
        {
            public IArmComponent Parent;
            public IArmComponent Child;
            public Transform Cylinder;
        }

        public void BuildVisuals(AssembledArm arm)
        {
            Clear();
            if (arm == null) return;

            _visualRoot = new GameObject($"ArmVisual_{arm.Name}");
            _visualRoot.transform.SetParent(transform, false);

            BuildNodeRecursive(arm.Root, isRoot: true);
            SyncFromModel();
        }

        public void SyncFromModel()
        {
            for (int i = 0; i < _nodes.Count; i++)
            {
                NodeBinding node = _nodes[i];
                node.Component.WorldTransform.ToUnityPose(out Vector3 pos, out Quaternion rot);
                node.Transform.localPosition = pos;
                node.Transform.localRotation = rot;
            }

            for (int i = 0; i < _links.Count; i++)
            {
                LinkBinding link = _links[i];
                Vector3 start = link.Parent.WorldPosition.ToUnity();
                Vector3 end = link.Child.WorldPosition.ToUnity();
                Vector3 diff = end - start;
                float length = diff.magnitude;

                if (length < 1e-4f)
                {
                    link.Cylinder.gameObject.SetActive(false);
                    continue;
                }

                link.Cylinder.gameObject.SetActive(true);
                link.Cylinder.localPosition = (start + end) * 0.5f;
                link.Cylinder.localRotation = Quaternion.FromToRotation(Vector3.up, diff / length);
                link.Cylinder.localScale = new Vector3(linkRadius * 2f, length * 0.5f, linkRadius * 2f);
            }

            _gripper?.Sync();
        }

        public void Clear()
        {
            _nodes.Clear();
            _links.Clear();
            _gripper = null;

            if (_visualRoot != null)
            {
                if (Application.isPlaying)
                    Destroy(_visualRoot);
                else
                    DestroyImmediate(_visualRoot);
                _visualRoot = null;
            }
        }

        private void BuildNodeRecursive(IArmComponent component, bool isRoot)
        {
            var nodeGo = new GameObject($"Node_{component.Id}");
            nodeGo.transform.SetParent(_visualRoot.transform, false);
            _nodes.Add(new NodeBinding { Component = component, Transform = nodeGo.transform });

            if (isRoot)
            {
                CreatePrimitive(PrimitiveType.Cylinder, "BasePedestal", nodeGo.transform,
                    new Vector3(0f, 0.05f, 0f), new Vector3(0.6f, 0.05f, 0.6f), new Color(0.22f, 0.24f, 0.28f));
            }
            else if (component is EndEffectorNode ee)
            {
                CreatePrimitive(PrimitiveType.Sphere, "TCP", nodeGo.transform,
                    Vector3.zero, Vector3.one * (jointSize * 0.8f), new Color(0.2f, 0.85f, 0.35f));
                if (ee.Gripper is RobotGripper gripper)
                    _gripper = new GripperVisual(gripper, nodeGo.transform);
            }
            else if (component is ArmSegment seg)
            {
                if (seg.Joint == null)
                {
                    CreatePrimitive(PrimitiveType.Sphere, "FixedHub", nodeGo.transform,
                        Vector3.zero, Vector3.one * (jointSize * 0.6f), new Color(0.45f, 0.48f, 0.52f));
                }
                else if (seg.Joint.IsRotational)
                {
                    CreatePrimitive(PrimitiveType.Sphere, "RotationalJoint", nodeGo.transform,
                        Vector3.zero, Vector3.one * jointSize, new Color(0.95f, 0.55f, 0.15f));
                }
                else
                {
                    CreatePrimitive(PrimitiveType.Cube, "SlidingJoint", nodeGo.transform,
                        Vector3.zero, Vector3.one * (jointSize * 1.1f), new Color(0.15f, 0.75f, 0.9f));
                }
            }

            if (component is ArmSegment parentSeg && parentSeg.Children != null)
            {
                for (int i = 0; i < parentSeg.Children.Count; i++)
                {
                    IArmComponent child = parentSeg.Children[i];
                    GameObject linkGo = CreatePrimitive(PrimitiveType.Cylinder, $"Link_{component.Id}_to_{child.Id}",
                        _visualRoot.transform, Vector3.zero, Vector3.one, new Color(0.72f, 0.75f, 0.8f));

                    _links.Add(new LinkBinding
                    {
                        Parent = component,
                        Child = child,
                        Cylinder = linkGo.transform
                    });

                    BuildNodeRecursive(child, isRoot: false);
                }
            }
        }

        internal static GameObject CreatePrimitive(
            PrimitiveType type,
            string name,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null)
                rend.material.color = color;

            return go;
        }
    }
}

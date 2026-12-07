using System.IO;
using UnityEngine;
using RobotArm.Core.Construction;
using RobotArm.Core.Interfaces;
using RobotArm.Core.Kinematics;
using RobotArm.Core.Model.Gripper;
using NumMat4 = System.Numerics.Matrix4x4;
using NumVec3 = System.Numerics.Vector3;

namespace RobotArm.Engine
{
    [RequireComponent(typeof(ArmVisualizer))]
    public class RobotArmController : MonoBehaviour
    {
        [Header("JSON Presets (in StreamingAssets/ArmConfigs/)")]
        [SerializeField] private string[] configFileNames =
        {
            "four_dof_parallel.json",
            "telescopic_magnetic.json"
        };
        [SerializeField] private int activePresetIndex = 0;

        [Header("IK Settings")]
        [SerializeField] private Transform targetTransform;
        [SerializeField] private bool ikEnabled = true;
        [SerializeField] private float ikTolerance = 0.01f;
        [SerializeField] private int maxIterations = 25;

        private ArmVisualizer _visualizer;
        private ArmConfigLoader _loader;
        private FABRIKSolver _ikSolver;
        private IKSettings _ikSettings;
        private IKResult? _lastIkResult;

        public AssembledArm ActiveArm { get; private set; }

        private void Awake()
        {
            _visualizer = GetComponent<ArmVisualizer>();
            _loader = new ArmConfigLoader();
            _ikSolver = new FABRIKSolver();
            _ikSettings = new IKSettings
            {
                Tolerance = ikTolerance,
                MaxIterations = maxIterations
            };

            EnsureTargetExists();
        }

        private void Start()
        {
            LoadPreset(activePresetIndex);
        }

        private void Update()
        {
            if (ActiveArm == null) return;

#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Alpha1)) LoadPreset(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) LoadPreset(1);
            if (Input.GetKeyDown(KeyCode.R)) ResetToHome();
            if (Input.GetKeyDown(KeyCode.Tab)) ikEnabled = !ikEnabled;
#endif

            if (ikEnabled && targetTransform != null)
            {
                _ikSettings.Tolerance = ikTolerance;
                _ikSettings.MaxIterations = maxIterations;

                Vector3 localTarget = transform.InverseTransformPoint(targetTransform.position);
                NumVec3 numTarget = UnityMathAdapter.ToNumerics(localTarget);
                _lastIkResult = _ikSolver.Solve(ActiveArm.Root, ActiveArm.EndEffector, numTarget, _ikSettings);
            }

            _visualizer.SyncFromModel();
        }

        public void LoadPreset(int index)
        {
            if (configFileNames == null || configFileNames.Length == 0) return;
            index = Mathf.Clamp(index, 0, configFileNames.Length - 1);
            activePresetIndex = index;

            string path = Path.Combine(Application.streamingAssetsPath, "ArmConfigs", configFileNames[index]);
            if (!File.Exists(path))
            {
                Debug.LogError($"[RobotArmController] Config file not found at: {path}");
                return;
            }

            ActiveArm = _loader.BuildFromFile(path);
            _visualizer.BuildVisuals(ActiveArm);
            _lastIkResult = null;
        }

        public void ResetToHome()
        {
            if (ActiveArm == null) return;

            ActiveArm.ResetToHome();
            _visualizer.SyncFromModel();

            if (targetTransform != null)
            {
                Vector3 homeWorld = transform.TransformPoint(
                    UnityMathAdapter.ToUnity(ActiveArm.EndEffector.WorldPosition));
                targetTransform.position = homeWorld;
            }
        }

        private void EnsureTargetExists()
        {
            if (targetTransform != null) return;

            GameObject targetGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            targetGo.name = "IK_Target";
            targetGo.transform.position = transform.TransformPoint(new Vector3(1.2f, 1.5f, 0.5f));
            targetGo.transform.localScale = Vector3.one * 0.22f;

            Renderer rend = targetGo.GetComponent<Renderer>();
            if (rend != null)
                rend.material.color = new Color(0.95f, 0.2f, 0.45f);

            targetGo.AddComponent<DraggableTarget>();
            targetTransform = targetGo.transform;
        }

        private void OnGUI()
        {
            if (ActiveArm == null) return;

            GUILayout.BeginArea(new Rect(14, 14, 310, 440), GUI.skin.box);
            GUILayout.Label($"<b>{ActiveArm.Name}</b>", new GUIStyle(GUI.skin.label) { richText = true });

            if (ActiveArm.Gripper is RobotGripper gripper)
                GUILayout.Label($"Gripper: {gripper.Strategy.Name} (Max {gripper.Strategy.MaxPayloadKg:F1} kg)");

            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < configFileNames.Length; i++)
            {
                string label = i == activePresetIndex ? $"[{i + 1}] Active" : $"Preset {i + 1}";
                if (GUILayout.Button(label))
                    LoadPreset(i);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(ikEnabled ? "Mode: IK (Click for Manual)" : "Mode: Manual FK (Click for IK)"))
                ikEnabled = !ikEnabled;

            if (GUILayout.Button("Home", GUILayout.Width(65)))
                ResetToHome();
            GUILayout.EndHorizontal();

            Vector3 tcp = UnityMathAdapter.ToUnity(ActiveArm.EndEffector.WorldPosition);
            GUILayout.Label($"TCP: ({tcp.x:F2}, {tcp.y:F2}, {tcp.z:F2})");

            if (ikEnabled && _lastIkResult.HasValue)
                GUILayout.Label($"IK Error: {_lastIkResult.Value.FinalError:F4} m");

            GUILayout.Space(6);
            GUILayout.Label(ikEnabled ? "Joint States (IK Driven):" : "Joint Controls (Manual FK):");

            bool manualChanged = false;
            for (int i = 0; i < ActiveArm.Joints.Count; i++)
            {
                IJoint joint = ActiveArm.Joints[i];
                GUILayout.Label($"{joint.Id}: {joint.CurrentValue:F2} [{joint.MinLimit:F0} .. {joint.MaxLimit:F0}]");

                if (!ikEnabled)
                {
                    float next = GUILayout.HorizontalSlider(joint.CurrentValue, joint.MinLimit, joint.MaxLimit);
                    if (Mathf.Abs(next - joint.CurrentValue) > 1e-4f)
                    {
                        joint.SetValue(next);
                        manualChanged = true;
                    }
                }
            }

            if (manualChanged)
                ActiveArm.Root.UpdateWorldTransform(NumMat4.Identity);

            GUILayout.EndArea();
        }

        private void OnDrawGizmos()
        {
            if (ActiveArm == null || targetTransform == null) return;

            Vector3 tcpWorld = transform.TransformPoint(
                UnityMathAdapter.ToUnity(ActiveArm.EndEffector.WorldPosition));

            Gizmos.color = Color.magenta;
            Gizmos.DrawLine(tcpWorld, targetTransform.position);
        }
    }
}
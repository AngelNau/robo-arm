using System.IO;
using UnityEngine;
using RobotArm.Core.Construction;
using RobotArm.Core.Facade;
using RobotArm.Core.Interfaces;
using RobotArm.Core.Kinematics;
using RobotArm.Core.Model.Gripper;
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
        [SerializeField] private bool useFabrik = true;
        [SerializeField] private float ikTolerance = 0.01f;
        [SerializeField] private int maxIterations = 25;

        private ArmVisualizer _visualizer;
        private ArmConfigLoader _loader;
        private IIKSolver _fabrikSolver;
        private IIKSolver _ccdSolver;

        public RobotArmFacade Facade { get; private set; }
        public IRobotArm RobotArm => Facade;

        private void Awake()
        {
            _visualizer = GetComponent<ArmVisualizer>();
            _loader = new ArmConfigLoader();
            _fabrikSolver = new FABRIKSolver();
            _ccdSolver = new CCDSolver();

            EnsureTargetExists();
        }

        private void Start()
        {
            LoadPreset(activePresetIndex);
        }

        private void Update()
        {
            if (Facade == null) return;

#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Alpha1)) LoadPreset(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) LoadPreset(1);
            if (Input.GetKeyDown(KeyCode.R)) ResetToHome();
            if (Input.GetKeyDown(KeyCode.Tab)) ikEnabled = !ikEnabled;
            if (Input.GetKeyDown(KeyCode.K)) ToggleIKSolver();
#endif

            Facade.Update(Time.deltaTime);

            if (ikEnabled && targetTransform != null)
            {
                Facade.IKSettings.Tolerance = ikTolerance;
                Facade.IKSettings.MaxIterations = maxIterations;

                Vector3 localTarget = transform.InverseTransformPoint(targetTransform.position);
                NumVec3 numTarget = UnityMathAdapter.ToNumerics(localTarget);
                Facade.MoveToTarget(numTarget);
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

            AssembledArm arm = _loader.BuildFromFile(path);
            IIKSolver activeSolver = useFabrik ? _fabrikSolver : _ccdSolver;
            var settings = new IKSettings
            {
                Tolerance = ikTolerance,
                MaxIterations = maxIterations
            };

            Facade = new RobotArmFacade(arm, activeSolver, ikSettings: settings);
            _visualizer.BuildVisuals(arm);
        }

        public void ToggleIKSolver()
        {
            useFabrik = !useFabrik;
            Facade?.SetIKSolver(useFabrik ? _fabrikSolver : _ccdSolver);
        }

        public void ResetToHome()
        {
            if (Facade == null) return;

            Facade.ResetToHome();
            _visualizer.SyncFromModel();

            if (targetTransform != null)
            {
                Vector3 homeWorld = transform.TransformPoint(
                    UnityMathAdapter.ToUnity(Facade.GetEndEffectorPosition()));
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
            if (Facade == null) return;

            GUILayout.BeginArea(new Rect(14, 14, 320, 470), GUI.skin.box);
            GUILayout.Label($"<b>{Facade.Name}</b>", new GUIStyle(GUI.skin.label) { richText = true });

            if (Facade.Gripper is RobotGripper gripper)
                GUILayout.Label($"Gripper: {gripper.Strategy.Name} [{gripper.State}] (Max {gripper.Strategy.MaxPayloadKg:F1} kg)");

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
            if (GUILayout.Button(ikEnabled ? "Mode: IK" : "Mode: Manual FK"))
                ikEnabled = !ikEnabled;

            if (GUILayout.Button($"Solver: {Facade.ActiveSolver.Name}"))
                ToggleIKSolver();

            if (GUILayout.Button("Home", GUILayout.Width(58)))
                ResetToHome();
            GUILayout.EndHorizontal();

            Vector3 tcp = UnityMathAdapter.ToUnity(Facade.GetEndEffectorPosition());
            GUILayout.Label($"TCP: ({tcp.x:F2}, {tcp.y:F2}, {tcp.z:F2})");

            if (ikEnabled && Facade.LastIKResult.HasValue)
            {
                IKResult res = Facade.LastIKResult.Value;
                GUILayout.Label($"IK ({res.SolverName}): err {res.FinalError:F4} m | {res.Iterations} iters");
            }

            GUILayout.Space(6);
            GUILayout.Label(ikEnabled ? "Joint States (IK Driven):" : "Joint Controls (Manual FK):");

            for (int i = 0; i < Facade.Joints.Count; i++)
            {
                IJoint joint = Facade.Joints[i];
                GUILayout.Label($"{joint.Id}: {joint.CurrentValue:F2} [{joint.MinLimit:F0} .. {joint.MaxLimit:F0}]");

                if (!ikEnabled)
                {
                    float next = GUILayout.HorizontalSlider(joint.CurrentValue, joint.MinLimit, joint.MaxLimit);
                    if (Mathf.Abs(next - joint.CurrentValue) > 1e-4f)
                        Facade.SetJointValue(joint.Id, next);
                }
            }

            GUILayout.EndArea();
        }

        private void OnDrawGizmos()
        {
            if (Facade == null || targetTransform == null) return;

            Vector3 tcpWorld = transform.TransformPoint(
                UnityMathAdapter.ToUnity(Facade.GetEndEffectorPosition()));

            Gizmos.color = Color.magenta;
            Gizmos.DrawLine(tcpWorld, targetTransform.position);
        }
    }
}
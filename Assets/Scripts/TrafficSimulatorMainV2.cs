using UnityEngine;
using TrafficSimulator.Core;
using TrafficSimulator.OSM;
using TrafficSimulator.Rendering;
using TrafficSimulator.VehicleLogic;
using TrafficSimulator.Traffic;
using TrafficSimulator.Optimization;
using TrafficSimulator.RL;
using TrafficSimulator.DebugTools;
using System.Collections.Generic;

namespace TrafficSimulator
{
    public class TrafficSimulatorMainV2 : MonoBehaviour
    {
        [Header("Network Settings")]
        public bool UseOSMFile = false;
        public string OSMFilePath = "map.osm";
        public int GridSize = 8;
        public float BlockSize = 80f;
        public float MapScale = 1f;
        public string NetworkType = "Grid";

        [Header("Vehicle Settings")]
        public int InitialVehicleCount = 100;
        public int MaxVehicles = 5000;
        public float SpawnInterval = 1.5f;

        [Header("Performance & CCD")]
        public float SpatialGridCellSize = 30f;
        public bool EnableCCD = true;

        [Header("Reinforcement Learning")]
        public bool EnableAdaptiveTrafficLights = true;
        public bool EnableRLTraining = true;
        public float RLDecisionInterval = 2.0f;
        public SignalControlMode DefaultSignalMode = SignalControlMode.QLearning;
        public bool ShowRLStats = true;

        [Header("Stress Test")]
        public bool AutoStressTest = false;
        public int StressTestTargetVehicles = 3000;
        public float StressTestSpawnInterval = 0.3f;

        [Header("Materials")]
        public Material RoadMaterial;
        public Material MarkingMaterial;
        public Material[] VehicleMaterials;
        public Material TrafficLightGreen;
        public Material TrafficLightYellow;
        public Material TrafficLightRed;
        public Material GroundMaterial;
        public Material DebugLineMaterial;

        [Header("Debug Visualization")]
        public bool ShowFPS = true;
        public bool ShowStats = true;
        public bool ShowCollisionDebug = true;
        public bool DrawGridCells = false;
        public bool DrawSweptTrajectory = false;

        private Core.RoadNetwork _roadNetwork;
        private SpatialGridV2 _spatialGrid;
        private VehicleManagerV2 _vehicleManager;
        private TrafficLightManager _trafficLightManager;
        private AdaptiveTrafficLightManager _adaptiveTLManager;

        private GameObject _roadObject;
        private GameObject _vehiclesParent;
        private GameObject _trafficLightsParent;
        private GameObject _groundPlane;
        private GameObject _debugParent;
        private RLDebugVisualizer _rlDebugVisualizer;

        private float _fpsTimer;
        private int _fpsCount;
        private float _currentFPS;
        private float _avgFrameTime;
        private float _frameTimeAccumulator;

        private GUIStyle _guiStyle;
        private List<Vector3> _debugLines = new List<Vector3>();

        public int VehicleCount { get { return _vehicleManager != null ? _vehicleManager.VehicleCount : 0; } }

        void Start()
        {
            InitializeMaterials();
            InitializeNetwork();
            InitializeSpatialGrid();
            InitializeTrafficLights();
            InitializeAdaptiveTrafficLights();
            InitializeVehicles();
            InitializeGround();
            InitializeDebugVisuals();

            if (AutoStressTest)
            {
                _vehicleManager.SetSpawnInterval(StressTestSpawnInterval);
                _vehicleManager.MaxVehicles = StressTestTargetVehicles;
            }

            Debug.Log("Traffic Simulator V2 initialized with CCD and RL adaptive lights!");
        }

        private void InitializeMaterials()
        {
            if (RoadMaterial == null)
            {
                RoadMaterial = new Material(Shader.Find("Standard"));
                RoadMaterial.color = new Color(0.18f, 0.18f, 0.18f);
                RoadMaterial.SetFloat("_Glossiness", 0.3f);
            }

            if (MarkingMaterial == null)
            {
                MarkingMaterial = new Material(Shader.Find("Standard"));
                MarkingMaterial.color = Color.yellow;
                MarkingMaterial.SetFloat("_Glossiness", 0f);
            }

            if (VehicleMaterials == null || VehicleMaterials.Length == 0)
            {
                VehicleMaterials = new Material[8];
                Color[] colors = {
                    new Color(0.85f, 0.1f, 0.1f),
                    new Color(0.15f, 0.3f, 0.85f),
                    new Color(0.1f, 0.6f, 0.2f),
                    new Color(0.9f, 0.75f, 0.1f),
                    new Color(0.95f, 0.95f, 0.95f),
                    new Color(0.0f, 0.75f, 0.85f),
                    new Color(0.6f, 0.2f, 0.7f),
                    new Color(0.95f, 0.55f, 0.1f)
                };
                for (int i = 0; i < 8; i++)
                {
                    VehicleMaterials[i] = new Material(Shader.Find("Standard"));
                    VehicleMaterials[i].color = colors[i];
                }
            }

            if (TrafficLightGreen == null)
            {
                TrafficLightGreen = new Material(Shader.Find("Standard"));
                TrafficLightGreen.color = Color.green;
                TrafficLightGreen.EnableKeyword("_EMISSION");
                TrafficLightGreen.SetColor("_EmissionColor", Color.green * 2f);
            }
            if (TrafficLightYellow == null)
            {
                TrafficLightYellow = new Material(Shader.Find("Standard"));
                TrafficLightYellow.color = Color.yellow;
                TrafficLightYellow.EnableKeyword("_EMISSION");
                TrafficLightYellow.SetColor("_EmissionColor", Color.yellow * 2f);
            }
            if (TrafficLightRed == null)
            {
                TrafficLightRed = new Material(Shader.Find("Standard"));
                TrafficLightRed.color = Color.red;
                TrafficLightRed.EnableKeyword("_EMISSION");
                TrafficLightRed.SetColor("_EmissionColor", Color.red * 2f);
            }

            if (GroundMaterial == null)
            {
                GroundMaterial = new Material(Shader.Find("Standard"));
                GroundMaterial.color = new Color(0.25f, 0.45f, 0.25f);
            }
        }

        private void InitializeNetwork()
        {
            OSMData osmData;

            if (UseOSMFile && System.IO.File.Exists(OSMFilePath))
            {
                OSMReader reader = new OSMReader();
                osmData = reader.ParseOSMFile(OSMFilePath, MapScale * 100f);
            }
            else
            {
                ProceduralRoadGenerator gen = new ProceduralRoadGenerator(GridSize, BlockSize, MapScale);
                osmData = NetworkType == "Manhattan" ? gen.GenerateManhattanNetwork() : gen.GenerateGridNetwork();
            }

            RoadNetworkBuilder builder = new RoadNetworkBuilder();
            _roadNetwork = builder.Build(osmData);

            RoadMeshGenerator meshGen = new RoadMeshGenerator();
            _roadObject = meshGen.GenerateRoadMesh(_roadNetwork, RoadMaterial, MarkingMaterial);

            IntersectionMeshGenerator interGen = new IntersectionMeshGenerator();
            GameObject interDetail = interGen.GenerateIntersectionDetail(_roadNetwork, RoadMaterial);
            interDetail.transform.SetParent(_roadObject.transform, false);
        }

        private void InitializeSpatialGrid()
        {
            Vector3 min = Vector3.zero;
            Vector3 max = Vector3.zero;
            bool first = true;

            foreach (var node in _roadNetwork.Nodes.Values)
            {
                if (first)
                {
                    min = node.Position;
                    max = node.Position;
                    first = false;
                }
                else
                {
                    min = Vector3.Min(min, node.Position);
                    max = Vector3.Max(max, node.Position);
                }
            }

            min -= Vector3.one * 200f;
            max += Vector3.one * 200f;

            _spatialGrid = new SpatialGridV2(min, max, SpatialGridCellSize);
            Debug.Log($"SpatialGridV2: {_spatialGrid.GridSizeX}x{_spatialGrid.GridSizeY}, cell={SpatialGridCellSize}m");
        }

        private void InitializeTrafficLights()
        {
            _trafficLightsParent = new GameObject("TrafficLights");
            _trafficLightManager = new TrafficLightManager(
                _roadNetwork, _trafficLightsParent,
                TrafficLightGreen, TrafficLightYellow, TrafficLightRed);
            _trafficLightManager.InitializeTrafficLights();
        }

        private void InitializeAdaptiveTrafficLights()
        {
            if (!EnableAdaptiveTrafficLights) return;

            _adaptiveTLManager = new AdaptiveTrafficLightManager(_roadNetwork, _spatialGrid);
            _adaptiveTLManager.Init(DefaultSignalMode == SignalControlMode.QLearning);
            _adaptiveTLManager.SetInterval(RLDecisionInterval);
            _adaptiveTLManager.SetTraining(EnableRLTraining);

            _adaptiveTLManager.OnStep += (lightId, action, reward) =>
            {
            };

            _adaptiveTLManager.OnSwitch += (lightId, nextPhase) =>
            {
            };

            Debug.Log($"[Main] Adaptive traffic lights initialized. " +
                      $"Mode: {DefaultSignalMode}, Training: {EnableRLTraining}");
        }

        private void InitializeVehicles()
        {
            _vehiclesParent = new GameObject("Vehicles");
            _vehicleManager = new VehicleManagerV2(_roadNetwork, _spatialGrid, _vehiclesParent, VehicleMaterials);
            _vehicleManager.SetSpawnInterval(SpawnInterval);
            _vehicleManager.MaxVehicles = MaxVehicles;
            _vehicleManager.SpawnVehicles(InitialVehicleCount);
        }

        private void InitializeGround()
        {
            _groundPlane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            _groundPlane.name = "Ground";
            _groundPlane.transform.position = new Vector3(0, -0.1f, 0);

            float size = Mathf.Max(GridSize * BlockSize * 2.5f, 2000f);
            _groundPlane.transform.localScale = new Vector3(size / 10f, 1f, size / 10f);

            Renderer r = _groundPlane.GetComponent<Renderer>();
            r.material = GroundMaterial;

            Collider col = _groundPlane.GetComponent<Collider>();
            if (col != null) Destroy(col);
        }

        private void InitializeDebugVisuals()
        {
            _debugParent = new GameObject("DebugVisuals");

            if (EnableAdaptiveTrafficLights && ShowRLStats)
            {
                _rlDebugVisualizer = _debugParent.AddComponent<RLDebugVisualizer>();
                _rlDebugVisualizer.ShowRLPanel = ShowRLStats;
                _rlDebugVisualizer.SetAdaptiveManager(_adaptiveTLManager, _roadNetwork);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;

            _trafficLightManager.UpdateTrafficLights(dt);
            if (_adaptiveTLManager != null)
            {
                _adaptiveTLManager.Update(dt);
            }
            _vehicleManager.UpdateVehicles(dt);

            if (ShowFPS)
            {
                _fpsTimer += dt;
                _fpsCount++;
                _frameTimeAccumulator += dt * 1000f;
                if (_fpsTimer >= 0.5f)
                {
                    _currentFPS = _fpsCount / _fpsTimer;
                    _avgFrameTime = _frameTimeAccumulator / _fpsCount;
                    _fpsTimer = 0f;
                    _fpsCount = 0;
                    _frameTimeAccumulator = 0f;
                }
            }

            if (DrawSweptTrajectory && Time.frameCount % 30 == 0)
            {
                _debugLines.Clear();
            }
        }

        void OnGUI()
        {
            if (_guiStyle == null)
            {
                _guiStyle = new GUIStyle();
                _guiStyle.fontSize = 14;
                _guiStyle.normal.textColor = Color.white;
                _guiStyle.fontStyle = FontStyle.Bold;
                _guiStyle.wordWrap = true;
            }

            if (!ShowFPS && !ShowStats && !ShowCollisionDebug && !ShowRLStats) return;

            int panelWidth = 320;
            int panelHeight = 24;
            if (ShowFPS) panelHeight += 22;
            if (ShowStats) panelHeight += 130;
            if (ShowCollisionDebug) panelHeight += 90;
            if (ShowRLStats && _adaptiveTLManager != null) panelHeight += 130;

            GUILayout.BeginArea(new Rect(10, 10, panelWidth, panelHeight));
            GUILayout.BeginVertical("box");

            GUILayout.Label("═══ TRAFFIC SIMULATOR V2 ═══", _guiStyle);

            if (ShowFPS)
            {
                Color fpsColor = _currentFPS > 55 ? Color.green : _currentFPS > 30 ? Color.yellow : Color.red;
                string fpsLabel = $"  FPS: {_currentFPS:F1}  |  Frame: {_avgFrameTime:F1}ms";
                GUI.color = fpsColor;
                GUILayout.Label(fpsLabel, _guiStyle);
                GUI.color = Color.white;
            }

            if (ShowStats && _vehicleManager != null)
            {
                GUILayout.Space(4);
                GUILayout.Label($"  Vehicles:     {_vehicleManager.VehicleCount} / {_vehicleManager.MaxVehicles}", _guiStyle);
                GUILayout.Label($"  Road Nodes:   {_roadNetwork?.Nodes.Count ?? 0}", _guiStyle);
                GUILayout.Label($"  Segments:     {_roadNetwork?.Segments.Count ?? 0}", _guiStyle);
                GUILayout.Label($"  Intersections:{_roadNetwork?.Intersections.Count ?? 0}", _guiStyle);
                GUILayout.Label($"  Total Lanes:  {_roadNetwork?.AllLanes.Count ?? 0}", _guiStyle);
                GUILayout.Label($"  Traffic Lights:{_trafficLightManager?.GetAllTrafficLights().Count ?? 0}", _guiStyle);
            }

            if (ShowCollisionDebug && _vehicleManager != null)
            {
                GUILayout.Space(4);
                GUIStyle collisionStyle = new GUIStyle(_guiStyle);
                collisionStyle.normal.textColor = _vehicleManager.CollisionCountLastFrame > 0 ? Color.red : Color.cyan;
                GUILayout.Label($"  CCD Collisions (frame): {_vehicleManager.CollisionCountLastFrame}", collisionStyle);
                GUILayout.Label($"  CCD Total Resolutions:  {_vehicleManager.TotalCollisionResolutions}", _guiStyle);
                GUILayout.Label($"  Grid Size: {_spatialGrid?.GridSizeX ?? 0} x {_spatialGrid?.GridSizeY ?? 0}", _guiStyle);
                GUILayout.Label($"  CCD: {(EnableCCD ? "<color=#00ff00>ACTIVE</color>" : "<color=#888888>OFF</color>")}", _guiStyle);
            }

            if (ShowRLStats && _adaptiveTLManager != null)
            {
                GUILayout.Space(4);
                GUILayout.Label("─ ─ ─  RL ADAPTIVE LIGHTS  ─ ─ ─", _guiStyle);
                GUILayout.Label($"  Mode:  {DefaultSignalMode}", _guiStyle);
                GUILayout.Label($"  RL Lights: {_adaptiveTLManager.ActiveRLLights}", _guiStyle);
                GUILayout.Label($"  Avg Wait:  {_adaptiveTLManager.GlobalAvgWait:F1} s", _guiStyle);
                GUILayout.Label($"  Total Queue: {_adaptiveTLManager.GlobalQueue} vehicles", _guiStyle);
                GUILayout.Label($"  Avg Reward: {_adaptiveTLManager.GlobalAvgReward:F2}", _guiStyle);
                GUILayout.Label($"  Q-Learning Updates: {_adaptiveTLManager.TotalUpdates}", _guiStyle);
                string trainingStatus = _adaptiveTLManager.IsTraining() ? "<color=#00ff00>TRAINING</color>" : "<color=#ffff00>EVAL</color>";
                GUILayout.Label($"  Status: {trainingStatus}", _guiStyle);
            }

            GUILayout.EndVertical();
            GUILayout.EndArea();

            DrawControlsHint();
        }

        private void DrawControlsHint()
        {
            GUIStyle hintStyle = new GUIStyle();
            hintStyle.fontSize = 11;
            hintStyle.normal.textColor = new Color(0.8f, 0.8f, 0.8f);

            string hint = "[WASD] Move  |  [RMB Drag] Rotate  |  [Scroll] Zoom  |  [Edges] Scroll";
            int hintWidth = 520;
            GUI.Label(new Rect(Screen.width - hintWidth - 10, Screen.height - 28, hintWidth, 22), hint, hintStyle);
        }

        public void AddVehicles(int count)
        {
            _vehicleManager?.SpawnVehicles(count);
        }

        public void ClearVehicles()
        {
            _vehicleManager?.ClearAllVehicles();
        }
    }
}

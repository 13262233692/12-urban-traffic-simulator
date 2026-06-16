using UnityEngine;
using TrafficSimulator.Core;
using TrafficSimulator.RL;
using TrafficSimulator.DebugTools;
using System.Collections.Generic;

namespace TrafficSimulator
{
    public class GameLoaderV3 : MonoBehaviour
    {
        [Header("Network Settings")]
        public int GridSize = 10;
        public float BlockSize = 100f;
        public float MapScale = 1f;
        public string NetworkType = "Manhattan";
        public bool UseManhattanLayout = true;

        [Header("Vehicle Settings")]
        public int InitialVehicles = 300;
        public int MaxVehicles = 3000;
        public float SpawnInterval = 1.0f;

        [Header("Performance")]
        public float SpatialGridCellSize = 30f;
        public bool EnableCCD = true;

        [Header("Reinforcement Learning")]
        public bool EnableAdaptiveLights = true;
        public bool EnableRLTraining = true;
        public SignalControlMode SignalMode = SignalControlMode.QLearning;
        public float RLDecisionInterval = 2.0f;

        [Header("Stress Test")]
        public bool AutoStressTest = false;
        public int StressTarget = 2000;
        public float StressInterval = 0.4f;

        [Header("Debug")]
        public bool ShowFPS = true;
        public bool ShowStats = true;
        public bool ShowRLStats = true;
        public bool ShowRLPanel = true;
        public bool ShowCollisionDebug = true;

        private TrafficSimulatorMainV2 _simulator;

        void Start()
        {
            GameObject simObj = new GameObject("TrafficSimulator");
            _simulator = simObj.AddComponent<TrafficSimulatorMainV2>();

            _simulator.GridSize = GridSize;
            _simulator.BlockSize = BlockSize;
            _simulator.MapScale = MapScale;
            _simulator.NetworkType = UseManhattanLayout ? "Manhattan" : "Grid";

            _simulator.InitialVehicleCount = InitialVehicles;
            _simulator.MaxVehicles = MaxVehicles;
            _simulator.SpawnInterval = SpawnInterval;

            _simulator.SpatialGridCellSize = SpatialGridCellSize;
            _simulator.EnableCCD = EnableCCD;

            _simulator.EnableAdaptiveTrafficLights = EnableAdaptiveLights;
            _simulator.EnableRLTraining = EnableRLTraining;
            _simulator.RLDecisionInterval = RLDecisionInterval;
            _simulator.DefaultSignalMode = SignalMode;
            _simulator.ShowRLStats = ShowRLStats;

            _simulator.AutoStressTest = AutoStressTest;
            _simulator.StressTestTargetVehicles = StressTarget;
            _simulator.StressTestSpawnInterval = StressInterval;

            _simulator.ShowFPS = ShowFPS;
            _simulator.ShowStats = ShowStats;
            _simulator.ShowCollisionDebug = ShowCollisionDebug;

            GameObject camObj = new GameObject("MainCamera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = false;
            cam.fieldOfView = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.7f, 0.85f);
            camObj.transform.position = new Vector3(
                GridSize * BlockSize * 0.5f,
                220f,
                GridSize * BlockSize * 0.3f);
            camObj.transform.rotation = Quaternion.Euler(65f, 0f, 0f);

            CameraController camCtrl = camObj.AddComponent<CameraController>();
            camCtrl.moveSpeed = 80f;
            camCtrl.zoomSpeed = 20f;
            camCtrl.minHeight = 20f;
            camCtrl.maxHeight = 400f;

            if (ShowRLPanel && EnableAdaptiveLights)
            {
                GameObject rlDebugObj = new GameObject("RLDebugVisualizer");
                var rlVis = rlDebugObj.AddComponent<RLDebugVisualizer>();
                rlVis.ShowRLPanel = ShowRLPanel;
                StartCoroutine(AttachRLVisualizer(rlVis));
            }

            Invoke("PrintStartMessage", 0.5f);
        }

        private System.Collections.IEnumerator AttachRLVisualizer(RLDebugVisualizer vis)
        {
            yield return new WaitForSeconds(1.0f);

            while (_simulator == null)
                yield return null;

            yield return new WaitForSeconds(0.5f);

            var simType = _simulator.GetType();
            var adaptiveField = simType.GetField("_adaptiveTLManager",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var networkField = simType.GetField("_roadNetwork",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            if (adaptiveField != null && networkField != null)
            {
                var mgr = adaptiveField.GetValue(_simulator) as AdaptiveTrafficLightManager;
                var net = networkField.GetValue(_simulator) as RoadNetwork;
                vis.SetAdaptiveManager(mgr, net);
            }
        }

        private void PrintStartMessage()
        {
            Debug.Log("══════════════════════════════════════════════════");
            Debug.Log("  TRAFFIC SIMULATOR V3 - RL Adaptive Lights");
            Debug.Log("══════════════════════════════════════════════════");
            Debug.Log($"  Network: {GridSize}x{GridSize} {NetworkType}");
            Debug.Log($"  Vehicles: {InitialVehicles} / Max {MaxVehicles}");
            Debug.Log($"  CCD: {(EnableCCD ? "Enabled" : "Disabled")}");
            Debug.Log($"  Signal Mode: {SignalMode}");
            Debug.Log($"  RL Training: {(EnableRLTraining ? "ON" : "OFF")}");
            Debug.Log($"  RL Decision Interval: {RLDecisionInterval}s");
            Debug.Log("══════════════════════════════════════════════════");
            Debug.Log("  WASD / Arrows - Move Camera");
            Debug.Log("  Mouse Right Drag - Rotate");
            Debug.Log("  Scroll Wheel - Zoom");
            Debug.Log("══════════════════════════════════════════════════");
        }
    }
}

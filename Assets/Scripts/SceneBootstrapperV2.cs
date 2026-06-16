using UnityEngine;
using TrafficSimulator;

namespace TrafficSimulator
{
    public class SceneBootstrapperV2 : MonoBehaviour
    {
        public int GridSize = 10;
        public float BlockSize = 100f;
        public int InitialVehicles = 500;
        public int MaxVehicles = 5000;
        public bool UseManhattanLayout = false;
        public bool AutoStressTest = false;
        public int StressTestTarget = 3000;
        public float SpatialGridCellSize = 30f;
        public bool ShowUI = true;

        void Start()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 120;

            CreateCamera();
            CreateSimulator();
            SetupLighting();

            if (ShowUI)
            {
                GameObject ui = new GameObject("UI");
                ui.AddComponent<UI.TrafficSimulatorUIV2>();
            }

            Debug.Log($"Bootstrap V2: {InitialVehicles}/{MaxVehicles} vehicles, {GridSize}x{GridSize} grid, cell={SpatialGridCellSize}m");
        }

        private void CreateCamera()
        {
            GameObject cam = new GameObject("Main Camera");
            cam.tag = "MainCamera";

            Camera c = cam.AddComponent<Camera>();
            c.clearFlags = CameraClearFlags.Skybox;
            c.backgroundColor = new Color(0.5f, 0.7f, 0.95f);
            c.nearClipPlane = 0.3f;
            c.farClipPlane = 5000f;
            c.fieldOfView = 60f;

            cam.AddComponent<AudioListener>();
            cam.AddComponent<CameraController>();

            float h = GridSize * BlockSize * 0.65f;
            h = Mathf.Max(h, 120f);
            cam.transform.position = new Vector3(0, h, -GridSize * BlockSize * 0.5f);
            cam.transform.rotation = Quaternion.Euler(48f, 0f, 0f);
        }

        private void CreateSimulator()
        {
            GameObject sim = new GameObject("TrafficSimulator");
            TrafficSimulatorMainV2 main = sim.AddComponent<TrafficSimulatorMainV2>();

            main.GridSize = GridSize;
            main.BlockSize = BlockSize;
            main.InitialVehicleCount = InitialVehicles;
            main.MaxVehicles = MaxVehicles;
            main.NetworkType = UseManhattanLayout ? "Manhattan" : "Grid";
            main.SpatialGridCellSize = SpatialGridCellSize;
            main.EnableCCD = true;
            main.AutoStressTest = AutoStressTest;
            main.StressTestTargetVehicles = StressTestTarget;
            main.ShowCollisionDebug = true;
        }

        private void SetupLighting()
        {
            GameObject lightObj = new GameObject("Directional Light");
            Light light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.95f, 0.85f);
            light.intensity = 1.25f;
            light.shadows = LightShadows.Hard;
            light.shadowStrength = 0.65f;
            light.shadowResolution = UnityEngine.Rendering.LightShadowResolution.VeryHigh;
            light.shadowNearPlane = 1f;

            lightObj.transform.rotation = Quaternion.Euler(52f, -25f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.45f, 0.65f, 0.95f);
            RenderSettings.ambientEquatorColor = new Color(0.75f, 0.72f, 0.65f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.32f, 0.26f);
            RenderSettings.ambientIntensity = 1.0f;
        }
    }
}

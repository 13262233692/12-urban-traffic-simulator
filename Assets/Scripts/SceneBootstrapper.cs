using UnityEngine;

namespace TrafficSimulator
{
    public class SceneBootstrapper : MonoBehaviour
    {
        public int GridSize = 8;
        public float BlockSize = 80f;
        public int InitialVehicles = 200;
        public bool UseManhattanGrid = false;

        private GameObject _simulatorObj;
        private GameObject _cameraObj;

        void Awake()
        {
            CreateCamera();
            CreateSimulator();
            SetupLighting();
        }

        private void CreateCamera()
        {
            _cameraObj = new GameObject("Main Camera");
            _cameraObj.tag = "MainCamera";

            Camera camera = _cameraObj.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.backgroundColor = new Color(0.5f, 0.7f, 0.9f);
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 3000f;
            camera.fieldOfView = 60f;

            _cameraObj.AddComponent<AudioListener>();
            _cameraObj.AddComponent<CameraController>();

            float cameraHeight = GridSize * BlockSize * 0.6f;
            cameraHeight = Mathf.Max(cameraHeight, 100f);
            _cameraObj.transform.position = new Vector3(0, cameraHeight, -GridSize * BlockSize * 0.5f);
            _cameraObj.transform.rotation = Quaternion.Euler(45f, 0f, 0f);
        }

        private void CreateSimulator()
        {
            _simulatorObj = new GameObject("TrafficSimulator");
            TrafficSimulatorMain simulator = _simulatorObj.AddComponent<TrafficSimulatorMain>();

            simulator.GridSize = GridSize;
            simulator.BlockSize = BlockSize;
            simulator.InitialVehicleCount = InitialVehicles;
            simulator.NetworkType = UseManhattanGrid ? "Manhattan" : "Grid";
        }

        private void SetupLighting()
        {
            GameObject lightObj = new GameObject("Directional Light");
            Light light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.95f, 0.85f);
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.7f;

            lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.4f, 0.6f, 0.9f);
            RenderSettings.ambientEquatorColor = new Color(0.7f, 0.7f, 0.6f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.3f, 0.25f);
        }
    }
}

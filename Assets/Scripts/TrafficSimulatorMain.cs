using UnityEngine;
using TrafficSimulator.Core;
using TrafficSimulator.OSM;
using TrafficSimulator.Rendering;
using TrafficSimulator.VehicleLogic;
using TrafficSimulator.Traffic;

namespace TrafficSimulator
{
    public class TrafficSimulatorMain : MonoBehaviour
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
        public float SpawnInterval = 1.5f;
        public float VehicleMaxSpeed = 33.33f;

        [Header("Performance")]
        public float SpatialGridCellSize = 50f;

        [Header("Materials")]
        public Material RoadMaterial;
        public Material MarkingMaterial;
        public Material[] VehicleMaterials;
        public Material TrafficLightGreen;
        public Material TrafficLightYellow;
        public Material TrafficLightRed;
        public Material GroundMaterial;

        [Header("Debug")]
        public bool ShowStats = true;
        public bool ShowFPS = true;

        public int VehicleCount { get { return _vehicleManager != null ? _vehicleManager.VehicleCount : 0; } }

        private RoadNetwork _roadNetwork;
        private SpatialGrid _spatialGrid;
        private VehicleManager _vehicleManager;
        private TrafficLightManager _trafficLightManager;

        private GameObject _roadObject;
        private GameObject _vehiclesParent;
        private GameObject _trafficLightsParent;
        private GameObject _groundPlane;

        private float _fpsTimer;
        private int _fpsCount;
        private float _currentFPS;

        private GUIStyle _guiStyle;

        void Start()
        {
            InitializeMaterials();
            InitializeNetwork();
            InitializeSpatialGrid();
            InitializeTrafficLights();
            InitializeVehicles();
            InitializeGround();

            Debug.Log("Traffic Simulator initialized successfully!");
        }

        private void InitializeMaterials()
        {
            if (RoadMaterial == null)
            {
                RoadMaterial = new Material(Shader.Find("Standard"));
                RoadMaterial.color = new Color(0.2f, 0.2f, 0.2f);
            }

            if (MarkingMaterial == null)
            {
                MarkingMaterial = new Material(Shader.Find("Standard"));
                MarkingMaterial.color = Color.yellow;
                MarkingMaterial.SetFloat("_Glossiness", 0f);
            }

            if (VehicleMaterials == null || VehicleMaterials.Length == 0)
            {
                VehicleMaterials = new Material[6];
                Color[] colors = { Color.red, Color.blue, Color.green, Color.yellow, Color.white, Color.cyan };
                for (int i = 0; i < 6; i++)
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
                TrafficLightGreen.SetColor("_EmissionColor", Color.green);
            }

            if (TrafficLightYellow == null)
            {
                TrafficLightYellow = new Material(Shader.Find("Standard"));
                TrafficLightYellow.color = Color.yellow;
                TrafficLightYellow.EnableKeyword("_EMISSION");
                TrafficLightYellow.SetColor("_EmissionColor", Color.yellow);
            }

            if (TrafficLightRed == null)
            {
                TrafficLightRed = new Material(Shader.Find("Standard"));
                TrafficLightRed.color = Color.red;
                TrafficLightRed.EnableKeyword("_EMISSION");
                TrafficLightRed.SetColor("_EmissionColor", Color.red);
            }

            if (GroundMaterial == null)
            {
                GroundMaterial = new Material(Shader.Find("Standard"));
                GroundMaterial.color = new Color(0.3f, 0.5f, 0.3f);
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
                ProceduralRoadGenerator generator = new ProceduralRoadGenerator(GridSize, BlockSize, MapScale);
                if (NetworkType == "Manhattan")
                {
                    osmData = generator.GenerateManhattanNetwork();
                }
                else
                {
                    osmData = generator.GenerateGridNetwork();
                }
            }

            RoadNetworkBuilder builder = new RoadNetworkBuilder();
            _roadNetwork = builder.Build(osmData);

            RoadMeshGenerator meshGenerator = new RoadMeshGenerator();
            _roadObject = meshGenerator.GenerateRoadMesh(_roadNetwork, RoadMaterial, MarkingMaterial);

            IntersectionMeshGenerator intersectionGen = new IntersectionMeshGenerator();
            GameObject intersectionDetail = intersectionGen.GenerateIntersectionDetail(_roadNetwork, RoadMaterial);
            intersectionDetail.transform.SetParent(_roadObject.transform, false);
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

            min -= Vector3.one * 100f;
            max += Vector3.one * 100f;

            _spatialGrid = new SpatialGrid(min, max, SpatialGridCellSize);
            Debug.Log($"Spatial grid created: {_spatialGrid.GridSizeX} x {_spatialGrid.GridSizeY} cells");
        }

        private void InitializeTrafficLights()
        {
            _trafficLightsParent = new GameObject("TrafficLights");
            _trafficLightManager = new TrafficLightManager(
                _roadNetwork, _trafficLightsParent,
                TrafficLightGreen, TrafficLightYellow, TrafficLightRed);
            _trafficLightManager.InitializeTrafficLights();
        }

        private void InitializeVehicles()
        {
            _vehiclesParent = new GameObject("Vehicles");
            _vehicleManager = new VehicleManager(_roadNetwork, _spatialGrid, _vehiclesParent, VehicleMaterials);
            _vehicleManager.SetSpawnInterval(SpawnInterval);
            _vehicleManager.SpawnVehicles(InitialVehicleCount);
        }

        private void InitializeGround()
        {
            _groundPlane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            _groundPlane.name = "Ground";
            _groundPlane.transform.position = new Vector3(0, -0.1f, 0);

            float groundSize = Mathf.Max(GridSize * BlockSize * 2f, 2000f);
            _groundPlane.transform.localScale = new Vector3(groundSize / 10f, 1f, groundSize / 10f);

            Renderer groundRenderer = _groundPlane.GetComponent<Renderer>();
            groundRenderer.material = GroundMaterial;
        }

        void Update()
        {
            float deltaTime = Time.deltaTime;

            _trafficLightManager.UpdateTrafficLights(deltaTime);
            _vehicleManager.UpdateVehicles(deltaTime);

            if (ShowFPS)
            {
                _fpsTimer += deltaTime;
                _fpsCount++;
                if (_fpsTimer >= 1f)
                {
                    _currentFPS = _fpsCount / _fpsTimer;
                    _fpsTimer = 0f;
                    _fpsCount = 0;
                }
            }
        }

        void OnGUI()
        {
            if (_guiStyle == null)
            {
                _guiStyle = new GUIStyle();
                _guiStyle.fontSize = 16;
                _guiStyle.normal.textColor = Color.white;
                _guiStyle.fontStyle = FontStyle.Bold;
            }

            if (ShowStats || ShowFPS)
            {
                GUILayout.BeginArea(new Rect(10, 10, 300, 200));
                GUILayout.BeginVertical("box");

                if (ShowFPS)
                {
                    GUILayout.Label($"FPS: {_currentFPS:F1}", _guiStyle);
                }

                if (ShowStats)
                {
                    GUILayout.Label($"Vehicles: {_vehicleManager?.VehicleCount ?? 0}", _guiStyle);
                    GUILayout.Label($"Road Nodes: {_roadNetwork?.Nodes.Count ?? 0}", _guiStyle);
                    GUILayout.Label($"Road Segments: {_roadNetwork?.Segments.Count ?? 0}", _guiStyle);
                    GUILayout.Label($"Intersections: {_roadNetwork?.Intersections.Count ?? 0}", _guiStyle);
                    GUILayout.Label($"Lanes: {_roadNetwork?.AllLanes.Count ?? 0}", _guiStyle);
                }

                GUILayout.EndVertical();
                GUILayout.EndArea();
            }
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

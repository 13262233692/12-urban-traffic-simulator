using UnityEngine;
using TrafficSimulator;

namespace TrafficSimulator
{
    public class GameLoaderV2 : MonoBehaviour
    {
        [Header("Network")]
        public int GridSize = 10;
        public float BlockSize = 100f;
        public bool UseManhattanLayout = false;

        [Header("Vehicles")]
        public int InitialVehicles = 500;
        public int MaxVehicles = 5000;

        [Header("Performance / CCD")]
        public float SpatialGridCellSize = 30f;

        [Header("Stress Test Mode")]
        public bool AutoStressTest = false;
        public int StressTestTargetVehicles = 3000;

        [Header("UI")]
        public bool ShowUI = true;

        void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 120;

            if (FindObjectOfType<SceneBootstrapperV2>() == null)
            {
                GameObject bootstrapObj = new GameObject("BootstrapperV2");
                SceneBootstrapperV2 boot = bootstrapObj.AddComponent<SceneBootstrapperV2>();

                boot.GridSize = GridSize;
                boot.BlockSize = BlockSize;
                boot.InitialVehicles = InitialVehicles;
                boot.MaxVehicles = MaxVehicles;
                boot.UseManhattanLayout = UseManhattanLayout;
                boot.AutoStressTest = AutoStressTest;
                boot.StressTestTarget = StressTestTargetVehicles;
                boot.SpatialGridCellSize = SpatialGridCellSize;
                boot.ShowUI = ShowUI;
            }
        }
    }
}

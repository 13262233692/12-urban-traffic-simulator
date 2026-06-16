using UnityEngine;
using TrafficSimulator;

namespace TrafficSimulator
{
    public class GameLoader : MonoBehaviour
    {
        public int GridSize = 10;
        public float BlockSize = 100f;
        public int InitialVehicles = 500;
        public bool UseManhattanLayout = false;
        public bool ShowUI = true;

        void Start()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;

            GameObject bootstrapperObj = new GameObject("Bootstrapper");
            SceneBootstrapper bootstrapper = bootstrapperObj.AddComponent<SceneBootstrapper>();
            bootstrapper.GridSize = GridSize;
            bootstrapper.BlockSize = BlockSize;
            bootstrapper.InitialVehicles = InitialVehicles;
            bootstrapper.UseManhattanGrid = UseManhattanLayout;

            if (ShowUI)
            {
                GameObject uiObj = new GameObject("UI");
                uiObj.AddComponent<TrafficSimulator.UI.TrafficSimulatorUI>();
            }

            Debug.Log($"Game Loader: Spawning {InitialVehicles} vehicles on {GridSize}x{GridSize} grid");
        }
    }
}

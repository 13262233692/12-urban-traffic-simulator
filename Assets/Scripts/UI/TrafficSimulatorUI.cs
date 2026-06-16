using UnityEngine;
using UnityEngine.UI;
using TrafficSimulator;

namespace TrafficSimulator.UI
{
    public class TrafficSimulatorUI : MonoBehaviour
    {
        public TrafficSimulatorMain Simulator;

        private GameObject _panel;
        private Text _statsText;
        private Text _fpsText;
        private Button _addVehiclesBtn;
        private Button _clearVehiclesBtn;
        private Slider _vehicleCountSlider;
        private InputField _vehicleCountInput;

        private float _fpsTimer;
        private int _fpsCount;
        private float _currentFPS;

        void Start()
        {
            if (Simulator == null)
            {
                Simulator = FindObjectOfType<TrafficSimulatorMain>();
            }

            CreateUI();
        }

        private void CreateUI()
        {
            Canvas canvas = gameObject.GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                gameObject.AddComponent<CanvasScaler>();
                gameObject.AddComponent<GraphicRaycaster>();
            }

            GameObject panelObj = new GameObject("ControlPanel");
            panelObj.transform.SetParent(transform, false);
            _panel = panelObj;

            Image panelImage = panelObj.AddComponent<Image>();
            panelImage.color = new Color(0, 0, 0, 0.7f);

            RectTransform panelRect = panelObj.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0, 1);
            panelRect.anchorMax = new Vector2(0, 1);
            panelRect.pivot = new Vector2(0, 1);
            panelRect.anchoredPosition = new Vector2(10, -10);
            panelRect.sizeDelta = new Vector2(250, 300);

            GameObject titleObj = new GameObject("Title");
            titleObj.transform.SetParent(panelObj.transform, false);
            Text titleText = titleObj.AddComponent<Text>();
            titleText.text = "Traffic Simulator";
            titleText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            titleText.fontSize = 18;
            titleText.fontStyle = FontStyle.Bold;
            titleText.alignment = TextAnchor.UpperCenter;
            titleText.color = Color.white;
            RectTransform titleRect = titleText.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0, 1);
            titleRect.anchorMax = new Vector2(1, 1);
            titleRect.pivot = new Vector2(0.5f, 1);
            titleRect.anchoredPosition = new Vector2(0, -5);
            titleRect.sizeDelta = new Vector2(0, 25);

            GameObject fpsObj = new GameObject("FPSText");
            fpsObj.transform.SetParent(panelObj.transform, false);
            _fpsText = fpsObj.AddComponent<Text>();
            _fpsText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            _fpsText.fontSize = 14;
            _fpsText.color = Color.green;
            _fpsText.alignment = TextAnchor.UpperLeft;
            RectTransform fpsRect = _fpsText.GetComponent<RectTransform>();
            fpsRect.anchorMin = new Vector2(0, 1);
            fpsRect.anchorMax = new Vector2(1, 1);
            fpsRect.pivot = new Vector2(0, 1);
            fpsRect.anchoredPosition = new Vector2(10, -35);
            fpsRect.sizeDelta = new Vector2(0, 20);

            GameObject statsObj = new GameObject("StatsText");
            statsObj.transform.SetParent(panelObj.transform, false);
            _statsText = statsObj.AddComponent<Text>();
            _statsText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            _statsText.fontSize = 12;
            _statsText.color = Color.white;
            _statsText.alignment = TextAnchor.UpperLeft;
            RectTransform statsRect = _statsText.GetComponent<RectTransform>();
            statsRect.anchorMin = new Vector2(0, 1);
            statsRect.anchorMax = new Vector2(1, 1);
            statsRect.pivot = new Vector2(0, 1);
            statsRect.anchoredPosition = new Vector2(10, -60);
            statsRect.sizeDelta = new Vector2(0, 100);

            GameObject button1Obj = new GameObject("AddVehiclesBtn");
            button1Obj.transform.SetParent(panelObj.transform, false);
            _addVehiclesBtn = button1Obj.AddComponent<Button>();
            Image btn1Image = button1Obj.AddComponent<Image>();
            btn1Image.color = new Color(0.2f, 0.6f, 0.2f);
            Text btn1Text = button1Obj.AddComponent<Text>();
            btn1Text.text = "Add 100 Vehicles";
            btn1Text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            btn1Text.fontSize = 12;
            btn1Text.color = Color.white;
            btn1Text.alignment = TextAnchor.MiddleCenter;
            RectTransform btn1Rect = button1Obj.GetComponent<RectTransform>();
            btn1Rect.anchorMin = new Vector2(0, 0);
            btn1Rect.anchorMax = new Vector2(1, 0);
            btn1Rect.pivot = new Vector2(0.5f, 0);
            btn1Rect.anchoredPosition = new Vector2(0, 60);
            btn1Rect.sizeDelta = new Vector2(-20, 30);
            _addVehiclesBtn.onClick.AddListener(OnAddVehiclesClicked);

            GameObject button2Obj = new GameObject("ClearVehiclesBtn");
            button2Obj.transform.SetParent(panelObj.transform, false);
            _clearVehiclesBtn = button2Obj.AddComponent<Button>();
            Image btn2Image = button2Obj.AddComponent<Image>();
            btn2Image.color = new Color(0.6f, 0.2f, 0.2f);
            Text btn2Text = button2Obj.AddComponent<Text>();
            btn2Text.text = "Clear All Vehicles";
            btn2Text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            btn2Text.fontSize = 12;
            btn2Text.color = Color.white;
            btn2Text.alignment = TextAnchor.MiddleCenter;
            RectTransform btn2Rect = button2Obj.GetComponent<RectTransform>();
            btn2Rect.anchorMin = new Vector2(0, 0);
            btn2Rect.anchorMax = new Vector2(1, 0);
            btn2Rect.pivot = new Vector2(0.5f, 0);
            btn2Rect.anchoredPosition = new Vector2(0, 20);
            btn2Rect.sizeDelta = new Vector3(-20, 30);
            _clearVehiclesBtn.onClick.AddListener(OnClearVehiclesClicked);
        }

        void Update()
        {
            _fpsTimer += Time.deltaTime;
            _fpsCount++;
            if (_fpsTimer >= 0.5f)
            {
                _currentFPS = _fpsCount / _fpsTimer;
                _fpsTimer = 0f;
                _fpsCount = 0;
                UpdateStats();
            }
        }

        private void UpdateStats()
        {
            if (_fpsText != null)
            {
                _fpsText.text = $"FPS: {_currentFPS:F1}";
                _fpsText.color = _currentFPS > 50 ? Color.green : _currentFPS > 30 ? Color.yellow : Color.red;
            }

            if (_statsText != null && Simulator != null)
            {
                _statsText.text = $"Vehicles: {Simulator.VehicleCount}\n" +
                                  $"Grid Size: {Simulator.GridSize}x{Simulator.GridSize}\n" +
                                  $"Block Size: {Simulator.BlockSize}m\n" +
                                  $"Press WASD to move\n" +
                                  $"Right-click drag to rotate\n" +
                                  $"Scroll to zoom";
            }
        }

        private void OnAddVehiclesClicked()
        {
            if (Simulator != null)
            {
                Simulator.AddVehicles(100);
            }
        }

        private void OnClearVehiclesClicked()
        {
            if (Simulator != null)
            {
                Simulator.ClearVehicles();
            }
        }
    }
}

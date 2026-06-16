using UnityEngine;
using UnityEngine.UI;
using TrafficSimulator;

namespace TrafficSimulator.UI
{
    public class TrafficSimulatorUIV2 : MonoBehaviour
    {
        public TrafficSimulatorMainV2 Simulator;

        private GameObject _panel;
        private Text _titleText;
        private Text _statsText;
        private Text _collisionText;
        private InputField _maxVehicleInput;
        private Button _addHundredBtn;
        private Button _addThousandBtn;
        private Button _clearBtn;
        private Button _stressTestBtn;
        private Toggle _ccdToggle;
        private Text _stressStatusText;
        private Text _rlStatsText;
        private Toggle _rlToggle;
        private Toggle _trainingToggle;
        private Dropdown _signalModeDropdown;

        private bool _stressTestActive = false;
        private int _stressTestTarget = 0;

        void Start()
        {
            if (Simulator == null)
            {
                Simulator = FindObjectOfType<TrafficSimulatorMainV2>();
            }
            CreateUI();
        }

        private void CreateUI()
        {
            Canvas canvas = GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 100;
                var scaler = gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                gameObject.AddComponent<GraphicRaycaster>();
            }

            CreateMainPanel();
            CreateBottomToolbar();
        }

        private void CreateMainPanel()
        {
            _panel = new GameObject("MainPanel");
            _panel.transform.SetParent(transform, false);
            Image panelImg = _panel.AddComponent<Image>();
            panelImg.color = new Color(0.05f, 0.05f, 0.08f, 0.82f);

            RectTransform pr = _panel.GetComponent<RectTransform>();
            pr.anchorMin = new Vector2(0, 1);
            pr.anchorMax = new Vector2(0, 1);
            pr.pivot = new Vector2(0, 1);
            pr.anchoredPosition = new Vector2(12, -12);
            pr.sizeDelta = new Vector2(360, 410);

            _titleText = CreateText("═══════════ TRAFFIC SIM V2 ═══════════", _panel.transform,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1),
                new Vector2(0, -6), new Vector2(0, 26), 15, FontStyle.Bold,
                new Color(0.4f, 0.85f, 1f), TextAnchor.UpperCenter);

            _statsText = CreateText("", _panel.transform,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1),
                new Vector2(12, -36), new Vector2(-24, 120), 13, FontStyle.Normal,
                Color.white, TextAnchor.UpperLeft);

            _ccdToggle = CreateToggle("CCD Continuous Collision Detection", _panel.transform,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1),
                new Vector2(12, -148), new Vector2(-24, 24), true, OnCCDChanged);

            _collisionText = CreateText("", _panel.transform,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1),
                new Vector2(12, -174), new Vector2(-24, 70), 12, FontStyle.Normal,
                new Color(1f, 0.6f, 0.6f), TextAnchor.UpperLeft);

            _stressStatusText = CreateText("", _panel.transform,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1),
                new Vector2(12, -238), new Vector2(-24, 30), 12, FontStyle.Bold,
                new Color(0.4f, 1f, 0.6f), TextAnchor.UpperLeft);

            CreateText("─── RL ADAPTIVE LIGHTS ───", _panel.transform,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1),
                new Vector2(0, -272), new Vector2(0, 20), 12, FontStyle.Bold,
                new Color(0.3f, 0.9f, 1f), TextAnchor.UpperCenter);

            _rlStatsText = CreateText("", _panel.transform,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1),
                new Vector2(12, -294), new Vector2(-24, 70), 12, FontStyle.Normal,
                new Color(0.7f, 0.95f, 1f), TextAnchor.UpperLeft);

            _rlToggle = CreateToggle("Enable Adaptive RL", _panel.transform,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1),
                new Vector2(12, -358), new Vector2(-24, 22), true, OnRLToggled);

            _trainingToggle = CreateToggle("Training Mode", _panel.transform,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1),
                new Vector2(180, -358), new Vector2(-24, 22), true, OnTrainingToggled);
        }

        private void CreateBottomToolbar()
        {
            GameObject toolbar = new GameObject("Toolbar");
            toolbar.transform.SetParent(transform, false);
            Image tbImg = toolbar.AddComponent<Image>();
            tbImg.color = new Color(0.05f, 0.05f, 0.08f, 0.85f);

            RectTransform tbr = toolbar.GetComponent<RectTransform>();
            tbr.anchorMin = new Vector2(0.5f, 0);
            tbr.anchorMax = new Vector2(0.5f, 0);
            tbr.pivot = new Vector2(0.5f, 0);
            tbr.anchoredPosition = new Vector2(0, 12);
            tbr.sizeDelta = new Vector2(900, 64);

            _addHundredBtn = CreateButton("+100", toolbar.transform,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(140, 0), new Vector2(130, 42),
                new Color(0.15f, 0.55f, 0.2f), OnAdd100);

            _addThousandBtn = CreateButton("+1000", toolbar.transform,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(300, 0), new Vector2(130, 42),
                new Color(0.18f, 0.42f, 0.75f), OnAdd1000);

            _clearBtn = CreateButton("CLEAR", toolbar.transform,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(460, 0), new Vector2(130, 42),
                new Color(0.65f, 0.15f, 0.15f), OnClear);

            _stressTestBtn = CreateButton("STRESS TEST", toolbar.transform,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(620, 0), new Vector2(130, 42),
                new Color(0.65f, 0.45f, 0.1f), OnStressTest);

            CreateText("Vehicles:", toolbar.transform,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(780, -8), new Vector2(80, 18), 11, FontStyle.Normal,
                Color.white, TextAnchor.MiddleCenter);

            _maxVehicleInput = CreateInputField("5000", toolbar.transform,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(850, 0), new Vector2(80, 32), OnMaxVehiclesChanged);
        }

        private Text CreateText(string content, Transform parent,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 pos, Vector2 size, int fontSize, FontStyle style,
            Color color, TextAnchor anchor)
        {
            GameObject obj = new GameObject("Text_" + content.Substring(0, Mathf.Min(8, content.Length)).Trim());
            obj.transform.SetParent(parent, false);
            Text t = obj.AddComponent<Text>();
            t.text = content;
            t.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.alignment = anchor;
            t.supportRichText = true;

            RectTransform r = t.GetComponent<RectTransform>();
            r.anchorMin = anchorMin;
            r.anchorMax = anchorMax;
            r.pivot = pivot;
            r.anchoredPosition = pos;
            r.sizeDelta = size;

            return t;
        }

        private Button CreateButton(string label, Transform parent,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 pos, Vector2 size, Color color, UnityEngine.Events.UnityAction callback)
        {
            GameObject obj = new GameObject("Btn_" + label);
            obj.transform.SetParent(parent, false);
            Button btn = obj.AddComponent<Button>();
            Image img = obj.AddComponent<Image>();
            img.color = color;
            img.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
            img.type = Image.Type.Sliced;

            Text t = obj.AddComponent<Text>();
            t.text = label;
            t.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            t.fontSize = 14;
            t.fontStyle = FontStyle.Bold;
            t.color = Color.white;
            t.alignment = TextAnchor.MiddleCenter;

            RectTransform r = obj.GetComponent<RectTransform>();
            r.anchorMin = anchorMin;
            r.anchorMax = anchorMax;
            r.pivot = pivot;
            r.anchoredPosition = pos;
            r.sizeDelta = size;

            btn.onClick.AddListener(callback);
            return btn;
        }

        private Toggle CreateToggle(string label, Transform parent,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 pos, Vector2 size, bool defaultValue, UnityEngine.Events.UnityAction<bool> callback)
        {
            GameObject obj = new GameObject("Toggle");
            obj.transform.SetParent(parent, false);

            Toggle toggle = obj.AddComponent<Toggle>();
            toggle.isOn = defaultValue;

            GameObject bgObj = new GameObject("Background");
            bgObj.transform.SetParent(obj.transform, false);
            Image bg = bgObj.AddComponent<Image>();
            bg.color = new Color(0.2f, 0.2f, 0.25f);
            RectTransform bgr = bg.GetComponent<RectTransform>();
            bgr.anchorMin = new Vector2(0, 0.5f);
            bgr.anchorMax = new Vector2(0, 0.5f);
            bgr.pivot = new Vector2(0, 0.5f);
            bgr.sizeDelta = new Vector2(18, 18);
            bgr.anchoredPosition = new Vector2(0, 0);

            GameObject checkObj = new GameObject("Checkmark");
            checkObj.transform.SetParent(bgObj.transform, false);
            Image check = checkObj.AddComponent<Image>();
            check.color = new Color(0.3f, 0.9f, 0.5f);
            RectTransform cr = check.GetComponent<RectTransform>();
            cr.anchorMin = Vector2.zero;
            cr.anchorMax = Vector2.one;
            cr.offsetMin = Vector2.one * 3f;
            cr.offsetMax = -Vector2.one * 3f;

            toggle.targetGraphic = bg;
            toggle.graphic = check;

            Text labelText = CreateText(label, obj.transform,
                new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0.5f),
                new Vector2(24, 0), new Vector2(-28, 22), 11, FontStyle.Normal,
                Color.white, TextAnchor.MiddleLeft);

            RectTransform r = obj.GetComponent<RectTransform>();
            r.anchorMin = anchorMin;
            r.anchorMax = anchorMax;
            r.pivot = pivot;
            r.anchoredPosition = pos;
            r.sizeDelta = size;

            toggle.onValueChanged.AddListener(callback);
            return toggle;
        }

        private InputField CreateInputField(string defaultText, Transform parent,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction<string> callback)
        {
            GameObject obj = new GameObject("InputField");
            obj.transform.SetParent(parent, false);

            Image img = obj.AddComponent<Image>();
            img.color = new Color(0.9f, 0.9f, 0.9f);

            InputField input = obj.AddComponent<InputField>();

            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(obj.transform, false);
            Text t = textObj.AddComponent<Text>();
            t.text = defaultText;
            t.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            t.fontSize = 13;
            t.fontStyle = FontStyle.Bold;
            t.color = Color.black;
            t.alignment = TextAnchor.MiddleCenter;
            t.supportRichText = true;
            RectTransform tr = t.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(4, 2);
            tr.offsetMax = new Vector2(-4, -2);

            input.textComponent = t;
            input.text = defaultText;
            input.characterLimit = 6;
            input.contentType = InputField.ContentType.IntegerNumber;

            RectTransform r = obj.GetComponent<RectTransform>();
            r.anchorMin = anchorMin;
            r.anchorMax = anchorMax;
            r.pivot = pivot;
            r.anchoredPosition = pos;
            r.sizeDelta = size;

            input.onEndEdit.AddListener(callback);
            return input;
        }

        void Update()
        {
            if (Simulator == null) return;

            if (_statsText != null)
            {
                string stats =
                    $"  Vehicles:      <b><color=#ffff55>{Simulator.VehicleCount}</color></b> / {Simulator.MaxVehicles}\n" +
                    $"  Grid:          {Simulator.GridSize} x {Simulator.GridSize}  ({Simulator.BlockSize}m blocks)\n" +
                    $"  Segments:      {_CountSegments()}\n" +
                    $"  Intersections: {_CountIntersections()}\n" +
                    $"  Traffic Lts:   {_CountTrafficLights()}";
                _statsText.text = stats;
            }

            if (_collisionText != null)
            {
                var vm = FindObjectOfType<VehicleManagerV2>();
                if (vm != null)
                {
                    int ccdFrame = vm.CollisionCountLastFrame;
                    int ccdTotal = vm.TotalCollisionResolutions;
                    string colColor = ccdFrame > 5 ? "#ff5555" : ccdFrame > 0 ? "#ffaa55" : "#55ff88";
                    _collisionText.text =
                        $"  ⚠ CCD Collisions (frame):  <b><color={colColor}>{ccdFrame}</color></b>\n" +
                        $"  ✓ CCD Resolved (total):    <b>{ccdTotal}</b>\n" +
                        $"  ◉ Grid cells queried:      3x3 around occupied\n" +
                        $"  ↻ DDA sweep:               Enabled for all moves";
                }
            }

            if (_stressStatusText != null)
            {
                if (_stressTestActive)
                {
                    float progress = (float)Simulator.VehicleCount / _stressTestTarget;
                    _stressStatusText.text =
                        $"  ▓▓ STRESS TEST ACTIVE ▓▓  {progress * 100:F0}%\n" +
                        $"  Target: {_stressTestTarget} vehicles";
                }
            }

            if (_rlStatsText != null)
            {
                var mgr = FindAdaptiveManager();
                if (mgr != null)
                {
                    float wait = mgr.GlobalAvgWait;
                    string waitColor = wait > 60 ? "#ff5555" : wait > 30 ? "#ffaa00" : "#55ff88";
                    float reward = mgr.GlobalAvgReward;
                    string rewColor = reward > 0 ? "#55ff88" : "#ff8855";
                    _rlStatsText.text =
                        $"  Avg Wait:   <b><color={waitColor}>{wait:F1}s</color></b>  Queue: {mgr.GlobalQueue}\n" +
                        $"  Avg Reward: <b><color={rewColor}>{reward:F2}</color></b>  Updates: {mgr.TotalUpdates}\n" +
                        $"  RL Lights:  {mgr.ActiveRLLights}  Mode: {Simulator.DefaultSignalMode}";
                }
                else
                {
                    _rlStatsText.text = "  RL system not active";
                }
            }
        }

        private int _CountSegments()
        {
            var main = Simulator;
            var field = typeof(TrafficSimulatorMainV2).GetField("_roadNetwork",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field == null) return 0;
            var net = field.GetValue(Simulator) as Core.RoadNetwork;
            return net != null ? net.Segments.Count : 0;
        }

        private int _CountIntersections()
        {
            var field = typeof(TrafficSimulatorMainV2).GetField("_roadNetwork",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field == null) return 0;
            var net = field.GetValue(Simulator) as Core.RoadNetwork;
            return net != null ? net.Intersections.Count : 0;
        }

        private int _CountTrafficLights()
        {
            var field = typeof(TrafficSimulatorMainV2).GetField("_trafficLightManager",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field == null) return 0;
            var tlm = field.GetValue(Simulator) as TrafficLightManager;
            return tlm != null ? tlm.GetAllTrafficLights().Count : 0;
        }

        private void OnAdd100()
        {
            Simulator?.AddVehicles(100);
        }

        private void OnAdd1000()
        {
            Simulator?.AddVehicles(1000);
        }

        private void OnClear()
        {
            Simulator?.ClearVehicles();
            _stressTestActive = false;
        }

        private void OnStressTest()
        {
            _stressTestActive = !_stressTestActive;
            if (_stressTestActive)
            {
                _stressTestTarget = Simulator.MaxVehicles;
                var vm = FindObjectOfType<VehicleManagerV2>();
                if (vm != null) vm.SetSpawnInterval(0.2f);
            }
            else
            {
                var vm = FindObjectOfType<VehicleManagerV2>();
                if (vm != null) vm.SetSpawnInterval(Simulator != null ? Simulator.SpawnInterval : 1.5f);
            }
        }

        private void OnCCDChanged(bool value)
        {
            if (Simulator != null)
            {
                Simulator.EnableCCD = value;
            }
        }

        private void OnMaxVehiclesChanged(string value)
        {
            int result;
            if (int.TryParse(value, out result) && result > 0)
            {
                var vm = FindObjectOfType<VehicleManagerV2>();
                if (vm != null) vm.MaxVehicles = result;
            }
        }

        private RL.AdaptiveTrafficLightManager FindAdaptiveManager()
        {
            var field = typeof(TrafficSimulatorMainV2).GetField("_adaptiveTLManager",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field == null || Simulator == null) return null;
            return field.GetValue(Simulator) as RL.AdaptiveTrafficLightManager;
        }

        private void OnRLToggled(bool value)
        {
            if (Simulator != null)
            {
                Simulator.EnableAdaptiveTrafficLights = value;
                var mgr = FindAdaptiveManager();
                if (mgr != null && _trainingToggle != null)
                {
                    mgr.SetTraining(_trainingToggle.isOn);
                }
            }
        }

        private void OnTrainingToggled(bool value)
        {
            var mgr = FindAdaptiveManager();
            if (mgr != null)
            {
                mgr.SetTraining(value);
            }
        }
    }
}

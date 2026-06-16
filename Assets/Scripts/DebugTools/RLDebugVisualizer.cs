using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.RL;
using TrafficSimulator.Core;

namespace TrafficSimulator.DebugTools
{
    public class RLDebugVisualizer : MonoBehaviour
    {
        public AdaptiveTrafficLightManager AdaptiveManager;
        public RoadNetwork Network;

        [Header("Display Options")]
        public bool ShowRLPanel = true;
        public bool ShowRewardCurve = true;
        public bool ShowQValueBars = true;
        public bool ShowIntersectionLabels = true;
        public bool ShowQueueHeatmap = true;
        public bool DrawWaitTimeOnCars = false;

        [Header("Panel Settings")]
        public int PanelWidth = 420;
        public int PanelHeight = 360;
        public int CurveHeight = 120;

        private GUIStyle _headerStyle;
        private GUIStyle _valueStyle;
        private GUIStyle _smallStyle;
        private GUIStyle _barStyle;
        private Texture2D _barTexture;
        private Texture2D _curveTexture;
        private bool _stylesInitialized = false;

        private Queue<float> _globalRewardHistory = new Queue<float>();
        private Queue<float> _globalWaitHistory = new Queue<float>();
        private int _historySize = 200;
        private float _historyTimer = 0f;
        private float _historyInterval = 1.0f;

        private int _selectedIntersection = -1;
        private Vector2 _scrollPos;

        void Update()
        {
            if (AdaptiveManager == null) return;

            _historyTimer += Time.deltaTime;
            if (_historyTimer >= _historyInterval)
            {
                _historyTimer = 0f;
                _globalRewardHistory.Enqueue(AdaptiveManager.GlobalAvgReward);
                _globalWaitHistory.Enqueue(AdaptiveManager.GlobalAvgWait);
                if (_globalRewardHistory.Count > _historySize)
                    _globalRewardHistory.Dequeue();
                if (_globalWaitHistory.Count > _historySize)
                    _globalWaitHistory.Dequeue();
            }
        }

        void OnGUI()
        {
            if (!ShowRLPanel || AdaptiveManager == null) return;

            EnsureStyles();

            int x = Screen.width - PanelWidth - 15;
            int y = 10;

            GUILayout.BeginArea(new Rect(x, y, PanelWidth, PanelHeight));
            GUILayout.BeginVertical("box", GUILayout.Width(PanelWidth), GUILayout.Height(PanelHeight));

            GUILayout.Label("═══ RL ADAPTIVE TRAFFIC CONTROL ═══", _headerStyle);

            DrawGlobalMetrics();

            if (ShowRewardCurve)
            {
                GUILayout.Space(6);
                DrawRewardCurve();
            }

            if (ShowQValueBars)
            {
                GUILayout.Space(4);
                DrawQValueBars();
            }

            GUILayout.Space(4);
            DrawIntersectionList();

            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (_stylesInitialized) return;

            _headerStyle = new GUIStyle(GUI.skin.label);
            _headerStyle.fontSize = 14;
            _headerStyle.fontStyle = FontStyle.Bold;
            _headerStyle.alignment = TextAnchor.MiddleCenter;
            _headerStyle.normal.textColor = new Color(0.3f, 0.9f, 1f);

            _valueStyle = new GUIStyle(GUI.skin.label);
            _valueStyle.fontSize = 12;
            _valueStyle.fontStyle = FontStyle.Bold;

            _smallStyle = new GUIStyle(GUI.skin.label);
            _smallStyle.fontSize = 10;
            _smallStyle.normal.textColor = Color.gray;

            _barStyle = new GUIStyle(GUI.skin.box);
            _barStyle.border = new RectOffset(0, 0, 0, 0);
            _barStyle.margin = new RectOffset(0, 0, 0, 0);
            _barStyle.padding = new RectOffset(0, 0, 0, 0);

            if (_barTexture == null)
            {
                _barTexture = new Texture2D(1, 1);
                _barTexture.SetPixel(0, 0, Color.white);
                _barTexture.Apply();
            }
            if (_curveTexture == null)
            {
                _curveTexture = new Texture2D(1, 1);
                _curveTexture.SetPixel(0, 0, Color.white);
                _curveTexture.Apply();
            }

            _stylesInitialized = true;
        }

        private void DrawGlobalMetrics()
        {
            GUILayout.Space(4);
            GUILayout.Label("  Global Metrics", _valueStyle);

            GUILayout.BeginHorizontal();
            GUILayout.Space(12);

            GUILayout.BeginVertical();
            GUILayout.Label($"Avg Wait", _smallStyle);
            float wait = AdaptiveManager.GlobalAvgWait;
            GUI.color = wait > 60f ? Color.red : wait > 30f ? Color.yellow : Color.green;
            GUILayout.Label($"{wait:F1} s", _valueStyle);
            GUI.color = Color.white;
            GUILayout.EndVertical();

            GUILayout.BeginVertical();
            GUILayout.Label($"Queue", _smallStyle);
            int queue = AdaptiveManager.GlobalQueue;
            GUI.color = queue > 200 ? Color.red : queue > 80 ? Color.yellow : Color.green;
            GUILayout.Label($"{queue}", _valueStyle);
            GUI.color = Color.white;
            GUILayout.EndVertical();

            GUILayout.BeginVertical();
            GUILayout.Label($"Reward", _smallStyle);
            float reward = AdaptiveManager.GlobalAvgReward;
            GUI.color = reward > 0 ? Color.green : Color.red;
            GUILayout.Label($"{reward:F2}", _valueStyle);
            GUI.color = Color.white;
            GUILayout.EndVertical();

            GUILayout.BeginVertical();
            GUILayout.Label($"Updates", _smallStyle);
            GUILayout.Label($"{AdaptiveManager.TotalUpdates}", _valueStyle);
            GUILayout.EndVertical();

            GUILayout.BeginVertical();
            GUILayout.Label($"RL Lights", _smallStyle);
            GUILayout.Label($"{AdaptiveManager.ActiveRLLights}", _valueStyle);
            GUILayout.EndVertical();

            GUILayout.EndHorizontal();
        }

        private void DrawRewardCurve()
        {
            GUILayout.Label("  Reward / Wait Time Trend", _valueStyle);

            Rect curveRect = GUILayoutUtility.GetRect(PanelWidth - 20, CurveHeight);
            curveRect.x += 10;

            GUI.Box(curveRect, "");

            if (_globalRewardHistory.Count < 2)
            {
                GUI.color = Color.gray;
                GUI.Label(curveRect, " Collecting data...", _smallStyle);
                GUI.color = Color.white;
                return;
            }

            float maxReward = 10f;
            float minReward = -10f;
            foreach (var r in _globalRewardHistory)
            {
                maxReward = Mathf.Max(maxReward, r);
                minReward = Mathf.Min(minReward, r);
            }
            float range = Mathf.Max(1f, maxReward - minReward);

            float maxWait = 60f;
            foreach (var w in _globalWaitHistory)
            {
                maxWait = Mathf.Max(maxWait, w);
            }

            float[] rewards = _globalRewardHistory.ToArray();
            float[] waits = _globalWaitHistory.ToArray();
            int n = rewards.Length;

            Color prevColor = GUI.color;

            GUI.color = new Color(1f, 0.8f, 0.2f, 0.3f);
            for (int i = 0; i < n - 1; i++)
            {
                float x1 = curveRect.x + (float)i / (n - 1) * curveRect.width;
                float x2 = curveRect.x + (float)(i + 1) / (n - 1) * curveRect.width;
                float y1 = curveRect.y + curveRect.height - (waits[i] / maxWait) * curveRect.height;
                float y2 = curveRect.y + curveRect.height - (waits[i + 1] / maxWait) * curveRect.height;
                DrawLine(x1, y1, x2, y2, new Color(1f, 0.8f, 0.2f, 0.5f), 2f);
            }

            GUI.color = new Color(0.2f, 1f, 0.4f, 0.3f);
            for (int i = 0; i < n - 1; i++)
            {
                float x1 = curveRect.x + (float)i / (n - 1) * curveRect.width;
                float x2 = curveRect.x + (float)(i + 1) / (n - 1) * curveRect.width;
                float y1 = curveRect.y + curveRect.height - ((rewards[i] - minReward) / range) * curveRect.height;
                float y2 = curveRect.y + curveRect.height - ((rewards[i + 1] - minReward) / range) * curveRect.height;
                DrawLine(x1, y1, x2, y2, new Color(0.2f, 1f, 0.4f), 2f);
            }

            GUI.color = prevColor;

            GUILayout.BeginHorizontal();
            GUILayout.Space(10);
            GUI.color = new Color(0.2f, 1f, 0.4f);
            GUILayout.Label("■ Reward", _smallStyle);
            GUI.color = new Color(1f, 0.8f, 0.2f);
            GUILayout.Label("■ Wait Time", _smallStyle);
            GUI.color = Color.white;
            GUILayout.EndHorizontal();
        }

        private void DrawLine(float x1, float y1, float x2, float y2, Color color, float width)
        {
            float angle = Mathf.Atan2(y2 - y1, x2 - x1) * Mathf.Rad2Deg;
            float dist = Vector2.Distance(new Vector2(x1, y1), new Vector2(x2, y2));
            GUIUtility.RotateAroundPivot(angle, new Vector2(x1, y1));
            GUI.DrawTexture(new Rect(x1, y1 - width / 2, dist, width), _curveTexture);
            GUIUtility.RotateAroundPivot(-angle, new Vector2(x1, y1));
        }

        private void DrawQValueBars()
        {
            if (_selectedIntersection < 0)
            {
                GUILayout.Label("  Select an intersection to see Q-Values", _smallStyle);
                return;
            }

            var agent = AdaptiveManager.GetAgent(_selectedIntersection);
            if (agent == null) return;

            GUILayout.Label($"  Q-Values (Int {_selectedIntersection})", _valueStyle);
            GUILayout.Label($"  States: {agent.StateCount} | Explore ε: {agent.CurrentExplorationRate:F3}", _smallStyle);

            if (Network == null) return;

            var light = FindLight(_selectedIntersection);
            if (light == null) return;

            var obs = AdaptiveManager.GetObserver(_selectedIntersection);
            if (obs == null) return;

            var state = obs.ObserveState(light.CurrentPhaseIndex, light.PhaseTimer);
            int stateId = agent.GetOrCreateStateId(state);
            float[] qValues = agent.GetQValues(stateId);

            GUILayout.BeginHorizontal();
            GUILayout.Space(12);

            for (int a = 0; a < qValues.Length; a++)
            {
                string label = a == 0 ? "STAY" : "SWITCH";
                float q = qValues[a];
                float maxQ = Mathf.Max(Mathf.Abs(qValues[0]), Mathf.Abs(qValues[1]), 1f);
                float barWidth = 80f;
                float barHeight = 60f;
                float fill = Mathf.Abs(q) / maxQ;

                GUILayout.BeginVertical(GUILayout.Width(barWidth + 10));
                GUILayout.Label($"  {label}", _smallStyle);

                Rect barRect = GUILayoutUtility.GetRect(barWidth, barHeight);
                GUI.Box(barRect, "");
                Color barColor = q >= 0 ? new Color(0.2f, 0.8f, 0.3f) : new Color(0.9f, 0.3f, 0.2f);
                GUI.color = barColor;
                GUI.DrawTexture(new Rect(barRect.x + 2, barRect.y + barRect.height * (1 - fill),
                                        barRect.width - 4, barRect.height * fill), _barTexture);
                GUI.color = Color.white;

                GUILayout.Label($"  {q:F2}", _valueStyle);
                GUILayout.EndVertical();
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(2);
            int bestAction = qValues[0] >= qValues[1] ? 0 : 1;
            string bestLabel = bestAction == 0 ? "STAY" : "SWITCH";
            GUI.color = Color.cyan;
            GUILayout.Label($"  Policy: {bestLabel} (ΔQ = {qValues[1] - qValues[0]:F2})", _smallStyle);
            GUI.color = Color.white;
        }

        private void DrawIntersectionList()
        {
            GUILayout.Space(4);
            GUILayout.Label("  Intersections (click to inspect)", _valueStyle);

            _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.Height(80));

            var lightIds = AdaptiveManager.GetLightIds();
            lightIds.Sort();

            foreach (int id in lightIds)
            {
                var agent = AdaptiveManager.GetAgent(id);
                var light = FindLight(id);
                if (light == null) continue;

                string phaseName = light.CurrentState == LightState.Green ? "GREEN" :
                                  light.CurrentState == LightState.Yellow ? "YELLOW" : "RED";
                Color phaseColor = light.CurrentState == LightState.Green ? Color.green :
                                   light.CurrentState == LightState.Yellow ? Color.yellow : Color.red;

                bool isSelected = _selectedIntersection == id;
                GUILayout.BeginHorizontal();

                GUI.color = isSelected ? Color.cyan : Color.white;
                if (GUILayout.Button($"  [{id}] P{light.CurrentPhaseIndex} {phaseName}  " +
                                     $"(states: {agent?.StateCount ?? 0})",
                                     GUILayout.Width(PanelWidth - 40)))
                {
                    _selectedIntersection = isSelected ? -1 : id;
                }
                GUI.color = Color.white;

                GUILayout.EndHorizontal();
            }

            GUILayout.EndScrollView();
        }

        private TrafficLight FindLight(int id)
        {
            if (Network == null) return null;
            foreach (var inter in Network.Intersections)
            {
                if (inter.TrafficLight != null && inter.TrafficLight.Id == id)
                    return inter.TrafficLight;
            }
            return null;
        }

        void OnDrawGizmos()
        {
            if (!ShowIntersectionLabels || Network == null) return;

            foreach (var inter in Network.Intersections)
            {
                if (inter.TrafficLight == null) continue;

                Vector3 pos = inter.CenterNode.Position + Vector3.up * 6f;

                Color color = inter.TrafficLight.CurrentState == LightState.Green ? Color.green :
                             inter.TrafficLight.CurrentState == LightState.Yellow ? Color.yellow : Color.red;

                Gizmos.color = color;
                Gizmos.DrawSphere(pos, 1.2f);

                if (inter.TrafficLight.UseAdaptiveRL)
                {
                    Gizmos.color = Color.cyan;
                    Gizmos.DrawWireSphere(pos, 2.2f);
                }
            }
        }

        public void SetAdaptiveManager(AdaptiveTrafficLightManager mgr, RoadNetwork net)
        {
            AdaptiveManager = mgr;
            Network = net;
            _globalRewardHistory.Clear();
            _globalWaitHistory.Clear();
        }
    }
}

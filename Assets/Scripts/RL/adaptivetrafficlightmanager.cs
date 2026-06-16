using System;
using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.Core;
using TrafficSimulator.VehicleLogic;

namespace TrafficSimulator.RL
{
    public class AdaptiveTrafficLightManager
    {
        private RoadNetwork _network;
        private SpatialGridV2 _spatialGrid;

        private Dictionary<int, QLearningAgent> _agents = new Dictionary<int, QLearningAgent>();
        private Dictionary<int, IntersectionStateObserver> _observers = new Dictionary<int, IntersectionStateObserver>();
        private Dictionary<int, IntersectionState> _prevStates = new Dictionary<int, IntersectionState>();
        private Dictionary<int, int> _prevPhaseIndices = new Dictionary<int, int>();
        private Dictionary<int, float> _rewardAcc = new Dictionary<int, float>();

        private VehicleWaitTracker _waitTracker = new VehicleWaitTracker();
        private List<Vehicle> _vehicleCache = new List<Vehicle>(5000);

        private float _decisionInterval = 2.0f;
        private float _decisionTimer = 0f;
        private bool _training = true;

        public int TotalDecisions { get; private set; }
        public int TotalUpdates { get; private set; }
        public int ActiveRLLights { get { return _agents.Count; } }
        public float GlobalAvgWait { get; private set; }
        public int GlobalQueue { get; private set; }
        public float GlobalAvgReward { get; private set; }

        public event Action<int, RLAction, float> OnStep;
        public event Action<int, int> OnSwitch;

        public AdaptiveTrafficLightManager(RoadNetwork network, SpatialGridV2 grid)
        {
            _network = network;
            _spatialGrid = grid;
        }

        public void Init(bool rlForAll = true)
        {
            int count = 0;
            foreach (var inter in _network.Intersections)
            {
                if (inter.IncomingSegments.Count < 2) continue;
                if (inter.TrafficLight == null) continue;

                int id = inter.TrafficLight.Id;
                int interId = inter.CenterNode.Id.GetHashCode();

                inter.TrafficLight.RLStats = new IntersectionStats { IntersectionId = interId };

                var obs = new IntersectionStateObserver(inter, _network, _spatialGrid, _waitTracker);
                _observers[id] = obs;

                if (rlForAll)
                {
                    var agent = new QLearningAgent(interId, 2, 0.3f, 0.95f, 1.0f, 0.9995f, 0.08f);
                    agent.OnLearningUpdate += (s, a, r, ns) => TotalUpdates++;
                    _agents[id] = agent;
                    inter.TrafficLight.ControlMode = SignalControlMode.QLearning;
                    inter.TrafficLight.UseAdaptiveRL = true;
                    count++;
                }
                else
                {
                    inter.TrafficLight.ControlMode = SignalControlMode.MaxPressure;
                    inter.TrafficLight.UseAdaptiveRL = false;
                }

                _prevStates[id] = new IntersectionState
                {
                    IntersectionId = interId,
                    IncomingLaneStates = new List<LaneState>()
                };
                _prevPhaseIndices[id] = 0;
                _rewardAcc[id] = 0f;
            }

            Debug.Log($"[AdaptiveTL] RL lights: {count}, Total: {_observers.Count}");
        }

        public void Update(float dt)
        {
            _decisionTimer += dt;

            UpdateWaitTracker();
            UpdateGlobalMetrics();

            foreach (var kvp in _observers)
            {
                kvp.Value.UpdateObserver(dt, _vehicleCache);
            }

            if (_decisionTimer >= _decisionInterval)
            {
                _decisionTimer = 0f;
                RunDecisions();
            }

            _vehicleCache.Clear();
        }

        private void UpdateWaitTracker()
        {
            var all = _spatialGrid.QueryAABB(Vector3.zero, new Vector3(99999f, 100f, 99999f));
            _vehicleCache.AddRange(all);
            foreach (var v in _vehicleCache)
            {
                _waitTracker.IsWaiting(v.Id, v);
            }
        }

        private TrafficLight FindLight(int id)
        {
            foreach (var inter in _network.Intersections)
            {
                if (inter.TrafficLight != null && inter.TrafficLight.Id == id)
                    return inter.TrafficLight;
            }
            return null;
        }

        private void RunDecisions()
        {
            foreach (var kvp in _observers)
            {
                int lightId = kvp.Key;
                var obs = kvp.Value;
                var light = FindLight(lightId);
                if (light == null) continue;

                var currState = obs.ObserveState(light.CurrentPhaseIndex, light.PhaseTimer);
                var prevState = _prevStates[lightId];

                if (_agents.TryGetValue(lightId, out var agent))
                {
                    ProcessQL(lightId, light, obs, currState, prevState, agent);
                }
                else if (light.ControlMode == SignalControlMode.MaxPressure)
                {
                    ProcessMaxPressure(lightId, light, currState);
                }

                _prevStates[lightId] = currState;
                _prevPhaseIndices[lightId] = light.CurrentPhaseIndex;

                light.RLStats?.RecordWaitTime(currState.AverageWaitAllLanes);
                int dep = 0;
                foreach (var ls in currState.IncomingLaneStates) dep += ls.DepartedVehicles;
                light.RLStats?.RecordThroughput(dep);

                TotalDecisions++;
            }
        }

        private void ProcessQL(int id, TrafficLight light, IntersectionStateObserver obs,
                              IntersectionState curr, IntersectionState prev, QLearningAgent agent)
        {
            int prevPhase = _prevPhaseIndices[id];
            bool switched = prevPhase != curr.CurrentPhaseIndex;

            if (prev.IncomingLaneStates.Count > 0 && curr.IncomingLaneStates.Count > 0)
            {
                RLAction act = switched ? RLAction.Switch : RLAction.Stay;
                float reward = agent.CalculateReward(prev, curr, act);

                int psid = agent.GetOrCreateStateId(prev);
                int csid = agent.GetOrCreateStateId(curr);
                agent.UpdateQValue(psid, act, reward, csid);

                if (_training && agent.StateCount > 10)
                {
                    agent.ExperienceReplay(3);
                }

                _rewardAcc[id] = reward;
                light.RLStats?.RecordReward(reward);
                OnStep?.Invoke(id, act, reward);
            }

            if (light.CanSwitchPhase())
            {
                int csid = agent.GetOrCreateStateId(curr);
                var action = agent.SelectAction(csid, _training);

                if (action == RLAction.Switch)
                {
                    int next = PickNextPhase(light, obs, curr);
                    light.RequestPhaseSwitch(next);
                    OnSwitch?.Invoke(id, next);
                }
            }
        }

        private int PickNextPhase(TrafficLight light, IntersectionStateObserver obs, IntersectionState state)
        {
            var groups = obs.GetPhaseLaneGroups();
            if (groups.Count <= 1)
                return (light.CurrentPhaseIndex + 1) % light.Phases.Count;

            int best = -1;
            float bestP = float.MinValue;
            int lc = 0;

            for (int p = 0; p < groups.Count; p++)
            {
                if (p == light.CurrentPhaseIndex) continue;

                float pressure = 0f;
                var g = groups[p];

                for (int l = 0; l < g.Count && lc < state.IncomingLaneStates.Count; l++)
                {
                    var ls = state.IncomingLaneStates[lc];
                    pressure += ls.QueueLength * 2f + ls.AverageWaitTime * 0.8f + ls.MaxWaitTime * 0.3f;
                    lc++;
                }

                if (pressure > bestP) { bestP = pressure; best = p; }
            }

            return best < 0 ? (light.CurrentPhaseIndex + 1) % light.Phases.Count : best;
        }

        private void ProcessMaxPressure(int id, TrafficLight light, IntersectionState state)
        {
            if (!light.CanSwitchPhase()) return;

            float currP = 0f, otherMaxP = 0f;
            int lanesPerPhase = Mathf.Max(1, state.IncomingLaneStates.Count / light.Phases.Count);

            for (int i = 0; i < state.IncomingLaneStates.Count; i++)
            {
                var ls = state.IncomingLaneStates[i];
                float p = ls.QueueLength * 2f + ls.AverageWaitTime * 0.5f + ls.MaxWaitTime * 0.2f;
                int phase = i / lanesPerPhase;
                if (phase >= light.Phases.Count) phase = light.Phases.Count - 1;

                if (phase == light.CurrentPhaseIndex) currP += p;
                else otherMaxP = Mathf.Max(otherMaxP, p);
            }

            float threshold = 8f;
            if (currP < 5f || otherMaxP - currP > threshold)
            {
                int next = PickNextPhase(light, _observers[id], state);
                light.RequestPhaseSwitch(next);
                OnSwitch?.Invoke(id, next);
            }
        }

        private void UpdateGlobalMetrics()
        {
            float waitSum = 0f;
            int queueSum = 0;
            int count = 0;
            float rewSum = 0f;

            foreach (var kvp in _observers)
            {
                var light = FindLight(kvp.Key);
                if (light == null) continue;

                var s = kvp.Value.ObserveState(light.CurrentPhaseIndex, light.PhaseTimer);
                waitSum += s.AverageWaitAllLanes;
                queueSum += s.TotalVehiclesWaiting;
                count++;

                if (_rewardAcc.TryGetValue(kvp.Key, out float r)) rewSum += r;
            }

            if (count > 0)
            {
                GlobalAvgWait = waitSum / count;
                GlobalAvgReward = rewSum / count;
            }
            GlobalQueue = queueSum;
        }

        public VehicleWaitTracker WaitTracker { get { return _waitTracker; } }
        public QLearningAgent GetAgent(int id) { return _agents.TryGetValue(id, out var a) ? a : null; }
        public IntersectionStateObserver GetObserver(int id) { return _observers.TryGetValue(id, out var o) ? o : null; }
        public void SetInterval(float sec) { _decisionInterval = Mathf.Max(0.5f, sec); }
        public void SetTraining(bool t) { _training = t; }
        public bool IsTraining() { return _training; }

        public string MetricsString()
        {
            return $"AvgWait={GlobalAvgWait:F1}s | Queue={GlobalQueue} | " +
                   $"AvgReward={GlobalAvgReward:F2} | Updates={TotalUpdates}";
        }

        public List<int> GetLightIds() { return new List<int>(_observers.Keys); }

        public void Reset()
        {
            _waitTracker.Clear();
            _vehicleCache.Clear();
            foreach (var a in _agents.Values) a.Reset();
            foreach (var o in _observers.Values) o.Reset();
            _prevStates.Clear();
            _prevPhaseIndices.Clear();
            _rewardAcc.Clear();
            _decisionTimer = 0f;
            TotalDecisions = 0;
            TotalUpdates = 0;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.Core;
using TrafficSimulator.VehicleLogic;

namespace TrafficSimulator.RL
{
    public class TrafficEvaluation
    {
        private RoadNetwork _network;
        private SpatialGridV2 _spatialGrid;
        private VehicleWaitTracker _waitTracker;

        private float _evalInterval = 10f;
        private float _evalTimer = 0f;
        private int _evalCount = 0;

        private Queue<float> _avgWaitHistory = new Queue<float>();
        private Queue<float> _throughputHistory = new Queue<float>();
        private Queue<int> _totalStopsHistory = new Queue<int>();
        private Queue<float> _avgSpeedHistory = new Queue<float>();
        private int _historySize = 60;

        private int _totalStops;
        private float _totalTravelTime;
        private int _totalVehiclesCompleted;
        private float _totalDistanceTraveled;
        private int _peakQueue;
        private float _peakWaitTime;

        private Dictionary<int, float> _prevSpeeds = new Dictionary<int, float>();
        private Dictionary<int, float> _vehicleStartTimes = new Dictionary<int, float>();
        private Dictionary<int, float> _vehicleStartDist = new Dictionary<int, float>();

        public float AverageWaitTime { get; private set; }
        public float AverageSpeed { get; private set; }
        public float AverageThroughput { get; private set; }
        public int TotalStops { get { return _totalStops; } }
        public int PeakQueue { get { return _peakQueue; } }
        public float PeakWaitTime { get { return _peakWaitTime; } }
        public float LevelOfService { get; private set; }

        public TrafficEvaluation(RoadNetwork network, SpatialGridV2 grid, VehicleWaitTracker waitTracker)
        {
            _network = network;
            _spatialGrid = grid;
            _waitTracker = waitTracker;
        }

        public void Update(float dt)
        {
            _evalTimer += dt;

            UpdateVehicleTracking(dt);

            if (_evalTimer >= _evalInterval)
            {
                _evalTimer = 0f;
                _evalCount++;
                RunEvaluation();
            }
        }

        private void UpdateVehicleTracking(float dt)
        {
            var allVehicles = _spatialGrid.QueryAABB(
                Vector3.zero, new Vector3(99999f, 100f, 99999f));

            foreach (var v in allVehicles)
            {
                if (!_vehicleStartTimes.ContainsKey(v.Id))
                {
                    _vehicleStartTimes[v.Id] = Time.time;
                    _vehicleStartDist[v.Id] = v.DistanceAlongLane;
                }

                if (_prevSpeeds.TryGetValue(v.Id, out float prevSpeed))
                {
                    if (prevSpeed > 1f && v.Speed < 0.5f)
                    {
                        _totalStops++;
                    }
                }
                _prevSpeeds[v.Id] = v.Speed;
            }
        }

        private void RunEvaluation()
        {
            var allVehicles = _spatialGrid.QueryAABB(
                Vector3.zero, new Vector3(99999f, 100f, 99999f));

            float totalWait = 0f;
            int waitingCount = 0;
            float totalSpeed = 0f;
            int totalQueue = 0;
            float maxWait = 0f;

            foreach (var v in allVehicles)
            {
                float wait = _waitTracker.GetWaitTime(v.Id);
                if (wait > 0f)
                {
                    totalWait += wait;
                    waitingCount++;
                    maxWait = Mathf.Max(maxWait, wait);
                }
                totalSpeed += v.Speed;

                if (v.Speed < 0.5f && wait > 1f)
                    totalQueue++;
            }

            int vehicleCount = allVehicles.Count;
            AverageWaitTime = waitingCount > 0 ? totalWait / waitingCount : 0f;
            AverageSpeed = vehicleCount > 0 ? totalSpeed / vehicleCount : 0f;

            _peakQueue = Mathf.Max(_peakQueue, totalQueue);
            _peakWaitTime = Mathf.Max(_peakWaitTime, maxWait);

            int throughputEstimate = Mathf.RoundToInt(vehicleCount * 0.15f);
            AverageThroughput = throughputEstimate;

            CalculateLevelOfService(totalQueue, AverageWaitTime);

            _avgWaitHistory.Enqueue(AverageWaitTime);
            _avgSpeedHistory.Enqueue(AverageSpeed);
            _throughputHistory.Enqueue(AverageThroughput);
            _totalStopsHistory.Enqueue(_totalStops);

            if (_avgWaitHistory.Count > _historySize)
            {
                _avgWaitHistory.Dequeue();
                _avgSpeedHistory.Dequeue();
                _throughputHistory.Dequeue();
                _totalStopsHistory.Dequeue();
            }
        }

        private void CalculateLevelOfService(int queue, float avgWait)
        {
            float score = 100f;

            score -= Mathf.Min(avgWait * 1.2f, 60f);
            score -= Mathf.Min(queue * 0.8f, 30f);
            score -= Mathf.Min(_totalStops * 0.01f, 10f);

            if (AverageSpeed < 5f) score -= 10f;
            else if (AverageSpeed < 15f) score -= 5f;
            else if (AverageSpeed > 40f) score += 5f;

            LevelOfService = Mathf.Clamp(score, 0f, 100f);
        }

        public string GetLOSGrade()
        {
            if (LevelOfService >= 85f) return "A (Excellent)";
            if (LevelOfService >= 70f) return "B (Good)";
            if (LevelOfService >= 55f) return "C (Fair)";
            if (LevelOfService >= 40f) return "D (Poor)";
            if (LevelOfService >= 20f) return "E (Very Poor)";
            return "F (Failing)";
        }

        public Color GetLOSColor()
        {
            if (LevelOfService >= 85f) return Color.green;
            if (LevelOfService >= 70f) return new Color(0.5f, 1f, 0.3f);
            if (LevelOfService >= 55f) return Color.yellow;
            if (LevelOfService >= 40f) return new Color(1f, 0.5f, 0f);
            if (LevelOfService >= 20f) return new Color(1f, 0.2f, 0.2f);
            return Color.red;
        }

        public string GetSummary()
        {
            return $"LOS: {GetLOSGrade()} | Score: {LevelOfService:F0}/100\n" +
                   $"Avg Wait: {AverageWaitTime:F1}s | Peak: {PeakWaitTime:F1}s\n" +
                   $"Avg Speed: {AverageSpeed:F1} m/s\n" +
                   $"Peak Queue: {PeakQueue} vehicles\n" +
                   $"Total Stops: {_totalStops}";
        }

        public List<float> GetWaitHistory() { return new List<float>(_avgWaitHistory); }
        public List<float> GetSpeedHistory() { return new List<float>(_avgSpeedHistory); }
        public List<float> GetThroughputHistory() { return new List<float>(_throughputHistory); }

        public void SetEvalInterval(float sec) { _evalInterval = Mathf.Max(1f, sec); }

        public void Reset()
        {
            _avgWaitHistory.Clear();
            _throughputHistory.Clear();
            _totalStopsHistory.Clear();
            _avgSpeedHistory.Clear();
            _prevSpeeds.Clear();
            _vehicleStartTimes.Clear();
            _vehicleStartDist.Clear();
            _totalStops = 0;
            _peakQueue = 0;
            _peakWaitTime = 0f;
            _evalTimer = 0f;
            _evalCount = 0;
            AverageWaitTime = 0f;
            AverageSpeed = 0f;
            LevelOfService = 100f;
        }
    }
}

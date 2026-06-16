using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.Core;

namespace TrafficSimulator.RL
{
    public struct LaneState
    {
        public int QueueLength;
        public float AverageWaitTime;
        public float MaxWaitTime;
        public int ArrivingVehicles;
        public int DepartedVehicles;

        public override string ToString()
        {
            return $"Q={QueueLength}, AvgWait={AverageWaitTime:F1}s, MaxWait={MaxWaitTime:F1}s";
        }
    }

    public struct IntersectionState
    {
        public int IntersectionId;
        public List<LaneState> IncomingLaneStates;
        public int CurrentPhaseIndex;
        public float CurrentPhaseDuration;
        public float TimeSinceLastSwitch;
        public int TotalVehiclesWaiting;
        public float AverageWaitAllLanes;

        public override string ToString()
        {
            return $"Intersection {IntersectionId}: Phase={CurrentPhaseIndex}, " +
                   $"TotalQueue={TotalVehiclesWaiting}, AvgWait={AverageWaitAllLanes:F1}s";
        }
    }

    public enum RLAction
    {
        Stay = 0,
        Switch = 1
    }

    public class RLSignalPhase
    {
        public int Index;
        public string Name;
        public List<Lane> ActiveLanes = new List<Lane>();
        public float MinDuration = 5f;
        public float MaxDuration = 60f;
        public float YellowDuration = 3f;
        public float AllRedDuration = 1f;

        public bool IsValid;
    }

    public struct Transition
    {
        public int StateId;
        public RLAction Action;
        public float Reward;
        public int NextStateId;
        public bool Done;

        public override string ToString()
        {
            return $"s{StateId} → a{Action} → r{Reward:F2} → s{NextStateId}";
        }
    }

    public class IntersectionStats
    {
        public int IntersectionId;
        public float TotalWaitTime;
        public int TotalVehiclesProcessed;
        public int TotalPhaseSwitches;
        public float AverageThroughput;
        public float AverageWaitTime;
        public int TotalStops;

        public Queue<float> RewardHistory = new Queue<float>();
        public Queue<float> WaitTimeHistory = new Queue<float>();
        public Queue<int> ThroughputHistory = new Queue<int>();

        public int HistorySize = 300;

        public void RecordReward(float reward)
        {
            RewardHistory.Enqueue(reward);
            if (RewardHistory.Count > HistorySize)
                RewardHistory.Dequeue();
        }

        public void RecordWaitTime(float waitTime)
        {
            WaitTimeHistory.Enqueue(waitTime);
            if (WaitTimeHistory.Count > HistorySize)
                WaitTimeHistory.Dequeue();
        }

        public void RecordThroughput(int throughput)
        {
            ThroughputHistory.Enqueue(throughput);
            if (ThroughputHistory.Count > HistorySize)
                ThroughputHistory.Dequeue();
        }

        public float GetAverageReward()
        {
            if (RewardHistory.Count == 0) return 0f;
            float sum = 0f;
            foreach (var r in RewardHistory) sum += r;
            return sum / RewardHistory.Count;
        }

        public float GetAverageThroughput()
        {
            if (ThroughputHistory.Count == 0) return 0f;
            float sum = 0f;
            foreach (var t in ThroughputHistory) sum += t;
            return sum / ThroughputHistory.Count;
        }
    }

    public class VehicleWaitTracker
    {
        private Dictionary<int, float> _waitStartTimes = new Dictionary<int, float>();
        private Dictionary<int, Vector3> _lastPositions = new Dictionary<int, Vector3>();

        public float GetWaitTime(int vehicleId)
        {
            if (_waitStartTimes.TryGetValue(vehicleId, out float startTime))
            {
                return Time.time - startTime;
            }
            return 0f;
        }

        public bool IsWaiting(int vehicleId, Vehicle vehicle)
        {
            if (!_lastPositions.ContainsKey(vehicleId))
            {
                _lastPositions[vehicleId] = vehicle.Position;
                return false;
            }

            float moved = Vector3.Distance(_lastPositions[vehicleId], vehicle.Position);
            _lastPositions[vehicleId] = vehicle.Position;

            if (vehicle.Speed < 0.5f && moved < 0.1f)
            {
                if (!_waitStartTimes.ContainsKey(vehicleId))
                {
                    _waitStartTimes[vehicleId] = Time.time;
                }
                return true;
            }
            else
            {
                _waitStartTimes.Remove(vehicleId);
                return false;
            }
        }

        public void RemoveVehicle(int vehicleId)
        {
            _waitStartTimes.Remove(vehicleId);
            _lastPositions.Remove(vehicleId);
        }

        public void Clear()
        {
            _waitStartTimes.Clear();
            _lastPositions.Clear();
        }
    }
}

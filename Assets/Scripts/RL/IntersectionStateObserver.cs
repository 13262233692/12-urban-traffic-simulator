using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.Core;
using TrafficSimulator.VehicleLogic;

namespace TrafficSimulator.RL
{
    public class IntersectionStateObserver
    {
        private Core.Intersection _intersection;
        private RoadNetwork _network;
        private SpatialGridV2 _spatialGrid;
        private VehicleWaitTracker _waitTracker;

        private Dictionary<int, float> _laneArrivalCount = new Dictionary<int, float>();
        private Dictionary<int, float> _laneDepartureCount = new Dictionary<int, float>();
        private Dictionary<int, float> _lastObservedPositions = new Dictionary<int, float>();

        private float _observationInterval = 1.0f;
        private float _observationTimer = 0f;
        private int _observationCount = 0;

        public int IntersectionId { get { return _intersection.CenterNode.Id.GetHashCode(); } }

        public IntersectionStateObserver(Core.Intersection intersection,
                                        RoadNetwork network,
                                        SpatialGridV2 spatialGrid,
                                        VehicleWaitTracker waitTracker)
        {
            _intersection = intersection;
            _network = network;
            _spatialGrid = spatialGrid;
            _waitTracker = waitTracker;

            foreach (var segment in intersection.IncomingSegments)
            {
                var lanes = GetIncomingLanes(segment, intersection.CenterNode);
                foreach (var lane in lanes)
                {
                    _laneArrivalCount[lane.GetHashCode()] = 0;
                    _laneDepartureCount[lane.GetHashCode()] = 0;
                }
            }
        }

        private List<Lane> GetIncomingLanes(RoadSegment segment, RoadNode node)
        {
            List<Lane> lanes = new List<Lane>();
            if (segment.EndNode == node)
            {
                lanes.AddRange(segment.ForwardLanes);
            }
            if (segment.StartNode == node && !segment.OneWay)
            {
                lanes.AddRange(segment.BackwardLanes);
            }
            return lanes;
        }

        public void UpdateObserver(float deltaTime, List<Vehicle> allVehicles)
        {
            _observationTimer += deltaTime;
            if (_observationTimer >= _observationInterval)
            {
                _observationTimer = 0f;
                _observationCount++;
                UpdateFlowCounters(allVehicles);
            }
        }

        private void UpdateFlowCounters(List<Vehicle> allVehicles)
        {
            foreach (var segment in _intersection.IncomingSegments)
            {
                var lanes = GetIncomingLanes(segment, _intersection.CenterNode);
                foreach (var lane in lanes)
                {
                    int laneKey = lane.GetHashCode();
                    _laneArrivalCount[laneKey] = 0;
                    _laneDepartureCount[laneKey] = 0;
                }
            }

            float detectionRange = 150f;
            Vector3 center = _intersection.CenterNode.Position;
            Vector3 halfExtents = new Vector3(detectionRange, 5f, detectionRange);
            var nearbyVehicles = _spatialGrid.QueryAABB(center, halfExtents);

            foreach (var vehicle in nearbyVehicles)
            {
                if (vehicle.CurrentLane == null) continue;
                if (_lastObservedPositions.TryGetValue(vehicle.Id, out float lastPos))
                {
                    float laneKey = vehicle.CurrentLane.GetHashCode();
                    if (lastPos < laneKey && vehicle.DistanceAlongLane > lastPos)
                    {
                        _laneDepartureCount[laneKey]++;
                    }
                }

                _lastObservedPositions[vehicle.Id] = vehicle.DistanceAlongLane;
            }
        }

        public IntersectionState ObserveState(int currentPhaseIndex, float currentPhaseDuration)
        {
            IntersectionState state = new IntersectionState();
            state.IntersectionId = IntersectionId;
            state.CurrentPhaseIndex = currentPhaseIndex;
            state.CurrentPhaseDuration = currentPhaseDuration;

            float detectionRange = 150f;
            Vector3 center = _intersection.CenterNode.Position;
            Vector3 halfExtents = new Vector3(detectionRange, 5f, detectionRange);
            var nearbyVehicles = _spatialGrid.QueryAABB(center, halfExtents);

            state.IncomingLaneStates = new List<LaneState>();
            state.TotalVehiclesWaiting = 0;
            state.AverageWaitAllLanes = 0f;
            int laneWithVehicles = 0;
            float maxWaitTime = 0f;

            foreach (var segment in _intersection.IncomingSegments)
            {
                var lanes = GetIncomingLanes(segment, _intersection.CenterNode);
                foreach (var lane in lanes)
                {
                    LaneState laneState = new LaneState();
                    int laneKey = lane.GetHashCode();
                    int waitingInLane = 0;
                    float totalWaitInLane = 0f;
                    float laneMaxWait = 0f;

                    foreach (var vehicle in nearbyVehicles)
                    {
                        if (vehicle.CurrentLane != lane) continue;

                        float distToIntersection = lane.Length - vehicle.DistanceAlongLane;
                        if (distToIntersection < 0 || distToIntersection > detectionRange) continue;

                        bool isWaiting = _waitTracker.IsWaiting(vehicle.Id, vehicle);
                        if (isWaiting)
                        {
                            waitingInLane++;
                            float waitTime = _waitTracker.GetWaitTime(vehicle.Id);
                            totalWaitInLane += waitTime;
                            laneMaxWait = Mathf.Max(laneMaxWait, waitTime);
                            state.TotalVehiclesWaiting++;
                        }
                    }

                    laneState.QueueLength = waitingInLane;
                    laneState.AverageWaitTime = waitingInLane > 0 ? totalWaitInLane / waitingInLane : 0f;
                    laneState.MaxWaitTime = laneMaxWait;

                    if (_laneArrivalCount.TryGetValue(laneKey, out float arrivals))
                        laneState.ArrivingVehicles = (int)arrivals;
                    if (_laneDepartureCount.TryGetValue(laneKey, out float departures))
                        laneState.DepartedVehicles = (int)departures;

                    state.IncomingLaneStates.Add(laneState);

                    if (waitingInLane > 0)
                    {
                        state.AverageWaitAllLanes += laneState.AverageWaitTime;
                        laneWithVehicles++;
                        maxWaitTime = Mathf.Max(maxWaitTime, laneState.MaxWaitTime);
                    }
                }
            }

            if (laneWithVehicles > 0)
            {
                state.AverageWaitAllLanes /= laneWithVehicles;
            }

            return state;
        }

        public List<Lane> GetAllIncomingLanes()
        {
            List<Lane> allLanes = new List<Lane>();
            foreach (var segment in _intersection.IncomingSegments)
            {
                allLanes.AddRange(GetIncomingLanes(segment, _intersection.CenterNode));
            }
            return allLanes;
        }

        public List<List<Lane>> GetPhaseLaneGroups()
        {
            List<List<Lane>> phaseGroups = new List<List<Lane>>();
            var allLanes = GetAllIncomingLanes();

            if (allLanes.Count <= 2)
            {
                phaseGroups.Add(allLanes);
                return phaseGroups;
            }

            int lanesPerPhase = Mathf.Max(1, allLanes.Count / 2);
            for (int i = 0; i < allLanes.Count; i += lanesPerPhase)
            {
                int take = Mathf.Min(lanesPerPhase, allLanes.Count - i);
                phaseGroups.Add(allLanes.GetRange(i, take));
            }

            if (phaseGroups.Count == 1)
            {
                phaseGroups.Add(new List<Lane>());
            }

            return phaseGroups;
        }

        public float GetObservationInterval()
        {
            return _observationInterval;
        }

        public void Reset()
        {
            _observationTimer = 0f;
            _observationCount = 0;
            foreach (var key in _laneArrivalCount.Keys)
            {
                _laneArrivalCount[key] = 0;
                _laneDepartureCount[key] = 0;
            }
            _lastObservedPositions.Clear();
        }
    }
}

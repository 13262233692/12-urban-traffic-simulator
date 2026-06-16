using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.Core;

namespace TrafficSimulator.VehicleLogic
{
    public class IDMController
    {
        private RoadNetwork _network;
        private SpatialGrid _spatialGrid;

        public IDMController(RoadNetwork network, SpatialGrid spatialGrid)
        {
            _network = network;
            _spatialGrid = spatialGrid;
        }

        public void UpdateVehicle(Vehicle vehicle, float deltaTime)
        {
            if (vehicle.CurrentTurn != null)
            {
                UpdateOnTurn(vehicle, deltaTime);
            }
            else if (vehicle.CurrentLane != null)
            {
                UpdateOnLane(vehicle, deltaTime);
            }
        }

        private void UpdateOnLane(Vehicle vehicle, float deltaTime)
        {
            Lane lane = vehicle.CurrentLane;

            FindLeaderVehicle(vehicle);

            float desiredAcceleration = CalculateIDMAcceleration(vehicle);

            float trafficLightDeceleration = CalculateTrafficLightDeceleration(vehicle);
            if (trafficLightDeceleration < desiredAcceleration)
            {
                desiredAcceleration = trafficLightDeceleration;
            }

            vehicle.Speed += desiredAcceleration * deltaTime;
            vehicle.Speed = Mathf.Clamp(vehicle.Speed, 0f, vehicle.MaxSpeed);
            vehicle.IsBraking = desiredAcceleration < -0.5f;
            vehicle.BrakeIntensity = Mathf.Clamp01(-desiredAcceleration / vehicle.Deceleration);

            vehicle.DistanceAlongLane += vehicle.Speed * deltaTime;

            if (vehicle.DistanceAlongLane >= lane.Length)
            {
                HandleLaneEnd(vehicle);
            }
            else
            {
                Vector3 newPosition = Vector3.Lerp(lane.StartPosition, lane.EndPosition, vehicle.DistanceAlongLane / lane.Length);
                vehicle.Position = newPosition;
                vehicle.Velocity = lane.Direction * vehicle.Speed;
            }
        }

        private void UpdateOnTurn(Vehicle vehicle, float deltaTime)
        {
            TurnConnection turn = vehicle.CurrentTurn;

            vehicle.Speed = Mathf.Min(vehicle.Speed, 8f);
            vehicle.DistanceAlongTurn += vehicle.Speed * deltaTime;

            if (vehicle.DistanceAlongTurn >= turn.Length)
            {
                vehicle.CurrentLane = turn.ToLane;
                vehicle.DistanceAlongLane = 0f;
                vehicle.CurrentTurn = null;
                vehicle.DistanceAlongTurn = 0f;
                vehicle.HasReachedEnd = false;
            }
            else
            {
                float t = vehicle.DistanceAlongTurn / turn.Length;
                int segmentCount = turn.CurvePoints.Count - 1;
                float segmentFloat = t * segmentCount;
                int segmentIndex = Mathf.FloorToInt(segmentFloat);
                float segmentT = segmentFloat - segmentIndex;

                if (segmentIndex >= segmentCount)
                {
                    segmentIndex = segmentCount - 1;
                    segmentT = 1f;
                }

                Vector3 p0 = turn.CurvePoints[segmentIndex];
                Vector3 p1 = turn.CurvePoints[segmentIndex + 1];

                vehicle.Position = Vector3.Lerp(p0, p1, segmentT);
                vehicle.Velocity = (p1 - p0).normalized * vehicle.Speed;
            }
        }

        private void FindLeaderVehicle(Vehicle vehicle)
        {
            vehicle.LeaderVehicle = null;
            vehicle.DistanceToLeader = float.MaxValue;

            Lane lane = vehicle.CurrentLane;
            if (lane == null) return;

            List<Vehicle> nearbyVehicles = _spatialGrid.GetNearbyVehicles(vehicle);

            foreach (var other in nearbyVehicles)
            {
                if (other == vehicle) continue;
                if (other.CurrentLane != lane) continue;

                if (other.DistanceAlongLane > vehicle.DistanceAlongLane)
                {
                    float distance = other.DistanceAlongLane - vehicle.DistanceAlongLane - vehicle.Length;
                    if (distance < vehicle.DistanceToLeader && distance >= -1f)
                    {
                        vehicle.DistanceToLeader = distance;
                        vehicle.LeaderVehicle = other;
                    }
                }
            }

            if (vehicle.LeaderVehicle == null)
            {
                vehicle.DistanceToLeader = float.MaxValue;
            }
        }

        private float CalculateIDMAcceleration(Vehicle vehicle)
        {
            float v = vehicle.Speed;
            float v0 = vehicle.MaxSpeed;
            float s0 = vehicle.MinimumGap;
            float T = vehicle.DesiredTimeHeadway;
            float a = vehicle.Acceleration;
            float b = vehicle.ComfortableDeceleration;

            float freeRoadTerm = 1f - Mathf.Pow(v / v0, 4f);

            if (vehicle.LeaderVehicle == null || vehicle.DistanceToLeader >= 500f)
            {
                return a * freeRoadTerm;
            }

            float s = Mathf.Max(vehicle.DistanceToLeader, 0.1f);
            float deltaV = v - vehicle.LeaderVehicle.Speed;

            float sStar = s0 + Mathf.Max(0, v * T + (v * deltaV) / (2f * Mathf.Sqrt(a * b)));
            float interactionTerm = Mathf.Pow(sStar / s, 2f);

            float acceleration = a * (freeRoadTerm - interactionTerm);

            acceleration = Mathf.Max(acceleration, -vehicle.Deceleration);

            return acceleration;
        }

        private float CalculateTrafficLightDeceleration(Vehicle vehicle)
        {
            Lane lane = vehicle.CurrentLane;
            if (lane == null) return float.MaxValue;

            RoadNode endNode = lane.IsForward ? lane.Segment.EndNode : lane.Segment.StartNode;
            if (!endNode.IsIntersection || !endNode.HasTrafficLight)
                return float.MaxValue;

            if (endNode.TrafficLight == null)
                return float.MaxValue;

            if (endNode.TrafficLight.IsLaneGreen(lane))
                return float.MaxValue;

            float distanceToStop = lane.Length - vehicle.DistanceAlongLane;
            distanceToStop = Mathf.Max(distanceToStop, 0.1f);

            float v = vehicle.Speed;
            float b = vehicle.ComfortableDeceleration;

            float requiredDeceleration = (v * v) / (2f * Mathf.Max(distanceToStop - 2f, 0.5f));

            if (v < 0.5f && distanceToStop < 3f)
            {
                return -b * 0.5f;
            }

            return -Mathf.Min(requiredDeceleration, vehicle.Deceleration);
        }

        private void HandleLaneEnd(Vehicle vehicle)
        {
            Lane lane = vehicle.CurrentLane;
            if (lane == null)
            {
                vehicle.HasReachedEnd = true;
                return;
            }

            RoadNode endNode = lane.IsForward ? lane.Segment.EndNode : lane.Segment.StartNode;

            if (!endNode.IsIntersection)
            {
                vehicle.HasReachedEnd = true;
                return;
            }

            Lane nextLane = FindNextLane(lane, endNode);
            TurnConnection turn = FindTurnConnection(lane, endNode);

            if (turn != null)
            {
                vehicle.CurrentTurn = turn;
                vehicle.DistanceAlongTurn = 0f;
                vehicle.NextLane = turn.ToLane;
                vehicle.Position = turn.CurvePoints[0];
            }
            else if (nextLane != null)
            {
                vehicle.CurrentLane = nextLane;
                vehicle.DistanceAlongLane = 0f;
                vehicle.Position = nextLane.StartPosition;
            }
            else
            {
                vehicle.HasReachedEnd = true;
            }
        }

        private Lane FindNextLane(Lane currentLane, RoadNode node)
        {
            foreach (var segment in node.ConnectedSegments)
            {
                if (segment == currentLane.Segment) continue;

                List<Lane> outgoingLanes = new List<Lane>();

                if (segment.StartNode == node)
                {
                    outgoingLanes.AddRange(segment.ForwardLanes);
                }
                if (segment.EndNode == node && !segment.OneWay)
                {
                    outgoingLanes.AddRange(segment.BackwardLanes);
                }

                if (outgoingLanes.Count > 0)
                {
                    int laneIndex = Mathf.Min(currentLane.Index, outgoingLanes.Count - 1);
                    return outgoingLanes[laneIndex];
                }
            }

            return null;
        }

        private TurnConnection FindTurnConnection(Lane currentLane, RoadNode node)
        {
            Intersection intersection = null;
            foreach (var inter in _network.Intersections)
            {
                if (inter.CenterNode == node)
                {
                    intersection = inter;
                    break;
                }
            }

            if (intersection == null) return null;

            List<TurnConnection> validTurns = new List<TurnConnection>();
            foreach (var turn in intersection.TurnConnections)
            {
                if (turn.FromLane == currentLane)
                {
                    validTurns.Add(turn);
                }
            }

            if (validTurns.Count == 0) return null;

            int randomIndex = Random.Range(0, validTurns.Count);
            return validTurns[randomIndex];
        }
    }
}

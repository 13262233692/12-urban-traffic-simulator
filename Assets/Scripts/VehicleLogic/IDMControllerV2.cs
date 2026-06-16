using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.Core;
using TrafficSimulator.Optimization;

namespace TrafficSimulator.VehicleLogic
{
    public class IDMControllerV2
    {
        private Core.RoadNetwork _network;
        private SpatialGridV2 _spatialGrid;
        private ContinuousCollisionDetector _ccd;

        private List<GridCell> _cellBuffer = new List<GridCell>();
        private HashSet<GridCell> _cellDedupeSet = new HashSet<GridCell>();
        private HashSet<int> _checkedVehicles = new HashSet<int>();

        public float CCDEnabled = true;
        public float EmergencyBrakeMultiplier = 1.5f;
        public int CollisionCooldown = 5;

        public IDMControllerV2(Core.RoadNetwork network, SpatialGridV2 spatialGrid)
        {
            _network = network;
            _spatialGrid = spatialGrid;
            _ccd = new ContinuousCollisionDetector(spatialGrid);
        }

        public void UpdateVehicle(Vehicle vehicle, float deltaTime)
        {
            vehicle.PreviousPosition = vehicle.Position;

            if (vehicle.CollisionCooldownFrames > 0)
            {
                vehicle.CollisionCooldownFrames--;
                vehicle.InCollision = false;
            }

            Vector3 proposedPosition;

            if (vehicle.CurrentTurn != null)
            {
                UpdateOnTurn(vehicle, deltaTime, out proposedPosition);
            }
            else if (vehicle.CurrentLane != null)
            {
                UpdateOnLane(vehicle, deltaTime, out proposedPosition);
            }
            else
            {
                proposedPosition = vehicle.Position;
            }

            vehicle.ProposedPosition = proposedPosition;

            if (CCDEnabled && vehicle.CollisionCooldownFrames == 0)
            {
                CCDResult ccdResult = _ccd.SweepTestVehicle(
                    vehicle, vehicle.PreviousPosition, proposedPosition, deltaTime);

                if (ccdResult.HasCollision && ccdResult.CollisionTime >= 0f)
                {
                    _ccd.ResolveCollision(vehicle, ccdResult, deltaTime);
                    vehicle.InCollision = true;
                    vehicle.CollisionCooldownFrames = CollisionCooldown;

                    if (ccdResult.OtherVehicle != null)
                    {
                        ccdResult.OtherVehicle.InCollision = true;
                        ccdResult.OtherVehicle.CollisionCooldownFrames = CollisionCooldown;
                    }
                }
                else
                {
                    vehicle.Position = proposedPosition;
                }
            }
            else
            {
                vehicle.Position = proposedPosition;
            }
        }

        private void UpdateOnLane(Vehicle vehicle, float deltaTime, out Vector3 proposedPos)
        {
            Core.Lane lane = vehicle.CurrentLane;

            FindLeaderVehicleRobust(vehicle);

            float desiredAcceleration = CalculateIDMAcceleration(vehicle);

            float trafficLightDecel = CalculateTrafficLightDeceleration(vehicle);
            if (trafficLightDecel < desiredAcceleration)
            {
                desiredAcceleration = trafficLightDecel;
            }

            if (vehicle.LeaderVehicle != null && vehicle.DistanceToLeader < vehicle.MinimumGap * 0.8f)
            {
                desiredAcceleration = Mathf.Min(desiredAcceleration,
                    -vehicle.Deceleration * EmergencyBrakeMultiplier);
            }

            float emergencyDecel = CalculateCollisionPreventionDecel(vehicle);
            if (emergencyDecel < desiredAcceleration)
            {
                desiredAcceleration = emergencyDecel;
            }

            vehicle.Speed += desiredAcceleration * deltaTime;
            vehicle.Speed = Mathf.Clamp(vehicle.Speed, 0f, vehicle.MaxSpeed);
            vehicle.IsBraking = desiredAcceleration < -0.5f;
            vehicle.BrakeIntensity = Mathf.Clamp01(-desiredAcceleration / vehicle.Deceleration);

            vehicle.DistanceAlongLane += vehicle.Speed * deltaTime;

            if (vehicle.DistanceAlongLane >= lane.Length)
            {
                HandleLaneEnd(vehicle, out proposedPos);
            }
            else
            {
                proposedPos = Vector3.Lerp(lane.StartPosition, lane.EndPosition,
                    vehicle.DistanceAlongLane / lane.Length);
                vehicle.Velocity = lane.Direction * vehicle.Speed;
            }
        }

        private void UpdateOnTurn(Vehicle vehicle, float deltaTime, out Vector3 proposedPos)
        {
            TurnConnection turn = vehicle.CurrentTurn;

            vehicle.Speed = Mathf.Min(vehicle.Speed, 10f);
            vehicle.DistanceAlongTurn += vehicle.Speed * deltaTime;

            if (vehicle.DistanceAlongTurn >= turn.Length)
            {
                vehicle.CurrentLane = turn.ToLane;
                vehicle.DistanceAlongLane = 0f;
                vehicle.CurrentTurn = null;
                vehicle.DistanceAlongTurn = 0f;
                vehicle.HasReachedEnd = false;
                proposedPos = turn.ToLane.StartPosition;
                vehicle.Velocity = turn.ToLane.Direction * vehicle.Speed;
            }
            else
            {
                float t = vehicle.DistanceAlongTurn / turn.Length;
                int segCount = turn.CurvePoints.Count - 1;
                float segFloat = t * segCount;
                int segIndex = Mathf.FloorToInt(segFloat);
                float segT = segFloat - segIndex;

                if (segIndex >= segCount)
                {
                    segIndex = segCount - 1;
                    segT = 1f;
                }

                Vector3 p0 = turn.CurvePoints[segIndex];
                Vector3 p1 = turn.CurvePoints[segIndex + 1];

                proposedPos = Vector3.Lerp(p0, p1, segT);
                Vector3 tangent = (p1 - p0).normalized;
                vehicle.Velocity = tangent * vehicle.Speed;
            }
        }

        private void FindLeaderVehicleRobust(Vehicle vehicle)
        {
            vehicle.LeaderVehicle = null;
            vehicle.DistanceToLeader = float.MaxValue;

            Core.Lane lane = vehicle.CurrentLane;
            if (lane == null) return;

            List<Vehicle> candidates = _ccd.FindLeaderVehicleWithCCD(vehicle, 250f);

            if (candidates.Count == 0)
            {
                var nearby = _spatialGrid.GetNearbyVehicles(vehicle);
                _checkedVehicles.Clear();

                foreach (var other in nearby)
                {
                    if (other == vehicle) continue;
                    if (!_checkedVehicles.Add(other.Id)) continue;
                    if (other.CurrentLane != lane) continue;

                    float distanceAlongDelta = other.DistanceAlongLane - vehicle.DistanceAlongLane;

                    if (distanceAlongDelta > 0f && distanceAlongDelta < 300f)
                    {
                        float adjustedDist = distanceAlongDelta - vehicle.Length * 0.5f - other.Length * 0.5f;
                        if (adjustedDist < vehicle.DistanceToLeader)
                        {
                            vehicle.DistanceToLeader = adjustedDist;
                            vehicle.LeaderVehicle = other;
                        }
                    }
                }
                return;
            }

            Vehicle closest = candidates[0];
            float dist = Vector3.Distance(closest.Position, vehicle.Position)
                         - vehicle.Length * 0.5f - closest.Length * 0.5f;

            float laneDistance = closest.DistanceAlongLane - vehicle.DistanceAlongLane
                                 - vehicle.Length * 0.5f - closest.Length * 0.5f;

            vehicle.DistanceToLeader = Mathf.Max(0.1f, Mathf.Min(dist, laneDistance + 5f));
            vehicle.LeaderVehicle = closest;
        }

        private float CalculateIDMAcceleration(Vehicle vehicle)
        {
            float v = vehicle.Speed;
            float v0 = vehicle.MaxSpeed;
            float s0 = vehicle.MinimumGap;
            float T = vehicle.DesiredTimeHeadway;
            float a = vehicle.Acceleration;
            float b = vehicle.ComfortableDeceleration;

            float freeTerm = 1f - Mathf.Pow(v / Mathf.Max(v0, 0.1f), 4f);

            if (vehicle.LeaderVehicle == null || vehicle.DistanceToLeader >= 500f)
            {
                return a * freeTerm;
            }

            float s = Mathf.Max(vehicle.DistanceToLeader, 0.5f);
            float deltaV = v - vehicle.LeaderVehicle.Speed;

            float sqrtAB = Mathf.Sqrt(Mathf.Max(a * b, 0.01f));
            float denom = 2f * sqrtAB;
            float dynamicGap = (v * deltaV) / Mathf.Max(denom, 0.01f);

            float sStar = s0 + Mathf.Max(0, v * T + dynamicGap);
            float interaction = Mathf.Pow(sStar / Mathf.Max(s, 0.1f), 2f);

            float accel = a * (freeTerm - interaction);
            accel = Mathf.Max(accel, -vehicle.Deceleration);

            return accel;
        }

        private float CalculateTrafficLightDeceleration(Vehicle vehicle)
        {
            Core.Lane lane = vehicle.CurrentLane;
            if (lane == null) return float.MaxValue;

            RoadNode endNode = lane.IsForward ? lane.Segment.EndNode : lane.Segment.StartNode;
            if (!endNode.IsIntersection || !endNode.HasTrafficLight || endNode.TrafficLight == null)
                return float.MaxValue;

            if (endNode.TrafficLight.IsLaneGreen(lane))
                return float.MaxValue;

            float distToStop = lane.Length - vehicle.DistanceAlongLane;
            distToStop = Mathf.Max(distToStop - vehicle.Length * 0.5f, 0.2f);

            float v = vehicle.Speed;
            float b = vehicle.ComfortableDeceleration;

            if (v < 0.5f && distToStop < 4f)
            {
                return -b * 0.7f;
            }

            float required = (v * v) / (2f * Mathf.Max(distToStop - 1f, 0.5f));
            return -Mathf.Min(required, vehicle.Deceleration * 0.9f);
        }

        private float CalculateCollisionPreventionDecel(Vehicle vehicle)
        {
            Core.Lane lane = vehicle.CurrentLane;
            if (lane == null) return float.MaxValue;
            if (vehicle.LeaderVehicle == null) return float.MaxValue;

            float s = Mathf.Max(vehicle.DistanceToLeader, 0.1f);
            float v = vehicle.Speed;
            float vLead = vehicle.LeaderVehicle.Speed;

            float brakeDistanceLead = (vLead * vLead) / (2f * vehicle.LeaderVehicle.Deceleration);
            float brakeDistanceSelf = (v * v) / (2f * vehicle.Deceleration);

            if (brakeDistanceSelf > s + brakeDistanceLead - 1f)
            {
                float margin = s + brakeDistanceLead - brakeDistanceSelf;
                if (margin < 0f)
                {
                    float requiredDecel = (v * v) / (2f * Mathf.Max(s + brakeDistanceLead - 0.5f, 0.5f));
                    return -Mathf.Min(requiredDecel * 1.2f, vehicle.Deceleration * EmergencyBrakeMultiplier);
                }
            }

            float ttc = float.MaxValue;
            if (v > vLead + 0.1f)
            {
                ttc = s / Mathf.Max(v - vLead, 0.01f);
            }

            if (ttc < 1.0f && ttc > 0f)
            {
                return -vehicle.Deceleration * 0.8f;
            }
            if (ttc < 0.5f && ttc > 0f)
            {
                return -vehicle.Deceleration * EmergencyBrakeMultiplier;
            }

            return float.MaxValue;
        }

        private void HandleLaneEnd(Vehicle vehicle, out Vector3 proposedPos)
        {
            Core.Lane lane = vehicle.CurrentLane;

            if (lane == null)
            {
                vehicle.HasReachedEnd = true;
                proposedPos = vehicle.Position;
                return;
            }

            RoadNode endNode = lane.IsForward ? lane.Segment.EndNode : lane.Segment.StartNode;

            if (!endNode.IsIntersection)
            {
                vehicle.HasReachedEnd = true;
                proposedPos = lane.EndPosition;
                return;
            }

            Core.Lane nextLane = FindNextLane(lane, endNode);
            TurnConnection turn = FindTurnConnection(lane, endNode);

            if (turn != null && turn.CurvePoints.Count >= 2)
            {
                vehicle.CurrentTurn = turn;
                vehicle.DistanceAlongTurn = 0f;
                vehicle.NextLane = turn.ToLane;
                proposedPos = turn.CurvePoints[0];
            }
            else if (nextLane != null)
            {
                vehicle.CurrentLane = nextLane;
                vehicle.DistanceAlongLane = 0f;
                proposedPos = nextLane.StartPosition;
            }
            else
            {
                vehicle.HasReachedEnd = true;
                proposedPos = lane.EndPosition;
            }
        }

        private Core.Lane FindNextLane(Core.Lane currentLane, RoadNode node)
        {
            foreach (var segment in node.ConnectedSegments)
            {
                if (segment == currentLane.Segment) continue;

                List<Core.Lane> outgoing = new List<Core.Lane>();
                if (segment.StartNode == node)
                {
                    outgoing.AddRange(segment.ForwardLanes);
                }
                if (segment.EndNode == node && !segment.OneWay)
                {
                    outgoing.AddRange(segment.BackwardLanes);
                }

                if (outgoing.Count > 0)
                {
                    int idx = Mathf.Min(currentLane.Index, outgoing.Count - 1);
                    return outgoing[idx];
                }
            }
            return null;
        }

        private TurnConnection FindTurnConnection(Core.Lane currentLane, RoadNode node)
        {
            Intersection inter = null;
            foreach (var candidate in _network.Intersections)
            {
                if (candidate.CenterNode == node)
                {
                    inter = candidate;
                    break;
                }
            }

            if (inter == null) return null;

            List<TurnConnection> validTurns = new List<TurnConnection>();
            foreach (var turn in inter.TurnConnections)
            {
                if (turn.FromLane == currentLane && turn.CurvePoints.Count >= 2)
                {
                    validTurns.Add(turn);
                }
            }

            if (validTurns.Count == 0) return null;

            int idx = Random.Range(0, validTurns.Count);
            return validTurns[idx];
        }
    }
}

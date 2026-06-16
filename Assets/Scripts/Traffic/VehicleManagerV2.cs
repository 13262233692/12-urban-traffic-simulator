using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.Core;
using TrafficSimulator.VehicleLogic;

namespace TrafficSimulator.Traffic
{
    public class VehicleManagerV2
    {
        private Core.RoadNetwork _network;
        private SpatialGridV2 _spatialGrid;
        private IDMControllerV2 _idmController;

        private List<Vehicle> _vehicles = new List<Vehicle>();
        private Queue<Vehicle> _vehiclePool = new Queue<Vehicle>();

        private GameObject _vehicleParent;
        private Material[] _vehicleMaterials;
        private int _nextVehicleId = 0;

        private List<Core.Lane> _spawnLanes = new List<Core.Lane>();
        private float _spawnTimer = 0f;
        private float _spawnInterval = 2f;
        private int _maxVehicles = 5000;

        private int _collisionCountLastFrame = 0;
        public int TotalCollisionResolutions { get; private set; }

        public int VehicleCount { get { return _vehicles.Count; } }
        public int MaxVehicles { get { return _maxVehicles; } set { _maxVehicles = value; } }
        public int CollisionCountLastFrame { get { return _collisionCountLastFrame; } }

        public VehicleManagerV2(Core.RoadNetwork network, SpatialGridV2 spatialGrid,
                               GameObject vehicleParent, Material[] vehicleMaterials)
        {
            _network = network;
            _spatialGrid = spatialGrid;
            _vehicleParent = vehicleParent;
            _vehicleMaterials = vehicleMaterials;

            _idmController = new IDMControllerV2(_network, _spatialGrid);

            InitializeSpawnLanes();
        }

        private void InitializeSpawnLanes()
        {
            int boundaryThreshold = 2;

            foreach (var lane in _network.AllLanes)
            {
                bool hasValidExit = false;

                RoadNode endNode = lane.IsForward ? lane.Segment.EndNode : lane.Segment.StartNode;
                if (!endNode.IsIntersection) continue;

                foreach (var inter in _network.Intersections)
                {
                    if (inter.CenterNode == endNode)
                    {
                        foreach (var turn in inter.TurnConnections)
                        {
                            if (turn.FromLane == lane)
                            {
                                hasValidExit = true;
                                break;
                            }
                        }
                        break;
                    }
                }

                if (hasValidExit)
                {
                    _spawnLanes.Add(lane);
                }
            }

            if (_spawnLanes.Count == 0)
            {
                _spawnLanes.AddRange(_network.AllLanes);
            }
        }

        public void SpawnVehicles(int count)
        {
            int safetyLimit = Mathf.Min(count, _maxVehicles - _vehicles.Count);
            for (int i = 0; i < safetyLimit; i++)
            {
                SpawnSingleVehicle();
            }
        }

        private Vehicle SpawnSingleVehicle()
        {
            if (_spawnLanes.Count == 0) return null;

            Core.Lane spawnLane = _spawnLanes[Random.Range(0, _spawnLanes.Count)];
            float minDistance = 15f;
            float maxDistance = Mathf.Max(spawnLane.Length * 0.6f, 30f);
            float spawnDistance = Random.Range(minDistance, maxDistance);

            bool positionSafe = false;
            int safetyAttempts = 0;
            while (!positionSafe && safetyAttempts < 5)
            {
                safetyAttempts++;

                Vector3 testPos = Vector3.Lerp(spawnLane.StartPosition, spawnLane.EndPosition,
                    spawnDistance / spawnLane.Length);

                float checkRadius = 10f;
                var nearby = _spatialGrid.QueryAABB(
                    testPos, new Vector3(checkRadius, 1f, checkRadius));

                bool tooClose = false;
                foreach (var v in nearby)
                {
                    if (v.CurrentLane == spawnLane &&
                        Mathf.Abs(v.DistanceAlongLane - spawnDistance) < minDistance)
                    {
                        tooClose = true;
                        break;
                    }
                }

                if (!tooClose)
                {
                    positionSafe = true;
                }
                else
                {
                    spawnDistance = Random.Range(minDistance, maxDistance);
                }
            }

            Vehicle vehicle;
            if (_vehiclePool.Count > 0)
            {
                vehicle = _vehiclePool.Dequeue();
                vehicle.GameObject.SetActive(true);
            }
            else
            {
                vehicle = CreateVehicle();
            }

            vehicle.Id = _nextVehicleId++;
            vehicle.CurrentLane = spawnLane;
            vehicle.DistanceAlongLane = spawnDistance;
            vehicle.Speed = Random.Range(spawnLane.Segment.SpeedLimit * 0.3f, spawnLane.Segment.SpeedLimit * 0.7f);
            vehicle.HasReachedEnd = false;
            vehicle.CurrentTurn = null;
            vehicle.LeaderVehicle = null;
            vehicle.CollisionCooldownFrames = 0;
            vehicle.InCollision = false;

            vehicle.MaxSpeed = Mathf.Min(spawnLane.Segment.SpeedLimit * 1.2f, 40f);
            vehicle.Acceleration = Random.Range(1.8f, 3.5f);
            vehicle.Deceleration = Random.Range(4f, 8f);
            vehicle.MinimumGap = Random.Range(1.5f, 3.5f);
            vehicle.DesiredTimeHeadway = Random.Range(0.8f, 2.2f);
            vehicle.Length = Random.Range(3.8f, 5.5f);
            vehicle.Width = Random.Range(1.6f, 2.0f);

            Vector3 startPos = Vector3.Lerp(spawnLane.StartPosition, spawnLane.EndPosition,
                spawnDistance / spawnLane.Length);

            vehicle.PreviousPosition = startPos;
            vehicle.Position = startPos;
            vehicle.ProposedPosition = startPos;
            vehicle.Transform.position = startPos;

            vehicle.Transform.rotation = Quaternion.LookRotation(spawnLane.Direction);
            vehicle.Velocity = spawnLane.Direction * vehicle.Speed;

            _vehicles.Add(vehicle);
            _spatialGrid.AddVehicle(vehicle);

            return vehicle;
        }

        private Vehicle CreateVehicle()
        {
            GameObject vehicleObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            vehicleObj.transform.SetParent(_vehicleParent.transform, false);
            vehicleObj.name = $"Vehicle_{_nextVehicleId}";

            Renderer renderer = vehicleObj.GetComponent<Renderer>();
            if (_vehicleMaterials != null && _vehicleMaterials.Length > 0)
            {
                renderer.material = _vehicleMaterials[Random.Range(0, _vehicleMaterials.Length)];
            }

            Collider col = vehicleObj.GetComponent<Collider>();
            if (col != null)
            {
                Object.Destroy(col);
            }

            Vehicle vehicle = new Vehicle
            {
                GameObject = vehicleObj,
                Transform = vehicleObj.transform
            };

            return vehicle;
        }

        public void UpdateVehicles(float deltaTime)
        {
            _spawnTimer += deltaTime;
            if (_spawnTimer >= _spawnInterval)
            {
                _spawnTimer = 0f;
                if (_vehicles.Count < _maxVehicles && _spawnLanes.Count > 0)
                {
                    int toSpawn = Mathf.Min(10, _maxVehicles - _vehicles.Count);
                    SpawnVehicles(toSpawn);
                }
            }

            _collisionCountLastFrame = 0;

            for (int i = _vehicles.Count - 1; i >= 0; i--)
            {
                Vehicle vehicle = _vehicles[i];
                bool hadCollision = vehicle.InCollision;

                _idmController.UpdateVehicle(vehicle, deltaTime);

                _spatialGrid.UpdateVehicleWithSweptTest(vehicle);

                if (vehicle.InCollision && !hadCollision)
                {
                    _collisionCountLastFrame++;
                    TotalCollisionResolutions++;
                }

                if (vehicle.HasReachedEnd || vehicle.CurrentLane == null)
                {
                    RemoveVehicle(vehicle);
                    continue;
                }

                UpdateVehicleVisual(vehicle);
            }
        }

        private void UpdateVehicleVisual(Vehicle vehicle)
        {
            vehicle.Transform.position = vehicle.Position + Vector3.up * (vehicle.Length * 0.12f);

            if (vehicle.Velocity.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(vehicle.Velocity.normalized);
                vehicle.Transform.rotation = targetRot;
            }

            float sx = vehicle.Width;
            float sy = vehicle.Length * 0.28f;
            float sz = vehicle.Length;
            vehicle.Transform.localScale = new Vector3(sx, sy, sz);

            Renderer r = vehicle.GameObject.GetComponent<Renderer>();
            if (r != null)
            {
                if (vehicle.InCollision)
                {
                    r.material.color = Color.Lerp(r.material.color, Color.white, 0.6f);
                }
                if (vehicle.IsBraking && vehicle.BrakeIntensity > 0.5f)
                {
                    Color c = r.material.color;
                    c = Color.Lerp(c, new Color(0.8f, 0.1f, 0.1f), 0.35f);
                    r.material.color = c;
                }
            }
        }

        private void RemoveVehicle(Vehicle vehicle)
        {
            _spatialGrid.RemoveVehicle(vehicle);
            _vehicles.Remove(vehicle);
            vehicle.GameObject.SetActive(false);
            _vehiclePool.Enqueue(vehicle);
        }

        public List<Vehicle> GetAllVehicles()
        {
            return _vehicles;
        }

        public void ClearAllVehicles()
        {
            foreach (var vehicle in _vehicles)
            {
                vehicle.GameObject.SetActive(false);
                _vehiclePool.Enqueue(vehicle);
            }
            _vehicles.Clear();
            _spatialGrid.Clear();
        }

        public void SetSpawnInterval(float interval)
        {
            _spawnInterval = Mathf.Max(0.1f, interval);
        }
    }
}

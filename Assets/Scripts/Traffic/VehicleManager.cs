using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.Core;
using TrafficSimulator.VehicleLogic;

namespace TrafficSimulator.Traffic
{
    public class VehicleManager
    {
        private RoadNetwork _network;
        private SpatialGrid _spatialGrid;
        private IDMController _idmController;

        private List<Vehicle> _vehicles = new List<Vehicle>();
        private Queue<Vehicle> _vehiclePool = new Queue<Vehicle>();

        private GameObject _vehicleParent;
        private Material[] _vehicleMaterials;
        private int _nextVehicleId = 0;

        private List<Lane> _spawnLanes = new List<Lane>();
        private float _spawnTimer = 0f;
        private float _spawnInterval = 2f;

        public int VehicleCount { get { return _vehicles.Count; } }

        public VehicleManager(RoadNetwork network, SpatialGrid spatialGrid, 
                             GameObject vehicleParent, Material[] vehicleMaterials)
        {
            _network = network;
            _spatialGrid = spatialGrid;
            _vehicleParent = vehicleParent;
            _vehicleMaterials = vehicleMaterials;

            _idmController = new IDMController(_network, _spatialGrid);

            InitializeSpawnLanes();
        }

        private void InitializeSpawnLanes()
        {
            foreach (var lane in _network.AllLanes)
            {
                RoadNode endNode = lane.IsForward ? lane.Segment.EndNode : lane.Segment.StartNode;
                if (!endNode.IsIntersection)
                {
                    continue;
                }

                bool hasValidExit = false;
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

            if (_spawnLanes.Count == 0 && _network.AllLanes.Count > 0)
            {
                _spawnLanes.AddRange(_network.AllLanes);
            }
        }

        public void SpawnVehicles(int count)
        {
            for (int i = 0; i < count; i++)
            {
                SpawnSingleVehicle();
            }
        }

        private Vehicle SpawnSingleVehicle()
        {
            if (_spawnLanes.Count == 0) return null;

            Lane spawnLane = _spawnLanes[Random.Range(0, _spawnLanes.Count)];
            float spawnDistance = Random.Range(10f, Mathf.Max(spawnLane.Length * 0.5f, 20f));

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
            vehicle.Speed = Random.Range(5f, 15f);
            vehicle.HasReachedEnd = false;
            vehicle.CurrentTurn = null;
            vehicle.LeaderVehicle = null;

            vehicle.MaxSpeed = Mathf.Min(spawnLane.Segment.SpeedLimit * 1.2f, 35f);
            vehicle.Acceleration = Random.Range(2.0f, 3.0f);
            vehicle.Deceleration = Random.Range(3.5f, 5.0f);
            vehicle.MinimumGap = Random.Range(1.5f, 3.0f);
            vehicle.DesiredTimeHeadway = Random.Range(1.0f, 2.0f);
            vehicle.Length = Random.Range(4.0f, 5.0f);

            Vector3 startPos = Vector3.Lerp(spawnLane.StartPosition, spawnLane.EndPosition, 
                                           spawnDistance / spawnLane.Length);
            vehicle.Position = startPos;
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

            Renderer renderer = vehicleObj.GetComponent<Renderer>();
            if (_vehicleMaterials != null && _vehicleMaterials.Length > 0)
            {
                renderer.material = _vehicleMaterials[Random.Range(0, _vehicleMaterials.Length)];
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
                if (_vehicles.Count < 5000 && _spawnLanes.Count > 0)
                {
                    int vehiclesToSpawn = Mathf.Min(10, 5000 - _vehicles.Count);
                    SpawnVehicles(vehiclesToSpawn);
                }
            }

            for (int i = _vehicles.Count - 1; i >= 0; i--)
            {
                Vehicle vehicle = _vehicles[i];

                _idmController.UpdateVehicle(vehicle, deltaTime);

                _spatialGrid.UpdateVehiclePosition(vehicle);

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
            vehicle.Transform.position = vehicle.Position + Vector3.up * (vehicle.Length * 0.15f);

            if (vehicle.Velocity.sqrMagnitude > 0.01f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(vehicle.Velocity.normalized);
                vehicle.Transform.rotation = targetRotation;
            }

            float scaleX = vehicle.Width;
            float scaleY = vehicle.Length * 0.3f;
            float scaleZ = vehicle.Length;
            vehicle.Transform.localScale = new Vector3(scaleX, scaleY, scaleZ);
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
            _spawnInterval = interval;
        }
    }
}

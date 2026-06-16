using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.Core;

namespace TrafficSimulator.VehicleLogic
{
    public class SpatialGrid
    {
        private float _cellSize;
        private int _gridSizeX;
        private int _gridSizeY;
        private Vector3 _origin;

        private List<Vehicle>[,] _grid;
        private Dictionary<int, Vehicle> _allVehicles = new Dictionary<int, Vehicle>();

        public float CellSize { get { return _cellSize; } }
        public int GridSizeX { get { return _gridSizeX; } }
        public int GridSizeY { get { return _gridSizeY; } }

        public SpatialGrid(Vector3 min, Vector3 max, float cellSize)
        {
            _cellSize = cellSize;
            _origin = min;

            _gridSizeX = Mathf.CeilToInt((max.x - min.x) / cellSize) + 1;
            _gridSizeY = Mathf.CeilToInt((max.z - min.z) / cellSize) + 1;

            _grid = new List<Vehicle>[_gridSizeX, _gridSizeY];
            for (int x = 0; x < _gridSizeX; x++)
            {
                for (int y = 0; y < _gridSizeY; y++)
                {
                    _grid[x, y] = new List<Vehicle>();
                }
            }
        }

        public void AddVehicle(Vehicle vehicle)
        {
            int cellX, cellY;
            GetCellIndex(vehicle.Position, out cellX, out cellY);

            cellX = Mathf.Clamp(cellX, 0, _gridSizeX - 1);
            cellY = Mathf.Clamp(cellY, 0, _gridSizeY - 1);

            vehicle.GridCellX = cellX;
            vehicle.GridCellY = cellY;

            _grid[cellX, cellY].Add(vehicle);
            _allVehicles[vehicle.Id] = vehicle;
        }

        public void RemoveVehicle(Vehicle vehicle)
        {
            if (_allVehicles.ContainsKey(vehicle.Id))
            {
                int cellX = vehicle.GridCellX;
                int cellY = vehicle.GridCellY;

                if (cellX >= 0 && cellX < _gridSizeX && cellY >= 0 && cellY < _gridSizeY)
                {
                    _grid[cellX, cellY].Remove(vehicle);
                }

                _allVehicles.Remove(vehicle.Id);
            }
        }

        public void UpdateVehiclePosition(Vehicle vehicle)
        {
            int oldCellX = vehicle.GridCellX;
            int oldCellY = vehicle.GridCellY;

            int newCellX, newCellY;
            GetCellIndex(vehicle.Position, out newCellX, out newCellY);

            newCellX = Mathf.Clamp(newCellX, 0, _gridSizeX - 1);
            newCellY = Mathf.Clamp(newCellY, 0, _gridSizeY - 1);

            if (oldCellX != newCellX || oldCellY != newCellY)
            {
                if (oldCellX >= 0 && oldCellX < _gridSizeX && oldCellY >= 0 && oldCellY < _gridSizeY)
                {
                    _grid[oldCellX, oldCellY].Remove(vehicle);
                }

                _grid[newCellX, newCellY].Add(vehicle);

                vehicle.GridCellX = newCellX;
                vehicle.GridCellY = newCellY;
            }
        }

        public List<Vehicle> GetNearbyVehicles(Vehicle vehicle)
        {
            List<Vehicle> nearby = new List<Vehicle>();

            int cellX = vehicle.GridCellX;
            int cellY = vehicle.GridCellY;

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    int checkX = cellX + dx;
                    int checkY = cellY + dy;

                    if (checkX >= 0 && checkX < _gridSizeX && checkY >= 0 && checkY < _gridSizeY)
                    {
                        nearby.AddRange(_grid[checkX, checkY]);
                    }
                }
            }

            return nearby;
        }

        public List<Vehicle> GetVehiclesInRadius(Vector3 position, float radius)
        {
            List<Vehicle> result = new List<Vehicle>();

            int minCellX, minCellY, maxCellX, maxCellY;
            GetCellRange(position, radius, out minCellX, out minCellY, out maxCellX, out maxCellY);

            float radiusSq = radius * radius;

            for (int x = minCellX; x <= maxCellX; x++)
            {
                for (int y = minCellY; y <= maxCellY; y++)
                {
                    if (x >= 0 && x < _gridSizeX && y >= 0 && y < _gridSizeY)
                    {
                        foreach (var vehicle in _grid[x, y])
                        {
                            float dx = vehicle.Position.x - position.x;
                            float dz = vehicle.Position.z - position.z;
                            if (dx * dx + dz * dz <= radiusSq)
                            {
                                result.Add(vehicle);
                            }
                        }
                    }
                }
            }

            return result;
        }

        public List<Vehicle> GetAllVehicles()
        {
            return new List<Vehicle>(_allVehicles.Values);
        }

        public int GetTotalVehicleCount()
        {
            return _allVehicles.Count;
        }

        private void GetCellIndex(Vector3 position, out int cellX, out int cellY)
        {
            cellX = Mathf.FloorToInt((position.x - _origin.x) / _cellSize);
            cellY = Mathf.FloorToInt((position.z - _origin.z) / _cellSize);
        }

        private void GetCellRange(Vector3 position, float radius, out int minCellX, out int minCellY, out int maxCellX, out int maxCellY)
        {
            minCellX = Mathf.FloorToInt((position.x - radius - _origin.x) / _cellSize);
            minCellY = Mathf.FloorToInt((position.z - radius - _origin.z) / _cellSize);
            maxCellX = Mathf.FloorToInt((position.x + radius - _origin.x) / _cellSize);
            maxCellY = Mathf.FloorToInt((position.z + radius - _origin.z) / _cellSize);
        }

        public void Clear()
        {
            for (int x = 0; x < _gridSizeX; x++)
            {
                for (int y = 0; y < _gridSizeY; y++)
                {
                    _grid[x, y].Clear();
                }
            }
            _allVehicles.Clear();
        }
    }
}

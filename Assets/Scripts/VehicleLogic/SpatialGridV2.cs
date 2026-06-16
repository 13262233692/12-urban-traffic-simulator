using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.Core;
using TrafficSimulator.Optimization;

namespace TrafficSimulator.VehicleLogic
{
    public class SpatialGridV2
    {
        private float _cellSize;
        private int _gridSizeX;
        private int _gridSizeY;
        private Vector3 _origin;

        private List<Vehicle>[,] _grid;
        private Dictionary<int, Vehicle> _allVehicles = new Dictionary<int, Vehicle>();

        private List<GridCell> _cellBuffer = new List<GridCell>();
        private HashSet<GridCell> _cellDedupeSet = new HashSet<GridCell>();
        private HashSet<int> _queryDedupeSet = new HashSet<int>();
        private List<Vehicle> _queryResultBuffer = new List<Vehicle>();

        public float CellSize { get { return _cellSize; } }
        public int GridSizeX { get { return _gridSizeX; } }
        public int GridSizeY { get { return _gridSizeY; } }
        public Vector3 Origin { get { return _origin; } }

        public SpatialGridV2(Vector3 min, Vector3 max, float cellSize)
        {
            _cellSize = cellSize;
            _origin = min;

            _gridSizeX = Mathf.CeilToInt((max.x - min.x) / cellSize) + 4;
            _gridSizeY = Mathf.CeilToInt((max.z - min.z) / cellSize) + 4;

            _origin.x -= cellSize * 2f;
            _origin.z -= cellSize * 2f;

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
            _allVehicles[vehicle.Id] = vehicle;
            RegisterVehicleToCells(vehicle, vehicle.Position, vehicle.Position);
        }

        public void RemoveVehicle(Vehicle vehicle)
        {
            UnregisterVehicleFromCells(vehicle);
            _allVehicles.Remove(vehicle.Id);
        }

        public void UpdateVehicleWithSweptTest(Vehicle vehicle)
        {
            UnregisterVehicleFromCells(vehicle);
            RegisterVehicleToCells(vehicle, vehicle.PreviousPosition, vehicle.Position);

            int cellX = Mathf.Clamp(
                Mathf.FloorToInt((vehicle.Position.x - _origin.x) / _cellSize),
                0, _gridSizeX - 1);
            int cellY = Mathf.Clamp(
                Mathf.FloorToInt((vehicle.Position.z - _origin.z) / _cellSize),
                0, _gridSizeY - 1);
            vehicle.GridCellX = cellX;
            vehicle.GridCellY = cellY;
        }

        private void RegisterVehicleToCells(Vehicle vehicle, Vector3 fromPos, Vector3 toPos)
        {
            float expandBy = Mathf.Max(vehicle.Length, vehicle.Width) * 0.5f + 1f;

            GridDDA.GetSweptAABBCells(
                new Vector2(fromPos.x, fromPos.z),
                new Vector2(toPos.x, toPos.z),
                expandBy, expandBy,
                _cellSize, new Vector2(_origin.x, _origin.z),
                _gridSizeX, _gridSizeY,
                _cellBuffer, _cellDedupeSet);

            vehicle.OccupiedCells.Clear();
            foreach (var cell in _cellBuffer)
            {
                _grid[cell.X, cell.Y].Add(vehicle);
                vehicle.OccupiedCells.Add(cell);
            }

            if (vehicle.OccupiedCells.Count == 0)
            {
                int cellX = Mathf.Clamp(
                    Mathf.FloorToInt((toPos.x - _origin.x) / _cellSize),
                    0, _gridSizeX - 1);
                int cellY = Mathf.Clamp(
                    Mathf.FloorToInt((toPos.z - _origin.z) / _cellSize),
                    0, _gridSizeY - 1);
                GridCell fallback = new GridCell(cellX, cellY);
                _grid[cellX, cellY].Add(vehicle);
                vehicle.OccupiedCells.Add(fallback);
            }
        }

        private void UnregisterVehicleFromCells(Vehicle vehicle)
        {
            if (vehicle.OccupiedCells.Count == 0)
            {
                if (vehicle.GridCellX >= 0 && vehicle.GridCellX < _gridSizeX &&
                    vehicle.GridCellY >= 0 && vehicle.GridCellY < _gridSizeY)
                {
                    _grid[vehicle.GridCellX, vehicle.GridCellY].Remove(vehicle);
                }
                return;
            }

            foreach (var cell in vehicle.OccupiedCells)
            {
                if (cell.X >= 0 && cell.X < _gridSizeX &&
                    cell.Y >= 0 && cell.Y < _gridSizeY)
                {
                    _grid[cell.X, cell.Y].Remove(vehicle);
                }
            }

            vehicle.OccupiedCells.Clear();
        }

        public List<Vehicle> GetNearbyVehicles(Vehicle vehicle)
        {
            List<Vehicle> nearby = new List<Vehicle>();
            _queryDedupeSet.Clear();
            _queryDedupeSet.Add(vehicle.Id);

            int expand = 1;

            if (vehicle.OccupiedCells.Count > 0)
            {
                foreach (var occ in vehicle.OccupiedCells)
                {
                    for (int dx = -expand; dx <= expand; dx++)
                    {
                        for (int dy = -expand; dy <= expand; dy++)
                        {
                            int cx = occ.X + dx;
                            int cy = occ.Y + dy;

                            if (cx >= 0 && cx < _gridSizeX && cy >= 0 && cy < _gridSizeY)
                            {
                                var cellList = _grid[cx, cy];
                                for (int i = 0; i < cellList.Count; i++)
                                {
                                    var v = cellList[i];
                                    if (_queryDedupeSet.Add(v.Id))
                                    {
                                        nearby.Add(v);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            else
            {
                int cellX = vehicle.GridCellX;
                int cellY = vehicle.GridCellY;

                for (int dx = -expand; dx <= expand; dx++)
                {
                    for (int dy = -expand; dy <= expand; dy++)
                    {
                        int cx = cellX + dx;
                        int cy = cellY + dy;

                        if (cx >= 0 && cx < _gridSizeX && cy >= 0 && cy < _gridSizeY)
                        {
                            var cellList = _grid[cx, cy];
                            for (int i = 0; i < cellList.Count; i++)
                            {
                                var v = cellList[i];
                                if (_queryDedupeSet.Add(v.Id))
                                {
                                    nearby.Add(v);
                                }
                            }
                        }
                    }
                }
            }

            return nearby;
        }

        public List<Vehicle> QueryAABB(Vector3 center, Vector3 halfExtents)
        {
            _queryResultBuffer.Clear();
            _queryDedupeSet.Clear();

            Vector2 c = new Vector2(center.x, center.z);
            Vector2 h = new Vector2(halfExtents.x, halfExtents.z);

            int minCellX = Mathf.Clamp(
                Mathf.FloorToInt((c.x - h.x - _origin.x) / _cellSize),
                0, _gridSizeX - 1);
            int maxCellX = Mathf.Clamp(
                Mathf.FloorToInt((c.x + h.x - _origin.x) / _cellSize),
                0, _gridSizeX - 1);
            int minCellY = Mathf.Clamp(
                Mathf.FloorToInt((c.y - h.y - _origin.z) / _cellSize),
                0, _gridSizeY - 1);
            int maxCellY = Mathf.Clamp(
                Mathf.FloorToInt((c.y + h.y - _origin.z) / _cellSize),
                0, _gridSizeY - 1);

            float hSqX = h.x * h.x;
            float hSqZ = h.y * h.y;

            for (int x = minCellX; x <= maxCellX; x++)
            {
                for (int y = minCellY; y <= maxCellY; y++)
                {
                    var cellList = _grid[x, y];
                    for (int i = 0; i < cellList.Count; i++)
                    {
                        var v = cellList[i];
                        if (!_queryDedupeSet.Add(v.Id)) continue;

                        float dx = v.Position.x - center.x;
                        float dz = v.Position.z - center.z;

                        if (dx * dx <= hSqX && dz * dz <= hSqZ)
                        {
                            _queryResultBuffer.Add(v);
                        }
                    }
                }
            }

            return _queryResultBuffer;
        }

        public List<Vehicle> GetVehiclesInCell(int cellX, int cellY)
        {
            if (cellX < 0 || cellX >= _gridSizeX || cellY < 0 || cellY >= _gridSizeY)
                return null;
            return _grid[cellX, cellY];
        }

        public List<Vehicle> GetAllVehicles()
        {
            return new List<Vehicle>(_allVehicles.Values);
        }

        public int GetTotalVehicleCount()
        {
            return _allVehicles.Count;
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

        public void ValidateAndFixRegistration(Vehicle vehicle)
        {
            int expectedCount = 0;
            for (int x = 0; x < _gridSizeX; x++)
            {
                for (int y = 0; y < _gridSizeY; y++)
                {
                    if (_grid[x, y].Contains(vehicle))
                    {
                        expectedCount++;
                    }
                }
            }

            if (expectedCount != vehicle.OccupiedCells.Count)
            {
                UnregisterVehicleFromCells(vehicle);
                RegisterVehicleToCells(vehicle, vehicle.Position, vehicle.Position);
            }
        }
    }
}

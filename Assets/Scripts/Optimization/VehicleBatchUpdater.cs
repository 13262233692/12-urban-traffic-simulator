using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.Core;
using TrafficSimulator.VehicleLogic;
using TrafficSimulator.Traffic;

namespace TrafficSimulator.Optimization
{
    public class VehicleBatchUpdater
    {
        private RoadNetwork _network;
        private SpatialGrid _spatialGrid;
        private IDMController _idmController;

        private List<Vehicle> _vehicles;
        private int _batchSize = 100;
        private int _currentBatchIndex = 0;

        public VehicleBatchUpdater(RoadNetwork network, SpatialGrid spatialGrid, 
                                  IDMController idmController, List<Vehicle> vehicles)
        {
            _network = network;
            _spatialGrid = spatialGrid;
            _idmController = idmController;
            _vehicles = vehicles;
        }

        public void SetBatchSize(int size)
        {
            _batchSize = Mathf.Max(1, size);
        }

        public void UpdateAll(float deltaTime)
        {
            for (int i = 0; i < _vehicles.Count; i++)
            {
                _idmController.UpdateVehicle(_vehicles[i], deltaTime);
                _spatialGrid.UpdateVehiclePosition(_vehicles[i]);
            }
        }

        public void UpdateBatched(float deltaTime, float timeBudgetMs)
        {
            float startTime = Time.realtimeSinceStartup * 1000f;
            int vehiclesProcessed = 0;

            while (vehiclesProcessed < _vehicles.Count)
            {
                if (_currentBatchIndex >= _vehicles.Count)
                {
                    _currentBatchIndex = 0;
                }

                int batchEnd = Mathf.Min(_currentBatchIndex + _batchSize, _vehicles.Count);

                for (int i = _currentBatchIndex; i < batchEnd; i++)
                {
                    _idmController.UpdateVehicle(_vehicles[i], deltaTime);
                    _spatialGrid.UpdateVehiclePosition(_vehicles[i]);
                    vehiclesProcessed++;
                }

                _currentBatchIndex = batchEnd;

                float elapsed = Time.realtimeSinceStartup * 1000f - startTime;
                if (elapsed > timeBudgetMs)
                {
                    break;
                }
            }
        }

        public void UpdateSpatialGridAll()
        {
            for (int i = 0; i < _vehicles.Count; i++)
            {
                _spatialGrid.UpdateVehiclePosition(_vehicles[i]);
            }
        }
    }
}

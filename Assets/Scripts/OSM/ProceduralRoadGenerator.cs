using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.Core;

namespace TrafficSimulator.OSM
{
    public class ProceduralRoadGenerator
    {
        private int _gridSize;
        private float _blockSize;
        private float _scale;

        public ProceduralRoadGenerator(int gridSize = 10, float blockSize = 100f, float scale = 1f)
        {
            _gridSize = gridSize;
            _blockSize = blockSize;
            _scale = scale;
        }

        public OSMData GenerateGridNetwork()
        {
            OSMData osmData = new OSMData();
            long nodeId = 0;
            long wayId = 0;

            OSMNode[,] gridNodes = new OSMNode[_gridSize + 1, _gridSize + 1];
            float halfSize = _gridSize * _blockSize * 0.5f;

            for (int x = 0; x <= _gridSize; x++)
            {
                for (int z = 0; z <= _gridSize; z++)
                {
                    float worldX = x * _blockSize - halfSize;
                    float worldZ = z * _blockSize - halfSize;

                    OSMNode node = new OSMNode
                    {
                        Id = nodeId++,
                        WorldPosition = new Vector3(worldX * _scale, 0f, worldZ * _scale)
                    };

                    gridNodes[x, z] = node;
                    osmData.Nodes[node.Id] = node;
                }
            }

            for (int x = 0; x <= _gridSize; x++)
            {
                OSMWay way = new OSMWay
                {
                    Id = wayId++,
                    IsHighway = true,
                    HighwayType = "secondary",
                    Lanes = 2,
                    MaxSpeed = 50f / 3.6f,
                    OneWay = false,
                    Name = $"Vertical_{x}"
                };

                for (int z = 0; z <= _gridSize; z++)
                {
                    way.NodeIds.Add(gridNodes[x, z].Id);
                }

                osmData.Ways.Add(way);
            }

            for (int z = 0; z <= _gridSize; z++)
            {
                OSMWay way = new OSMWay
                {
                    Id = wayId++,
                    IsHighway = true,
                    HighwayType = "secondary",
                    Lanes = 2,
                    MaxSpeed = 50f / 3.6f,
                    OneWay = false,
                    Name = $"Horizontal_{z}"
                };

                for (int x = 0; x <= _gridSize; x++)
                {
                    way.NodeIds.Add(gridNodes[x, z].Id);
                }

                osmData.Ways.Add(way);
            }

            Vector3 minPos = new Vector3(-halfSize * _scale, 0f, -halfSize * _scale);
            Vector3 maxPos = new Vector3(halfSize * _scale, 0f, halfSize * _scale);
            osmData.MinLat = -_gridSize;
            osmData.MaxLat = _gridSize;
            osmData.MinLon = -_gridSize;
            osmData.MaxLon = _gridSize;

            Debug.Log($"Generated grid network: {osmData.Nodes.Count} nodes, {osmData.Ways.Count} ways");
            return osmData;
        }

        public OSMData GenerateManhattanNetwork()
        {
            OSMData osmData = new OSMData();
            long nodeId = 0;
            long wayId = 0;

            int hStreets = _gridSize + 4;
            int vAvenues = _gridSize + 2;
            float blockHeight = _blockSize * 0.6f;
            float blockWidth = _blockSize * 1.5f;

            OSMNode[,] gridNodes = new OSMNode[vAvenues, hStreets];
            float halfWidth = (vAvenues - 1) * blockWidth * 0.5f;
            float halfHeight = (hStreets - 1) * blockHeight * 0.5f;

            for (int x = 0; x < vAvenues; x++)
            {
                for (int z = 0; z < hStreets; z++)
                {
                    float worldX = x * blockWidth - halfWidth;
                    float worldZ = z * blockHeight - halfHeight;

                    OSMNode node = new OSMNode
                    {
                        Id = nodeId++,
                        WorldPosition = new Vector3(worldX * _scale, 0f, worldZ * _scale)
                    };

                    gridNodes[x, z] = node;
                    osmData.Nodes[node.Id] = node;
                }
            }

            for (int x = 0; x < vAvenues; x++)
            {
                int lanes = (x == 0 || x == vAvenues - 1) ? 2 : 1;
                float speed = (x == 0 || x == vAvenues - 1) ? 60f : 40f;

                OSMWay way = new OSMWay
                {
                    Id = wayId++,
                    IsHighway = true,
                    HighwayType = x == 0 || x == vAvenues - 1 ? "primary" : "secondary",
                    Lanes = lanes,
                    MaxSpeed = speed / 3.6f,
                    OneWay = true,
                    Name = $"Avenue_{x}"
                };

                for (int z = 0; z < hStreets; z++)
                {
                    way.NodeIds.Add(gridNodes[x, z].Id);
                }

                osmData.Ways.Add(way);
            }

            for (int z = 0; z < hStreets; z++)
            {
                OSMWay way = new OSMWay
                {
                    Id = wayId++,
                    IsHighway = true,
                    HighwayType = "residential",
                    Lanes = 1,
                    MaxSpeed = 30f / 3.6f,
                    OneWay = true,
                    Name = $"Street_{z}"
                };

                if (z % 2 == 0)
                {
                    for (int x = 0; x < vAvenues; x++)
                    {
                        way.NodeIds.Add(gridNodes[x, z].Id);
                    }
                }
                else
                {
                    for (int x = vAvenues - 1; x >= 0; x--)
                    {
                        way.NodeIds.Add(gridNodes[x, z].Id);
                    }
                }

                osmData.Ways.Add(way);
            }

            Debug.Log($"Generated Manhattan network: {osmData.Nodes.Count} nodes, {osmData.Ways.Count} ways");
            return osmData;
        }
    }
}

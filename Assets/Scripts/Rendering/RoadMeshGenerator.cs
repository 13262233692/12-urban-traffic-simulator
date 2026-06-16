using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.Core;

namespace TrafficSimulator.Rendering
{
    public class RoadMeshGenerator
    {
        private RoadNetwork _network;
        private Material _roadMaterial;
        private Material _markingMaterial;

        private List<Vector3> _roadVertices = new List<Vector3>();
        private List<int> _roadTriangles = new List<int>();
        private List<Vector2> _roadUVs = new List<Vector2>();

        private List<Vector3> _markingVertices = new List<Vector3>();
        private List<int> _markingTriangles = new List<int>();

        public GameObject GenerateRoadMesh(RoadNetwork network, Material roadMaterial, Material markingMaterial)
        {
            _network = network;
            _roadMaterial = roadMaterial;
            _markingMaterial = markingMaterial;

            _roadVertices.Clear();
            _roadTriangles.Clear();
            _roadUVs.Clear();
            _markingVertices.Clear();
            _markingTriangles.Clear();

            GameObject roadObject = new GameObject("RoadNetwork");

            GenerateSegmentsMesh();
            GenerateIntersectionsMesh();
            GenerateLaneMarkings();

            Mesh roadMesh = new Mesh();
            roadMesh.name = "RoadMesh";
            roadMesh.vertices = _roadVertices.ToArray();
            roadMesh.triangles = _roadTriangles.ToArray();
            roadMesh.uv = _roadUVs.ToArray();
            roadMesh.RecalculateNormals();
            roadMesh.RecalculateBounds();

            GameObject roadSurface = new GameObject("RoadSurface");
            roadSurface.transform.SetParent(roadObject.transform, false);
            MeshFilter roadFilter = roadSurface.AddComponent<MeshFilter>();
            roadFilter.mesh = roadMesh;
            MeshRenderer roadRenderer = roadSurface.AddComponent<MeshRenderer>();
            roadRenderer.material = _roadMaterial;

            if (_markingVertices.Count > 0)
            {
                Mesh markingMesh = new Mesh();
                markingMesh.name = "MarkingMesh";
                markingMesh.vertices = _markingVertices.ToArray();
                markingMesh.triangles = _markingTriangles.ToArray();
                markingMesh.RecalculateNormals();
                markingMesh.RecalculateBounds();

                GameObject markingSurface = new GameObject("LaneMarkings");
                markingSurface.transform.SetParent(roadObject.transform, false);
                markingSurface.transform.position = new Vector3(0, 0.01f, 0);
                MeshFilter markingFilter = markingSurface.AddComponent<MeshFilter>();
                markingFilter.mesh = markingMesh;
                MeshRenderer markingRenderer = markingSurface.AddComponent<MeshRenderer>();
                markingRenderer.material = _markingMaterial;
            }

            return roadObject;
        }

        private void GenerateSegmentsMesh()
        {
            foreach (var segment in _network.Segments)
            {
                AddRoadSegment(segment);
            }
        }

        private void AddRoadSegment(RoadSegment segment)
        {
            Vector3 dir = segment.Direction;
            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;

            int totalLanes = segment.OneWay ? segment.LaneCount : segment.LaneCount * 2;
            float halfWidth = _network.RoadWidthPerLane * totalLanes * 0.5f;

            Vector3 leftEdgeStart = segment.StartNode.Position - right * halfWidth;
            Vector3 rightEdgeStart = segment.StartNode.Position + right * halfWidth;
            Vector3 leftEdgeEnd = segment.EndNode.Position - right * halfWidth;
            Vector3 rightEdgeEnd = segment.EndNode.Position + right * halfWidth;

            int vertexIndex = _roadVertices.Count;

            _roadVertices.Add(leftEdgeStart);
            _roadVertices.Add(rightEdgeStart);
            _roadVertices.Add(leftEdgeEnd);
            _roadVertices.Add(rightEdgeEnd);

            _roadTriangles.Add(vertexIndex);
            _roadTriangles.Add(vertexIndex + 2);
            _roadTriangles.Add(vertexIndex + 1);

            _roadTriangles.Add(vertexIndex + 1);
            _roadTriangles.Add(vertexIndex + 2);
            _roadTriangles.Add(vertexIndex + 3);

            float uvScale = 0.1f;
            float length = segment.Length;
            _roadUVs.Add(new Vector2(0, 0));
            _roadUVs.Add(new Vector2(halfWidth * uvScale * 2, 0));
            _roadUVs.Add(new Vector2(0, length * uvScale));
            _roadUVs.Add(new Vector2(halfWidth * uvScale * 2, length * uvScale));
        }

        private void GenerateIntersectionsMesh()
        {
            foreach (var intersection in _network.Intersections)
            {
                AddIntersection(intersection);
            }
        }

        private void AddIntersection(Intersection intersection)
        {
            Vector3 center = intersection.CenterNode.Position;
            List<Vector3> edgePoints = new List<Vector3>();

            foreach (var segment in intersection.CenterNode.ConnectedSegments)
            {
                Vector3 dir = segment.Direction;
                if (segment.EndNode == intersection.CenterNode)
                {
                    dir = -dir;
                }

                Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
                int totalLanes = segment.OneWay ? segment.LaneCount : segment.LaneCount * 2;
                float halfWidth = _network.RoadWidthPerLane * totalLanes * 0.5f;

                Vector3 leftPoint = center + dir * halfWidth * 0.5f - right * halfWidth;
                Vector3 rightPoint = center + dir * halfWidth * 0.5f + right * halfWidth;

                edgePoints.Add(leftPoint);
                edgePoints.Add(rightPoint);
            }

            if (edgePoints.Count < 4) return;

            Vector3[] orderedPoints = SortPointsByAngle(edgePoints, center);

            int vertexIndex = _roadVertices.Count;
            _roadVertices.Add(center);
            _roadUVs.Add(new Vector2(0.5f, 0.5f));

            for (int i = 0; i < orderedPoints.Length; i++)
            {
                _roadVertices.Add(orderedPoints[i]);
                _roadUVs.Add(new Vector2(0, 0));
            }

            for (int i = 0; i < orderedPoints.Length; i++)
            {
                int nextIndex = (i + 1) % orderedPoints.Length;
                _roadTriangles.Add(vertexIndex);
                _roadTriangles.Add(vertexIndex + 1 + i);
                _roadTriangles.Add(vertexIndex + 1 + nextIndex);
            }
        }

        private Vector3[] SortPointsByAngle(List<Vector3> points, Vector3 center)
        {
            Vector3[] sorted = points.ToArray();
            System.Array.Sort(sorted, (a, b) =>
            {
                float angleA = Mathf.Atan2(a.x - center.x, a.z - center.z);
                float angleB = Mathf.Atan2(b.x - center.x, b.z - center.z);
                return angleA.CompareTo(angleB);
            });
            return sorted;
        }

        private void GenerateLaneMarkings()
        {
            foreach (var segment in _network.Segments)
            {
                AddSegmentLaneMarkings(segment);
            }
        }

        private void AddSegmentLaneMarkings(RoadSegment segment)
        {
            Vector3 dir = segment.Direction;
            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;

            int totalLanes = segment.OneWay ? segment.LaneCount : segment.LaneCount * 2;
            float halfWidth = _network.RoadWidthPerLane * totalLanes * 0.5f;

            AddLineMarking(
                segment.StartNode.Position - right * halfWidth,
                segment.EndNode.Position - right * halfWidth,
                _network.LaneMarkingWidth
            );

            AddLineMarking(
                segment.StartNode.Position + right * halfWidth,
                segment.EndNode.Position + right * halfWidth,
                _network.LaneMarkingWidth
            );

            if (!segment.OneWay)
            {
                AddDashedLineMarking(
                    segment.StartNode.Position,
                    segment.EndNode.Position,
                    _network.LaneMarkingWidth,
                    2f, 4f
                );
            }

            for (int i = 1; i < segment.LaneCount; i++)
            {
                float offset = -halfWidth + _network.RoadWidthPerLane * i;
                AddDashedLineMarking(
                    segment.StartNode.Position + right * offset,
                    segment.EndNode.Position + right * offset,
                    _network.LaneMarkingWidth,
                    2f, 4f
                );
            }

            if (!segment.OneWay)
            {
                for (int i = 1; i < segment.LaneCount; i++)
                {
                    float offset = halfWidth - _network.RoadWidthPerLane * i;
                    AddDashedLineMarking(
                        segment.StartNode.Position + right * offset,
                        segment.EndNode.Position + right * offset,
                        _network.LaneMarkingWidth,
                        2f, 4f
                    );
                }
            }
        }

        private void AddLineMarking(Vector3 start, Vector3 end, float width)
        {
            Vector3 dir = (end - start).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized * width * 0.5f;

            int vertexIndex = _markingVertices.Count;

            _markingVertices.Add(start - right);
            _markingVertices.Add(start + right);
            _markingVertices.Add(end - right);
            _markingVertices.Add(end + right);

            _markingTriangles.Add(vertexIndex);
            _markingTriangles.Add(vertexIndex + 2);
            _markingTriangles.Add(vertexIndex + 1);

            _markingTriangles.Add(vertexIndex + 1);
            _markingTriangles.Add(vertexIndex + 2);
            _markingTriangles.Add(vertexIndex + 3);
        }

        private void AddDashedLineMarking(Vector3 start, Vector3 end, float width, float dashLength, float gapLength)
        {
            float totalLength = Vector3.Distance(start, end);
            Vector3 dir = (end - start).normalized;

            float currentDistance = 0f;
            while (currentDistance + dashLength < totalLength)
            {
                Vector3 dashStart = start + dir * currentDistance;
                Vector3 dashEnd = start + dir * (currentDistance + dashLength);
                AddLineMarking(dashStart, dashEnd, width);
                currentDistance += dashLength + gapLength;
            }
        }
    }
}

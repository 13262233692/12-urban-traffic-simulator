using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.Core;

namespace TrafficSimulator.Rendering
{
    public class IntersectionMeshGenerator
    {
        private RoadNetwork _network;
        private Material _roadMaterial;

        private List<Vector3> _vertices = new List<Vector3>();
        private List<int> _triangles = new List<int>();
        private List<Vector2> _uvs = new List<Vector2>();

        public GameObject GenerateIntersectionDetail(RoadNetwork network, Material roadMaterial)
        {
            _network = network;
            _roadMaterial = roadMaterial;

            _vertices.Clear();
            _triangles.Clear();
            _uvs.Clear();

            GameObject intersectionObject = new GameObject("IntersectionDetails");

            foreach (var intersection in network.Intersections)
            {
                GenerateTurnCurves(intersection);
            }

            if (_vertices.Count > 0)
            {
                Mesh mesh = new Mesh();
                mesh.name = "IntersectionMesh";
                mesh.vertices = _vertices.ToArray();
                mesh.triangles = _triangles.ToArray();
                mesh.uv = _uvs.ToArray();
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();

                GameObject meshObj = new GameObject("TurnCurves");
                meshObj.transform.SetParent(intersectionObject.transform, false);
                meshObj.transform.position = new Vector3(0, 0.005f, 0);
                MeshFilter filter = meshObj.AddComponent<MeshFilter>();
                filter.mesh = mesh;
                MeshRenderer renderer = meshObj.AddComponent<MeshRenderer>();
                renderer.material = _roadMaterial;
            }

            return intersectionObject;
        }

        private void GenerateTurnCurves(Intersection intersection)
        {
            foreach (var turn in intersection.TurnConnections)
            {
                GenerateTurnCurveMesh(turn);
            }
        }

        private void GenerateTurnCurveMesh(TurnConnection turn)
        {
            if (turn.CurvePoints.Count < 2) return;

            float laneWidth = _network.RoadWidthPerLane * 0.8f;

            List<Vector3> leftEdges = new List<Vector3>();
            List<Vector3> rightEdges = new List<Vector3>();

            for (int i = 0; i < turn.CurvePoints.Count; i++)
            {
                Vector3 point = turn.CurvePoints[i];
                Vector3 tangent;

                if (i == 0)
                {
                    tangent = (turn.CurvePoints[i + 1] - point).normalized;
                }
                else if (i == turn.CurvePoints.Count - 1)
                {
                    tangent = (point - turn.CurvePoints[i - 1]).normalized;
                }
                else
                {
                    tangent = (turn.CurvePoints[i + 1] - turn.CurvePoints[i - 1]).normalized;
                }

                Vector3 right = Vector3.Cross(Vector3.up, tangent).normalized * laneWidth * 0.5f;

                leftEdges.Add(point - right);
                rightEdges.Add(point + right);
            }

            int vertexIndex = _vertices.Count;

            for (int i = 0; i < turn.CurvePoints.Count; i++)
            {
                _vertices.Add(leftEdges[i]);
                _vertices.Add(rightEdges[i]);
                _uvs.Add(new Vector2(0, i / (float)(turn.CurvePoints.Count - 1)));
                _uvs.Add(new Vector2(1, i / (float)(turn.CurvePoints.Count - 1)));
            }

            for (int i = 0; i < turn.CurvePoints.Count - 1; i++)
            {
                int baseIndex = vertexIndex + i * 2;

                _triangles.Add(baseIndex);
                _triangles.Add(baseIndex + 2);
                _triangles.Add(baseIndex + 1);

                _triangles.Add(baseIndex + 1);
                _triangles.Add(baseIndex + 2);
                _triangles.Add(baseIndex + 3);
            }
        }
    }
}

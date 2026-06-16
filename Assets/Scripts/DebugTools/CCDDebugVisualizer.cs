using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.Core;
using TrafficSimulator.Optimization;
using TrafficSimulator.VehicleLogic;

namespace TrafficSimulator.DebugTools
{
    public class CCDDebugVisualizer : MonoBehaviour
    {
        public bool EnableDraw = true;
        public bool DrawVehicleTrails = true;
        public bool DrawOccupiedCells = true;
        public bool DrawCollisionEvents = true;
        public bool DrawLeaderConnections = true;
        public bool DrawSweptArea = false;

        public float TrailDuration = 2.0f;
        public int MaxVehiclesToDebug = 100;

        private TrafficSimulatorMainV2 _main;
        private VehicleManagerV2 _vehicleManager;
        private SpatialGridV2 _spatialGrid;

        private Dictionary<int, Queue<Vector3>> _trails = new Dictionary<int, Queue<Vector3>>();
        private List<Vector3> _collisionPoints = new List<Vector3>();
        private Dictionary<int, float> _collisionTimers = new Dictionary<int, float>();

        void Start()
        {
            _main = FindObjectOfType<TrafficSimulatorMainV2>();
            _vehicleManager = FindObjectOfType<VehicleManagerV2>();

            var field = typeof(TrafficSimulatorMainV2).GetField("_spatialGrid",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null && _main != null)
            {
                _spatialGrid = field.GetValue(_main) as SpatialGridV2;
            }
        }

        void Update()
        {
            if (!EnableDraw || _vehicleManager == null) return;

            var vehicles = _vehicleManager.GetAllVehicles();
            int processed = 0;

            for (int i = 0; i < vehicles.Count && processed < MaxVehiclesToDebug; i++, processed++)
            {
                var v = vehicles[i];

                if (DrawVehicleTrails)
                {
                    RecordTrail(v);
                }

                if (DrawCollisionEvents && v.InCollision)
                {
                    _collisionPoints.Add(v.Position);
                }
            }

            if (_collisionPoints.Count > 300)
            {
                _collisionPoints.RemoveRange(0, _collisionPoints.Count - 300);
            }
        }

        void OnRenderObject()
        {
            if (!EnableDraw) return;
            if (Camera.current == null) return;
            if (_vehicleManager == null) return;

            Material lineMat = _main != null && _main.DebugLineMaterial != null
                ? _main.DebugLineMaterial : CreateDefaultLineMaterial();

            if (lineMat != null)
            {
                lineMat.SetPass(0);
            }

            GL.PushMatrix();
            GL.Begin(GL.LINES);
            GL.Color(new Color(1f, 1f, 0f, 0.3f));

            var vehicles = _vehicleManager.GetAllVehicles();
            int processed = 0;

            for (int i = 0; i < vehicles.Count && processed < MaxVehiclesToDebug; i++, processed++)
            {
                var v = vehicles[i];

                if (DrawVehicleTrails)
                    DrawVehicleTrail(v);

                if (DrawSweptArea)
                    DrawSweptAABB(v);

                if (DrawLeaderConnections && v.LeaderVehicle != null)
                {
                    GL.Color(Color.green);
                    GL.Vertex(v.Position + Vector3.up * 0.5f);
                    GL.Vertex(v.LeaderVehicle.Position + Vector3.up * 0.5f);
                    GL.Color(new Color(1f, 1f, 0f, 0.3f));
                }
            }

            if (DrawCollisionEvents)
            {
                GL.Color(Color.red);
                for (int i = 0; i < _collisionPoints.Count; i += 2)
                {
                    if (i + 1 >= _collisionPoints.Count) break;
                    Vector3 p = _collisionPoints[i];
                    GL.Vertex(p + Vector3.up * 0.5f);
                    GL.Vertex(p + Vector3.up * 4f);
                }
            }

            GL.End();
            GL.PopMatrix();

            if (DrawOccupiedCells && _spatialGrid != null)
            {
                DrawOccupiedCellsVisual();
            }
        }

        private void RecordTrail(Vehicle v)
        {
            if (!_trails.ContainsKey(v.Id))
            {
                _trails[v.Id] = new Queue<Vector3>();
            }

            var queue = _trails[v.Id];
            queue.Enqueue(v.Position);

            int maxPoints = Mathf.CeilToInt(TrailDuration / Mathf.Max(Time.deltaTime, 0.001f));
            while (queue.Count > maxPoints)
            {
                queue.Dequeue();
            }
        }

        private void DrawVehicleTrail(Vehicle v)
        {
            if (!_trails.ContainsKey(v.Id)) return;

            var points = _trails[v.Id].ToArray();
            if (points.Length < 2) return;

            Color trailColor = v.InCollision ? Color.red : new Color(0f, 1f, 0.6f, 0.6f);
            GL.Color(trailColor);

            for (int i = 1; i < points.Length; i++)
            {
                float alpha = (float)i / points.Length;
                GL.Color(new Color(trailColor.r, trailColor.g, trailColor.b, alpha * 0.5f));
                GL.Vertex(points[i - 1] + Vector3.up * 0.3f);
                GL.Vertex(points[i] + Vector3.up * 0.3f);
            }
        }

        private void DrawSweptAABB(Vehicle v)
        {
            Vector3 p1 = v.PreviousPosition;
            Vector3 p2 = v.Position;
            Vector3 min = Vector3.Min(p1, p2) - new Vector3(v.Width * 0.5f + 1f, 0, v.Length * 0.5f + 1f);
            Vector3 max = Vector3.Max(p1, p2) + new Vector3(v.Width * 0.5f + 1f, 0, v.Length * 0.5f + 1f);
            float y = 0.5f;

            GL.Color(v.InCollision ? new Color(1f, 0f, 0f, 0.35f) : new Color(0f, 0.5f, 1f, 0.2f));

            GL.Vertex3(min.x, y, min.z); GL.Vertex3(max.x, y, min.z);
            GL.Vertex3(max.x, y, min.z); GL.Vertex3(max.x, y, max.z);
            GL.Vertex3(max.x, y, max.z); GL.Vertex3(min.x, y, max.z);
            GL.Vertex3(min.x, y, max.z); GL.Vertex3(min.x, y, min.z);

            GL.Color(new Color(1f, 0f, 1f, 0.5f));
            GL.Vertex(p1 + Vector3.up * 0.4f);
            GL.Vertex(p2 + Vector3.up * 0.4f);
        }

        private void DrawOccupiedCellsVisual()
        {
            Material cellMat = CreateDefaultLineMaterial();
            if (cellMat != null) cellMat.SetPass(0);

            GL.PushMatrix();
            GL.Begin(GL.LINES);

            HashSet<GridCell> drawnCells = new HashSet<GridCell>();

            var vehicles = _vehicleManager.GetAllVehicles();
            for (int i = 0; i < Mathf.Min(vehicles.Count, 200); i++)
            {
                var v = vehicles[i];
                foreach (var cell in v.OccupiedCells)
                {
                    if (drawnCells.Add(cell))
                    {
                        DrawCellOutline(cell);
                    }
                }
            }

            GL.End();
            GL.PopMatrix();
        }

        private void DrawCellOutline(GridCell cell)
        {
            if (_spatialGrid == null) return;

            float size = _spatialGrid.CellSize;
            Vector3 origin = _spatialGrid.Origin;
            float x0 = origin.x + cell.X * size;
            float z0 = origin.z + cell.Y * size;
            float y = 0.2f;

            GL.Color(new Color(1f, 0.5f, 0f, 0.25f));

            GL.Vertex3(x0, y, z0); GL.Vertex3(x0 + size, y, z0);
            GL.Vertex3(x0 + size, y, z0); GL.Vertex3(x0 + size, y, z0 + size);
            GL.Vertex3(x0 + size, y, z0 + size); GL.Vertex3(x0, y, z0 + size);
            GL.Vertex3(x0, y, z0 + size); GL.Vertex3(x0, y, z0);
        }

        private Material CreateDefaultLineMaterial()
        {
            Shader shader = Shader.Find("Hidden/Internal-Colored");
            if (shader == null) return null;
            Material mat = new Material(shader);
            mat.hideFlags = HideFlags.HideAndDontSave;
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            mat.SetInt("_ZWrite", 0);
            mat.SetFloat("_ZBias", -1.0f);
            return mat;
        }
    }
}

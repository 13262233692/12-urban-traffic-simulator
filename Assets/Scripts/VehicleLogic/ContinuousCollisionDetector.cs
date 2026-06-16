using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.Core;
using TrafficSimulator.Optimization;

namespace TrafficSimulator.VehicleLogic
{
    public struct CCDResult
    {
        public bool HasCollision;
        public float CollisionTime;
        public Vector3 CollisionPoint;
        public Vehicle OtherVehicle;
        public float PenetrationDepth;
    }

    public class ContinuousCollisionDetector
    {
        private SpatialGridV2 _spatialGrid;

        private List<GridCell> _cellBuffer = new List<GridCell>();
        private HashSet<GridCell> _cellDedupeSet = new HashSet<GridCell>();
        private HashSet<int> _checkedVehicleIds = new HashSet<int>();

        public ContinuousCollisionDetector(SpatialGridV2 spatialGrid)
        {
            _spatialGrid = spatialGrid;
        }

        public CCDResult SweepTestVehicle(Vehicle vehicle, Vector3 fromPos, Vector3 toPos, float deltaTime)
        {
            CCDResult result = new CCDResult();
            result.HasCollision = false;
            result.CollisionTime = 1.0f;
            result.OtherVehicle = null;

            float vehicleHalfW = vehicle.Width * 0.5f;
            float vehicleHalfL = vehicle.Length * 0.5f;
            float expandBy = Mathf.Max(vehicleHalfL, vehicleHalfW);

            GridDDA.GetSweptAABBCells(
                new Vector2(fromPos.x, fromPos.z),
                new Vector2(toPos.x, toPos.z),
                expandBy + 5f, expandBy + 5f,
                _spatialGrid.CellSize, _spatialGrid.Origin,
                _spatialGrid.GridSizeX, _spatialGrid.GridSizeY,
                _cellBuffer, _cellDedupeSet);

            _checkedVehicleIds.Clear();
            _checkedVehicleIds.Add(vehicle.Id);

            float earliestTOI = 1.0f;
            Vehicle earliestHitVehicle = null;
            float earliestPenetration = 0f;
            Vector3 earliestPoint = Vector3.zero;

            foreach (var cell in _cellBuffer)
            {
                var vehiclesInCell = _spatialGrid.GetVehiclesInCell(cell.X, cell.Y);
                if (vehiclesInCell == null) continue;

                foreach (var other in vehiclesInCell)
                {
                    if (_checkedVehicleIds.Add(other.Id)) continue;
                    _checkedVehicleIds.Add(other.Id);

                    if (other == vehicle) continue;

                    Vector3 otherFrom = other.PreviousPosition;
                    Vector3 otherTo = other.Position;

                    float toi = 1.0f;
                    float penetration = 0f;
                    Vector3 hitPoint;

                    if (IntersectMovingAABBSwept(
                        fromPos, toPos, vehicleHalfL, vehicleHalfW,
                        otherFrom, otherTo, other.Length * 0.5f, other.Width * 0.5f,
                        out toi, out penetration, out hitPoint))
                    {
                        if (toi < earliestTOI)
                        {
                            earliestTOI = toi;
                            earliestHitVehicle = other;
                            earliestPenetration = penetration;
                            earliestPoint = hitPoint;
                        }
                    }
                }
            }

            if (earliestHitVehicle != null)
            {
                result.HasCollision = true;
                result.CollisionTime = earliestTOI;
                result.OtherVehicle = earliestHitVehicle;
                result.PenetrationDepth = earliestPenetration;
                result.CollisionPoint = earliestPoint;
            }

            return result;
        }

        private bool IntersectMovingAABBSwept(
            Vector3 aFrom, Vector3 aTo, float aHalfL, float aHalfW,
            Vector3 bFrom, Vector3 bTo, float bHalfL, float bHalfW,
            out float toi, out float penetration, out Vector3 hitPoint)
        {
            toi = 1.0f;
            penetration = 0f;
            hitPoint = Vector3.zero;

            Vector3 aVel = aTo - aFrom;
            Vector3 bVel = bTo - bFrom;
            Vector3 relativeVel = aVel - bVel;

            float minX = Mathf.Min(aFrom.x - aHalfW, aTo.x - aHalfW) - Mathf.Max(bFrom.x + bHalfW, bTo.x + bHalfW);
            float maxX = Mathf.Max(aFrom.x + aHalfW, aTo.x + aHalfW) - Mathf.Min(bFrom.x - bHalfW, bTo.x - bHalfW);
            float minZ = Mathf.Min(aFrom.z - aHalfL, aTo.z - aHalfL) - Mathf.Max(bFrom.z + bHalfL, bTo.z + bHalfL);
            float maxZ = Mathf.Max(aFrom.z + aHalfL, aTo.z + aHalfL) - Mathf.Min(bFrom.z - bHalfL, bTo.z - bHalfL);

            if (maxX < 0 || minX > 0 || maxZ < 0 || minZ > 0)
            {
                return false;
            }

            return IntersectRayAABB2D(
                new Vector2(aFrom.x, aFrom.z),
                new Vector2(relativeVel.x, relativeVel.z),
                new Vector2(bFrom.x - bHalfW, bFrom.z - bHalfL),
                new Vector2(bFrom.x + bHalfW, bFrom.z + bHalfL),
                new Vector2(bTo.x - bHalfW, bTo.z - bHalfL),
                new Vector2(bTo.x + bHalfW, bTo.z + bHalfL),
                out toi, out penetration, out hitPoint);
        }

        private bool IntersectRayAABB2D(
            Vector2 rayOrigin, Vector2 rayDir,
            Vector2 bMinFrom, Vector2 bMaxFrom,
            Vector2 bMinTo, Vector2 bMaxTo,
            out float toi, out float penetration, out Vector3 hitPoint)
        {
            toi = 1.0f;
            penetration = 0f;
            hitPoint = Vector3.zero;

            Vector2 bMin = Vector2.Min(bMinFrom, bMinTo);
            Vector2 bMax = Vector2.Max(bMaxFrom, bMaxTo);

            bMin -= new Vector2(1.5f, 1.5f);
            bMax += new Vector2(1.5f, 1.5f);

            float tFirst = 0.0f;
            float tLast = 1.0f;

            float invDx = (rayDir.x != 0f) ? 1f / rayDir.x : float.MaxValue;
            float invDz = (rayDir.z != 0f) ? 1f / rayDir.z : float.MaxValue;

            float tx1 = (bMin.x - rayOrigin.x) * invDx;
            float tx2 = (bMax.x - rayOrigin.x) * invDx;
            float tNearX = Mathf.Min(tx1, tx2);
            float tFarX = Mathf.Max(tx1, tx2);

            if (tNearX > tFirst) tFirst = tNearX;
            if (tFarX < tLast) tLast = tFarX;
            if (tFirst > tLast) return false;

            float tz1 = (bMin.y - rayOrigin.y) * invDz;
            float tz2 = (bMax.y - rayOrigin.y) * invDz;
            float tNearZ = Mathf.Min(tz1, tz2);
            float tFarZ = Mathf.Max(tz1, tz2);

            if (tNearZ > tFirst) tFirst = tNearZ;
            if (tFarZ < tLast) tLast = tFarZ;
            if (tFirst > tLast) return false;

            if (tFirst < 0f) tFirst = 0f;
            if (tFirst > 1f) return false;

            toi = tFirst;

            Vector2 hit2D = rayOrigin + rayDir * toi;
            hitPoint = new Vector3(hit2D.x, 0f, hit2D.y);

            float overlapX = Mathf.Min(bMax.x - rayOrigin.x - rayDir.x * 1f,
                rayOrigin.x + rayDir.x * 1f - bMin.x);
            float overlapZ = Mathf.Min(bMax.y - rayOrigin.y - rayDir.y * 1f,
                rayOrigin.y + rayDir.y * 1f - bMin.y);
            penetration = Mathf.Min(overlapX, overlapZ);

            return true;
        }

        public List<Vehicle> FindLeaderVehicleWithCCD(Vehicle vehicle, float maxLookAhead = 200f)
        {
            List<Vehicle> results = new List<Vehicle>();
            Lane lane = vehicle.CurrentLane;
            if (lane == null) return results;

            Vector3 forward = lane.Direction;
            Vector3 halfExtents = new Vector3(vehicle.Width * 0.5f + 1f, 1f, maxLookAhead);

            Vector3 boxCenter = vehicle.Position + forward * (maxLookAhead * 0.5f);

            var nearby = _spatialGrid.QueryAABB(boxCenter, halfExtents);

            _checkedVehicleIds.Clear();
            _checkedVehicleIds.Add(vehicle.Id);

            foreach (var other in nearby)
            {
                if (_checkedVehicleIds.Contains(other.Id)) continue;
                _checkedVehicleIds.Add(other.Id);
                if (other == vehicle) continue;
                if (other.CurrentLane != lane) continue;
                if (other.DistanceAlongLane <= vehicle.DistanceAlongLane) continue;

                Vector3 toOther = other.Position - vehicle.Position;
                float forwardDot = Vector3.Dot(toOther, forward);
                if (forwardDot < -0.5f) continue;
                if (forwardDot > maxLookAhead) continue;

                Vector3 perpDist = toOther - forward * forwardDot;
                float lateralDist = perpDist.magnitude;
                if (lateralDist > (vehicle.Width + other.Width) * 0.5f + 0.5f) continue;

                results.Add(other);
            }

            results.Sort((a, b) =>
            {
                float distA = Vector3.Distance(a.Position, vehicle.Position);
                float distB = Vector3.Distance(b.Position, vehicle.Position);
                return distA.CompareTo(distB);
            });

            return results;
        }

        public void ResolveCollision(Vehicle vehicle, CCDResult collision, float deltaTime)
        {
            if (!collision.HasCollision || collision.OtherVehicle == null) return;

            Vehicle a = vehicle;
            Vehicle b = collision.OtherVehicle;

            float t = Mathf.Clamp01(collision.CollisionTime - 0.001f);

            Vector3 prevA = Vector3.Lerp(a.PreviousPosition, a.Position, t);
            Vector3 prevB = Vector3.Lerp(b.PreviousPosition, b.Position, t);

            a.Position = prevA;
            b.Position = prevB;

            Vector3 normal = (a.Position - b.Position);
            normal.y = 0f;
            if (normal.sqrMagnitude < 0.0001f)
            {
                normal = Vector3.back;
            }
            normal.Normalize();

            float overlap = collision.PenetrationDepth + 0.02f;
            a.Position += normal * overlap * 0.5f;
            b.Position -= normal * overlap * 0.5f;

            if (a.Speed > b.Speed)
            {
                float minGap = Mathf.Max(a.MinimumGap, b.MinimumGap);
                float desiredSpeed = Mathf.Max(0f, b.Speed * 0.8f);
                a.Speed = desiredSpeed;
            }
            else
            {
                a.Speed = Mathf.Min(a.Speed, b.Speed * 0.9f);
            }

            a.Speed = Mathf.Max(0f, a.Speed);
        }
    }
}

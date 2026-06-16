using System.Collections.Generic;
using UnityEngine;

namespace TrafficSimulator.Optimization
{
    public struct GridCell
    {
        public int X;
        public int Y;

        public GridCell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public override bool Equals(object obj)
        {
            return obj is GridCell cell && X == cell.X && Y == cell.Y;
        }

        public override int GetHashCode()
        {
            return (X << 16) ^ Y;
        }

        public static bool operator ==(GridCell a, GridCell b)
        {
            return a.X == b.X && a.Y == b.Y;
        }

        public static bool operator !=(GridCell a, GridCell b)
        {
            return !(a == b);
        }
    }

    public static class GridDDA
    {
        public static List<GridCell> TraceLine(Vector2 start, Vector2 end,
            float cellSize, Vector2 origin, int gridSizeX, int gridSizeY)
        {
            List<GridCell> cells = new List<GridCell>();

            float startX = start.x - origin.x;
            float startY = start.y - origin.y;
            float endX = end.x - origin.x;
            float endY = end.y - origin.y;

            int cellX = Mathf.FloorToInt(startX / cellSize);
            int cellY = Mathf.FloorToInt(startY / cellSize);

            int endCellX = Mathf.FloorToInt(endX / cellSize);
            int endCellY = Mathf.FloorToInt(endY / cellSize);

            cellX = Mathf.Clamp(cellX, 0, gridSizeX - 1);
            cellY = Mathf.Clamp(cellY, 0, gridSizeY - 1);
            endCellX = Mathf.Clamp(endCellX, 0, gridSizeX - 1);
            endCellY = Mathf.Clamp(endCellY, 0, gridSizeY - 1);

            cells.Add(new GridCell(cellX, cellY));

            if (cellX == endCellX && cellY == endCellY)
            {
                return cells;
            }

            int stepX, stepY;
            float tMaxX, tMaxY;
            float tDeltaX, tDeltaY;

            float dx = endX - startX;
            float dy = endY - startY;

            if (dx == 0f)
            {
                stepX = 0;
                tMaxX = float.MaxValue;
                tDeltaX = 0f;
            }
            else if (dx > 0f)
            {
                stepX = 1;
                float nextBoundaryX = (cellX + 1) * cellSize;
                tMaxX = (nextBoundaryX - startX) / dx;
                tDeltaX = cellSize / dx;
            }
            else
            {
                stepX = -1;
                float nextBoundaryX = cellX * cellSize;
                tMaxX = (nextBoundaryX - startX) / dx;
                tDeltaX = -cellSize / dx;
            }

            if (dy == 0f)
            {
                stepY = 0;
                tMaxY = float.MaxValue;
                tDeltaY = 0f;
            }
            else if (dy > 0f)
            {
                stepY = 1;
                float nextBoundaryY = (cellY + 1) * cellSize;
                tMaxY = (nextBoundaryY - startY) / dy;
                tDeltaY = cellSize / dy;
            }
            else
            {
                stepY = -1;
                float nextBoundaryY = cellY * cellSize;
                tMaxY = (nextBoundaryY - startY) / dy;
                tDeltaY = -cellSize / dy;
            }

            int safetyCounter = 0;
            int maxSteps = (Mathf.Abs(endCellX - cellX) + Mathf.Abs(endCellY - cellY)) * 2 + 10;

            while (safetyCounter < maxSteps && (cellX != endCellX || cellY != endCellY))
            {
                safetyCounter++;

                if (tMaxX < tMaxY)
                {
                    cellX += stepX;
                    tMaxX += tDeltaX;
                }
                else
                {
                    cellY += stepY;
                    tMaxY += tDeltaY;
                }

                if (cellX < 0 || cellX >= gridSizeX || cellY < 0 || cellY >= gridSizeY)
                {
                    break;
                }

                cells.Add(new GridCell(cellX, cellY));
            }

            return cells;
        }

        public static void TraceLineNonAlloc(Vector2 start, Vector2 end,
            float cellSize, Vector2 origin, int gridSizeX, int gridSizeY,
            List<GridCell> result, HashSet<GridCell> dedupeSet)
        {
            result.Clear();

            float startX = start.x - origin.x;
            float startY = start.y - origin.y;
            float endX = end.x - origin.x;
            float endY = end.y - origin.y;

            int cellX = Mathf.FloorToInt(startX / cellSize);
            int cellY = Mathf.FloorToInt(startY / cellSize);

            int endCellX = Mathf.FloorToInt(endX / cellSize);
            int endCellY = Mathf.FloorToInt(endY / cellSize);

            cellX = Mathf.Clamp(cellX, 0, gridSizeX - 1);
            cellY = Mathf.Clamp(cellY, 0, gridSizeY - 1);
            endCellX = Mathf.Clamp(endCellX, 0, gridSizeX - 1);
            endCellY = Mathf.Clamp(endCellY, 0, gridSizeY - 1);

            GridCell first = new GridCell(cellX, cellY);
            result.Add(first);
            dedupeSet?.Add(first);

            if (cellX == endCellX && cellY == endCellY)
            {
                return;
            }

            int stepX, stepY;
            float tMaxX, tMaxY;
            float tDeltaX, tDeltaY;

            float dx = endX - startX;
            float dy = endY - startY;

            if (dx == 0f)
            {
                stepX = 0;
                tMaxX = float.MaxValue;
                tDeltaX = 0f;
            }
            else if (dx > 0f)
            {
                stepX = 1;
                float nextBoundaryX = (cellX + 1) * cellSize;
                tMaxX = (nextBoundaryX - startX) / dx;
                tDeltaX = cellSize / dx;
            }
            else
            {
                stepX = -1;
                float nextBoundaryX = cellX * cellSize;
                tMaxX = (nextBoundaryX - startX) / dx;
                tDeltaX = -cellSize / dx;
            }

            if (dy == 0f)
            {
                stepY = 0;
                tMaxY = float.MaxValue;
                tDeltaY = 0f;
            }
            else if (dy > 0f)
            {
                stepY = 1;
                float nextBoundaryY = (cellY + 1) * cellSize;
                tMaxY = (nextBoundaryY - startY) / dy;
                tDeltaY = cellSize / dy;
            }
            else
            {
                stepY = -1;
                float nextBoundaryY = cellY * cellSize;
                tMaxY = (nextBoundaryY - startY) / dy;
                tDeltaY = -cellSize / dy;
            }

            int safetyCounter = 0;
            int maxSteps = (Mathf.Abs(endCellX - cellX) + Mathf.Abs(endCellY - cellY)) * 2 + 10;

            while (safetyCounter < maxSteps && (cellX != endCellX || cellY != endCellY))
            {
                safetyCounter++;

                if (tMaxX < tMaxY)
                {
                    cellX += stepX;
                    tMaxX += tDeltaX;
                }
                else
                {
                    cellY += stepY;
                    tMaxY += tDeltaY;
                }

                if (cellX < 0 || cellX >= gridSizeX || cellY < 0 || cellY >= gridSizeY)
                {
                    break;
                }

                GridCell c = new GridCell(cellX, cellY);
                if (dedupeSet != null)
                {
                    if (!dedupeSet.Contains(c))
                    {
                        dedupeSet.Add(c);
                        result.Add(c);
                    }
                }
                else
                {
                    result.Add(c);
                }
            }
        }

        public static List<GridCell> GetAABBCells(Vector2 center, float halfWidth, float halfHeight,
            float cellSize, Vector2 origin, int gridSizeX, int gridSizeY)
        {
            List<GridCell> cells = new List<GridCell>();

            float minX = center.x - halfWidth - origin.x;
            float maxX = center.x + halfWidth - origin.x;
            float minY = center.y - halfHeight - origin.y;
            float maxY = center.y + halfHeight - origin.y;

            int minCellX = Mathf.Clamp(Mathf.FloorToInt(minX / cellSize), 0, gridSizeX - 1);
            int maxCellX = Mathf.Clamp(Mathf.FloorToInt(maxX / cellSize), 0, gridSizeX - 1);
            int minCellY = Mathf.Clamp(Mathf.FloorToInt(minY / cellSize), 0, gridSizeY - 1);
            int maxCellY = Mathf.Clamp(Mathf.FloorToInt(maxY / cellSize), 0, gridSizeY - 1);

            for (int x = minCellX; x <= maxCellX; x++)
            {
                for (int y = minCellY; y <= maxCellY; y++)
                {
                    cells.Add(new GridCell(x, y));
                }
            }

            return cells;
        }

        public static void GetSweptAABBCells(Vector2 prevCenter, Vector2 currCenter,
            float halfWidth, float halfHeight,
            float cellSize, Vector2 origin, int gridSizeX, int gridSizeY,
            List<GridCell> result, HashSet<GridCell> dedupeSet)
        {
            result.Clear();
            dedupeSet?.Clear();

            Vector2 min = Vector2.Min(prevCenter, currCenter);
            Vector2 max = Vector2.Max(prevCenter, currCenter);

            float aabbMinX = min.x - halfWidth - origin.x;
            float aabbMaxX = max.x + halfWidth - origin.x;
            float aabbMinY = min.y - halfHeight - origin.y;
            float aabbMaxY = max.y + halfHeight - origin.y;

            int minCellX = Mathf.Clamp(Mathf.FloorToInt(aabbMinX / cellSize), 0, gridSizeX - 1);
            int maxCellX = Mathf.Clamp(Mathf.FloorToInt(aabbMaxX / cellSize), 0, gridSizeX - 1);
            int minCellY = Mathf.Clamp(Mathf.FloorToInt(aabbMinY / cellSize), 0, gridSizeY - 1);
            int maxCellY = Mathf.Clamp(Mathf.FloorToInt(aabbMaxY / cellSize), 0, gridSizeY - 1);

            for (int x = minCellX; x <= maxCellX; x++)
            {
                for (int y = minCellY; y <= maxCellY; y++)
                {
                    GridCell c = new GridCell(x, y);
                    result.Add(c);
                    dedupeSet?.Add(c);
                }
            }

            TraceLineNonAlloc(prevCenter, currCenter, cellSize, origin,
                gridSizeX, gridSizeY, result, dedupeSet);
        }
    }
}

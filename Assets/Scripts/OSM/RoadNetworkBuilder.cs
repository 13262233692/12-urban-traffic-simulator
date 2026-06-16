using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.Core;

namespace TrafficSimulator.OSM
{
    public class RoadNetworkBuilder
    {
        private OSMData _osmData;
        private RoadNetwork _network;

        public RoadNetwork Build(OSMData osmData)
        {
            _osmData = osmData;
            _network = new RoadNetwork();

            CreateNodes();
            CreateSegments();
            CreateLanes();
            IdentifyIntersections();
            BuildIntersectionConnections();

            Debug.Log($"Road network built: {_network.Nodes.Count} nodes, {_network.Segments.Count} segments, {_network.Intersections.Count} intersections");
            return _network;
        }

        private void CreateNodes()
        {
            foreach (var kvp in _osmData.Nodes)
            {
                RoadNode node = new RoadNode
                {
                    Id = kvp.Key,
                    Position = kvp.Value.WorldPosition
                };
                _network.Nodes[node.Id] = node;
            }
        }

        private void CreateSegments()
        {
            long segmentId = 0;

            foreach (var osmWay in _osmData.Ways)
            {
                if (osmWay.NodeIds.Count < 2) continue;

                for (int i = 0; i < osmWay.NodeIds.Count - 1; i++)
                {
                    long startNodeId = osmWay.NodeIds[i];
                    long endNodeId = osmWay.NodeIds[i + 1];

                    if (!_network.Nodes.ContainsKey(startNodeId) || !_network.Nodes.ContainsKey(endNodeId))
                        continue;

                    RoadNode startNode = _network.Nodes[startNodeId];
                    RoadNode endNode = _network.Nodes[endNodeId];

                    RoadSegment segment = new RoadSegment
                    {
                        Id = segmentId++,
                        StartNode = startNode,
                        EndNode = endNode,
                        SpeedLimit = osmWay.MaxSpeed,
                        RoadType = osmWay.HighwayType,
                        LaneCount = osmWay.Lanes,
                        OneWay = osmWay.OneWay,
                        Length = Vector3.Distance(startNode.Position, endNode.Position),
                        Direction = (endNode.Position - startNode.Position).normalized
                    };

                    startNode.ConnectedSegments.Add(segment);
                    endNode.ConnectedSegments.Add(segment);

                    _network.Segments.Add(segment);
                }
            }
        }

        private void CreateLanes()
        {
            foreach (var segment in _network.Segments)
            {
                Vector3 forwardDir = segment.Direction;
                Vector3 rightDir = Vector3.Cross(Vector3.up, forwardDir).normalized;

                float halfRoadWidth = _network.RoadWidthPerLane * segment.LaneCount * 0.5f;
                float laneOffset = _network.RoadWidthPerLane * 0.5f;

                for (int i = 0; i < segment.LaneCount; i++)
                {
                    float offset = -halfRoadWidth + laneOffset + i * _network.RoadWidthPerLane;

                    Lane forwardLane = new Lane
                    {
                        Index = i,
                        Segment = segment,
                        IsForward = true,
                        StartPosition = segment.StartNode.Position + rightDir * offset,
                        EndPosition = segment.EndNode.Position + rightDir * offset,
                        Length = segment.Length
                    };
                    forwardLane.Direction = (forwardLane.EndPosition - forwardLane.StartPosition).normalized;

                    segment.ForwardLanes.Add(forwardLane);
                    _network.AllLanes.Add(forwardLane);
                }

                if (!segment.OneWay)
                {
                    for (int i = 0; i < segment.LaneCount; i++)
                    {
                        float offset = halfRoadWidth - laneOffset - i * _network.RoadWidthPerLane;

                        Lane backwardLane = new Lane
                        {
                            Index = i,
                            Segment = segment,
                            IsForward = false,
                            StartPosition = segment.EndNode.Position + rightDir * offset,
                            EndPosition = segment.StartNode.Position + rightDir * offset,
                            Length = segment.Length
                        };
                        backwardLane.Direction = (backwardLane.EndPosition - backwardLane.StartPosition).normalized;

                        segment.BackwardLanes.Add(backwardLane);
                        _network.AllLanes.Add(backwardLane);
                    }
                }
            }
        }

        private void IdentifyIntersections()
        {
            foreach (var kvp in _network.Nodes)
            {
                RoadNode node = kvp.Value;

                if (node.ConnectedSegments.Count >= 3)
                {
                    node.IsIntersection = true;
                }
                else if (node.ConnectedSegments.Count == 2)
                {
                    var seg1 = node.ConnectedSegments[0];
                    var seg2 = node.ConnectedSegments[1];
                    float dot = Vector3.Dot(seg1.Direction, seg2.Direction);
                    if (Mathf.Abs(dot) < 0.9f)
                    {
                        node.IsIntersection = true;
                    }
                }
            }
        }

        private void BuildIntersectionConnections()
        {
            foreach (var kvp in _network.Nodes)
            {
                RoadNode node = kvp.Value;
                if (!node.IsIntersection) continue;

                Intersection intersection = new Intersection
                {
                    CenterNode = node,
                    HasTrafficLight = false
                };

                foreach (var segment in node.ConnectedSegments)
                {
                    bool isIncoming = segment.StartNode == node;
                    bool isOutgoing = segment.EndNode == node;

                    if (isIncoming)
                    {
                        intersection.OutgoingSegments.Add(segment);
                    }
                    if (isOutgoing)
                    {
                        intersection.IncomingSegments.Add(segment);
                    }

                    if (!segment.OneWay)
                    {
                        if (isIncoming)
                        {
                            intersection.IncomingSegments.Add(segment);
                        }
                        if (isOutgoing)
                        {
                            intersection.OutgoingSegments.Add(segment);
                        }
                    }
                }

                GenerateTurnConnections(intersection);

                _network.Intersections.Add(intersection);
            }
        }

        private void GenerateTurnConnections(Intersection intersection)
        {
            RoadNode center = intersection.CenterNode;
            float roadWidth = _network.RoadWidthPerLane;

            foreach (var incomingSeg in intersection.IncomingSegments)
            {
                List<Lane> incomingLanes = GetIncomingLanes(incomingSeg, center);

                foreach (var outgoingSeg in intersection.OutgoingSegments)
                {
                    if (incomingSeg == outgoingSeg) continue;

                    List<Lane> outgoingLanes = GetOutgoingLanes(outgoingSeg, center);

                    for (int i = 0; i < Mathf.Min(incomingLanes.Count, outgoingLanes.Count); i++)
                    {
                        Lane fromLane = incomingLanes[i];
                        Lane toLane = outgoingLanes[i];

                        TurnDirection direction = CalculateTurnDirection(fromLane, toLane, center.Position);

                        TurnConnection turn = new TurnConnection
                        {
                            FromLane = fromLane,
                            ToLane = toLane,
                            Direction = direction
                        };

                        GenerateBezierCurve(turn, center.Position, roadWidth);

                        intersection.TurnConnections.Add(turn);
                    }
                }
            }
        }

        private List<Lane> GetIncomingLanes(RoadSegment segment, RoadNode node)
        {
            List<Lane> lanes = new List<Lane>();

            if (segment.EndNode == node)
            {
                lanes.AddRange(segment.ForwardLanes);
            }
            if (segment.StartNode == node && !segment.OneWay)
            {
                lanes.AddRange(segment.BackwardLanes);
            }

            return lanes;
        }

        private List<Lane> GetOutgoingLanes(RoadSegment segment, RoadNode node)
        {
            List<Lane> lanes = new List<Lane>();

            if (segment.StartNode == node)
            {
                lanes.AddRange(segment.ForwardLanes);
            }
            if (segment.EndNode == node && !segment.OneWay)
            {
                lanes.AddRange(segment.BackwardLanes);
            }

            return lanes;
        }

        private TurnDirection CalculateTurnDirection(Lane fromLane, Lane toLane, Vector3 center)
        {
            Vector3 incomingDir = fromLane.Direction;
            Vector3 outgoingDir = toLane.Direction;

            float cross = Vector3.Cross(incomingDir, outgoingDir).y;
            float dot = Vector3.Dot(incomingDir, outgoingDir);

            if (dot > 0.7f)
            {
                return TurnDirection.Straight;
            }
            else if (cross > 0)
            {
                return TurnDirection.Left;
            }
            else
            {
                return TurnDirection.Right;
            }
        }

        private void GenerateBezierCurve(TurnConnection turn, Vector3 center, float roadWidth)
        {
            Vector3 startPoint = turn.FromLane.EndPosition;
            Vector3 endPoint = turn.ToLane.StartPosition;
            Vector3 incomingDir = turn.FromLane.Direction;
            Vector3 outgoingDir = turn.ToLane.Direction;

            float curveDistance = Mathf.Min(roadWidth * 3f, Vector3.Distance(startPoint, endPoint) * 0.5f);

            Vector3 controlPoint1 = startPoint + incomingDir * curveDistance;
            Vector3 controlPoint2 = endPoint - outgoingDir * curveDistance;

            int segmentCount = 8;
            turn.CurvePoints.Clear();

            for (int i = 0; i <= segmentCount; i++)
            {
                float t = i / (float)segmentCount;
                Vector3 point = CalculateCubicBezier(t, startPoint, controlPoint1, controlPoint2, endPoint);
                turn.CurvePoints.Add(point);
            }

            turn.Length = CalculateCurveLength(turn.CurvePoints);
        }

        private Vector3 CalculateCubicBezier(float t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
        {
            float u = 1 - t;
            float tt = t * t;
            float uu = u * u;
            float uuu = uu * u;
            float ttt = tt * t;

            return uuu * p0 + 3 * uu * t * p1 + 3 * u * tt * p2 + ttt * p3;
        }

        private float CalculateCurveLength(List<Vector3> points)
        {
            float length = 0f;
            for (int i = 1; i < points.Count; i++)
            {
                length += Vector3.Distance(points[i - 1], points[i]);
            }
            return length;
        }
    }
}

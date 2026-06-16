using System.Collections.Generic;
using UnityEngine;

namespace TrafficSimulator.Core
{
    public class RoadNode
    {
        public long Id;
        public Vector3 Position;
        public List<RoadSegment> ConnectedSegments = new List<RoadSegment>();
        public bool IsIntersection;
        public bool HasTrafficLight;
        public TrafficLight TrafficLight;
    }

    public class Lane
    {
        public int Index;
        public RoadSegment Segment;
        public Vector3 StartPosition;
        public Vector3 EndPosition;
        public Vector3 Direction;
        public float Length;
        public bool IsForward;
    }

    public class RoadSegment
    {
        public long Id;
        public RoadNode StartNode;
        public RoadNode EndNode;
        public List<Lane> ForwardLanes = new List<Lane>();
        public List<Lane> BackwardLanes = new List<Lane>();
        public float Length;
        public float SpeedLimit;
        public string RoadType;
        public int LaneCount;
        public bool OneWay;
        public Vector3 Direction;
    }

    public class Intersection
    {
        public RoadNode CenterNode;
        public List<RoadSegment> IncomingSegments = new List<RoadSegment>();
        public List<RoadSegment> OutgoingSegments = new List<RoadSegment>();
        public List<TurnConnection> TurnConnections = new List<TurnConnection>();
        public bool HasTrafficLight;
        public TrafficLight TrafficLight;
    }

    public class TurnConnection
    {
        public Lane FromLane;
        public Lane ToLane;
        public List<Vector3> CurvePoints = new List<Vector3>();
        public float Length;
        public TurnDirection Direction;
    }

    public enum TurnDirection
    {
        Left,
        Straight,
        Right
    }

    public class RoadNetwork
    {
        public Dictionary<long, RoadNode> Nodes = new Dictionary<long, RoadNode>();
        public List<RoadSegment> Segments = new List<RoadSegment>();
        public List<Intersection> Intersections = new List<Intersection>();
        public List<Lane> AllLanes = new List<Lane>();

        public float RoadWidthPerLane = 3.5f;
        public float LaneMarkingWidth = 0.15f;
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace TrafficSimulator.Core
{
    public class OSMNode
    {
        public long Id;
        public float Latitude;
        public float Longitude;
        public Vector3 WorldPosition;
        public Dictionary<string, string> Tags = new Dictionary<string, string>();
    }

    public class OSMWay
    {
        public long Id;
        public List<long> NodeIds = new List<long>();
        public Dictionary<string, string> Tags = new Dictionary<string, string>();
        public bool IsHighway;
        public string HighwayType;
        public int Lanes = 1;
        public float MaxSpeed = 50f;
        public bool OneWay;
        public string Name;
    }

    public class OSMData
    {
        public Dictionary<long, OSMNode> Nodes = new Dictionary<long, OSMNode>();
        public List<OSMWay> Ways = new List<OSMWay>();
        public float MinLat;
        public float MaxLat;
        public float MinLon;
        public float MaxLon;
    }
}

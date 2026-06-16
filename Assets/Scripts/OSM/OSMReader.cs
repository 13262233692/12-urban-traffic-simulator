using System.Collections.Generic;
using System.IO;
using System.Xml;
using UnityEngine;
using TrafficSimulator.Core;

namespace TrafficSimulator.OSM
{
    public class OSMReader
    {
        private float _centerLat;
        private float _centerLon;
        private float _scale = 1f;

        public OSMData ParseOSMFile(string filePath, float scale = 100f)
        {
            _scale = scale;
            OSMData osmData = new OSMData();

            if (!File.Exists(filePath))
            {
                Debug.LogError($"OSM file not found: {filePath}");
                return osmData;
            }

            XmlDocument doc = new XmlDocument();
            doc.Load(filePath);

            XmlNodeList nodeNodes = doc.SelectNodes("//node");
            XmlNodeList wayNodes = doc.SelectNodes("//way");
            XmlNodeList boundsNode = doc.SelectNodes("//bounds");

            if (boundsNode.Count > 0)
            {
                XmlElement bounds = boundsNode[0] as XmlElement;
                osmData.MinLat = float.Parse(bounds.GetAttribute("minlat"), System.Globalization.CultureInfo.InvariantCulture);
                osmData.MaxLat = float.Parse(bounds.GetAttribute("maxlat"), System.Globalization.CultureInfo.InvariantCulture);
                osmData.MinLon = float.Parse(bounds.GetAttribute("minlon"), System.Globalization.CultureInfo.InvariantCulture);
                osmData.MaxLon = float.Parse(bounds.GetAttribute("maxlon"), System.Globalization.CultureInfo.InvariantCulture);

                _centerLat = (osmData.MinLat + osmData.MaxLat) * 0.5f;
                _centerLon = (osmData.MinLon + osmData.MaxLon) * 0.5f;
            }

            foreach (XmlNode nodeNode in nodeNodes)
            {
                OSMNode osmNode = ParseNode(nodeNode);
                osmData.Nodes[osmNode.Id] = osmNode;

                if (boundsNode.Count == 0)
                {
                    if (osmNode.Latitude < osmData.MinLat) osmData.MinLat = osmNode.Latitude;
                    if (osmNode.Latitude > osmData.MaxLat) osmData.MaxLat = osmNode.Latitude;
                    if (osmNode.Longitude < osmData.MinLon) osmData.MinLon = osmNode.Longitude;
                    if (osmNode.Longitude > osmData.MaxLon) osmData.MaxLon = osmNode.Longitude;
                }
            }

            if (boundsNode.Count == 0)
            {
                _centerLat = (osmData.MinLat + osmData.MaxLat) * 0.5f;
                _centerLon = (osmData.MinLon + osmData.MaxLon) * 0.5f;
            }

            foreach (var kvp in osmData.Nodes)
            {
                kvp.Value.WorldPosition = LatLonToWorld(kvp.Value.Latitude, kvp.Value.Longitude);
            }

            foreach (XmlNode wayNode in wayNodes)
            {
                OSMWay osmWay = ParseWay(wayNode);
                if (osmWay.IsHighway)
                {
                    osmData.Ways.Add(osmWay);
                }
            }

            Debug.Log($"OSM parsing complete: {osmData.Nodes.Count} nodes, {osmData.Ways.Count} highways");
            return osmData;
        }

        private OSMNode ParseNode(XmlNode nodeNode)
        {
            OSMNode node = new OSMNode();
            XmlElement element = nodeNode as XmlElement;

            node.Id = long.Parse(element.GetAttribute("id"));
            node.Latitude = float.Parse(element.GetAttribute("lat"), System.Globalization.CultureInfo.InvariantCulture);
            node.Longitude = float.Parse(element.GetAttribute("lon"), System.Globalization.CultureInfo.InvariantCulture);

            XmlNodeList tagNodes = nodeNode.SelectNodes("tag");
            foreach (XmlNode tagNode in tagNodes)
            {
                XmlElement tagElement = tagNode as XmlElement;
                string key = tagElement.GetAttribute("k");
                string value = tagElement.GetAttribute("v");
                node.Tags[key] = value;
            }

            return node;
        }

        private OSMWay ParseWay(XmlNode wayNode)
        {
            OSMWay way = new OSMWay();
            XmlElement element = wayNode as XmlElement;

            way.Id = long.Parse(element.GetAttribute("id"));

            XmlNodeList ndNodes = wayNode.SelectNodes("nd");
            foreach (XmlNode ndNode in ndNodes)
            {
                XmlElement ndElement = ndNode as XmlElement;
                long refId = long.Parse(ndElement.GetAttribute("ref"));
                way.NodeIds.Add(refId);
            }

            XmlNodeList tagNodes = wayNode.SelectNodes("tag");
            foreach (XmlNode tagNode in tagNodes)
            {
                XmlElement tagElement = tagNode as XmlElement;
                string key = tagElement.GetAttribute("k");
                string value = tagElement.GetAttribute("v");
                way.Tags[key] = value;

                switch (key)
                {
                    case "highway":
                        way.IsHighway = IsValidHighwayType(value);
                        way.HighwayType = value;
                        break;
                    case "lanes":
                        int lanes;
                        if (int.TryParse(value, out lanes))
                        {
                            way.Lanes = lanes;
                        }
                        break;
                    case "maxspeed":
                        float maxSpeed;
                        if (float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out maxSpeed))
                        {
                            way.MaxSpeed = maxSpeed / 3.6f;
                        }
                        break;
                    case "oneway":
                        way.OneWay = value == "yes";
                        break;
                    case "name":
                        way.Name = value;
                        break;
                }
            }

            if (way.IsHighway && way.Lanes == 0)
            {
                way.Lanes = GetDefaultLanes(way.HighwayType);
            }

            if (way.IsHighway && way.MaxSpeed <= 0)
            {
                way.MaxSpeed = GetDefaultMaxSpeed(way.HighwayType);
            }

            return way;
        }

        private bool IsValidHighwayType(string type)
        {
            string[] validTypes = { "motorway", "trunk", "primary", "secondary", "tertiary", 
                                    "unclassified", "residential", "living_street", "service",
                                    "motorway_link", "trunk_link", "primary_link", "secondary_link", "tertiary_link" };
            return System.Array.Exists(validTypes, t => t == type);
        }

        private int GetDefaultLanes(string highwayType)
        {
            switch (highwayType)
            {
                case "motorway": return 4;
                case "trunk": return 4;
                case "primary": return 2;
                case "secondary": return 2;
                case "tertiary": return 2;
                default: return 1;
            }
        }

        private float GetDefaultMaxSpeed(string highwayType)
        {
            switch (highwayType)
            {
                case "motorway": return 120f / 3.6f;
                case "trunk": return 100f / 3.6f;
                case "primary": return 80f / 3.6f;
                case "secondary": return 60f / 3.6f;
                case "tertiary": return 50f / 3.6f;
                case "residential": return 30f / 3.6f;
                default: return 50f / 3.6f;
            }
        }

        private Vector3 LatLonToWorld(float lat, float lon)
        {
            float dLat = lat - _centerLat;
            float dLon = lon - _centerLon;

            float metersPerDegreeLat = 111320f;
            float metersPerDegreeLon = 111320f * Mathf.Cos(_centerLat * Mathf.Deg2Rad);

            float x = dLon * metersPerDegreeLon * _scale / 100f;
            float z = dLat * metersPerDegreeLat * _scale / 100f;

            return new Vector3(x, 0f, z);
        }
    }
}

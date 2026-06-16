using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.Core;

namespace TrafficSimulator.Traffic
{
    public class TrafficLightManager
    {
        private RoadNetwork _network;
        private List<TrafficLight> _trafficLights = new List<TrafficLight>();
        private GameObject _trafficLightParent;
        private Material _greenMaterial;
        private Material _yellowMaterial;
        private Material _redMaterial;

        public TrafficLightManager(RoadNetwork network, GameObject parent, 
                                   Material greenMat, Material yellowMat, Material redMat)
        {
            _network = network;
            _trafficLightParent = parent;
            _greenMaterial = greenMat;
            _yellowMaterial = yellowMat;
            _redMaterial = redMat;
        }

        public void InitializeTrafficLights()
        {
            int lightId = 0;

            foreach (var intersection in _network.Intersections)
            {
                if (intersection.IncomingSegments.Count < 2) continue;

                TrafficLight trafficLight = new TrafficLight
                {
                    Id = lightId++,
                    Position = intersection.CenterNode.Position,
                    CurrentState = LightState.Green
                };

                CreateTrafficLightPhases(trafficLight, intersection);

                _trafficLights.Add(trafficLight);
                intersection.TrafficLight = trafficLight;
                intersection.HasTrafficLight = true;
                intersection.CenterNode.HasTrafficLight = true;
                intersection.CenterNode.TrafficLight = trafficLight;

                CreateTrafficLightVisual(trafficLight);
            }

            Debug.Log($"Traffic lights initialized: {_trafficLights.Count}");
        }

        private void CreateTrafficLightPhases(TrafficLight trafficLight, Intersection intersection)
        {
            var incomingSegments = intersection.IncomingSegments;
            if (incomingSegments.Count < 2) return;

            List<Lane> phase1Lanes = new List<Lane>();
            List<Lane> phase2Lanes = new List<Lane>();

            for (int i = 0; i < incomingSegments.Count; i++)
            {
                var segment = incomingSegments[i];
                var lanes = GetIncomingLanesForSegment(segment, intersection.CenterNode);

                if (i % 2 == 0)
                {
                    phase1Lanes.AddRange(lanes);
                }
                else
                {
                    phase2Lanes.AddRange(lanes);
                }
            }

            TrafficLightPhase phase1 = new TrafficLightPhase
            {
                Name = "Phase1",
                Duration = 15f,
                State = LightState.Green,
                ActiveLanes = phase1Lanes
            };

            TrafficLightPhase phase2 = new TrafficLightPhase
            {
                Name = "Phase2",
                Duration = 15f,
                State = LightState.Green,
                ActiveLanes = phase2Lanes
            };

            trafficLight.Phases.Add(phase1);
            trafficLight.Phases.Add(phase2);
            trafficLight.CurrentPhaseIndex = 0;
        }

        private List<Lane> GetIncomingLanesForSegment(RoadSegment segment, RoadNode node)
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

        private void CreateTrafficLightVisual(TrafficLight trafficLight)
        {
            GameObject lightObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lightObj.name = $"TrafficLight_{trafficLight.Id}";
            lightObj.transform.SetParent(_trafficLightParent.transform, false);
            lightObj.transform.position = trafficLight.Position + Vector3.up * 3f;
            lightObj.transform.localScale = new Vector3(0.5f, 3f, 0.5f);

            Renderer renderer = lightObj.GetComponent<Renderer>();
            renderer.material = _redMaterial;

            GameObject lightBulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lightBulb.name = "LightBulb";
            lightBulb.transform.SetParent(lightObj.transform, false);
            lightBulb.transform.localPosition = new Vector3(0, 1.2f, 0.3f);
            lightBulb.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);

            Renderer bulbRenderer = lightBulb.GetComponent<Renderer>();
            bulbRenderer.material = _greenMaterial;
            bulbRenderer.material.EnableKeyword("_EMISSION");
            bulbRenderer.material.SetColor("_EmissionColor", Color.green * 2f);
        }

        public void UpdateTrafficLights(float deltaTime)
        {
            foreach (var light in _trafficLights)
            {
                LightState previousState = light.CurrentState;
                light.Update(deltaTime);

                if (previousState != light.CurrentState)
                {
                    UpdateTrafficLightVisual(light);
                }
            }
        }

        private void UpdateTrafficLightVisual(TrafficLight light)
        {
            string lightName = $"TrafficLight_{light.Id}";
            Transform lightTransform = _trafficLightParent.transform.Find(lightName);
            if (lightTransform == null) return;

            Transform bulbTransform = lightTransform.Find("LightBulb");
            if (bulbTransform == null) return;

            Renderer bulbRenderer = bulbTransform.GetComponent<Renderer>();

            switch (light.CurrentState)
            {
                case LightState.Green:
                    bulbRenderer.material = _greenMaterial;
                    bulbRenderer.material.EnableKeyword("_EMISSION");
                    bulbRenderer.material.SetColor("_EmissionColor", Color.green * 2f);
                    break;
                case LightState.Yellow:
                    bulbRenderer.material = _yellowMaterial;
                    bulbRenderer.material.EnableKeyword("_EMISSION");
                    bulbRenderer.material.SetColor("_EmissionColor", Color.yellow * 2f);
                    break;
                case LightState.Red:
                    bulbRenderer.material = _redMaterial;
                    bulbRenderer.material.EnableKeyword("_EMISSION");
                    bulbRenderer.material.SetColor("_EmissionColor", Color.red * 2f);
                    break;
            }
        }

        public List<TrafficLight> GetAllTrafficLights()
        {
            return _trafficLights;
        }
    }
}

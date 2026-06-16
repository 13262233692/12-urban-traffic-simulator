using System.Collections.Generic;
using UnityEngine;

namespace TrafficSimulator.Core
{
    public class TrafficLightPhase
    {
        public string Name;
        public float Duration;
        public List<Lane> ActiveLanes = new List<Lane>();
        public LightState State;
    }

    public enum LightState
    {
        Red,
        Yellow,
        Green
    }

    public class TrafficLight
    {
        public int Id;
        public Vector3 Position;
        public List<TrafficLightPhase> Phases = new List<TrafficLightPhase>();
        public int CurrentPhaseIndex;
        public float PhaseTimer;
        public LightState CurrentState;

        public float YellowDuration = 3f;
        public float AllRedDuration = 1f;

        public void Update(float deltaTime)
        {
            if (Phases.Count == 0) return;

            PhaseTimer += deltaTime;
            var currentPhase = Phases[CurrentPhaseIndex];
            float phaseDuration = currentPhase.Duration;

            if (PhaseTimer >= phaseDuration)
            {
                PhaseTimer = 0f;
                CurrentPhaseIndex = (CurrentPhaseIndex + 1) % Phases.Count;
                CurrentState = LightState.Green;
            }
            else if (PhaseTimer >= phaseDuration - YellowDuration - AllRedDuration)
            {
                CurrentState = LightState.Yellow;
            }
            else if (PhaseTimer >= phaseDuration - AllRedDuration)
            {
                CurrentState = LightState.Red;
            }
        }

        public bool IsLaneGreen(Lane lane)
        {
            if (Phases.Count == 0) return true;

            var currentPhase = Phases[CurrentPhaseIndex];
            return currentPhase.ActiveLanes.Contains(lane) && CurrentState == LightState.Green;
        }
    }
}

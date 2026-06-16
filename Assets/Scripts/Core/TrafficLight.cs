using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.RL;

namespace TrafficSimulator.Core
{
    public class TrafficLightPhase
    {
        public string Name;
        public float Duration;
        public List<Lane> ActiveLanes = new List<Lane>();
        public LightState State;
        public int TotalVehiclesServed;
        public float AverageGreenTime;
    }

    public enum LightState
    {
        Red,
        Yellow,
        Green
    }

    public enum SignalControlMode
    {
        FixedTiming = 0,
        QLearning = 1,
        MaxPressure = 2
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
        public float MinGreenDuration = 5f;
        public float MaxGreenDuration = 60f;
        public float ElapsedGreenTime;

        public SignalControlMode ControlMode = SignalControlMode.FixedTiming;
        public bool UseAdaptiveRL = false;

        public int TotalPhaseSwitches;
        public float TotalIdleTime;
        public float TotalCongestedTime;

        public IntersectionStats RLStats;
        public bool SwitchRequested = false;
        public int NextPhaseIndexOverride = -1;

        public void Update(float deltaTime)
        {
            if (Phases.Count == 0) return;

            if (CurrentState == LightState.Green)
            {
                ElapsedGreenTime += deltaTime;
            }

            if (ControlMode == SignalControlMode.FixedTiming)
            {
                UpdateFixedTiming(deltaTime);
            }
            else
            {
                UpdateAdaptiveMode(deltaTime);
            }
        }

        private void UpdateFixedTiming(float deltaTime)
        {
            PhaseTimer += deltaTime;
            var currentPhase = Phases[CurrentPhaseIndex];
            float phaseDuration = currentPhase.Duration;

            if (PhaseTimer >= phaseDuration)
            {
                PhaseTimer = 0f;
                CurrentPhaseIndex = (CurrentPhaseIndex + 1) % Phases.Count;
                CurrentState = LightState.Green;
                TotalPhaseSwitches++;
                ElapsedGreenTime = 0f;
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

        private void UpdateAdaptiveMode(float deltaTime)
        {
            PhaseTimer += deltaTime;

            float transitionDuration = YellowDuration + AllRedDuration;

            if (CurrentState == LightState.Green)
            {
                if (SwitchRequested && PhaseTimer >= MinGreenDuration)
                {
                    CurrentState = LightState.Yellow;
                    PhaseTimer = 0f;
                    SwitchRequested = false;
                    return;
                }

                if (PhaseTimer >= MaxGreenDuration)
                {
                    CurrentState = LightState.Yellow;
                    PhaseTimer = 0f;
                    return;
                }
            }
            else if (CurrentState == LightState.Yellow)
            {
                if (PhaseTimer >= YellowDuration)
                {
                    CurrentState = LightState.Red;
                    PhaseTimer = 0f;
                }
            }
            else if (CurrentState == LightState.Red)
            {
                if (PhaseTimer >= AllRedDuration)
                {
                    if (NextPhaseIndexOverride >= 0)
                    {
                        CurrentPhaseIndex = NextPhaseIndexOverride % Phases.Count;
                        NextPhaseIndexOverride = -1;
                    }
                    else
                    {
                        CurrentPhaseIndex = (CurrentPhaseIndex + 1) % Phases.Count;
                    }
                    CurrentState = LightState.Green;
                    PhaseTimer = 0f;
                    TotalPhaseSwitches++;
                    ElapsedGreenTime = 0f;
                }
            }
        }

        public void RequestPhaseSwitch(int nextPhase = -1)
        {
            SwitchRequested = true;
            if (nextPhase >= 0)
            {
                NextPhaseIndexOverride = nextPhase;
            }
        }

        public bool CanSwitchPhase()
        {
            return CurrentState == LightState.Green && PhaseTimer >= MinGreenDuration;
        }

        public float GetRemainingTransitionTime()
        {
            if (CurrentState == LightState.Green)
                return Mathf.Max(0, MinGreenDuration - PhaseTimer) + YellowDuration + AllRedDuration;
            if (CurrentState == LightState.Yellow)
                return YellowDuration - PhaseTimer + AllRedDuration;
            if (CurrentState == LightState.Red)
                return AllRedDuration - PhaseTimer;
            return 0f;
        }

        public bool IsLaneGreen(Lane lane)
        {
            if (Phases.Count == 0) return true;

            var currentPhase = Phases[CurrentPhaseIndex];
            return currentPhase.ActiveLanes.Contains(lane) && CurrentState == LightState.Green;
        }

        public int GetActiveLaneCount()
        {
            if (Phases.Count == 0) return 0;
            return Phases[CurrentPhaseIndex].ActiveLanes.Count;
        }
    }
}

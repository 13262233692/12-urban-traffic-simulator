using System;
using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.Core;

namespace TrafficSimulator.RL
{
    public class QLearningAgent
    {
        private Dictionary<int, float[]> _qTable;
        private Dictionary<IntersectionState, int> _stateToId;
        private List<IntersectionState> _idToState;

        private float _learningRate;
        private float _discountFactor;
        private float _explorationRate;
        private float _explorationDecay;
        private float _minExplorationRate;

        private int _actionCount;
        private int _nextStateId;

        private int _intersectionId;

        private Queue<Transition> _experienceBuffer;
        private int _bufferSize = 1000;

        public int TotalUpdates { get; private set; }
        public int ExplorationCount { get; private set; }
        public int ExploitationCount { get; private set; }
        public float CurrentExplorationRate { get { return _explorationRate; } }
        public int StateCount { get { return _idToState.Count; } }
        public int QTableEntries { get { return _qTable.Count; } }

        public event Action<int, RLAction, float, int> OnLearningUpdate;

        public QLearningAgent(int intersectionId, int actionCount = 2,
            float learningRate = 0.3f, float discountFactor = 0.95f,
            float initialExploration = 1.0f, float explorationDecay = 0.9995f,
            float minExploration = 0.05f)
        {
            _intersectionId = intersectionId;
            _actionCount = actionCount;
            _learningRate = learningRate;
            _discountFactor = discountFactor;
            _explorationRate = initialExploration;
            _explorationDecay = explorationDecay;
            _minExplorationRate = minExploration;

            _qTable = new Dictionary<int, float[]>();
            _stateToId = new Dictionary<IntersectionState, int>(new StateEqualityComparer());
            _idToState = new List<IntersectionState>();
            _experienceBuffer = new Queue<Transition>();
            _nextStateId = 0;
        }

        public int GetOrCreateStateId(IntersectionState state)
        {
            if (_stateToId.TryGetValue(state, out int existingId))
            {
                return existingId;
            }

            int newId = _nextStateId++;
            _stateToId[state] = newId;
            _idToState.Add(state);

            _qTable[newId] = new float[_actionCount];
            Array.Clear(_qTable[newId], 0, _actionCount);

            return newId;
        }

        public RLAction SelectAction(int stateId, bool training = true)
        {
            if (!_qTable.ContainsKey(stateId))
            {
                _qTable[stateId] = new float[_actionCount];
            }

            float[] qValues = _qTable[stateId];

            if (training && UnityEngine.Random.value < _explorationRate)
            {
                ExplorationCount++;
                return (RLAction)UnityEngine.Random.Range(0, _actionCount);
            }
            else
            {
                ExploitationCount++;
                return GetBestAction(qValues);
            }
        }

        private RLAction GetBestAction(float[] qValues)
        {
            int bestAction = 0;
            float bestValue = qValues[0];

            for (int i = 1; i < _actionCount; i++)
            {
                if (qValues[i] > bestValue)
                {
                    bestValue = qValues[i];
                    bestAction = i;
                }
                else if (qValues[i] == bestValue && UnityEngine.Random.value < 0.5f)
                {
                    bestAction = i;
                }
            }

            return (RLAction)bestAction;
        }

        public float[] GetQValues(int stateId)
        {
            if (_qTable.TryGetValue(stateId, out float[] values))
            {
                float[] copy = new float[values.Length];
                Array.Copy(values, copy, values.Length);
                return copy;
            }
            return new float[_actionCount];
        }

        public float GetMaxQValue(int stateId)
        {
            if (_qTable.TryGetValue(stateId, out float[] values))
            {
                float max = float.MinValue;
                for (int i = 0; i < values.Length; i++)
                {
                    if (values[i] > max) max = values[i];
                }
                return max;
            }
            return 0f;
        }

        public void UpdateQValue(int stateId, RLAction action, float reward, int nextStateId)
        {
            if (!_qTable.ContainsKey(stateId))
            {
                _qTable[stateId] = new float[_actionCount];
            }
            if (!_qTable.ContainsKey(nextStateId))
            {
                _qTable[nextStateId] = new float[_actionCount];
            }

            float currentQ = _qTable[stateId][(int)action];
            float maxNextQ = GetMaxQValue(nextStateId);

            float newQ = BellmanUpdate(currentQ, reward, maxNextQ);
            _qTable[stateId][(int)action] = newQ;

            TotalUpdates++;

            _experienceBuffer.Enqueue(new Transition
            {
                StateId = stateId,
                Action = action,
                Reward = reward,
                NextStateId = nextStateId
            });

            if (_experienceBuffer.Count > _bufferSize)
            {
                _experienceBuffer.Dequeue();
            }

            _explorationRate = Mathf.Max(
                _minExplorationRate,
                _explorationRate * _explorationDecay);

            OnLearningUpdate?.Invoke(stateId, action, reward, nextStateId);
        }

        private float BellmanUpdate(float currentQ, float reward, float maxNextQ)
        {
            return currentQ + _learningRate * (reward + _discountFactor * maxNextQ - currentQ);
        }

        public void ExperienceReplay(int batchSize = 10)
        {
            if (_experienceBuffer.Count < batchSize) return;

            List<Transition> allTransitions = new List<Transition>(_experienceBuffer);
            for (int i = 0; i < batchSize; i++)
            {
                int idx = UnityEngine.Random.Range(0, allTransitions.Count);
                Transition t = allTransitions[idx];
                UpdateQValue(t.StateId, t.Action, t.Reward, t.NextStateId);
            }
        }

        public float CalculateReward(IntersectionState prevState, IntersectionState currentState, RLAction action)
        {
            float reward = 0f;

            float avgWaitPrev = prevState.AverageWaitAllLanes;
            float avgWaitCurr = currentState.AverageWaitAllLanes;
            float totalQueuePrev = prevState.TotalVehiclesWaiting;
            float totalQueueCurr = currentState.TotalVehiclesWaiting;

            float waitTimeReduction = avgWaitPrev - avgWaitCurr;
            float queueReduction = totalQueuePrev - totalQueueCurr;

            reward += waitTimeReduction * 0.4f;
            reward += queueReduction * 0.3f;

            if (avgWaitCurr > 30f)
            {
                reward -= (avgWaitCurr - 30f) * 0.5f;
            }

            if (totalQueueCurr > 30)
            {
                reward -= (totalQueueCurr - 30) * 0.2f;
            }

            float maxWaitPrev = 0f;
            float maxWaitCurr = 0f;
            foreach (var ls in prevState.IncomingLaneStates)
                maxWaitPrev = Mathf.Max(maxWaitPrev, ls.MaxWaitTime);
            foreach (var ls in currentState.IncomingLaneStates)
                maxWaitCurr = Mathf.Max(maxWaitCurr, ls.MaxWaitTime);

            if (maxWaitCurr > 60f)
            {
                reward -= (maxWaitCurr - 60f) * 0.3f;
            }

            if (action == RLAction.Switch)
            {
                float switchPenalty = 3f;
                float phaseDuration = currentState.CurrentPhaseDuration;
                float minDuration = 5f;

                if (phaseDuration < minDuration)
                {
                    switchPenalty += (minDuration - phaseDuration) * 2f;
                }

                if (totalQueueCurr < 2)
                {
                    switchPenalty += 5f;
                }

                reward -= switchPenalty;

                int maxQueueLaneIndex = -1;
                int maxQueue = 0;
                for (int i = 0; i < currentState.IncomingLaneStates.Count; i++)
                {
                    if (currentState.IncomingLaneStates[i].QueueLength > maxQueue)
                    {
                        maxQueue = currentState.IncomingLaneStates[i].QueueLength;
                        maxQueueLaneIndex = i;
                    }
                }

                int phaseIndex = currentState.CurrentPhaseIndex;
                int lanesPerPhase = Mathf.Max(1, currentState.IncomingLaneStates.Count / 2);
                bool maxQueueInActivePhase = (maxQueueLaneIndex >= phaseIndex * lanesPerPhase)
                                           && (maxQueueLaneIndex < (phaseIndex + 1) * lanesPerPhase);

                if (maxQueue > 10 && maxQueueInActivePhase)
                {
                    reward += 8f;
                }
            }
            else
            {
                float throughputBonus = 0f;
                foreach (var ls in currentState.IncomingLaneStates)
                {
                    throughputBonus += ls.DepartedVehicles * 0.5f;
                }
                reward += throughputBonus;

                if (currentState.CurrentPhaseDuration > 45f)
                {
                    reward -= (currentState.CurrentPhaseDuration - 45f) * 0.2f;
                }
            }

            reward = Mathf.Clamp(reward, -50f, 50f);

            return reward;
        }

        public void Reset()
        {
            _qTable.Clear();
            _stateToId.Clear();
            _idToState.Clear();
            _experienceBuffer.Clear();
            _nextStateId = 0;
            TotalUpdates = 0;
            ExplorationCount = 0;
            ExploitationCount = 0;
            _explorationRate = 1.0f;
        }

        public void SetLearningRate(float rate)
        {
            _learningRate = Mathf.Clamp01(rate);
        }

        public void SetExplorationRate(float rate)
        {
            _explorationRate = Mathf.Clamp01(rate);
        }

        public string GetDebugInfo()
        {
            return $"Intersection {_intersectionId}: " +
                   $"States={_idToState.Count}, " +
                   $"Updates={TotalUpdates}, " +
                   $"Explore={ExplorationCount}, " +
                   $"Exploit={ExploitationCount}, " +
                   $"ε={_explorationRate:F3}";
        }

        private class StateEqualityComparer : IEqualityComparer<IntersectionState>
        {
            public bool Equals(IntersectionState x, IntersectionState y)
            {
                if (x.IntersectionId != y.IntersectionId) return false;
                if (x.CurrentPhaseIndex != y.CurrentPhaseIndex) return false;
                if (x.IncomingLaneStates.Count != y.IncomingLaneStates.Count) return false;

                for (int i = 0; i < x.IncomingLaneStates.Count; i++)
                {
                    var a = x.IncomingLaneStates[i];
                    var b = y.IncomingLaneStates[i];

                    if (DiscretizeQueue(a.QueueLength) != DiscretizeQueue(b.QueueLength))
                        return false;
                    if (DiscretizeWait(a.AverageWaitTime) != DiscretizeWait(b.AverageWaitTime))
                        return false;
                }

                if (DiscretizeDuration(x.CurrentPhaseDuration) != DiscretizeDuration(y.CurrentPhaseDuration))
                    return false;

                return true;
            }

            public int GetHashCode(IntersectionState obj)
            {
                int hash = obj.IntersectionId * 397;
                hash ^= obj.CurrentPhaseIndex * 97;

                for (int i = 0; i < obj.IncomingLaneStates.Count; i++)
                {
                    var ls = obj.IncomingLaneStates[i];
                    hash ^= DiscretizeQueue(ls.QueueLength) * (i + 1) * 7;
                    hash ^= DiscretizeWait(ls.AverageWaitTime) * (i + 1) * 13;
                }

                hash ^= DiscretizeDuration(obj.CurrentPhaseDuration) * 31;

                return hash;
            }

            private int DiscretizeQueue(int queue)
            {
                if (queue <= 0) return 0;
                if (queue <= 2) return 1;
                if (queue <= 5) return 2;
                if (queue <= 10) return 3;
                if (queue <= 20) return 4;
                if (queue <= 40) return 5;
                return 6;
            }

            private int DiscretizeWait(float wait)
            {
                if (wait <= 0f) return 0;
                if (wait <= 5f) return 1;
                if (wait <= 15f) return 2;
                if (wait <= 30f) return 3;
                if (wait <= 60f) return 4;
                if (wait <= 120f) return 5;
                return 6;
            }

            private int DiscretizeDuration(float duration)
            {
                if (duration <= 5f) return 0;
                if (duration <= 15f) return 1;
                if (duration <= 30f) return 2;
                if (duration <= 45f) return 3;
                if (duration <= 60f) return 4;
                return 5;
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.Optimization;

namespace TrafficSimulator.Core
{
    public class Vehicle
    {
        public int Id;
        public GameObject GameObject;
        public Transform Transform;
        public Vector3 Position;
        public Vector3 PreviousPosition;
        public Vector3 Velocity;
        public float Speed;
        public float MaxSpeed = 33.33f;
        public float Acceleration = 2.5f;
        public float Deceleration = 4.0f;
        public float ComfortableDeceleration = 1.5f;
        public float MinimumGap = 2.0f;
        public float DesiredTimeHeadway = 1.5f;
        public float Length = 4.5f;
        public float Width = 1.8f;

        public Lane CurrentLane;
        public float DistanceAlongLane;

        public Vehicle LeaderVehicle;
        public float DistanceToLeader;

        public bool IsBraking;
        public float BrakeIntensity;

        public bool HasReachedEnd;
        public Lane NextLane;
        public TurnConnection CurrentTurn;
        public float DistanceAlongTurn;

        public int GridCellX;
        public int GridCellY;

        public List<GridCell> OccupiedCells = new List<GridCell>();

        public bool InCollision;
        public int CollisionCooldownFrames;

        public Vector3 ProposedPosition;
    }
}

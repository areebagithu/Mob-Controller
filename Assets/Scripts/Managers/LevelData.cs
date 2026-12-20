using System;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Data-driven definition for each of the 5 Eco Swarm levels designed in Assignment 2.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelData", menuName = "Eco Swarm/Level Data")]
    public class LevelData : ScriptableObject
    {
        [Serializable]
        public struct GateSpec
        {
            public string labelName;
            public float x;
            public float z;
            public MultiplierGate.GateOperation operation;
            public int value;
            public bool isMoving;
            public float moveSpeed;
            public float moveRange;
        }

        [Serializable]
        public struct RestoreSpec
        {
            public float gateX;
            public float gateZ;
            public float patchX;
            public float patchZ;
            public bool opensBridgeBlocker;
        }

        [Serializable]
        public struct BlockerSpec
        {
            public string blockerName;
            public float x;
            public float z;
            public float width;
            public float depth;
            public bool isMoving;
            public float moveSpeed;
            public float moveRange;
            public bool openedByRestore;
            public BlockerObstacle.ObstacleCategory category;
            public int maxHealth;
            public int requiredCrowdSize;
        }

        [Serializable]
        public struct PickupSpec
        {
            public string labelName;
            public float x;
            public float z;
            public UnitAgent.GuardianType guardianType;
            public int count;
        }

        public enum HazardKind
        {
            RiverCurrent = 0,
            FactoryPress = 1,
            ToxicPool = 2
        }

        [Serializable]
        public struct HazardSpec
        {
            public string hazardName;
            public HazardKind kind;
            public float x;
            public float z;
            public float width;
            public float depth;
            [Tooltip("RiverCurrent: sideways push speed (negative = push left). FactoryPress: seconds between slams. ToxicPool: damage ticks per second.")]
            public float strength;
            [Tooltip("FactoryPress: start offset in seconds, so two presses can slam in turn.")]
            public float phase;
        }

        [Serializable]
        public struct PipeSpec
        {
            public string pipeName;
            public float entryX;
            public float entryZ;
            public float exitX;
            public float exitZ;
            [Tooltip("How many guardians come out for each one that goes in (2 = doubles).")]
            public int multiplier;
            [Tooltip("Seconds a guardian spends inside the pipe.")]
            public float travelTime;
        }

        [Serializable]
        public struct EnergyPickupSpec
        {
            public string labelName;
            public float x;
            public float z;
            public int energyAmount;
        }

        [Header("Identity & Visuals")]
        public int levelIndex = 1;
        public string levelName = "Dry Meadow";
        public string goalSummary = "Capture the pollution outpost";
        public Color groundColor = new Color(0.76f, 0.71f, 0.54f);
        public Color skyColor = new Color(0.70f, 0.86f, 0.94f);
        public Color curbBorderColor = new Color(0.68f, 0.67f, 0.63f);
        public Color enemyBaseTint = new Color(0f, 0f, 0f, 0f);
        public Color sunColor = new Color(1.0f, 0.95f, 0.84f);
        public float sunIntensity = 1.55f;
        public Color ambientTint = new Color(0.62f, 0.68f, 0.72f);
        public Color fogColor = new Color(0.72f, 0.86f, 0.92f);
        public float fogDensity = 0.008f;

        [Header("Difficulty & Rewards")]
        public int enemyBaseMaxHP = 35;
        public float initialEnemyDelay = 1.4f;
        public float enemySpawnInterval = 2.6f;
        public int enemyWaveSize = 3;
        public int targetTimeSeconds = 60;
        public int threeStarTimeSeconds = 45;
        public int winEnergyReward = 45;
        public int loseParticipationEnergy = 10;

        [Header("Boss Shield & Twin Outposts (Levels 4-5)")]
        public bool hasBossShield = false;
        public float bossShieldDuration = 8f;
        public float bossShieldCooldown = 10f;
        public bool enableTwinOutposts = false;
        public int outpostMaxHP = 18;
        public float outpostZ = 9.9f;
        public float outpostSpawnInterval = 4.6f;
        public int outpostWaveSize = 1;

        [Header("Enemy Mix (share of each wave that is not a basic swordsman)")]
        [Range(0f, 1f)] public float archerShare = 0f;
        [Range(0f, 1f)] public float heavyShare = 0f;
        [Tooltip("Spawns an Enemy Boss Mob every N waves (0 disables periodic boss spawns).")]
        public int bossWaveInterval = 0;
        [Tooltip("Spawns the Smog Titan boss unit once when the enemy base drops to 50% HP.")]
        public bool bossAtHalfHealth = false;
        public int bossHP = 40;

        [Header("Level Layout")]
        public List<GateSpec> multiplierGates = new List<GateSpec>();
        public List<RestoreSpec> restorationGates = new List<RestoreSpec>();
        public List<BlockerSpec> blockers = new List<BlockerSpec>();
        public List<PickupSpec> soldierPickups = new List<PickupSpec>();
        public List<EnergyPickupSpec> energyPickups = new List<EnergyPickupSpec>();
        public List<HazardSpec> hazards = new List<HazardSpec>();
        public List<PipeSpec> pipes = new List<PipeSpec>();
    }
}

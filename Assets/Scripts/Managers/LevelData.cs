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

        [Header("Level Layout")]
        public List<GateSpec> multiplierGates = new List<GateSpec>();
        public List<RestoreSpec> restorationGates = new List<RestoreSpec>();
        public List<BlockerSpec> blockers = new List<BlockerSpec>();
        public List<PickupSpec> soldierPickups = new List<PickupSpec>();
    }
}

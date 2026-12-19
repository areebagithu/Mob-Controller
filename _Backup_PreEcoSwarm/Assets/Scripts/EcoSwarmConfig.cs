using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Central data-driven configuration asset for Eco Swarm: Nature's Comeback.
    /// Exposes all tunable gameplay numbers in the Inspector (no magic numbers in code).
    /// </summary>
    [CreateAssetMenu(fileName = "EcoSwarmConfig", menuName = "Eco Swarm/Game Config")]
    public class EcoSwarmConfig : ScriptableObject
    {
        [Header("Cannon Controls & Spawning")]
        [Tooltip("Horizontal steering speed for keyboard and velocity cap for pointer drag.")]
        public float cannonMoveSpeed = 14f;

        [Tooltip("Maximum distance the cannon can move left or right from center.")]
        public float cannonHorizontalLimit = 4.5f;

        [Tooltip("Pointer drag pixels-to-world sensitivity.")]
        public float dragSensitivity = 0.018f;

        [Tooltip("Friendly guardians launched per second while holding fire.")]
        public float launchRate = 4f;

        [Tooltip("Small horizontal randomness on spawn so streams look organic.")]
        public float spawnJitterX = 0.14f;

        [Header("Unit Movement & Combat")]
        [Tooltip("Forward movement speed of friendly guardians.")]
        public float guardianSpeed = 6.5f;

        [Tooltip("Forward movement speed of enemy polluters.")]
        public float enemySpeed = 4.0f;

        [Tooltip("Damage dealt to Enemy Base per guardian that reaches it.")]
        public int guardianDamageToBase = 1;

        [Tooltip("Damage dealt to Player Defense Line per enemy that breaches it.")]
        public int enemyDamageToPlayer = 1;

        [Tooltip("Maximum X coordinate inside the battlefield lane.")]
        public float laneBoundaryX = 5.2f;

        [Header("Enemy Wave Spawner")]
        [Tooltip("Seconds before the first enemy wave spawns.")]
        public float initialEnemyDelay = 1.2f;

        [Tooltip("Seconds between enemy wave spawns.")]
        public float enemySpawnInterval = 2.6f;

        [Tooltip("Number of enemy units spawned per wave.")]
        public int enemyWaveSize = 3;

        [Tooltip("Horizontal spread width for enemy wave spawning.")]
        public float enemyWaveSpreadX = 3.2f;

        [Header("Base Health")]
        [Tooltip("Starting hit points of the Enemy Polluter Base.")]
        public int enemyBaseMaxHP = 40;

        [Tooltip("Starting hit points of the Player Defense Line.")]
        public int playerBaseMaxHP = 5;

        [Header("Eco Swarm Twist — Restoration & Energy")]
        [Tooltip("Friendly guardians absorbed by a RESTORE gate to heal a polluted patch.")]
        public int restoreRequiredUnits = 10;

        [Tooltip("Bonus cleansing energy awarded when a polluted patch is restored.")]
        public int restoreBonusEnergy = 20;

        [Tooltip("Energy gained for each enemy unit defeated in a clash.")]
        public int energyPerEnemyDefeated = 2;

        [Tooltip("Base energy reward for capturing the Enemy Base.")]
        public int energyPerWin = 60;

        [Header("Object Pooling")]
        [Tooltip("Pre-warmed pool capacity per unit team.")]
        public int initialPoolSizePerTeam = 80;

        [Header("Game Feel & Feedback")]
        [Tooltip("Duration of camera shake on impacts.")]
        public float cameraShakeDuration = 0.14f;

        [Tooltip("World-space intensity of camera shake.")]
        public float cameraShakeIntensity = 0.16f;

        [Tooltip("Duration of hit color flash on bases and gates.")]
        public float hitFlashDuration = 0.08f;

        [Tooltip("Master volume for procedural sound effects.")]
        [Range(0f, 1f)]
        public float audioVolume = 0.45f;
    }
}

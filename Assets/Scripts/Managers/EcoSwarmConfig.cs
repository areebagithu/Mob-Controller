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

        [Header("Special Nature Guardians (Gradual Introduction)")]
        [Tooltip("Shot number when the first special guardian begins appearing.")]
        public int specialGuardianStartShot = 5;

        [Tooltip("Spawn a special guardian (Rock -> Water -> Vine) every N shots after start.")]
        public int specialGuardianCadence = 4;

        [Tooltip("Speed multiplier for Rock Guardians (slightly slower).")]
        public float rockSpeedMultiplier = 0.78f;

        [Tooltip("Bonus HP and Base Damage for Rock Guardians.")]
        public int rockBonusHP = 2;
        public int rockBonusDamage = 1;

        [Tooltip("Speed multiplier for Water Guardians.")]
        public float waterSpeedMultiplier = 1.08f;

        [Tooltip("Speed multiplier applied to enemies snared by a Vine Guardian.")]
        public float vineSlowMultiplier = 0.42f;

        [Tooltip("Duration in seconds of Vine Guardian enemy slow.")]
        public float vineSlowDuration = 3.0f;

        [Tooltip("Radius in meters of Vine Guardian slow pulse on collision.")]
        public float vineSlowRadius = 2.4f;

        [Header("Player-Chosen Guardian Types")]
        [Tooltip("When true, the player picks Rock/Water/Vine with the guardian buttons (keys 1-4). When false, the old automatic cycle is used.")]
        public bool playerChoosesGuardianType = true;

        [Tooltip("Seconds for each special guardian button to recharge.")]
        public float rockRechargeSeconds = 6f;
        public float waterRechargeSeconds = 4f;
        public float vineRechargeSeconds = 5f;

        [Tooltip("How many shots of the chosen special type one charge gives.")]
        public int specialShotsPerCharge = 5;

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

        [Header("Object Pooling & Crowd Management")]
        [Tooltip("Pre-warmed pool capacity per unit team.")]
        public int initialPoolSizePerTeam = 80;

        [Tooltip("Maximum active friendly crowd characters allowed for smooth performance.")]
        public int maxCrowdSize = 120;

        [Tooltip("How strongly trailing friendly units follow the cannon's horizontal lane position.")]
        public float crowdFollowStrength = 3.8f;

        [Tooltip("Minimum comfortable spacing between neighboring crowd units.")]
        public float separationRadius = 0.78f;

        [Tooltip("Lateral push strength preventing crowd units from overlapping.")]
        public float separationStrength = 5.2f;

        [Tooltip("Forward probe distance to steer smoothly around solid barriers.")]
        public float obstacleAvoidDistance = 2.1f;

        [Tooltip("Lateral steer speed when routing around solid obstacles.")]
        public float obstacleAvoidStrength = 9.0f;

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

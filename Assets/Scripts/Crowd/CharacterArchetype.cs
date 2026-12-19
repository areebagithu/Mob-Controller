using UnityEngine;

namespace EcoSwarm
{
    public enum FactionSide
    {
        Friendly,
        Enemy
    }

    public enum CharacterRoleClass
    {
        // Friendly medieval roster
        BasicSwordsman,
        Archer,
        HeavyKnight,
        Spearman,
        RoyalGuard,
        SpecialWarrior,

        // Enemy medieval roster
        EnemySwordsman,
        EnemyArcher,
        EnemyHeavySoldier,
        EnemyCommander,
        FinalBoss
    }

    /// <summary>
    /// Data-driven unit definition supporting distinct medieval fantasy roles,
    /// movement speeds, collider sizing, ranged/melee reach, and command auras.
    /// </summary>
    [CreateAssetMenu(fileName = "CharacterArchetype", menuName = "Eco Swarm/Character Archetype")]
    public class CharacterArchetype : ScriptableObject
    {
        [Header("Identification")]
        public FactionSide faction = FactionSide.Friendly;
        public CharacterRoleClass roleClass = CharacterRoleClass.BasicSwordsman;
        public string displayName = "Basic Swordsman";
        public Color factionAccentColor = new Color(0.22f, 0.56f, 0.94f);
        public bool requiresExternalHumanoidModel = true;

        [Header("Combat & Movement Stats")]
        public int maxHP = 2;
        public int attackDamage = 1;
        public float moveSpeed = 6.2f;
        public float runSpeedThreshold = 5.5f;
        public float attackRange = 1.1f;
        public float attackCooldown = 0.85f;
        public bool isBoss = false;

        [Header("Aura / Special Role Support")]
        [Tooltip("Bonus damage multiplier or slow/support aura radius (>0 enables aura).")]
        public float commandAuraRadius = 0f;
        public float commandSpeedBoost = 1.0f;

        [Header("Collider & Scale Tuning")]
        public float colliderRadius = 0.42f;
        public float colliderHeight = 1.75f;
        public float unitScale = 1.0f;
    }
}

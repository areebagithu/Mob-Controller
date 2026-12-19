using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Dedicated faction & class identification system for separating Friendly and Enemy characters
    /// across physics layers, combat targeting, command auras, and UI indicators.
    /// </summary>
    public class UnitIdentity : MonoBehaviour
    {
        [SerializeField] private FactionSide faction = FactionSide.Friendly;
        [SerializeField] private CharacterRoleClass roleClass = CharacterRoleClass.BasicSwordsman;
        [SerializeField] private CharacterArchetype archetype;

        public FactionSide Faction => archetype != null ? archetype.faction : faction;
        public CharacterRoleClass RoleClass => archetype != null ? archetype.roleClass : roleClass;
        public CharacterArchetype Archetype => archetype;

        public bool IsFriendly => Faction == FactionSide.Friendly;
        public bool IsEnemy => Faction == FactionSide.Enemy;
        public bool IsRanged => archetype != null && archetype.attackRange > 2.4f;
        public bool IsBoss => archetype != null && archetype.isBoss;

        public string DisplayTitle => archetype != null ? archetype.displayName : roleClass.ToString();

        public void Configure(CharacterArchetype data)
        {
            archetype = data;
            if (data != null)
            {
                faction = data.faction;
                roleClass = data.roleClass;
            }
            ApplyLayerFromFaction();
        }

        public void ApplyLayerFromFaction()
        {
            string targetLayerName = IsFriendly ? "FriendlyUnit" : "EnemyUnit";
            int layer = LayerMask.NameToLayer(targetLayerName);
            if (layer >= 0)
            {
                gameObject.layer = layer;
            }
        }

        public bool IsHostileTo(UnitIdentity other)
        {
            return other != null && other.Faction != Faction;
        }
    }
}

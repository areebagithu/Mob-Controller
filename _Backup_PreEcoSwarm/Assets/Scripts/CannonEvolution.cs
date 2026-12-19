using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Updates the visible 3D cannon model through three distinct evolution tiers
    /// as the player buys upgrades in the Shop.
    /// </summary>
    public class CannonEvolution : MonoBehaviour
    {
        [Header("Evolution Tier Parts")]
        [SerializeField] private GameObject tier1SingleBarrel;
        [SerializeField] private GameObject tier2TwinBarrels;
        [SerializeField] private GameObject tier3TitanCrest;

        [Header("Tier Thresholds (Total Upgrade Levels)")]
        [SerializeField] private int tier2Threshold = 3;
        [SerializeField] private int tier3Threshold = 7;

        public int CurrentTier { get; private set; } = 1;

        public string GetTierDisplayName(int totalUpgradeLevel)
        {
            if (totalUpgradeLevel >= tier3Threshold) return "Tier 3: Elder Grove Titan";
            if (totalUpgradeLevel >= tier2Threshold) return "Tier 2: Twin-Vine Cannon";
            return "Tier 1: Sprout Launcher";
        }

        public bool IsChampionUnlocked(int totalUpgradeLevel) => totalUpgradeLevel >= tier3Threshold;

        /// <summary>
        /// Toggles visible cannon geometry according to total purchased upgrade levels.
        /// </summary>
        public void ApplyEvolution(int totalUpgradeLevel)
        {
            if (totalUpgradeLevel >= tier3Threshold)
            {
                CurrentTier = 3;
            }
            else if (totalUpgradeLevel >= tier2Threshold)
            {
                CurrentTier = 2;
            }
            else
            {
                CurrentTier = 1;
            }

            if (tier1SingleBarrel != null) tier1SingleBarrel.SetActive(CurrentTier == 1);
            if (tier2TwinBarrels != null) tier2TwinBarrels.SetActive(CurrentTier >= 2);
            if (tier3TitanCrest != null) tier3TitanCrest.SetActive(CurrentTier >= 3);
        }
    }
}

using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// ScriptableObject defining one meta-progression upgrade with exponential cost growth.
    /// Balance upgrades by editing assets in the Inspector rather than hardcoding numbers.
    /// </summary>
    [CreateAssetMenu(fileName = "UpgradeData", menuName = "Eco Swarm/Upgrade Data")]
    public class UpgradeData : ScriptableObject
    {
        public string upgradeId = "fire_rate";
        public string upgradeName = "Cannon Fire Rate";
        [TextArea] public string description = "Increases guardian launch rate.";
        public int baseCost = 50;
        public float costGrowth = 1.5f;
        public float valuePerLevel = 1f;
        public int maxLevel = 6;

        /// <summary>
        /// Exponential cost curve: baseCost * costGrowth^currentLevel.
        /// </summary>
        public int CostAt(int currentLevel)
        {
            if (currentLevel >= maxLevel)
            {
                return 0;
            }

            return Mathf.RoundToInt(baseCost * Mathf.Pow(costGrowth, currentLevel));
        }

        public float ValueAt(int currentLevel)
        {
            return valuePerLevel * Mathf.Clamp(currentLevel, 0, maxLevel);
        }
    }
}

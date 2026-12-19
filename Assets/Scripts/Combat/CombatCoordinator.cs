using System.Collections.Generic;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Central zero-allocation combat target coordinator. Maintains active Friendly & Enemy
    /// combatant lists and load-balances target selection so crowds split into simultaneous fights
    /// rather than unnecessarily swarming a single target.
    /// </summary>
    public class CombatCoordinator : MonoBehaviour
    {
        private readonly List<UnitAgent> _friendlies = new List<UnitAgent>(140);
        private readonly List<UnitAgent> _enemies = new List<UnitAgent>(100);

        public static CombatCoordinator Instance { get; private set; }

        public int FriendlyCount => _friendlies.Count;
        public int EnemyCount => _enemies.Count;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Register(UnitAgent unit)
        {
            if (unit == null || unit.CombatIndex >= 0) return;
            List<UnitAgent> list = unit.UnitTeam == UnitAgent.Team.Friendly ? _friendlies : _enemies;
            unit.CombatIndex = list.Count;
            unit.CombatListTeam = unit.UnitTeam;
            list.Add(unit);
        }

        public void Unregister(UnitAgent unit)
        {
            if (unit == null || unit.CombatIndex < 0) return;
            List<UnitAgent> list = unit.CombatListTeam == UnitAgent.Team.Friendly ? _friendlies : _enemies;
            int idx = unit.CombatIndex;
            if (idx < 0 || idx >= list.Count || list[idx] != unit)
            {
                unit.CombatIndex = -1;
                return;
            }

            int last = list.Count - 1;
            UnitAgent tail = list[last];
            list[idx] = tail;
            tail.CombatIndex = idx;
            list.RemoveAt(last);
            unit.CombatIndex = -1;
        }

        public void ClearAll()
        {
            for (int i = 0; i < _friendlies.Count; i++)
            {
                if (_friendlies[i] != null) _friendlies[i].CombatIndex = -1;
            }
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i] != null) _enemies[i].CombatIndex = -1;
            }
            _friendlies.Clear();
            _enemies.Clear();
        }

        /// <summary>
        /// Selects an appropriate hostile target within detectionRange, penalizing already-crowded
        /// targets so multiple soldiers fight simultaneously across the frontline.
        /// </summary>
        public UnitAgent AcquireTarget(UnitAgent seeker, float detectionRange, UnitAgent currentTarget)
        {
            if (seeker == null || seeker.IsConsumed || seeker.IsDying) return null;

            Vector3 seekerPos = seeker.CachedPosition;
            float maxRangeSq = detectionRange * detectionRange;
            float stickyRangeSq = maxRangeSq * 1.45f;

            // Keep sticky target if still valid & reasonably close
            bool currentValid = IsTargetValid(seeker, currentTarget, stickyRangeSq);
            if (currentValid)
            {
                float curDistSq = SqrDistXZ(seekerPos, currentTarget.CachedPosition);
                if (curDistSq <= 2.4f * 2.4f || currentTarget.TargetedByCount <= 2)
                {
                    return currentTarget;
                }
            }

            List<UnitAgent> candidates = seeker.UnitTeam == UnitAgent.Team.Friendly ? _enemies : _friendlies;
            UnitAgent best = currentValid ? currentTarget : null;
            float bestScore = best != null
                ? SqrDistXZ(seekerPos, best.CachedPosition) + (Mathf.Max(0, best.TargetedByCount - 1) * 3.0f)
                : float.MaxValue;

            for (int i = 0; i < candidates.Count; i++)
            {
                UnitAgent c = candidates[i];
                if (c == null || c.IsConsumed || c.IsDying || !c.gameObject.activeInHierarchy) continue;

                float dSq = SqrDistXZ(seekerPos, c.CachedPosition);
                if (dSq > maxRangeSq) continue;

                // Load-balance penalty discourages dogpiling a single unit when others are free
                float loadPenalty = c.TargetedByCount * 3.2f;
                float score = dSq + loadPenalty;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = c;
                }
            }

            return best;
        }

        public static bool IsTargetValid(UnitAgent seeker, UnitAgent target, float maxSqrRange = 225f)
        {
            if (seeker == null || target == null) return false;
            if (target.IsConsumed || target.IsDying || !target.gameObject.activeInHierarchy) return false;
            if (target.UnitTeam == seeker.UnitTeam) return false;
            return SqrDistXZ(seeker.CachedPosition, target.CachedPosition) <= maxSqrRange;
        }

        private static float SqrDistXZ(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return dx * dx + dz * dz;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Manages the active friendly crowd: adaptive formations (Compact, Wide, Defensive),
    /// smooth player-following steering, non-overlapping neighbor separation,
    /// performance max-crowd cap, and real-time HUD telemetry.
    /// </summary>
    public class CrowdFormationManager : MonoBehaviour
    {
        public enum FormationMode
        {
            Compact,
            Wide,
            Defensive
        }

        [Header("Scene References")]
        [SerializeField] private EcoSwarmConfig config;
        [SerializeField] private CannonController cannonController;
        [SerializeField] private FormationMode defaultFormation = FormationMode.Compact;

        private readonly List<UnitAgent> _friendlyUnits = new List<UnitAgent>(140);
        private float _rankRefreshTimer;

        public FormationMode CurrentFormation { get; private set; }
        public int ActiveCount => _friendlyUnits.Count;
        public int MaxCrowdSize => config != null ? Mathf.Max(10, config.maxCrowdSize) : 120;

        public event Action<int, int, FormationMode> OnCrowdStateChanged;

        private void Awake()
        {
            CurrentFormation = defaultFormation;
        }

        private void Start()
        {
            NotifyListeners();
        }

        private void Update()
        {
            if (_friendlyUnits.Count <= 1) return;

            _rankRefreshTimer += Time.deltaTime;
            if (_rankRefreshTimer >= 0.14f)
            {
                _rankRefreshTimer = 0f;
                RefreshFormationRanks();
            }
        }

        public bool CanSpawnFriendly()
        {
            return _friendlyUnits.Count < MaxCrowdSize;
        }

        public int ReserveAvailableSlots(int desiredCount)
        {
            int available = Mathf.Max(0, MaxCrowdSize - _friendlyUnits.Count);
            return Mathf.Min(Mathf.Max(0, desiredCount), available);
        }

        public void RegisterFriendly(UnitAgent unit)
        {
            if (unit == null || unit.FormationIndex >= 0) return;
            unit.FormationIndex = _friendlyUnits.Count;
            _friendlyUnits.Add(unit);
            NotifyListeners();
        }

        public void UnregisterFriendly(UnitAgent unit)
        {
            if (unit == null) return;
            int idx = unit.FormationIndex;
            if (idx < 0 || idx >= _friendlyUnits.Count || _friendlyUnits[idx] != unit) return;

            int last = _friendlyUnits.Count - 1;
            UnitAgent tail = _friendlyUnits[last];
            _friendlyUnits[idx] = tail;
            tail.FormationIndex = idx;
            _friendlyUnits.RemoveAt(last);
            unit.FormationIndex = -1;
            NotifyListeners();
        }

        public void ClearAll()
        {
            for (int i = 0; i < _friendlyUnits.Count; i++)
            {
                if (_friendlyUnits[i] != null)
                {
                    _friendlyUnits[i].FormationIndex = -1;
                }
            }
            _friendlyUnits.Clear();
            NotifyListeners();
        }

        public void CycleFormation()
        {
            FormationMode next = CurrentFormation switch
            {
                FormationMode.Compact => FormationMode.Wide,
                FormationMode.Wide => FormationMode.Defensive,
                _ => FormationMode.Compact
            };
            SetFormation(next);
        }

        public void SetFormation(FormationMode mode)
        {
            if (CurrentFormation == mode) return;
            CurrentFormation = mode;
            RefreshFormationRanks();
            NotifyListeners();
        }

        /// <summary>
        /// Computes smooth horizontal formation follow + neighbor separation velocity for a friendly unit.
        /// </summary>
        public Vector3 ComputeFriendlyVelocity(UnitAgent unit, Vector3 pos, float baseForwardSpeed)
        {
            float followStrength = config != null ? config.crowdFollowStrength : 3.8f;
            float sepRadius = config != null ? config.separationRadius : 0.78f;
            float sepStrength = config != null ? config.separationStrength : 5.2f;
            float laneLimit = config != null ? config.laneBoundaryX : 5.2f;

            // 1. Adaptive formation layout dimensions based on current crowd size
            int count = Mathf.Max(1, _friendlyUnits.Count);
            int cols;
            float colSpacing;
            float speedScale = 1f;

            switch (CurrentFormation)
            {
                case FormationMode.Wide:
                    cols = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(count) * 1.45f), 3, 12);
                    colSpacing = count > 60 ? 0.68f : 0.80f;
                    break;
                case FormationMode.Defensive:
                    cols = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(count) * 1.15f), 3, 9);
                    colSpacing = 0.70f;
                    speedScale = 0.90f;
                    break;
                default: // Compact
                    cols = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(count) * 0.85f), 2, 7);
                    colSpacing = count > 60 ? 0.56f : 0.62f;
                    speedScale = 1.04f;
                    break;
            }

            int slot = Mathf.Max(0, unit.FormationIndex);
            int col = slot % cols;
            float colOffsetX = (col - (cols - 1) * 0.5f) * colSpacing;

            // 2. Smooth player cannon follow (stronger near launch, settling gently downfield)
            float cannonX = cannonController != null ? cannonController.transform.position.x : 0f;
            float followBlend = Mathf.Lerp(0.18f, 0.78f, Mathf.InverseLerp(4f, -10.5f, pos.z));
            float anchorX = Mathf.Lerp(pos.x, cannonX, followBlend);
            float desiredX = Mathf.Clamp(anchorX + colOffsetX, -laneLimit + 0.35f, laneLimit - 0.35f);

            float velX = Mathf.Clamp((desiredX - pos.x) * followStrength, -7.5f, 7.5f);
            float velZ = baseForwardSpeed * speedScale;

            // 3. Zero-allocation pairwise neighbor separation to prevent overlapping
            float sepRadiusSq = sepRadius * sepRadius;
            float pushX = 0f;
            float pushZ = 0f;

            for (int i = 0; i < _friendlyUnits.Count; i++)
            {
                UnitAgent other = _friendlyUnits[i];
                if (other == null || other == unit || other.IsConsumed) continue;

                Vector3 diff = pos - other.CachedPosition;
                diff.y = 0f;
                float sqrMag = diff.sqrMagnitude;
                if (sqrMag > 0.0001f && sqrMag < sepRadiusSq)
                {
                    float dist = Mathf.Sqrt(sqrMag);
                    float weight = (sepRadius - dist) / sepRadius;
                    pushX += (diff.x / dist) * weight;
                    pushZ += (diff.z / dist) * weight;
                }
            }

            velX += pushX * sepStrength;
            velZ = Mathf.Max(baseForwardSpeed * 0.55f, velZ + pushZ * (sepStrength * 0.32f));

            // 4. Hard lane clamp safety
            if (pos.x > laneLimit) velX = Mathf.Min(velX, -6f);
            else if (pos.x < -laneLimit) velX = Mathf.Max(velX, 6f);

            return new Vector3(velX, 0f, velZ);
        }

        private void RefreshFormationRanks()
        {
            bool defensiveFrontHeavy = CurrentFormation == FormationMode.Defensive;
            _friendlyUnits.Sort((a, b) =>
            {
                if (a == null && b == null) return 0;
                if (a == null) return 1;
                if (b == null) return -1;

                if (defensiveFrontHeavy)
                {
                    int aHeavy = a.Type == UnitAgent.GuardianType.Rock ? 1 : 0;
                    int bHeavy = b.Type == UnitAgent.GuardianType.Rock ? 1 : 0;
                    if (aHeavy != bHeavy) return bHeavy.CompareTo(aHeavy);
                }
                return b.CachedPosition.z.CompareTo(a.CachedPosition.z);
            });

            for (int i = 0; i < _friendlyUnits.Count; i++)
            {
                if (_friendlyUnits[i] != null)
                {
                    _friendlyUnits[i].FormationIndex = i;
                }
            }
        }

        private void NotifyListeners()
        {
            OnCrowdStateChanged?.Invoke(_friendlyUnits.Count, MaxCrowdSize, CurrentFormation);
        }
    }
}

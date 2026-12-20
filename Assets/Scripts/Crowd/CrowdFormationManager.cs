using System;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Manages the active friendly crowd for top-down Mob Control:
    /// adaptive formations (Compact, Wide, Defensive), smooth cannon-following steering,
    /// zero-allocation spatial hash neighbor separation, max-crowd cap, and HUD telemetry.
    /// </summary>
    public class CrowdFormationManager : MonoBehaviour
    {
        public enum FormationMode
        {
            Compact,
            Wide,
            Defensive
        }

        private const int MaxTrackedUnits = 256;
        private const int SpatialBucketCount = 512;

        [Header("Scene References")]
        [SerializeField] private EcoSwarmConfig config;
        [SerializeField] private CannonController cannonController;
        [SerializeField] private FormationMode defaultFormation = FormationMode.Compact;

        private readonly List<UnitAgent> _friendlyUnits = new List<UnitAgent>(140);
        private float _rankRefreshTimer;

        private readonly int[] _cellHead = new int[SpatialBucketCount];
        private readonly int[] _unitNext = new int[MaxTrackedUnits];
        private readonly Vector3[] _cachedPositions = new Vector3[MaxTrackedUnits];
        private int _lastSpatialBuildFrame = -1;
        private int _spatialUnitCount;
        private bool _spatialDirty = true;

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

        /// <summary>
        /// Average position of the living friendly crowd (used by the floating crowd counter).
        /// </summary>
        public bool TryGetCrowdCenter(out Vector3 center, out float frontZ)
        {
            center = Vector3.zero;
            frontZ = float.MinValue;
            int n = 0;
            for (int i = 0; i < _friendlyUnits.Count; i++)
            {
                UnitAgent u = _friendlyUnits[i];
                if (u == null || u.IsConsumed || u.IsDying) continue;
                Vector3 p = u.CachedPosition;
                center += p;
                if (p.z > frontZ) frontZ = p.z;
                n++;
            }
            if (n == 0) return false;
            center /= n;
            return true;
        }

        public bool CanSpawnFriendly() => _friendlyUnits.Count < MaxCrowdSize;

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
            _spatialDirty = true;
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
            _spatialDirty = true;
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
            _spatialDirty = true;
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
            float sepStrength = config != null ? config.separationStrength : 5.2f;
            float laneLimit = config != null ? config.laneBoundaryX : 5.2f;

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
                default:
                    cols = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(count) * 0.85f), 2, 7);
                    colSpacing = count > 60 ? 0.56f : 0.62f;
                    speedScale = 1.04f;
                    break;
            }

            int slot = Mathf.Max(0, unit.FormationIndex);
            int col = slot % cols;
            float colOffsetX = (col - (cols - 1) * 0.5f) * colSpacing;

            float cannonX = cannonController != null ? cannonController.transform.position.x : 0f;
            float followBlend = Mathf.Lerp(0.18f, 0.78f, Mathf.InverseLerp(4f, -10.5f, pos.z));
            float anchorX = Mathf.Lerp(pos.x, cannonX, followBlend);
            float desiredX = Mathf.Clamp(anchorX + colOffsetX, -laneLimit + 0.35f, laneLimit - 0.35f);

            float velX = Mathf.Clamp((desiredX - pos.x) * followStrength, -7.5f, 7.5f);
            float velZ = baseForwardSpeed * speedScale;

            Vector3 push = ComputeSeparationPush(unit, pos);
            velX += push.x * sepStrength;
            velZ = Mathf.Max(baseForwardSpeed * 0.55f, velZ + push.z * (sepStrength * 0.32f));

            if (pos.x > laneLimit) velX = Mathf.Min(velX, -6f);
            else if (pos.x < -laneLimit) velX = Mathf.Max(velX, 6f);

            return new Vector3(velX, 0f, velZ);
        }

        private Vector3 ComputeSeparationPush(UnitAgent unit, Vector3 pos)
        {
            if (_friendlyUnits.Count <= 1 || unit == null) return Vector3.zero;

            EnsureSpatialHashForFrame();

            float sepRadius = config != null ? config.separationRadius : 0.78f;
            float sepRadiusSq = sepRadius * sepRadius;
            float cellSize = Mathf.Max(0.6f, sepRadius * 1.1f);
            int cx = Mathf.FloorToInt(pos.x / cellSize);
            int cz = Mathf.FloorToInt(pos.z / cellSize);

            float pushX = 0f;
            float pushZ = 0f;

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    int bucket = HashCell(cx + dx, cz + dz);
                    int idx = _cellHead[bucket];
                    while (idx >= 0 && idx < _friendlyUnits.Count && idx < _spatialUnitCount)
                    {
                        UnitAgent other = _friendlyUnits[idx];
                        if (other != null && other != unit && !other.IsConsumed)
                        {
                            Vector3 otherPos = _cachedPositions[idx];
                            float diffX = pos.x - otherPos.x;
                            float diffZ = pos.z - otherPos.z;
                            float sqrMag = diffX * diffX + diffZ * diffZ;
                            if (sqrMag > 0.0001f && sqrMag < sepRadiusSq)
                            {
                                float dist = Mathf.Sqrt(sqrMag);
                                float weight = (sepRadius - dist) / sepRadius;
                                pushX += (diffX / dist) * weight;
                                pushZ += (diffZ / dist) * weight;
                            }
                        }
                        idx = _unitNext[idx];
                    }
                }
            }

            return new Vector3(pushX, 0f, pushZ);
        }

        private void EnsureSpatialHashForFrame()
        {
            int frame = Time.frameCount;
            if (!_spatialDirty && _lastSpatialBuildFrame == frame) return;
            _lastSpatialBuildFrame = frame;
            _spatialDirty = false;

            for (int b = 0; b < SpatialBucketCount; b++) _cellHead[b] = -1;

            float sepRadius = config != null ? config.separationRadius : 0.78f;
            float cellSize = Mathf.Max(0.6f, sepRadius * 1.1f);
            _spatialUnitCount = Mathf.Min(_friendlyUnits.Count, MaxTrackedUnits);

            for (int i = 0; i < _spatialUnitCount; i++)
            {
                UnitAgent u = _friendlyUnits[i];
                if (u == null || u.IsConsumed)
                {
                    _unitNext[i] = -1;
                    continue;
                }

                Vector3 p = u.CachedPosition;
                _cachedPositions[i] = p;
                int cx = Mathf.FloorToInt(p.x / cellSize);
                int cz = Mathf.FloorToInt(p.z / cellSize);
                int bucket = HashCell(cx, cz);

                _unitNext[i] = _cellHead[bucket];
                _cellHead[bucket] = i;
            }
        }

        private static int HashCell(int cx, int cz)
        {
            unchecked
            {
                int h = (cx * 73856093) ^ (cz * 19349663);
                return (h & 0x7FFFFFFF) % SpatialBucketCount;
            }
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

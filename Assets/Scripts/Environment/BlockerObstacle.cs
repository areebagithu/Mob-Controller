using System.Collections;
using TMPro;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Modular interactive obstacle supporting all Eco Swarm & medieval battlefield barriers:
    /// Wooden Barricades, Stone Walls (min-crowd siege), Large Rocks, Broken Bridges (challenge/repair),
    /// River Crossings, Spiked Barriers, Enemy Defensive Structures, Destructible Crates,
    /// plus preserved Weak Rock & Small Sludge mechanics.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(Rigidbody))]
    public class BlockerObstacle : MonoBehaviour, IDamageable
    {
        public enum ObstacleCategory
        {
            SolidBarrier = 0,
            WeakRockObstacle = 1,
            SmallPollutionObstacle = 2,
            WoodenBarricade = 3,
            StoneWall = 4,
            LargeRock = 5,
            BrokenBridge = 6,
            RiverCrossing = 7,
            SpikedBarrier = 8,
            EnemyDefensiveStructure = 9,
            DestructibleCrateBarricade = 10,
            EnemyBlock = 11
        }

        [SerializeField] private ObstacleCategory category = ObstacleCategory.SolidBarrier;
        [SerializeField] private int maxHealth = 3;
        [SerializeField] private int requiredCrowdSize = 0;
        [SerializeField] private bool isMoving = false;
        [SerializeField] private float moveSpeed = 1.8f;
        [SerializeField] private float moveRange = 2.4f;
        [SerializeField] private TMP_Text statusLabel;

        private Rigidbody _rb;
        private BoxCollider _boxCollider;
        private LateralOscillator _oscillator;
        private int _currentHP;
        private int _repairProgress;
        private bool _isClearedOrOpen;
        private float _towerFireTimer;
        private float _lastNeedFeedbackTime = -5f;
        private float _hitBounceTimer;
        private Vector3 _baseScale;
        private GameManager _gameManager;
        private FeedbackManager _feedbackManager;
        private CrowdFormationManager _crowdManager;
        private ObjectPool _arrowPool;

        private bool _lockedUntilRestored;
        private GameObject _brokenVisualRoot;
        private GameObject _repairedVisualRoot;

        public ObstacleCategory Category => category;
        public bool IsSolidBlocking =>
            !_isClearedOrOpen &&
            (category == ObstacleCategory.SolidBarrier ||
             (category == ObstacleCategory.BrokenBridge && _lockedUntilRestored) ||
             (category == ObstacleCategory.StoneWall && !MeetsCrowdRequirement()));

        public void Configure(
            bool moving,
            float speed,
            float range,
            GameManager gameManager,
            FeedbackManager feedbackManager,
            ObstacleCategory obsCategory = ObstacleCategory.SolidBarrier,
            int hp = 3,
            TMP_Text label = null,
            int minCrowd = 0,
            CrowdFormationManager crowdMgr = null)
        {
            category = obsCategory;
            maxHealth = Mathf.Max(1, hp);
            _currentHP = maxHealth;
            requiredCrowdSize = Mathf.Max(0, minCrowd);
            isMoving = moving;
            moveSpeed = speed;
            moveRange = range;
            _gameManager = gameManager;
            _feedbackManager = feedbackManager;
            _crowdManager = crowdMgr;
            _isClearedOrOpen = false;
            _repairProgress = 0;
            _towerFireTimer = 0.6f;
            if (label != null) statusLabel = label;

            _baseScale = transform.localScale;
            _oscillator.Configure(transform.position.x, isMoving, moveSpeed, moveRange);

            if (_rb == null) _rb = GetComponent<Rigidbody>();
            if (_rb != null)
            {
                _rb.useGravity = false;
                _rb.isKinematic = !isMoving;
                _rb.constraints = RigidbodyConstraints.FreezePositionY
                                | RigidbodyConstraints.FreezePositionZ
                                | RigidbodyConstraints.FreezeRotation;
            }

            RefreshStatusLabel();
        }

        /// <summary>
        /// The obstacle can only be opened by its linked RESTORE gate (guardians slide around it until then).
        /// </summary>
        public void LockUntilRestored()
        {
            _lockedUntilRestored = true;
            RefreshStatusLabel();
        }

        public void BindBridgeVisuals(GameObject brokenVisual, GameObject repairedVisual)
        {
            _brokenVisualRoot = brokenVisual;
            _repairedVisualRoot = repairedVisual;
            if (_brokenVisualRoot != null) _brokenVisualRoot.SetActive(true);
            if (_repairedVisualRoot != null) _repairedVisualRoot.SetActive(false);
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _boxCollider = GetComponent<BoxCollider>();
            _baseScale = transform.localScale;
            _currentHP = maxHealth;
            _oscillator.Configure(transform.position.x, isMoving, moveSpeed, moveRange);
            RefreshStatusLabel();
        }

        private void Update()
        {
            if (_hitBounceTimer > 0f)
            {
                _hitBounceTimer = Mathf.Max(0f, _hitBounceTimer - Time.deltaTime);
                float t = _hitBounceTimer / 0.10f;
                float squash = Mathf.Sin(t * Mathf.PI) * 0.12f;
                transform.localScale = new Vector3(
                    _baseScale.x * (1f + squash * 0.6f),
                    _baseScale.y * (1f - squash),
                    _baseScale.z * (1f + squash * 0.6f));
            }
            else if (transform.localScale != _baseScale)
            {
                transform.localScale = _baseScale;
            }

            if (_isClearedOrOpen || _gameManager == null || !_gameManager.IsPlaying) return;

            if (category == ObstacleCategory.EnemyDefensiveStructure)
            {
                TickDefenseTower();
            }
        }

        private void FixedUpdate()
        {
            if (_isClearedOrOpen)
            {
                if (_rb != null && !_rb.isKinematic) _rb.linearVelocity = Vector3.zero;
                return;
            }
            _oscillator.Step(_rb, _gameManager != null && _gameManager.IsPlaying);
        }

        private void TickDefenseTower()
        {
            _towerFireTimer += Time.deltaTime;
            if (_towerFireTimer < 1.35f) return;

            if (CombatCoordinator.Instance == null) return;

            // Acquire nearest friendly target inside 8.5m using a lightweight probe position
            var dummy = CombatCoordinator.Instance;
            if (dummy.FriendlyCount == 0) return;

            // Find closest friendly unit ahead of or near the tower
            UnitAgent nearest = FindNearestFriendlyInRange(8.5f);
            if (nearest == null) return;

            _towerFireTimer = 0f;
            if (_arrowPool == null)
            {
                var go = GameObject.Find("ArrowPool");
                if (go != null) _arrowPool = go.GetComponent<ObjectPool>();
            }
            if (_arrowPool != null)
            {
                Vector3 muzzle = transform.position + Vector3.up * 1.4f;
                Vector3 dir = (nearest.CachedPosition + Vector3.up * 0.6f - muzzle).normalized;
                GameObject arrowObj = _arrowPool.Get(muzzle, Quaternion.LookRotation(dir));
                if (arrowObj.TryGetComponent<ArrowProjectile>(out var arrow))
                {
                    arrow.Launch(FactionSide.Enemy, 1, dir, _arrowPool);
                }
            }
        }

        private UnitAgent FindNearestFriendlyInRange(float range)
        {
            // Uses a zero-alloc Unity Sphere check only once every 1.35s for stationary towers
            Collider[] hits = Physics.OverlapSphere(transform.position, range, 1 << LayerMask.NameToLayer("FriendlyUnit"), QueryTriggerInteraction.Collide);
            UnitAgent best = null;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] != null && hits[i].TryGetComponent<UnitAgent>(out var ua) && !ua.IsConsumed && !ua.IsDying)
                {
                    float dSq = (ua.CachedPosition - transform.position).sqrMagnitude;
                    if (dSq < bestDistSq)
                    {
                        bestDistSq = dSq;
                        best = ua;
                    }
                }
            }
            return best;
        }

        public bool ApplyDamage(int amount, Vector3 hitPoint, GameObject source)
        {
            if (_isClearedOrOpen) return true;
            if (category == ObstacleCategory.SolidBarrier || category == ObstacleCategory.RiverCrossing) return false;
            if (category == ObstacleCategory.StoneWall && !MeetsCrowdRequirement()) return false;

            ApplyObstacleDamage(Mathf.Max(1, amount), hitPoint, true);
            return _currentHP <= 0;
        }

        private bool MeetsCrowdRequirement()
        {
            if (requiredCrowdSize <= 0) return true;
            if (_crowdManager == null) _crowdManager = FindFirstObjectByType<CrowdFormationManager>();
            return _crowdManager != null && _crowdManager.ActiveCount >= requiredCrowdSize;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isClearedOrOpen || _gameManager == null || !_gameManager.IsPlaying)
            {
                return;
            }

            if (!other.TryGetComponent<UnitAgent>(out var unit) || unit.IsConsumed || unit.IsDying)
            {
                return;
            }

            Vector3 hitPos = unit.transform.position;

            if (unit.UnitTeam == UnitAgent.Team.Friendly)
            {
                switch (category)
                {
                    case ObstacleCategory.WeakRockObstacle:
                    {
                        int dmg = unit.Type == UnitAgent.GuardianType.Rock ? 3 : 1;
                        if (unit.Type != UnitAgent.GuardianType.Rock) unit.Consume();
                        else unit.TakeClashDamage(1);
                        ApplyObstacleDamage(dmg, hitPos, unit.Type == UnitAgent.GuardianType.Rock);
                        return;
                    }

                    case ObstacleCategory.SmallPollutionObstacle:
                    {
                        if (unit.Type == UnitAgent.GuardianType.Water)
                        {
                            unit.Consume();
                            ApplyObstacleDamage(maxHealth, hitPos, true);
                        }
                        else
                        {
                            unit.Consume();
                            _feedbackManager?.OnUnitClash(hitPos);
                        }
                        return;
                    }

                    case ObstacleCategory.LargeRock:
                    {
                        int dmg = unit.Type == UnitAgent.GuardianType.Rock ? 4 : Mathf.Max(1, unit.BaseDamage);
                        if (unit.Type == UnitAgent.GuardianType.Rock) unit.TakeClashDamage(1);
                        else unit.Consume();
                        ApplyObstacleDamage(dmg, hitPos, true);
                        return;
                    }

                    case ObstacleCategory.WoodenBarricade:
                    case ObstacleCategory.DestructibleCrateBarricade:
                    case ObstacleCategory.EnemyDefensiveStructure:
                    {
                        int dmg = Mathf.Max(1, unit.BaseDamage);
                        unit.Consume();
                        ApplyObstacleDamage(dmg, hitPos, true);
                        return;
                    }

                    case ObstacleCategory.EnemyBlock:
                    {
                        int dmg = Mathf.Max(1, unit.BaseDamage);
                        if (unit.IsChampion) unit.TakeClashDamage(1);
                        else unit.Consume();
                        ApplyObstacleDamage(dmg, hitPos, true);
                        return;
                    }

                    case ObstacleCategory.SpikedBarrier:
                    {
                        _feedbackManager?.OnSpikeTrap(hitPos);
                        if (unit.Type == UnitAgent.GuardianType.Rock)
                        {
                            unit.TakeClashDamage(1);
                            ApplyObstacleDamage(3, hitPos, true);
                        }
                        else
                        {
                            bool died = unit.TakeClashDamage(2);
                            if (!died) EdgeSlideUnit(unit);
                            ApplyObstacleDamage(1, hitPos, false);
                        }
                        return;
                    }

                    case ObstacleCategory.StoneWall:
                    {
                        if (!MeetsCrowdRequirement())
                        {
                            EdgeSlideUnit(unit);
                            if (Time.time - _lastNeedFeedbackTime > 1.1f)
                            {
                                _lastNeedFeedbackTime = Time.time;
                                _feedbackManager?.OnStoneBreach(transform.position, false, requiredCrowdSize);
                            }
                            return;
                        }
                        unit.Consume();
                        ApplyObstacleDamage(Mathf.Max(1, unit.BaseDamage), hitPos, true);
                        return;
                    }

                    case ObstacleCategory.BrokenBridge:
                    {
                        if (_lockedUntilRestored)
                        {
                            EdgeSlideUnit(unit);
                            if (Time.time - _lastNeedFeedbackTime > 1.4f)
                            {
                                _lastNeedFeedbackTime = Time.time;
                                _feedbackManager?.ShowWorldPopup(transform.position + Vector3.up * 1.2f, "RESTORE TO REPAIR!", new Color(1f, 0.85f, 0.3f));
                            }
                            return;
                        }
                        if (_repairProgress < maxHealth)
                        {
                            unit.Consume();
                            _repairProgress++;
                            RefreshStatusLabel();
                            _feedbackManager?.OnRestoreProgress(transform.position + Vector3.up * 0.7f, _repairProgress, maxHealth);
                            if (_repairProgress >= maxHealth)
                            {
                                RepairBridge();
                            }
                        }
                        return;
                    }

                    case ObstacleCategory.RiverCrossing:
                    {
                        unit.TriggerVaultJump();
                        if (unit.Type != UnitAgent.GuardianType.Water)
                        {
                            unit.ApplySlow(0.58f, 0.85f);
                        }
                        else
                        {
                            _feedbackManager?.OnWaterSplash(hitPos);
                        }
                        return;
                    }

                    case ObstacleCategory.SolidBarrier:
                    default:
                        EdgeSlideUnit(unit);
                        return;
                }
            }

            // Enemy units slide around solid walls/bridges cleanly too
            if (category == ObstacleCategory.SolidBarrier || category == ObstacleCategory.StoneWall || category == ObstacleCategory.BrokenBridge)
            {
                EdgeSlideUnit(unit);
            }
        }

        private void EdgeSlideUnit(UnitAgent unit)
        {
            Bounds b = _boxCollider != null ? _boxCollider.bounds : new Bounds(transform.position, Vector3.one);
            float dirX = unit.transform.position.x >= b.center.x ? 1f : -1f;
            float edgeX = Mathf.Clamp(b.center.x + dirX * (b.extents.x + 0.52f), -5.0f, 5.0f);
            Vector3 slid = new Vector3(edgeX, unit.transform.position.y, unit.transform.position.z);
            unit.transform.position = slid;
            if (unit.TryGetComponent<Rigidbody>(out var rb))
            {
                rb.position = slid;
            }
        }

        private void ApplyObstacleDamage(int dmg, Vector3 hitPos, bool specialBonus)
        {
            _currentHP = Mathf.Max(0, _currentHP - dmg);
            RefreshStatusLabel();

            if (category == ObstacleCategory.SmallPollutionObstacle || category == ObstacleCategory.RiverCrossing)
            {
                _feedbackManager?.OnWaterSplash(hitPos);
            }
            else if (category == ObstacleCategory.WoodenBarricade || category == ObstacleCategory.DestructibleCrateBarricade || category == ObstacleCategory.EnemyDefensiveStructure)
            {
                _feedbackManager?.OnWoodHit(hitPos, _currentHP <= 0);
            }
            else if (category == ObstacleCategory.StoneWall)
            {
                _feedbackManager?.OnStoneBreach(transform.position, _currentHP <= 0, requiredCrowdSize);
            }
            else
            {
                _feedbackManager?.OnRockSmash(hitPos);
            }

            if (_currentHP <= 0)
            {
                _isClearedOrOpen = true;
                _feedbackManager?.OnObstacleDestroyed(transform.position, category);
                if (specialBonus)
                {
                    int bonus = category == ObstacleCategory.EnemyDefensiveStructure ? 15 : 5;
                    _gameManager?.RegisterPatchRestored(bonus);
                }
                gameObject.SetActive(false);
            }
            else if (gameObject.activeInHierarchy)
            {
                _hitBounceTimer = 0.10f;
            }
        }

        private void RepairBridge()
        {
            if (_isClearedOrOpen) return;
            _isClearedOrOpen = true;
            if (_boxCollider != null) _boxCollider.enabled = false;
            if (_brokenVisualRoot != null) _brokenVisualRoot.SetActive(false);
            if (_repairedVisualRoot != null) _repairedVisualRoot.SetActive(true);
            RefreshStatusLabel();
            _feedbackManager?.OnBridgeRepaired(transform.position);
            _gameManager?.RegisterPatchRestored(10);
            StartCoroutine(BridgePopAnimation());
        }

        private IEnumerator BridgePopAnimation()
        {
            // Planks drop in one after another with a small bounce
            if (_repairedVisualRoot != null && _repairedVisualRoot.transform.childCount > 0)
            {
                Transform deck = _repairedVisualRoot.transform.Find("WalkDeck");
                if (deck != null)
                {
                    Renderer deckRend = deck.GetComponent<Renderer>();
                    int plankCount = 7;
                    Vector3 ds = deck.localScale;
                    float plankDepth = ds.z / plankCount;
                    deck.gameObject.SetActive(false);
                    var planks = new Transform[plankCount];
                    for (int i = 0; i < plankCount; i++)
                    {
                        var plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        Destroy(plank.GetComponent<Collider>());
                        plank.name = $"Plank_{i}";
                        plank.transform.SetParent(_repairedVisualRoot.transform, false);
                        plank.transform.localScale = new Vector3(ds.x, ds.y, plankDepth * 0.9f);
                        plank.transform.localPosition = deck.localPosition + new Vector3(0f, 2f, -ds.z * 0.5f + plankDepth * (i + 0.5f));
                        if (deckRend != null) plank.GetComponent<Renderer>().sharedMaterial = deckRend.sharedMaterial;
                        planks[i] = plank.transform;
                    }
                    float total = plankCount * 0.08f + 0.25f;
                    float el = 0f;
                    while (el < total)
                    {
                        el += Time.deltaTime;
                        for (int i = 0; i < plankCount; i++)
                        {
                            float t = Mathf.Clamp01((el - i * 0.08f) / 0.25f);
                            float bounce = t < 1f ? Mathf.Sin(t * Mathf.PI) * 0.18f * (1f - t) : 0f;
                            float y = Mathf.Lerp(2f, 0f, t * t) + bounce;
                            Vector3 lp = planks[i].localPosition;
                            planks[i].localPosition = new Vector3(lp.x, deck.localPosition.y + y, lp.z);
                        }
                        yield return null;
                    }
                    yield break;
                }
            }

            Transform animT = _repairedVisualRoot != null ? _repairedVisualRoot.transform : transform;
            Vector3 targetScale = animT.localScale;
            float elapsed = 0f;
            while (elapsed < 0.30f)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / 0.30f);
                animT.localScale = Vector3.Lerp(new Vector3(targetScale.x, 0.1f, targetScale.z), targetScale, t);
                yield return null;
            }
            animT.localScale = targetScale;
        }

        private void RefreshStatusLabel()
        {
            if (statusLabel == null) return;
            statusLabel.text = category switch
            {
                ObstacleCategory.WeakRockObstacle => $"WEAK ROCK\n{_currentHP}/{maxHealth}",
                ObstacleCategory.SmallPollutionObstacle => "SLUDGE\n(WATER)",
                ObstacleCategory.WoodenBarricade => $"BARRICADE\n{_currentHP}/{maxHealth}",
                ObstacleCategory.DestructibleCrateBarricade => $"CRATES\n{_currentHP}/{maxHealth}",
                ObstacleCategory.LargeRock => $"BOULDER\n{_currentHP}/{maxHealth}",
                ObstacleCategory.StoneWall => requiredCrowdSize > 0 ? $"STONE GATE\nNEED {requiredCrowdSize}+ ({_currentHP})" : $"WALL\n{_currentHP}/{maxHealth}",
                ObstacleCategory.BrokenBridge => _isClearedOrOpen ? "BRIDGE OPEN!" : (_lockedUntilRestored ? "BROKEN BRIDGE\nRESTORE TO REPAIR" : $"BROKEN BRIDGE\nREPAIR {_repairProgress}/{maxHealth}"),
                ObstacleCategory.RiverCrossing => "RIVER FORD\n(WATER BOOST)",
                ObstacleCategory.SpikedBarrier => $"SPIKES\n{_currentHP}/{maxHealth}",
                ObstacleCategory.EnemyDefensiveStructure => $"WAR TOWER\n{_currentHP}/{maxHealth}",
                ObstacleCategory.EnemyBlock => _currentHP.ToString(),
                _ => string.Empty
            };
        }

        /// <summary>
        /// Opens a blocked shortcut or completes a Broken Bridge repair via RestorationGate.
        /// </summary>
        public void OpenShortcut()
        {
            if (category == ObstacleCategory.BrokenBridge)
            {
                RepairBridge();
                return;
            }
            _isClearedOrOpen = true;
            gameObject.SetActive(false);
        }
    }
}

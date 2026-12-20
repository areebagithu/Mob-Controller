using System.Collections.Generic;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Controls movement, gate-trigger memory, guardian type traits (Leaf, Rock, Water, Vine),
    /// procedural march/pop animation, and zero-allocation pooled combat.
    /// Uses Rigidbody.linearVelocity in FixedUpdate (never transform.position).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class UnitAgent : MonoBehaviour, IPoolable, IDamageable
    {
        public enum Team
        {
            Friendly,
            Enemy
        }

        public enum GuardianType
        {
            Leaf,
            Rock,
            Water,
            Vine
        }

        [Header("Team & Guardian Role")]
        [SerializeField] private Team team = Team.Friendly;
        [SerializeField] private GuardianType guardianType = GuardianType.Leaf;
        [SerializeField] private float laneCorrectionStrength = 8f;
        [SerializeField] private float maxBattlefieldZ = 18f;

        [Header("Medieval Role & Animation (Optional)")]
        [SerializeField] private UnitIdentity unitIdentity;
        [SerializeField] private CharacterArchetype archetype;
        [SerializeField] private CharacterAnimatorDriver animatorDriver;
        [SerializeField] private ObjectPool projectilePool;
        [SerializeField] private float defaultMeleeRange = 1.45f;
        [SerializeField] private float defaultAttackCooldown = 0.62f;
        [SerializeField] private float defaultDetectionRange = 5.8f;

        [Header("Visuals & Pooled Animation")]
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private Material championMaterial;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private float walkCycleSpeed = 12f;
        [SerializeField] private float hopHeight = 0.14f;
        [SerializeField] private float waddleAngle = 8f;
        [SerializeField] private float forwardTilt = 7f;
        [SerializeField] private float spawnPopDuration = 0.15f;

        private Rigidbody _rb;
        private Collider _collider;
        private ObjectPool _ownerPool;
        private ObjectPool _cachedArrowPool;
        private EcoSwarmConfig _config;
        private GameManager _gameManager;
        private FeedbackManager _feedbackManager;
        private EnemyAIController _enemyAI;
        private UnitHealthBar _healthBar;

        private readonly HashSet<int> _triggeredGateIds = new HashSet<int>();
        private static readonly Collider[] _vineOverlapBuffer = new Collider[64];

        private float _moveSpeed;
        private float _slowTimer;
        private float _slowMultiplier = 1f;
        private int _hp = 1;
        private int _maxHP = 1;
        private int _baseDamage = 1;
        private int _spawnBaseHP = 1;
        private int _spawnBaseDamage = 1;
        private float _attackRange = 1.45f;
        private float _attackCooldown = 0.62f;
        private float _detectionRange = 5.8f;
        private float _attackTimer;
        private float _scanTimer;
        private float _hitReactTimer;
        private float _attackLungeTimer;
        private float _deathTimer;
        private bool _isChampion;
        private bool _isConsumed;
        private bool _isDying;
        private UnitAgent _currentTarget;
        private UnitAgent _pendingMeleeTarget;
        private float _pendingAttackFallbackTimer;
        private int _targetedByCount;
        internal int CombatIndex = -1;
        internal Team CombatListTeam = Team.Friendly;
        private float _animTime;
        private float _animPhaseOffset;
        private float _visualScaleVariance = 1f;
        private CrowdFormationManager _crowdManager;
        private static int _obstacleLayerMask = -1;
        internal int FormationIndex = -1;
        private Vector3 _defaultScale;
        private Vector3 _defaultVisualLocalPos;
        private Vector3 _defaultVisualLocalScale = Vector3.one;
        private Vector3 _pushVelocity;
        private float _pushTimer;
        private bool _hasTintOverride;
        private Color _tintOverride = Color.white;
        private bool _knockbackOnHit;
        private Material _defaultSharedMaterial;
        private bool _cachedDefaults;

        public Team UnitTeam => team;
        public GuardianType Type => guardianType;
        public ObjectPool OwnerPool => _ownerPool;
        public bool IsConsumed => _isConsumed;
        public bool IsDying => _isDying;
        public int CurrentHP => _hp;
        public int MaxHP => _maxHP;
        public int BaseDamage => _baseDamage;
        public int SpawnBaseHP => _spawnBaseHP;
        public int SpawnBaseDamage => _spawnBaseDamage;
        public Vector3 CachedPosition => _rb != null ? _rb.position : transform.position;
        public bool IsChampion => _isChampion;
        public UnitAgent CurrentTarget => _currentTarget;
        public int TargetedByCount => _targetedByCount;
        public EnemyAIController EnemyAI => _enemyAI;

        public void AssignTarget(UnitAgent newTarget)
        {
            if (_currentTarget == newTarget) return;
            if (_currentTarget != null) _currentTarget._targetedByCount = Mathf.Max(0, _currentTarget._targetedByCount - 1);
            _currentTarget = newTarget;
            if (_currentTarget != null) _currentTarget._targetedByCount++;
        }

        public void ClearTarget()
        {
            if (_currentTarget != null)
            {
                _currentTarget._targetedByCount = Mathf.Max(0, _currentTarget._targetedByCount - 1);
                _currentTarget = null;
            }
        }

        public void OnSpawnedFromPool()
        {
            _isConsumed = false;
            _isDying = false;
            _deathTimer = 0f;
            _slowTimer = 0f;
            _slowMultiplier = 1f;
            _hitReactTimer = 0f;
            _attackLungeTimer = 0f;
            _pendingMeleeTarget = null;
            _pendingAttackFallbackTimer = 0f;
            _triggeredGateIds.Clear();
            _pushVelocity = Vector3.zero;
            _pushTimer = 0f;
            if (_collider != null) _collider.enabled = true;
        }

        public void OnReturnedToPool()
        {
            _isConsumed = true;
            _isDying = false;
            ClearTarget();
            CombatCoordinator.Instance?.Unregister(this);
            _crowdManager?.UnregisterFriendly(this);
            _healthBar?.Hide();
            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
        }

        public bool ApplyDamage(int amount, Vector3 hitPoint, GameObject source)
        {
            return TakeClashDamage(Mathf.Max(1, amount));
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _collider = GetComponent<Collider>();
            _rb.useGravity = false;
            _rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            _animPhaseOffset = (Mathf.Abs(GetInstanceID()) % 64) * 0.21f;
            _visualScaleVariance = 0.94f + ((Mathf.Abs(GetInstanceID()) % 13) * 0.01f);
            if (_obstacleLayerMask < 0)
            {
                int obsLayer = LayerMask.NameToLayer("Obstacle");
                _obstacleLayerMask = obsLayer >= 0 ? (1 << obsLayer) : 0;
            }
            if (unitIdentity == null) unitIdentity = GetComponent<UnitIdentity>();
            if (animatorDriver == null) animatorDriver = GetComponentInChildren<CharacterAnimatorDriver>(true);
            _enemyAI = GetComponent<EnemyAIController>();
            _healthBar = GetComponent<UnitHealthBar>();
            if (_healthBar == null) _healthBar = gameObject.AddComponent<UnitHealthBar>();
            if (archetype != null && unitIdentity != null) unitIdentity.Configure(archetype);
            CacheVisualDefaults();
        }

        private void CacheVisualDefaults()
        {
            if (_cachedDefaults) return;
            _cachedDefaults = true;
            _defaultScale = transform.localScale;
            if (bodyRenderer == null) bodyRenderer = GetComponent<Renderer>();
            if (bodyRenderer != null) _defaultSharedMaterial = bodyRenderer.sharedMaterial;
            if (visualRoot != null)
            {
                _defaultVisualLocalPos = visualRoot.localPosition;
                _defaultVisualLocalScale = visualRoot.localScale;
            }
        }

        /// <summary>
        /// Resets pooled state before launching onto the battlefield without allocating materials.
        /// </summary>
        public void Initialize(
            Team unitTeam,
            ObjectPool ownerPool,
            EcoSwarmConfig config,
            GameManager gameManager,
            FeedbackManager feedbackManager,
            int hp = 1,
            int baseDamage = 1,
            bool isChampion = false)
        {
            CacheVisualDefaults();

            team = unitTeam;
            _ownerPool = ownerPool;
            _config = config;
            _gameManager = gameManager;
            _feedbackManager = feedbackManager;

            _isChampion = isChampion;
            _isConsumed = false;
            _isDying = false;
            _deathTimer = 0f;
            _animTime = 0f;
            _slowTimer = 0f;
            _slowMultiplier = 1f;
            _hitReactTimer = 0f;
            _attackLungeTimer = 0f;
            _pendingMeleeTarget = null;
            _pendingAttackFallbackTimer = 0f;
            _targetedByCount = 0;
            ClearTarget();
            _triggeredGateIds.Clear();
            _pushVelocity = Vector3.zero;
            _pushTimer = 0f;
            _hasTintOverride = false;
            _knockbackOnHit = isChampion;
            _spawnBaseHP = Mathf.Max(1, hp);
            _spawnBaseDamage = Mathf.Max(1, baseDamage);
            _attackTimer = defaultAttackCooldown * 0.75f;
            _scanTimer = (Mathf.Abs(GetInstanceID()) % 5) * 0.03f;
            if (_collider != null) _collider.enabled = true;
            animatorDriver?.ResetForPool();

            if (archetype != null)
            {
                team = archetype.faction == FactionSide.Friendly ? Team.Friendly : Team.Enemy;
                unitIdentity?.Configure(archetype);
                _hp = Mathf.Max(_spawnBaseHP, archetype.maxHP);
                _baseDamage = Mathf.Max(_spawnBaseDamage, archetype.attackDamage);
                _moveSpeed = archetype.moveSpeed;
                _attackRange = Mathf.Max(1.1f, archetype.attackRange);
                _attackCooldown = Mathf.Max(0.25f, archetype.attackCooldown);
                _detectionRange = Mathf.Max(defaultDetectionRange, _attackRange + 2.0f);
            }
            else if (team == Team.Friendly)
            {
                ApplyGuardianTraits(_spawnBaseHP, _spawnBaseDamage, config);
                _attackRange = defaultMeleeRange;
                _attackCooldown = defaultAttackCooldown;
                _detectionRange = defaultDetectionRange;
            }
            else
            {
                _hp = Mathf.Max(1, hp);
                _baseDamage = Mathf.Max(1, baseDamage);
                _moveSpeed = config != null ? config.enemySpeed : 4f;
                _attackRange = defaultMeleeRange;
                _attackCooldown = defaultAttackCooldown + 0.08f;
                _detectionRange = defaultDetectionRange;
            }
            _maxHP = _hp;

            transform.rotation = team == Team.Friendly ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
            float roleScale = archetype != null ? archetype.unitScale : 1f;
            float varietyScale = team == Team.Friendly ? _visualScaleVariance : 1f;
            transform.localScale = (isChampion ? _defaultScale * 1.68f : _defaultScale) * (roleScale * varietyScale);

            if (team == Team.Enemy)
            {
                _enemyAI = GetComponent<EnemyAIController>();
                _enemyAI?.ResetAI();
            }

            if (_healthBar == null)
            {
                _healthBar = GetComponent<UnitHealthBar>();
                if (_healthBar == null) _healthBar = gameObject.AddComponent<UnitHealthBar>();
            }
            bool isLeader = (archetype != null && archetype.isBoss) || (_enemyAI != null && _enemyAI.IsCommander);
            _healthBar.Configure(team == Team.Friendly, isLeader || isChampion, (archetype != null && archetype.isBoss) || isChampion ? 2.35f : 1.65f);
            _healthBar.UpdateHealth(_hp, _maxHP);

            CombatCoordinator.Instance?.Register(this);

            if (team == Team.Friendly)
            {
                if (_crowdManager == null)
                {
                    _crowdManager = FindFirstObjectByType<CrowdFormationManager>();
                }
                _crowdManager?.RegisterFriendly(this);
            }
            else
            {
                _crowdManager?.UnregisterFriendly(this);
            }

            if (bodyRenderer != null && _defaultSharedMaterial != null)
            {
                bodyRenderer.sharedMaterial = (isChampion && championMaterial != null)
                    ? championMaterial
                    : _defaultSharedMaterial;
                MaterialTintUtility.SetColor(bodyRenderer, RestBodyColor());
            }

            if (visualRoot != null)
            {
                visualRoot.localPosition = _defaultVisualLocalPos;
                visualRoot.localRotation = Quaternion.identity;
                visualRoot.localScale = _defaultVisualLocalScale * 0.35f;
            }

            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
        }

        private void ApplyGuardianTraits(int baseHp, int baseDmg, EcoSwarmConfig cfg)
        {
            float baseSpeed = cfg != null ? cfg.guardianSpeed : 6.5f;
            switch (guardianType)
            {
                case GuardianType.Rock:
                    _hp = Mathf.Max(1, baseHp + (cfg != null ? cfg.rockBonusHP : 2));
                    _baseDamage = Mathf.Max(1, baseDmg + (cfg != null ? cfg.rockBonusDamage : 1));
                    _moveSpeed = baseSpeed * (cfg != null ? cfg.rockSpeedMultiplier : 0.78f);
                    break;
                case GuardianType.Water:
                    _hp = Mathf.Max(1, baseHp);
                    _baseDamage = Mathf.Max(1, baseDmg);
                    _moveSpeed = baseSpeed * (cfg != null ? cfg.waterSpeedMultiplier : 1.08f);
                    break;
                case GuardianType.Vine:
                    _hp = Mathf.Max(1, baseHp);
                    _baseDamage = Mathf.Max(1, baseDmg);
                    _moveSpeed = baseSpeed;
                    break;
                default:
                    _hp = Mathf.Max(1, baseHp);
                    _baseDamage = Mathf.Max(1, baseDmg);
                    _moveSpeed = baseSpeed;
                    break;
            }
        }

        /// <summary>
        /// Slows an enemy unit temporarily (triggered when hit or snared by a Vine Guardian).
        /// </summary>
        public void ApplySlow(float speedMultiplier, float duration)
        {
            if (_isConsumed) return;
            _slowMultiplier = Mathf.Clamp(speedMultiplier, 0.2f, 1f);
            _slowTimer = Mathf.Max(_slowTimer, duration);
        }

        public bool HasTriggeredGate(int gateInstanceId) => _triggeredGateIds.Contains(gateInstanceId);

        public void MarkGateTriggered(int gateInstanceId) => _triggeredGateIds.Add(gateInstanceId);

        public void CopyTriggeredGatesFrom(UnitAgent source)
        {
            if (source == null) return;
            foreach (int id in source._triggeredGateIds)
            {
                _triggeredGateIds.Add(id);
            }
        }

        public void CopyTriggeredGatesTo(List<int> destination)
        {
            if (destination == null) return;
            foreach (int id in _triggeredGateIds) destination.Add(id);
        }

        public void MarkGatesTriggered(List<int> gateIds, int start, int count)
        {
            if (gateIds == null) return;
            int end = Mathf.Min(gateIds.Count, start + count);
            for (int i = start; i < end; i++) _triggeredGateIds.Add(gateIds[i]);
        }

        public void ConfigureAsEnemyRole(int hp, int damage, float speed, bool isCommander, Vector3 scaleMult)
        {
            _hp = Mathf.Max(1, hp);
            _maxHP = _hp;
            _baseDamage = Mathf.Max(1, damage);
            _moveSpeed = Mathf.Max(1f, speed);
            transform.localScale = Vector3.Scale(_defaultScale, scaleMult);
            if (_enemyAI == null) _enemyAI = GetComponent<EnemyAIController>();
            _enemyAI?.ConfigureAsCommander(isCommander);
            _healthBar?.Configure(false, isCommander, isCommander ? 2.0f : 1.65f);
            _healthBar?.UpdateHealth(_hp, _maxHP);
        }

        /// <summary>
        /// Gives a pooled enemy a combat role (archer range, heavy knockback). Call after Initialize / ConfigureAsEnemyRole.
        /// </summary>
        public void ConfigureEnemyCombatProfile(float attackRange, float attackCooldown, float detectionRange, bool knockbackOnHit)
        {
            _attackRange = Mathf.Max(1.1f, attackRange);
            _attackCooldown = Mathf.Max(0.25f, attackCooldown);
            _detectionRange = Mathf.Max(_attackRange + 1.5f, detectionRange);
            _knockbackOnHit = knockbackOnHit;
        }

        /// <summary>
        /// Tints the body until the unit returns to its pool (hit flashes return to this colour).
        /// </summary>
        public void SetBodyTint(Color tint)
        {
            _hasTintOverride = true;
            _tintOverride = tint;
            if (bodyRenderer != null) MaterialTintUtility.SetColor(bodyRenderer, tint);
        }

        /// <summary>
        /// Adds an outside velocity (river current, knockback) for a short time without teleporting the unit.
        /// Call every physics step to keep a constant push (holdTime ~0.1s).
        /// </summary>
        public void ApplyExternalPush(Vector3 velocity, float holdTime)
        {
            if (_isConsumed || _isDying) return;
            velocity.y = 0f;
            _pushVelocity = velocity;
            _pushTimer = Mathf.Max(_pushTimer, holdTime);
        }

        private Color RestBodyColor()
        {
            if (_hasTintOverride) return _tintOverride;
            return MaterialTintUtility.GetSharedColor(bodyRenderer, Color.white);
        }

        public bool TakeClashDamage(int dmg)
        {
            if (_isConsumed || _isDying) return true;
            _hp = Mathf.Max(0, _hp - Mathf.Max(1, dmg));
            _healthBar?.UpdateHealth(_hp, _maxHP);

            if (_hp <= 0)
            {
                BeginDeath();
                return true;
            }

            _hitReactTimer = 0.14f;
            animatorDriver?.TriggerHit();
            if (bodyRenderer != null)
            {
                MaterialTintUtility.SetColor(bodyRenderer, Color.white);
            }
            return false;
        }

        public void TriggerVaultJump()
        {
            animatorDriver?.TriggerJump();
        }

        public void HandleAnimationAttackImpact()
        {
            if (_isConsumed || _isDying || _pendingMeleeTarget == null) return;
            UnitAgent target = _pendingMeleeTarget;
            _pendingMeleeTarget = null;
            _pendingAttackFallbackTimer = 0f;
            DeliverMeleeHit(target);
        }

        public void HandleAnimationDefeatComplete()
        {
            if (_isDying && !_isConsumed)
            {
                Consume();
            }
        }

        private void BeginDeath()
        {
            if (_isDying || _isConsumed) return;
            _isDying = true;
            _deathTimer = 0f;
            _pendingMeleeTarget = null;
            _pendingAttackFallbackTimer = 0f;
            if (_collider != null) _collider.enabled = false;
            if (_rb != null) _rb.linearVelocity = Vector3.zero;
            ClearTarget();
            CombatCoordinator.Instance?.Unregister(this);
            _crowdManager?.UnregisterFriendly(this);
            _healthBar?.Hide();
            animatorDriver?.TriggerDeath();
            if (team == Team.Enemy) _gameManager?.RegisterEnemyDefeated();
            else if (team == Team.Friendly) _gameManager?.RegisterFriendlyLost();
        }

        public void Consume()
        {
            if (_isConsumed) return;

            _isConsumed = true;
            _isDying = false;
            ClearTarget();
            CombatCoordinator.Instance?.Unregister(this);
            _crowdManager?.UnregisterFriendly(this);
            _healthBar?.Hide();
            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
            }

            if (_ownerPool != null)
            {
                _ownerPool.Return(gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            bool hasAnimCtrl = animatorDriver != null && animatorDriver.IsControllerReady;

            if (_isDying)
            {
                _deathTimer += Time.deltaTime;
                if (!hasAnimCtrl && visualRoot != null)
                {
                    float t = Mathf.Clamp01(_deathTimer / 0.24f);
                    visualRoot.localRotation = Quaternion.Euler(-84f * t, 0f, 0f);
                    visualRoot.localScale = _defaultVisualLocalScale * Mathf.Lerp(1f, 0.35f, t);
                }
                float maxDeathWait = hasAnimCtrl ? 0.34f : 0.24f;
                if (_deathTimer >= maxDeathWait) Consume();
                return;
            }

            if (_slowTimer > 0f)
            {
                _slowTimer -= Time.deltaTime;
                if (_slowTimer <= 0f)
                {
                    _slowMultiplier = 1f;
                }
            }

            if (_hitReactTimer > 0f)
            {
                _hitReactTimer -= Time.deltaTime;
                if (_hitReactTimer <= 0f && bodyRenderer != null)
                {
                    MaterialTintUtility.SetColor(bodyRenderer, RestBodyColor());
                }
            }

            if (_attackLungeTimer > 0f)
            {
                _attackLungeTimer -= Time.deltaTime;
            }

            bool surgeActive = team == Team.Friendly && _gameManager != null && _gameManager.IsVictorySurge;
            if (_isConsumed || _gameManager == null || (!_gameManager.IsPlaying && !surgeActive))
            {
                animatorDriver?.UpdateLocomotion(0f, false);
                return;
            }

            if (_pendingAttackFallbackTimer > 0f)
            {
                _pendingAttackFallbackTimer -= Time.deltaTime;
                if (_pendingAttackFallbackTimer <= 0f && _pendingMeleeTarget != null)
                {
                    HandleAnimationAttackImpact();
                }
            }

            if (!surgeActive) TickCombat();

            float currentSpeed = _rb != null ? _rb.linearVelocity.magnitude : _moveSpeed * _slowMultiplier;
            bool inCombat = _currentTarget != null;
            animatorDriver?.UpdateLocomotion(currentSpeed, inCombat);

            if (visualRoot == null)
            {
                return;
            }

            _animTime += Time.deltaTime;

            if (_animTime < spawnPopDuration)
            {
                float t = Mathf.Clamp01(_animTime / spawnPopDuration);
                float overshoot = Mathf.Sin(t * Mathf.PI) * 0.20f;
                float pop = Mathf.Lerp(0.28f, 1.0f, t) + overshoot;
                visualRoot.localScale = _defaultVisualLocalScale * pop;
            }
            else if (_hitReactTimer > 0f)
            {
                visualRoot.localScale = new Vector3(_defaultVisualLocalScale.x * 1.14f, _defaultVisualLocalScale.y * 0.86f, _defaultVisualLocalScale.z * 1.14f);
            }
            else if (_isChampion)
            {
                float auraPulse = 1f + Mathf.Sin(_animTime * 6.5f) * 0.045f;
                visualRoot.localScale = _defaultVisualLocalScale * auraPulse;
            }
            else
            {
                visualRoot.localScale = _defaultVisualLocalScale;
            }

            if (hasAnimCtrl)
            {
                visualRoot.localPosition = _defaultVisualLocalPos;
                visualRoot.localRotation = Quaternion.identity;
                return;
            }

            float phase = (_animTime * walkCycleSpeed * _slowMultiplier) + _animPhaseOffset;
            float hopY = currentSpeed > 0.2f ? Mathf.Abs(Mathf.Sin(phase)) * hopHeight : 0f;
            float roll = currentSpeed > 0.2f ? Mathf.Sin(phase) * waddleAngle : 0f;
            float lungeZ = _attackLungeTimer > 0f ? Mathf.Sin((_attackLungeTimer / 0.12f) * Mathf.PI) * 0.26f : 0f;

            visualRoot.localPosition = new Vector3(_defaultVisualLocalPos.x, _defaultVisualLocalPos.y + hopY, _defaultVisualLocalPos.z + lungeZ);
            visualRoot.localRotation = Quaternion.Euler(forwardTilt + (_attackLungeTimer > 0f ? 14f : 0f), 0f, roll);
        }

        private void TickCombat()
        {
            _attackTimer += Time.deltaTime;
            _scanTimer -= Time.deltaTime;

            if (_scanTimer <= 0f)
            {
                _scanTimer = 0.15f;
                if (CombatCoordinator.Instance != null)
                {
                    UnitAgent picked = CombatCoordinator.Instance.AcquireTarget(this, _detectionRange, _currentTarget);
                    AssignTarget(picked);
                }
            }

            if (_currentTarget == null) return;

            if (!CombatCoordinator.IsTargetValid(this, _currentTarget, (_detectionRange * 1.4f) * (_detectionRange * 1.4f)))
            {
                ClearTarget();
                return;
            }

            Vector3 toTarget = _currentTarget.CachedPosition - CachedPosition;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;

            if (toTarget.sqrMagnitude > 0.001f)
            {
                Quaternion aim = Quaternion.LookRotation(toTarget.normalized);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, aim, 540f * Time.deltaTime);
            }

            if (dist <= _attackRange && _attackTimer >= _attackCooldown)
            {
                _attackTimer = 0f;
                ExecuteAttack(_currentTarget, toTarget.normalized);
            }
        }

        private void ExecuteAttack(UnitAgent target, Vector3 dir)
        {
            if (target == null || target.IsConsumed || target.IsDying) return;
            animatorDriver?.TriggerAttack();
            _attackLungeTimer = 0.12f;

            bool isRanged = _attackRange > 2.4f;
            ObjectPool arrowPool = ResolveArrowPool();
            if (isRanged && arrowPool != null)
            {
                FactionSide side = team == Team.Friendly ? FactionSide.Friendly : FactionSide.Enemy;
                GameObject projObj = arrowPool.Get(CachedPosition + Vector3.up * 0.85f + dir * 0.45f, Quaternion.LookRotation(dir));
                if (projObj.TryGetComponent<ArrowProjectile>(out var arrow))
                {
                    arrow.Launch(side, _baseDamage, dir, arrowPool);
                }
                return;
            }

            if (animatorDriver != null && animatorDriver.IsControllerReady)
            {
                // Damage lands cleanly at the Punch / Jab AnimationEvent impact frame
                _pendingMeleeTarget = target;
                _pendingAttackFallbackTimer = 0.20f;
            }
            else
            {
                DeliverMeleeHit(target);
            }
        }

        private void DeliverMeleeHit(UnitAgent target)
        {
            if (target == null || target.IsConsumed || target.IsDying) return;
            Vector3 midpoint = (CachedPosition + target.CachedPosition) * 0.5f;
            if (team == Team.Friendly)
            {
                if (guardianType == GuardianType.Vine) ApplyVineSlowPulse(target.CachedPosition);
                else if (guardianType == GuardianType.Water) _feedbackManager?.OnWaterSplash(midpoint);
            }

            target.TakeClashDamage(_baseDamage);
            if (_knockbackOnHit && !target.IsConsumed && !target.IsDying)
            {
                Vector3 shove = target.CachedPosition - CachedPosition;
                shove.y = 0f;
                if (shove.sqrMagnitude > 0.0001f) target.ApplyExternalPush(shove.normalized * 7f, 0.16f);
            }
            _feedbackManager?.OnUnitClash(midpoint);
        }

        private ObjectPool ResolveArrowPool()
        {
            if (projectilePool != null) return projectilePool;
            if (_cachedArrowPool == null)
            {
                var go = GameObject.Find("ArrowPool");
                if (go != null) _cachedArrowPool = go.GetComponent<ObjectPool>();
            }
            return _cachedArrowPool;
        }

        private void FixedUpdate()
        {
            bool surgeActive = team == Team.Friendly && _gameManager != null && _gameManager.IsVictorySurge;
            if (_isConsumed || _isDying || _gameManager == null || (!_gameManager.IsPlaying && !surgeActive))
            {
                _rb.linearVelocity = Vector3.zero;
                return;
            }

            if (surgeActive)
            {
                Vector3 toBase = new Vector3(0f, _rb.position.y, 12.2f) - _rb.position;
                toBase.y = 0f;
                Vector3 dir = toBase.sqrMagnitude > 0.01f ? toBase.normalized : Vector3.forward;
                _rb.linearVelocity = dir * (_moveSpeed * 1.85f);
                return;
            }

            if (Mathf.Abs(_rb.position.z) > maxBattlefieldZ)
            {
                Consume();
                return;
            }

            float effectiveSpeed = _moveSpeed * _slowMultiplier;
            float limit = _config != null ? _config.laneBoundaryX : 5.2f;
            Vector3 velocity;

            if (team == Team.Friendly && _crowdManager != null)
            {
                velocity = _crowdManager.ComputeFriendlyVelocity(this, _rb.position, effectiveSpeed);
                velocity.x += ComputeSolidObstacleAvoidance();

                if (_currentTarget != null && !_currentTarget.IsConsumed && !_currentTarget.IsDying)
                {
                    Vector3 toTarget = _currentTarget.CachedPosition - _rb.position;
                    toTarget.y = 0f;
                    float dist = toTarget.magnitude;
                    if (dist <= _attackRange * 0.92f)
                    {
                        velocity.x *= 0.25f;
                        velocity.z *= 0.12f;
                    }
                    else if (dist <= _detectionRange && dist > 0.05f)
                    {
                        velocity.x = Mathf.Lerp(velocity.x, (toTarget.x / dist) * effectiveSpeed, 0.55f);
                    }
                }
            }
            else if (team == Team.Enemy && _enemyAI != null)
            {
                float aiSpeed = _moveSpeed * _enemyAI.GetEffectiveSpeedMultiplier(_slowMultiplier);
                velocity = _enemyAI.ComputeMoveVelocity(this, aiSpeed, _attackRange, limit);
            }
            else
            {
                float zDir = team == Team.Friendly ? 1f : -1f;
                float xCorrection = 0f;
                if (_rb.position.x > limit) xCorrection = -laneCorrectionStrength;
                else if (_rb.position.x < -limit) xCorrection = laneCorrectionStrength;
                velocity = new Vector3(xCorrection, 0f, zDir * effectiveSpeed);
            }

            if (_pushTimer > 0f)
            {
                _pushTimer -= Time.fixedDeltaTime;
                velocity += _pushVelocity;
                if (_pushTimer <= 0f) _pushVelocity = Vector3.zero;
            }

            _rb.linearVelocity = velocity;
        }

        private float ComputeSolidObstacleAvoidance()
        {
            if (_obstacleLayerMask == 0) return 0f;
            float probeDist = _config != null ? _config.obstacleAvoidDistance : 2.1f;
            float avoidForce = _config != null ? _config.obstacleAvoidStrength : 9.0f;

            Vector3 origin = _rb.position + Vector3.up * 0.4f;
            if (Physics.SphereCast(origin, 0.36f, Vector3.forward, out RaycastHit hit, probeDist, _obstacleLayerMask, QueryTriggerInteraction.Collide))
            {
                if (hit.collider != null && hit.collider.TryGetComponent<BlockerObstacle>(out var blocker)
                    && blocker.IsSolidBlocking)
                {
                    float centerX = hit.collider.bounds.center.x;
                    float steerSign = _rb.position.x >= centerX ? 1f : -1f;
                    float urgency = 1f - Mathf.Clamp01(hit.distance / probeDist);
                    return steerSign * avoidForce * Mathf.Lerp(0.45f, 1.15f, urgency);
                }
            }
            return 0f;
        }

        private void OnTriggerEnter(Collider other)
        {
            // Trigger overlaps are preserved for EnemyBase, PlayerDefenseLine, Gates, Pickups, and BlockerObstacle;
            // Unit-vs-unit fighting is driven by CombatCoordinator cooldown attacks in TickCombat().
        }

        private void ApplyVineSlowPulse(Vector3 center)
        {
            float slowMult = _config != null ? _config.vineSlowMultiplier : 0.42f;
            float slowDur = _config != null ? _config.vineSlowDuration : 3.0f;
            float radius = _config != null ? _config.vineSlowRadius : 2.4f;

            int count = Physics.OverlapSphereNonAlloc(center, radius, _vineOverlapBuffer);
            bool snaredAny = false;
            for (int i = 0; i < count; i++)
            {
                if (_vineOverlapBuffer[i] != null && _vineOverlapBuffer[i].TryGetComponent<UnitAgent>(out var nearby))
                {
                    if (nearby.UnitTeam == Team.Enemy && !nearby.IsConsumed)
                    {
                        nearby.ApplySlow(slowMult, slowDur);
                        snaredAny = true;
                    }
                }
            }

            if (snaredAny)
            {
                _feedbackManager?.OnVineSnare(center);
            }
        }
    }
}

using UnityEngine;
using UnityEngine.EventSystems;

namespace EcoSwarm
{
    /// <summary>
    /// Handles player drag/keyboard aiming, continuous guardian spawning, upgrade scaling,
    /// and visible cannon evolution (launching golden Champion guardians at Tier 3).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CannonController : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private EcoSwarmConfig config;
        [SerializeField] private ObjectPool friendlyPool;
        [SerializeField] private ObjectPool rockPool;
        [SerializeField] private ObjectPool waterPool;
        [SerializeField] private ObjectPool vinePool;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private Transform cannonVisual;
        [SerializeField] private CannonEvolution cannonEvolution;
        [SerializeField] private CrowdFormationManager crowdManager;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private FeedbackManager feedbackManager;

        [Header("Upgrade Assets")]
        [SerializeField] private UpgradeData fireRateUpgrade;
        [SerializeField] private UpgradeData strengthUpgrade;

        [Header("Recoil & Track Animation")]
        [SerializeField] private float recoilScaleZ = 0.84f;
        [SerializeField] private float recoilRecoverySpeed = 14f;
        [SerializeField] private float barrelKickDistance = 0.24f;
        [SerializeField] private float maxBankAngle = 8f;
        [SerializeField] private float wheelSpinMultiplier = 115f;
        [SerializeField] private Transform wheelLeft;
        [SerializeField] private Transform wheelRight;
        [SerializeField] private Transform railRollerFront;
        [SerializeField] private Transform railRollerBack;
        [SerializeField] private Transform barrelRecoilGroup;
        [SerializeField] private Transform muzzleFlashVisual;
        [SerializeField] private ParticleSystem muzzleParticles;

        private Rigidbody _rb;
        private float _targetX;
        private float _lastPointerX;
        private float _prevWorldX;
        private float _smoothedVelX;
        private float _barrelKickZ;
        private float _pitchKickDeg;
        private float _muzzleFlashTimer;
        private bool _isDragging;
        private float _fireTimer;
        private int _shotCounter;
        private int _specialCycleIndex;
        private float _effectiveLaunchRate;
        private int _guardianHP;
        private int _guardianDamage;
        private bool _championEnabled;
        private float _championCharge;
        private Vector3 _baseVisualScale = Vector3.one;
        private Vector3 _baseBarrelLocalPos = Vector3.zero;
        private Vector3 _baseMuzzleFlashScale = Vector3.one;

        // Player-chosen special guardians (index 0 = Rock, 1 = Water, 2 = Vine)
        private readonly float[] _specialCharge = { 0.5f, 0.5f, 0.5f };
        private UnitAgent.GuardianType _activeSpecial = UnitAgent.GuardianType.Leaf;
        private int _specialShotsLeft;

        public UnitAgent.GuardianType ActiveGuardianType => _activeSpecial;
        public int ActiveSpecialShotsLeft => _specialShotsLeft;
        public bool PlayerChoosesGuardians => config == null || config.playerChoosesGuardianType;
        public event System.Action OnGuardianSelectionChanged;

        public float ChampionCharge01 => Mathf.Clamp01(_championCharge);
        public bool IsChampionReady => _championCharge >= 0.999f;
        public event System.Action<float> OnChampionChargeChanged;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.useGravity = false;
            _rb.constraints = RigidbodyConstraints.FreezePositionY
                            | RigidbodyConstraints.FreezePositionZ
                            | RigidbodyConstraints.FreezeRotation;

            _targetX = transform.position.x;
            _prevWorldX = transform.position.x;
            if (crowdManager == null) crowdManager = FindFirstObjectByType<CrowdFormationManager>();

            if (cannonVisual != null)
            {
                _baseVisualScale = Vector3.one;
                if (wheelLeft == null) wheelLeft = cannonVisual.Find("Wheel_L");
                if (wheelRight == null) wheelRight = cannonVisual.Find("Wheel_R");
                if (railRollerFront == null) railRollerFront = cannonVisual.Find("RailRoller_Front");
                if (railRollerBack == null) railRollerBack = cannonVisual.Find("RailRoller_Back");
            }
            ResolveActiveBarrelGroup();
            if (muzzleFlashVisual == null && muzzlePoint != null)
            {
                muzzleFlashVisual = muzzlePoint.Find("MuzzleFlash");
            }
            if (muzzleFlashVisual != null)
            {
                _baseMuzzleFlashScale = muzzleFlashVisual.localScale;
                muzzleFlashVisual.gameObject.SetActive(false);
            }
            if (muzzleParticles == null && muzzlePoint != null)
            {
                muzzleParticles = muzzlePoint.GetComponentInChildren<ParticleSystem>(true);
            }
        }

        private void Start()
        {
            if (PlayerChoosesGuardians && GetComponent<GuardianHandUI>() == null)
            {
                gameObject.AddComponent<GuardianHandUI>().Bind(this, gameManager);
            }
            if (crowdManager != null && GetComponent<CrowdCountBubble>() == null)
            {
                gameObject.AddComponent<CrowdCountBubble>().Bind(crowdManager, gameManager);
            }
            ApplyUpgradesAndEvolution();
            _championCharge = 0f;
            OnChampionChargeChanged?.Invoke(_championCharge);
        }

        /// <summary>
        /// Reads saved upgrade levels and updates launch rate, guardian strength, and cannon model tier.
        /// </summary>
        public void ApplyUpgradesAndEvolution()
        {
            SaveData save = SaveSystem.Data;
            int fireLv = save.upgradeLevels[0];
            int strLv = save.upgradeLevels[1];

            float bonusRate = fireRateUpgrade != null ? fireRateUpgrade.ValueAt(fireLv) : fireLv;
            _effectiveLaunchRate = (config != null ? config.launchRate : 4f) + bonusRate;

            int bonusStrength = strengthUpgrade != null ? Mathf.RoundToInt(strengthUpgrade.ValueAt(strLv)) : strLv;
            _guardianHP = 1 + bonusStrength;
            _guardianDamage = (config != null ? config.guardianDamageToBase : 1) + (bonusStrength / 2);

            int totalLv = SaveSystem.GetTotalUpgradeLevel();
            if (cannonEvolution != null)
            {
                cannonEvolution.ApplyEvolution(totalLv);
                _championEnabled = cannonEvolution.IsChampionUnlocked(totalLv);
            }
            ResolveActiveBarrelGroup();
        }

        public void AddChampionCharge(float amount)
        {
            float next = Mathf.Clamp01(_championCharge + amount);
            if (!Mathf.Approximately(next, _championCharge))
            {
                _championCharge = next;
                OnChampionChargeChanged?.Invoke(_championCharge);
            }
        }

        public bool TryReleaseChampionShot()
        {
            if (!IsChampionReady || friendlyPool == null || muzzlePoint == null || gameManager == null || !gameManager.IsPlaying)
            {
                return false;
            }
            if (crowdManager != null && !crowdManager.CanSpawnFriendly()) return false;

            _championCharge = 0f;
            OnChampionChargeChanged?.Invoke(0f);

            int champHp = Mathf.Max(8, _guardianHP + 7);
            int champDmg = Mathf.Max(4, _guardianDamage + 3);
            Vector3 spawnPos = muzzlePoint.position;
            GameObject unitObj = friendlyPool.Get(spawnPos, Quaternion.identity);
            if (unitObj != null && unitObj.TryGetComponent<UnitAgent>(out var unit))
            {
                unit.Initialize(UnitAgent.Team.Friendly, friendlyPool, config, gameManager, feedbackManager, champHp, champDmg, isChampion: true);
                unit.TriggerVaultJump();
            }

            ApplyRecoilVisual(isChampion: true);
            gameManager.RegisterGuardianSpawned();
            feedbackManager?.OnGuardianSpawned(spawnPos, true);
            feedbackManager?.OnGateTriggered(spawnPos + Vector3.up * 1.1f, "CHAMPION!");
            return true;
        }

        private void Update()
        {
            UpdateTrackAndRecoilVisuals();

            if (gameManager == null || !gameManager.IsPlaying || config == null)
            {
                _isDragging = false;
                return;
            }

            HandleAimInput();
            HandleFireInput();
            TickSpecialCharges();
            HandleGuardianHotkeys();

            if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.Q))
            {
                crowdManager?.CycleFormation();
            }
        }

        private static int SpecialIndex(UnitAgent.GuardianType type)
        {
            return type switch
            {
                UnitAgent.GuardianType.Rock => 0,
                UnitAgent.GuardianType.Water => 1,
                UnitAgent.GuardianType.Vine => 2,
                _ => -1
            };
        }

        private float RechargeSeconds(int index)
        {
            if (config == null) return 5f;
            return index switch
            {
                0 => Mathf.Max(0.5f, config.rockRechargeSeconds),
                1 => Mathf.Max(0.5f, config.waterRechargeSeconds),
                _ => Mathf.Max(0.5f, config.vineRechargeSeconds)
            };
        }

        /// <summary>
        /// 0..1 charge of a special guardian button (Leaf is always 1).
        /// </summary>
        public float GetSpecialCharge01(UnitAgent.GuardianType type)
        {
            int idx = SpecialIndex(type);
            return idx < 0 ? 1f : Mathf.Clamp01(_specialCharge[idx]);
        }

        /// <summary>
        /// Called by the guardian buttons / keys 1-4. Leaf cancels back to the default stream.
        /// </summary>
        public bool TrySelectGuardianType(UnitAgent.GuardianType type)
        {
            if (gameManager == null || !gameManager.IsPlaying) return false;
            int idx = SpecialIndex(type);
            if (idx < 0)
            {
                if (_activeSpecial == UnitAgent.GuardianType.Leaf) return false;
                _activeSpecial = UnitAgent.GuardianType.Leaf;
                _specialShotsLeft = 0;
                OnGuardianSelectionChanged?.Invoke();
                return true;
            }
            if (_specialCharge[idx] < 0.999f || _activeSpecial == type) return false;

            // Switching away from an unfinished special forfeits its remaining shots
            _specialCharge[idx] = 0f;
            _activeSpecial = type;
            _specialShotsLeft = config != null ? Mathf.Max(1, config.specialShotsPerCharge) : 5;
            gameManager.NotifyFirstInput();
            if (muzzlePoint != null)
            {
                Color c = type switch
                {
                    UnitAgent.GuardianType.Rock => new Color(0.85f, 0.75f, 0.6f),
                    UnitAgent.GuardianType.Water => new Color(0.4f, 0.85f, 1f),
                    _ => new Color(0.45f, 1f, 0.45f)
                };
                feedbackManager?.ShowWorldPopup(muzzlePoint.position + Vector3.up * 1.2f, $"{type.ToString().ToUpper()} x{_specialShotsLeft}", c);
            }
            _barrelKickZ = -barrelKickDistance * 0.6f;
            _pitchKickDeg = 6f;
            OnGuardianSelectionChanged?.Invoke();
            return true;
        }

        private void TickSpecialCharges()
        {
            if (!PlayerChoosesGuardians) return;
            for (int i = 0; i < _specialCharge.Length; i++)
            {
                if (SpecialIndex(_activeSpecial) == i) continue; // meter refills after its shots are used
                if (_specialCharge[i] < 1f)
                {
                    _specialCharge[i] = Mathf.Min(1f, _specialCharge[i] + Time.deltaTime / RechargeSeconds(i));
                }
            }
        }

        private void HandleGuardianHotkeys()
        {
            if (!PlayerChoosesGuardians) return;
            if (Input.GetKeyDown(KeyCode.Alpha1)) TrySelectGuardianType(UnitAgent.GuardianType.Leaf);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) TrySelectGuardianType(UnitAgent.GuardianType.Rock);
            else if (Input.GetKeyDown(KeyCode.Alpha3)) TrySelectGuardianType(UnitAgent.GuardianType.Water);
            else if (Input.GetKeyDown(KeyCode.Alpha4)) TrySelectGuardianType(UnitAgent.GuardianType.Vine);
        }

        private void HandleAimInput()
        {
            if (Input.GetMouseButtonDown(0))
            {
                if (IsPointerOverUi()) return;
                _isDragging = true;
                _lastPointerX = Input.mousePosition.x;
                gameManager.NotifyFirstInput();
            }
            else if (Input.GetMouseButton(0) && _isDragging)
            {
                float deltaPixels = Input.mousePosition.x - _lastPointerX;
                _lastPointerX = Input.mousePosition.x;
                _targetX += deltaPixels * config.dragSensitivity;
            }
            else if (Input.GetMouseButtonUp(0))
            {
                _isDragging = false;
            }

            float horizontalAxis = Input.GetAxisRaw("Horizontal");
            if (Mathf.Abs(horizontalAxis) > 0.01f)
            {
                _targetX += horizontalAxis * config.cannonMoveSpeed * Time.deltaTime;
                gameManager.NotifyFirstInput();
            }

            _targetX = Mathf.Clamp(_targetX, -config.cannonHorizontalLimit, config.cannonHorizontalLimit);
        }

        private void HandleFireInput()
        {
            if (Input.GetMouseButtonDown(0) && IsPointerOverUi()) return;

            bool firePressedThisFrame = Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space);
            bool holdingFire = (_isDragging && Input.GetMouseButton(0)) || Input.GetKey(KeyCode.Space);

            float interval = 1f / Mathf.Max(0.1f, _effectiveLaunchRate);

            if (firePressedThisFrame)
            {
                _fireTimer = interval;
                gameManager.NotifyFirstInput();
            }

            if (!holdingFire)
            {
                _fireTimer = Mathf.Min(_fireTimer, interval * 0.5f);
                return;
            }

            _fireTimer += Time.deltaTime;
            if (_fireTimer >= interval)
            {
                _fireTimer -= interval;
                if (IsChampionReady)
                {
                    TryReleaseChampionShot();
                }
                else
                {
                    SpawnGuardian();
                }
            }
        }

        private void FixedUpdate()
        {
            if (gameManager == null || !gameManager.IsPlaying || config == null)
            {
                _rb.linearVelocity = Vector3.zero;
                return;
            }

            float deltaX = _targetX - _rb.position.x;
            if (Mathf.Abs(deltaX) < 0.005f)
            {
                _rb.linearVelocity = Vector3.zero;
                return;
            }

            float desiredSpeed = deltaX / Time.fixedDeltaTime;
            float maxSpeed = config.cannonMoveSpeed * 2f;
            _rb.linearVelocity = new Vector3(Mathf.Clamp(desiredSpeed, -maxSpeed, maxSpeed), 0f, 0f);
        }

        private void SpawnGuardian()
        {
            if (friendlyPool == null || muzzlePoint == null) return;
            if (crowdManager != null && !crowdManager.CanSpawnFriendly()) return;

            _shotCounter++;
            ObjectPool targetPool = SelectGuardianPool();
            bool isChamp = _championEnabled && (_shotCounter % 5 == 0);
            int hp = isChamp ? _guardianHP + 2 : _guardianHP;
            int dmg = isChamp ? _guardianDamage + 2 : _guardianDamage;

            float jitter = Random.Range(-config.spawnJitterX, config.spawnJitterX);
            Vector3 spawnPos = muzzlePoint.position + new Vector3(jitter, 0f, 0f);
            GameObject unitObj = targetPool.Get(spawnPos, Quaternion.identity);

            if (unitObj.TryGetComponent<UnitAgent>(out var unit))
            {
                unit.Initialize(UnitAgent.Team.Friendly, targetPool, config, gameManager, feedbackManager, hp, dmg, isChamp);
                unit.TriggerVaultJump();
            }

            ApplyRecoilVisual(isChamp);
            gameManager.RegisterGuardianSpawned();
            feedbackManager?.OnGuardianSpawned(muzzlePoint.position, isChamp);
            AddChampionCharge(0.085f);
        }

        /// <summary>
        /// Keeps Leaf Guardian as the default crowd unit while gradually mixing in Rock, Water, and Vine guardians.
        /// </summary>
        private ObjectPool SelectGuardianPool()
        {
            if (PlayerChoosesGuardians)
            {
                if (_activeSpecial == UnitAgent.GuardianType.Leaf || _specialShotsLeft <= 0) return friendlyPool;
                ObjectPool chosenPool = _activeSpecial switch
                {
                    UnitAgent.GuardianType.Rock => rockPool,
                    UnitAgent.GuardianType.Water => waterPool,
                    _ => vinePool
                };
                _specialShotsLeft--;
                if (_specialShotsLeft <= 0)
                {
                    _activeSpecial = UnitAgent.GuardianType.Leaf;
                }
                OnGuardianSelectionChanged?.Invoke();
                return chosenPool != null ? chosenPool : friendlyPool;
            }

            int startShot = config != null ? Mathf.Max(1, config.specialGuardianStartShot) : 5;
            int cadence = config != null ? Mathf.Max(2, config.specialGuardianCadence) : 4;

            if (_shotCounter < startShot || (_shotCounter - startShot) % cadence != 0)
            {
                return friendlyPool;
            }

            int pick = _specialCycleIndex % 3;
            _specialCycleIndex++;

            ObjectPool chosen = pick switch
            {
                0 => rockPool,
                1 => waterPool,
                _ => vinePool
            };

            return chosen != null ? chosen : friendlyPool;
        }

        private void ResolveActiveBarrelGroup()
        {
            if (cannonVisual == null) return;

            // Track whichever evolution tier barrel root is currently active for clean Z-kickback
            string[] candidates = { "Tier3_Titan", "Tier2_Twin", "Tier1_Single" };
            for (int i = 0; i < candidates.Length; i++)
            {
                Transform t = cannonVisual.Find(candidates[i]);
                if (t != null && t.gameObject.activeSelf)
                {
                    if (barrelRecoilGroup != t)
                    {
                        if (barrelRecoilGroup != null) barrelRecoilGroup.localPosition = _baseBarrelLocalPos;
                        barrelRecoilGroup = t;
                        _baseBarrelLocalPos = Vector3.zero;
                    }
                    return;
                }
            }
        }

        private void ApplyRecoilVisual(bool isChampion = false)
        {
            float punchScale = isChampion ? 1.55f : 1f;
            if (cannonVisual != null)
            {
                cannonVisual.localScale = new Vector3(
                    _baseVisualScale.x * (isChampion ? 1.16f : 1.10f),
                    _baseVisualScale.y * (isChampion ? 1.12f : 1.06f),
                    _baseVisualScale.z * (isChampion ? Mathf.Max(0.70f, recoilScaleZ - 0.08f) : recoilScaleZ));
            }

            _barrelKickZ = -barrelKickDistance * punchScale;
            _pitchKickDeg = isChampion ? -7.5f : -4.2f;
            _muzzleFlashTimer = isChampion ? 0.11f : 0.065f;

            if (muzzleFlashVisual != null)
            {
                muzzleFlashVisual.gameObject.SetActive(true);
                muzzleFlashVisual.localScale = _baseMuzzleFlashScale * (isChampion ? 1.55f : 1.05f);
            }

            if (muzzleParticles != null)
            {
                var emitParams = new ParticleSystem.EmitParams
                {
                    startColor = isChampion ? new Color(1f, 0.85f, 0.22f, 1f) : new Color(0.28f, 0.92f, 1f, 1f)
                };
                muzzleParticles.Emit(emitParams, isChampion ? 18 : 8);
            }

            if (wheelLeft != null) wheelLeft.Rotate(0f, -18f * punchScale, 0f, Space.Self);
            if (wheelRight != null) wheelRight.Rotate(0f, -18f * punchScale, 0f, Space.Self);
        }

        private void UpdateTrackAndRecoilVisuals()
        {
            float dt = Time.deltaTime;
            float deltaX = transform.position.x - _prevWorldX;
            _prevWorldX = transform.position.x;

            float rawVelX = dt > 0.0001f ? deltaX / dt : 0f;
            _smoothedVelX = Mathf.Lerp(_smoothedVelX, rawVelX, dt * 14f);

            // Spin track carriage rollers proportionally to horizontal rail distance
            float rollerSpin = deltaX * wheelSpinMultiplier;
            if (Mathf.Abs(rollerSpin) > 0.001f)
            {
                if (railRollerFront != null) railRollerFront.Rotate(0f, rollerSpin, 0f, Space.Self);
                if (railRollerBack != null) railRollerBack.Rotate(0f, rollerSpin, 0f, Space.Self);
                if (wheelLeft != null) wheelLeft.Rotate(0f, rollerSpin * 0.45f, 0f, Space.Self);
                if (wheelRight != null) wheelRight.Rotate(0f, -rollerSpin * 0.45f, 0f, Space.Self);
            }

            _barrelKickZ = Mathf.Lerp(_barrelKickZ, 0f, dt * recoilRecoverySpeed);
            _pitchKickDeg = Mathf.Lerp(_pitchKickDeg, 0f, dt * recoilRecoverySpeed);

            if (barrelRecoilGroup != null)
            {
                barrelRecoilGroup.localPosition = _baseBarrelLocalPos + new Vector3(0f, 0f, _barrelKickZ);
            }

            if (cannonVisual != null)
            {
                cannonVisual.localScale = Vector3.Lerp(cannonVisual.localScale, _baseVisualScale, dt * recoilRecoverySpeed);
                float bankZ = Mathf.Clamp(-_smoothedVelX * 0.65f, -maxBankAngle, maxBankAngle);
                cannonVisual.localRotation = Quaternion.Euler(_pitchKickDeg, 0f, bankZ);
            }

            if (_muzzleFlashTimer > 0f)
            {
                _muzzleFlashTimer -= dt;
                if (muzzleFlashVisual != null)
                {
                    float flashT = Mathf.Clamp01(_muzzleFlashTimer / 0.08f);
                    muzzleFlashVisual.localScale = _baseMuzzleFlashScale * Mathf.Lerp(0.4f, 1.25f, flashT);
                    if (_muzzleFlashTimer <= 0f) muzzleFlashVisual.gameObject.SetActive(false);
                }
            }
        }

        private static bool IsPointerOverUi()
        {
            if (EventSystem.current == null) return false;
            if (Input.touchCount > 0)
            {
                return EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId);
            }
            return EventSystem.current.IsPointerOverGameObject();
        }
    }
}

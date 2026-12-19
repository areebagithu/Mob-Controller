using UnityEngine;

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

        [Header("Recoil Juice")]
        [SerializeField] private float recoilScaleZ = 0.78f;
        [SerializeField] private float recoilRecoverySpeed = 12f;

        private Rigidbody _rb;
        private float _targetX;
        private float _lastPointerX;
        private bool _isDragging;
        private float _fireTimer;
        private int _shotCounter;
        private int _specialCycleIndex;
        private float _effectiveLaunchRate;
        private int _guardianHP;
        private int _guardianDamage;
        private bool _championEnabled;
        private Vector3 _baseVisualScale = Vector3.one;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.useGravity = false;
            _rb.constraints = RigidbodyConstraints.FreezePositionY
                            | RigidbodyConstraints.FreezePositionZ
                            | RigidbodyConstraints.FreezeRotation;

            _targetX = transform.position.x;
            if (crowdManager == null) crowdManager = FindFirstObjectByType<CrowdFormationManager>();

            if (cannonVisual != null)
            {
                _baseVisualScale = cannonVisual.localScale;
            }
        }

        private void Start()
        {
            ApplyUpgradesAndEvolution();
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
        }

        private void Update()
        {
            RecoverRecoilVisual();

            if (gameManager == null || !gameManager.IsPlaying || config == null)
            {
                _isDragging = false;
                return;
            }

            HandleAimInput();
            HandleFireInput();

            if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.Q))
            {
                crowdManager?.CycleFormation();
            }
        }

        private void HandleAimInput()
        {
            if (Input.GetMouseButtonDown(0))
            {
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
            bool firePressedThisFrame = Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space);
            bool holdingFire = Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space);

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
                SpawnGuardian();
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
            }

            ApplyRecoilVisual();
            gameManager.RegisterGuardianSpawned();
            feedbackManager?.OnGuardianSpawned(muzzlePoint.position, isChamp);
        }

        /// <summary>
        /// Keeps Leaf Guardian as the default crowd unit while gradually mixing in Rock, Water, and Vine guardians.
        /// </summary>
        private ObjectPool SelectGuardianPool()
        {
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

        private void ApplyRecoilVisual()
        {
            if (cannonVisual == null) return;
            cannonVisual.localScale = new Vector3(
                _baseVisualScale.x * 1.12f,
                _baseVisualScale.y * 1.08f,
                _baseVisualScale.z * recoilScaleZ);
        }

        private void RecoverRecoilVisual()
        {
            if (cannonVisual == null) return;
            cannonVisual.localScale = Vector3.Lerp(_cannonVisualSafe(), _baseVisualScale, Time.deltaTime * recoilRecoverySpeed);
        }

        private Vector3 _cannonVisualSafe() => cannonVisual.localScale;
    }
}

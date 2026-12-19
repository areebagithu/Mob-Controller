using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSwarm
{
    /// <summary>
    /// Handles Enemy Base health, incoming friendly damage, periodic enemy defender waves,
    /// and Level 5's alternating Smog Boss Shield (weakened by Restoration Gates).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class EnemyBase : MonoBehaviour, IDamageable
    {
        [Header("Scene References")]
        [SerializeField] private EcoSwarmConfig config;
        [SerializeField] private ObjectPool enemyPool;
        [SerializeField] private Transform spawnLine;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private FeedbackManager feedbackManager;

        [Header("Visuals & World HP UI")]
        [SerializeField] private Renderer baseRenderer;
        [SerializeField] private GameObject shieldVisual;
        [SerializeField] private Slider worldHpSlider;
        [SerializeField] private TMP_Text worldHpText;

        private int _currentHP;
        private int _maxHP = 40;
        private float _initialDelay = 1.4f;
        private float _spawnInterval = 2.6f;
        private int _waveSize = 3;

        private bool _hasBossShield;
        private float _shieldDuration = 8f;
        private float _shieldCooldown = 10f;
        private bool _shieldActive;
        private float _shieldTimer;

        private float _waveTimer;
        private int _waveCounter;
        private bool _initialDelayElapsed;
        private Color _baseColor;
        private Vector3 _baseScale;
        private Coroutine _hitFlashRoutine;

        public int CurrentHP => _currentHP;
        public int MaxHP => _maxHP;
        public bool IsShieldActive => _shieldActive;

        public void ConfigureFromLevel(LevelData level)
        {
            if (level == null) return;
            _maxHP = level.enemyBaseMaxHP;
            _currentHP = _maxHP;
            _initialDelay = level.initialEnemyDelay;
            _spawnInterval = level.enemySpawnInterval;
            _waveSize = level.enemyWaveSize;
            _hasBossShield = level.hasBossShield;
            _shieldDuration = level.bossShieldDuration;
            _shieldCooldown = level.bossShieldCooldown;
            _shieldActive = _hasBossShield;
            _shieldTimer = 0f;

            UpdateShieldVisual();
            UpdateWorldHpUI();
        }

        public void WeakenBossShield()
        {
            if (!_hasBossShield) return;
            _shieldActive = false;
            _shieldTimer = 0f;
            UpdateShieldVisual();
            gameManager?.NotifyBossShieldChanged(false);
        }

        private void Awake()
        {
            _baseScale = transform.localScale;
            if (baseRenderer != null)
            {
                _baseColor = MaterialTintUtility.GetSharedColor(baseRenderer, Color.white);
            }
        }

        private void Start()
        {
            if (_currentHP <= 0)
            {
                _maxHP = config != null ? config.enemyBaseMaxHP : 40;
                _currentHP = _maxHP;
                _initialDelay = config != null ? config.initialEnemyDelay : 1.2f;
                _spawnInterval = config != null ? config.enemySpawnInterval : 2.6f;
                _waveSize = config != null ? config.enemyWaveSize : 3;
            }

            _waveTimer = 0f;
            _waveCounter = 0;
            _initialDelayElapsed = false;
            UpdateShieldVisual();
            UpdateWorldHpUI();
            SpawnOutpostPatrolSquad();
            gameManager?.NotifyEnemyBaseHpChanged(_currentHP, _maxHP);
            gameManager?.NotifyBossShieldChanged(_shieldActive);
        }

        private void Update()
        {
            if (gameManager == null || !gameManager.IsPlaying || config == null || enemyPool == null)
            {
                return;
            }

            UpdateWaves();
            UpdateBossShield();
        }

        private void UpdateWaves()
        {
            _waveTimer += Time.deltaTime;
            if (!_initialDelayElapsed)
            {
                if (_waveTimer >= _initialDelay)
                {
                    _initialDelayElapsed = true;
                    _waveTimer = 0f;
                    SpawnEnemyWave();
                }
                return;
            }

            if (_waveTimer >= _spawnInterval)
            {
                _waveTimer -= _spawnInterval;
                SpawnEnemyWave();
            }
        }

        private void UpdateBossShield()
        {
            if (!_hasBossShield) return;

            _shieldTimer += Time.deltaTime;
            if (_shieldActive && _shieldTimer >= _shieldDuration)
            {
                _shieldActive = false;
                _shieldTimer = 0f;
                UpdateShieldVisual();
                gameManager?.NotifyBossShieldChanged(false);
            }
            else if (!_shieldActive && _shieldTimer >= _shieldCooldown)
            {
                _shieldActive = true;
                _shieldTimer = 0f;
                UpdateShieldVisual();
                gameManager?.NotifyBossShieldChanged(true);
            }
        }

        private void SpawnOutpostPatrolSquad()
        {
            if (enemyPool == null || config == null) return;

            for (int i = 0; i < 2; i++)
            {
                float xPos = i == 0 ? -2.2f : 2.2f;
                Vector3 pos = new Vector3(xPos, 0.5f, 4.6f);
                GameObject patrolObj = enemyPool.Get(pos, Quaternion.Euler(0f, 180f, 0f));
                if (patrolObj.TryGetComponent<UnitAgent>(out var unit))
                {
                    unit.Initialize(UnitAgent.Team.Enemy, enemyPool, config, gameManager, feedbackManager, 2, 1);
                    unit.EnemyAI?.ConfigureAsPatrol(new Vector3(0f, 0.5f, 4.6f), 2.8f, 0.6f);
                }
            }
        }

        private void SpawnEnemyWave()
        {
            _waveCounter++;
            Vector3 origin = spawnLine != null ? spawnLine.position : transform.position + Vector3.back * 1.8f;
            int count = Mathf.Max(1, _waveSize);
            float halfSpread = config.enemyWaveSpreadX * 0.5f;

            bool spawnCommanderSquad = _waveCounter % 3 == 2;
            EnemyAIController squadCommander = null;
            UnitAgent[] spawnedUnits = spawnCommanderSquad ? new UnitAgent[count] : null;

            for (int i = 0; i < count; i++)
            {
                float t = count == 1 ? 0.5f : (float)i / (count - 1);
                float xOffset = Mathf.Lerp(-halfSpread, halfSpread, t) + Random.Range(-0.25f, 0.25f);
                Vector3 pos = new Vector3(xOffset, origin.y, origin.z + Random.Range(-0.2f, 0.2f));

                GameObject enemyObj = enemyPool.Get(pos, Quaternion.Euler(0f, 180f, 0f));
                if (enemyObj.TryGetComponent<UnitAgent>(out var unit))
                {
                    if (spawnCommanderSquad && i == count / 2)
                    {
                        unit.Initialize(UnitAgent.Team.Enemy, enemyPool, config, gameManager, feedbackManager, 6, 2);
                        unit.ConfigureAsEnemyRole(6, 2, config.enemySpeed * 0.92f, true, new Vector3(1.24f, 1.24f, 1.24f));
                        squadCommander = unit.EnemyAI;
                    }
                    else
                    {
                        unit.Initialize(UnitAgent.Team.Enemy, enemyPool, config, gameManager, feedbackManager, 2, 1);
                    }
                    if (spawnedUnits != null) spawnedUnits[i] = unit;
                }
            }

            if (spawnCommanderSquad && squadCommander != null && spawnedUnits != null)
            {
                int cmdIdx = count / 2;
                for (int i = 0; i < spawnedUnits.Length; i++)
                {
                    if (i != cmdIdx && spawnedUnits[i] != null)
                    {
                        float sideX = (i - cmdIdx) * 1.15f;
                        spawnedUnits[i].EnemyAI?.AssignToCommander(squadCommander, new Vector3(sideX, 0f, -0.75f));
                    }
                }
            }
        }

        public bool ApplyDamage(int amount, Vector3 hitPoint, GameObject source)
        {
            if (gameManager == null || !gameManager.IsPlaying) return false;
            int dmg = Mathf.Max(1, amount);
            _currentHP = Mathf.Max(0, _currentHP - dmg);
            UpdateWorldHpUI();
            gameManager.NotifyEnemyBaseHpChanged(_currentHP, _maxHP);
            feedbackManager?.OnEnemyBaseHit(hitPoint, dmg, false);
            TriggerHitJuice();

            if (_currentHP <= 0)
            {
                gameManager.TriggerWin();
                return true;
            }
            return false;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (gameManager == null || !gameManager.IsPlaying || config == null) return;
            if (!other.TryGetComponent<UnitAgent>(out var unit)) return;
            if (unit.UnitTeam != UnitAgent.Team.Friendly || unit.IsConsumed) return;

            int rawDmg = Mathf.Max(1, unit.BaseDamage);
            unit.Consume();

            // Boss shield absorbs damage unless Champion or shield is down
            if (_shieldActive && !unit.IsChampion)
            {
                feedbackManager?.OnEnemyBaseHit(transform.position + Vector3.up * 1.4f, 0, true);
                TriggerHitJuice();
                return;
            }

            int dmg = _shieldActive && unit.IsChampion ? Mathf.Max(1, rawDmg / 2) : rawDmg;
            _currentHP = Mathf.Max(0, _currentHP - dmg);
            UpdateWorldHpUI();

            gameManager.NotifyEnemyBaseHpChanged(_currentHP, _maxHP);
            feedbackManager?.OnEnemyBaseHit(transform.position + Vector3.up * 1.4f, dmg, false);
            TriggerHitJuice();

            if (_currentHP <= 0)
            {
                gameManager.TriggerWin();
            }
        }

        private void UpdateShieldVisual()
        {
            if (shieldVisual != null)
            {
                shieldVisual.SetActive(_shieldActive);
            }
        }

        private void UpdateWorldHpUI()
        {
            if (worldHpSlider != null)
            {
                worldHpSlider.maxValue = _maxHP;
                worldHpSlider.value = _currentHP;
            }

            if (worldHpText != null)
            {
                worldHpText.text = _shieldActive ? $"SHIELD! {_currentHP}/{_maxHP}" : $"{_currentHP} / {_maxHP}";
            }
        }

        private void TriggerHitJuice()
        {
            if (!gameObject.activeInHierarchy) return;
            if (_hitFlashRoutine != null) StopCoroutine(_hitFlashRoutine);
            _hitFlashRoutine = StartCoroutine(HitFlashRoutine());
        }

        private IEnumerator HitFlashRoutine()
        {
            float duration = config != null ? config.hitFlashDuration : 0.08f;
            transform.localScale = _baseScale * 0.94f;
            if (baseRenderer != null) MaterialTintUtility.SetColor(baseRenderer, Color.white);
            yield return new WaitForSeconds(duration);
            transform.localScale = _baseScale;
            if (baseRenderer != null) MaterialTintUtility.SetColor(baseRenderer, _baseColor);
        }
    }
}

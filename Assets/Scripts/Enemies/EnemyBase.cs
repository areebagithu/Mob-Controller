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
        [SerializeField] private Renderer reactorCoreRenderer;
        [SerializeField] private GameObject shieldVisual;
        [SerializeField] private Slider worldHpSlider;
        [SerializeField] private TMP_Text worldHpText;
        [SerializeField] private TMP_Text frontHpText;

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
        private float _hitFlashTimer;
        private bool _isCollapsing;
        private float _collapseTimer;
        private float _collapseDuration = 2.5f;
        private float _collapseBurstCooldown;
        private Vector3 _basePosition;
        private Color _baseColor;
        private Color _reactorBaseColor = new Color(0.55f, 0.18f, 0.72f);
        private Vector3 _baseScale;
        private bool _defaultsCached;

        // Lasting shield break: each completed RESTORE gate removes one layer
        private int _shieldLayersTotal;
        private int _shieldLayersBroken;

        // Enemy mix & boss (from LevelData)
        private float _archerShare;
        private float _heavyShare;
        private int _bossWaveInterval;
        private bool _bossAtHalfHealth;
        private int _bossHP = 40;
        private bool _bossSpawned;
        private readonly System.Collections.Generic.List<UnitAgent> _activeBosses = new System.Collections.Generic.List<UnitAgent>(4);
        private float _bossSlamTimer;
        private float _bossSlamWindup = -1f;
        private Vector3 _bossSlamCenter;
        private GameObject _slamTelegraph;
        private bool _waveWarningShown;
        private static readonly Collider[] _slamBuffer = new Collider[96];

        private const float WaveWarningLead = 0.7f;
        private const float BossSlamInterval = 4f;
        private const float BossSlamWindupTime = 0.8f;
        private const float BossSlamRadius = 2.3f;

        public int CurrentHP => _currentHP;
        public int MaxHP => _maxHP;
        public bool IsShieldActive => _shieldActive;

        public void ConfigureFromLevel(LevelData level)
        {
            if (level == null) return;
            EnsureVisualDefaults();
            EnsureFrontHpText();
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
            _shieldLayersTotal = _hasBossShield ? Mathf.Max(1, level.restorationGates != null ? level.restorationGates.Count : 1) : 0;
            _shieldLayersBroken = 0;
            _archerShare = Mathf.Clamp01(level.archerShare);
            _heavyShare = Mathf.Clamp01(level.heavyShare);
            _bossWaveInterval = Mathf.Max(0, level.bossWaveInterval);
            _bossAtHalfHealth = level.bossAtHalfHealth;
            _bossHP = Mathf.Max(8, level.bossHP);
            _bossSpawned = false;
            _activeBosses.Clear();
            _bossSlamWindup = -1f;
            _isCollapsing = false;
            transform.position = _basePosition;
            transform.localScale = _baseScale;

            if (baseRenderer != null && level.enemyBaseTint.a > 0.01f)
            {
                _baseColor = level.enemyBaseTint;
                MaterialTintUtility.SetColor(baseRenderer, _baseColor);
            }

            UpdateShieldVisual();
            UpdateWorldHpUI();
        }

        public void StartCollapseSequence(float duration)
        {
            if (_isCollapsing) return;
            _isCollapsing = true;
            _collapseTimer = 0f;
            _collapseDuration = Mathf.Max(0.5f, duration);
            _collapseBurstCooldown = 0f;
            _shieldActive = false;
            UpdateShieldVisual();
            UpdateWorldHpUI();
        }

        public void StopCollapseSequence()
        {
            _isCollapsing = false;
        }

        /// <summary>
        /// Called by a completed RESTORE gate. Each call permanently removes one shield layer:
        /// with 2 layers, the first halves the shield-on time and the second destroys the shield for good.
        /// </summary>
        public void BreakShieldLayer()
        {
            if (!_hasBossShield) return;
            _shieldLayersBroken = Mathf.Min(_shieldLayersTotal, _shieldLayersBroken + 1);

            if (_shieldLayersBroken >= _shieldLayersTotal)
            {
                _hasBossShield = false;
                _shieldActive = false;
                feedbackManager?.ShowWorldPopup(transform.position + Vector3.up * 2.6f, "SHIELD DESTROYED!", new Color(0.55f, 1f, 0.6f));
            }
            else
            {
                _shieldDuration = Mathf.Max(1.5f, _shieldDuration * 0.5f);
                _shieldActive = false;
                feedbackManager?.ShowWorldPopup(transform.position + Vector3.up * 2.6f, $"SHIELD {_shieldLayersTotal - _shieldLayersBroken}/{_shieldLayersTotal}", new Color(0.86f, 0.56f, 1f));
            }
            _shieldTimer = 0f;
            UpdateShieldVisual();
            UpdateWorldHpUI();
            gameManager?.NotifyBossShieldChanged(false);
        }

        public int ShieldLayersLeft => _hasBossShield ? _shieldLayersTotal - _shieldLayersBroken : 0;

        public void WeakenBossShield()
        {
            if (!_hasBossShield) return;
            _shieldActive = false;
            _shieldTimer = 0f;
            UpdateShieldVisual();
            gameManager?.NotifyBossShieldChanged(false);
        }

        private void EnsureVisualDefaults()
        {
            if (_defaultsCached) return;
            _defaultsCached = true;
            _baseScale = transform.localScale;
            _basePosition = transform.position;
        }

        private void Awake()
        {
            EnsureVisualDefaults();
            if (baseRenderer != null)
            {
                _baseColor = MaterialTintUtility.GetSharedColor(baseRenderer, Color.white);
            }
            if (reactorCoreRenderer == null)
            {
                Transform rc = transform.Find("ReactorCore");
                if (rc != null) reactorCoreRenderer = rc.GetComponent<Renderer>();
            }
            if (reactorCoreRenderer != null)
            {
                _reactorBaseColor = MaterialTintUtility.GetSharedColor(reactorCoreRenderer, _reactorBaseColor);
            }
            EnsureFrontHpText();
        }

        private void EnsureFrontHpText()
        {
            if (frontHpText != null) return;
            Transform existing = transform.Find("FrontHpText");
            if (existing != null && existing.TryGetComponent<TMP_Text>(out var existingTmp))
            {
                frontHpText = existingTmp;
                return;
            }

            var lblObj = new GameObject("FrontHpText");
            lblObj.transform.SetParent(transform, false);
            lblObj.transform.localPosition = new Vector3(0f, 1.52f, -1.28f);
            lblObj.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
            var tmp = lblObj.AddComponent<TextMeshPro>();
            if (worldHpText != null && worldHpText.font != null) tmp.font = worldHpText.font;
            tmp.fontSize = 10.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.outlineWidth = 0.24f;
            tmp.outlineColor = new Color32(16, 10, 18, 245);
            tmp.GetComponent<RectTransform>().sizeDelta = new Vector2(5.2f, 2.2f);
            frontHpText = tmp;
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
            _waveWarningShown = false;
            UpdateShieldVisual();
            UpdateWorldHpUI();
            SpawnOutpostPatrolSquad();
            gameManager?.NotifyEnemyBaseHpChanged(_currentHP, _maxHP);
            gameManager?.NotifyBossShieldChanged(_shieldActive);
        }

        private void Update()
        {
            UpdateBaseVisualPulse();

            if (gameManager == null || !gameManager.IsPlaying || config == null || enemyPool == null)
            {
                if (_slamTelegraph != null && _slamTelegraph.activeSelf) _slamTelegraph.SetActive(false);
                return;
            }

            UpdateWaves();
            UpdateBossShield();
            UpdateBoss();
        }

        private void UpdateBaseVisualPulse()
        {
            if (_isCollapsing)
            {
                if (gameManager != null && !gameManager.IsVictorySurge)
                {
                    _isCollapsing = false;
                    return;
                }
                _collapseTimer += Time.deltaTime;
                float t = Mathf.Clamp01(_collapseTimer / _collapseDuration);
                float rumble = Mathf.Sin(_collapseTimer * 48f) * 0.14f * (1f - t * 0.4f);
                transform.position = _basePosition + new Vector3(rumble, -t * 0.85f, 0f);
                transform.localScale = new Vector3(_baseScale.x * (1f + t * 0.06f), _baseScale.y * Mathf.Lerp(1f, 0.55f, t), _baseScale.z);

                if (baseRenderer != null)
                {
                    MaterialTintUtility.SetColor(baseRenderer, Color.Lerp(_baseColor, new Color(0.24f, 0.72f, 0.38f), t * 0.75f));
                }

                _collapseBurstCooldown -= Time.deltaTime;
                if (_collapseBurstCooldown <= 0f)
                {
                    _collapseBurstCooldown = 0.38f;
                    feedbackManager?.OnLootRushExtracted(transform.position + new Vector3(Random.Range(-1.8f, 1.8f), 1.4f, -0.6f), 2);
                    gameManager?.AddRunBonusEnergy(2);
                }
                return;
            }

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer = Mathf.Max(0f, _hitFlashTimer - Time.deltaTime);
                float t = _hitFlashTimer / 0.10f;
                transform.localScale = Vector3.Lerp(_baseScale, _baseScale * 0.94f, Mathf.Sin(t * Mathf.PI));
                if (baseRenderer != null)
                {
                    MaterialTintUtility.SetColor(baseRenderer, Color.Lerp(_baseColor, Color.white, t * 0.7f));
                }
            }
            else if (transform.localScale != _baseScale)
            {
                transform.localScale = _baseScale;
                if (baseRenderer != null) MaterialTintUtility.SetColor(baseRenderer, _baseColor);
            }

            if (reactorCoreRenderer != null && _maxHP > 0)
            {
                float hpRatio = Mathf.Clamp01((float)_currentHP / _maxHP);
                float pulseSpeed = Mathf.Lerp(9f, 2.5f, hpRatio);
                float pulse = Mathf.Sin(Time.time * pulseSpeed) * 0.5f + 0.5f;
                Color dangerColor = hpRatio < 0.35f ? new Color(1f, 0.25f, 0.12f) : new Color(1f, 0.55f, 0.25f);
                MaterialTintUtility.SetColor(reactorCoreRenderer, Color.Lerp(_reactorBaseColor, dangerColor, pulse * (1.15f - hpRatio * 0.7f)));
            }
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

            if (!_waveWarningShown && _waveTimer >= _spawnInterval - WaveWarningLead)
            {
                _waveWarningShown = true;
                ShowWaveWarning();
            }

            if (_waveTimer >= _spawnInterval)
            {
                _waveTimer -= _spawnInterval;
                _waveWarningShown = false;
                SpawnEnemyWave();
            }
        }

        private void ShowWaveWarning()
        {
            // Telegraph: the factory "breathes in" and a WAVE! callout appears over the spawn line
            _hitFlashTimer = 0.10f;
            Vector3 origin = spawnLine != null ? spawnLine.position : transform.position + Vector3.back * 1.8f;
            int nextWave = _waveCounter + 1;
            string label = nextWave % 3 == 2 ? "SQUAD INCOMING!" : "WAVE!";
            feedbackManager?.ShowWorldPopup(origin + Vector3.up * 1.6f, label, new Color(1f, 0.45f, 0.35f));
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
                        ApplyEnemyKind(unit);
                    }
                    if (spawnedUnits != null) spawnedUnits[i] = unit;
                }
            }

            if (_bossWaveInterval > 0 && _waveCounter % _bossWaveInterval == 0 && _activeBosses.Count < 2)
            {
                int periodicHp = Mathf.Max(8, Mathf.RoundToInt(_bossHP * 0.65f));
                SpawnBoss(periodicHp, "BOSS ENEMY!");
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

        private void ApplyEnemyKind(UnitAgent unit)
        {
            if (unit == null || config == null) return;
            float roll = Random.value;
            if (roll < _heavyShare)
            {
                // Heavy Polluter: slow, tough, shoves guardians back
                unit.ConfigureAsEnemyRole(6, 2, config.enemySpeed * 0.62f, false, new Vector3(1.35f, 1.3f, 1.35f));
                unit.ConfigureEnemyCombatProfile(1.6f, 1.05f, 5.8f, true);
                unit.SetBodyTint(new Color(0.42f, 0.36f, 0.40f));
            }
            else if (roll < _heavyShare + _archerShare)
            {
                // Smog Archer: stops at range and shoots arrows, weak up close
                unit.ConfigureAsEnemyRole(1, 1, config.enemySpeed * 0.9f, false, new Vector3(0.9f, 1.05f, 0.9f));
                unit.ConfigureEnemyCombatProfile(5.2f, 1.25f, 7.5f, false);
                unit.SetBodyTint(new Color(0.95f, 0.62f, 0.22f));
            }
        }

        private void UpdateBoss()
        {
            if (_bossAtHalfHealth && !_bossSpawned && _maxHP > 0 && _currentHP <= _maxHP / 2)
            {
                SpawnBoss(_bossHP, "MEGA BOSS!");
            }

            for (int i = _activeBosses.Count - 1; i >= 0; i--)
            {
                UnitAgent b = _activeBosses[i];
                if (b == null || b.IsConsumed || b.IsDying || !b.gameObject.activeInHierarchy)
                {
                    _activeBosses.RemoveAt(i);
                    feedbackManager?.ShowWorldPopup(transform.position + Vector3.up * 2.4f, "BOSS DEFEATED!", new Color(0.55f, 1f, 0.6f));
                }
            }

            if (_activeBosses.Count == 0)
            {
                _bossSlamWindup = -1f;
                if (_slamTelegraph != null && _slamTelegraph.activeSelf) _slamTelegraph.SetActive(false);
                return;
            }

            UnitAgent leadBoss = _activeBosses[0];

            if (_bossSlamWindup >= 0f)
            {
                _bossSlamWindup += Time.deltaTime;
                float t = Mathf.Clamp01(_bossSlamWindup / BossSlamWindupTime);
                if (_slamTelegraph != null)
                {
                    _slamTelegraph.transform.position = _bossSlamCenter + Vector3.up * 0.06f;
                    float d = BossSlamRadius * 2f * Mathf.Lerp(0.35f, 1f, t);
                    _slamTelegraph.transform.localScale = new Vector3(d, 0.02f, d);
                }
                if (_bossSlamWindup >= BossSlamWindupTime)
                {
                    _bossSlamWindup = -1f;
                    DoBossSlam();
                }
                return;
            }

            _bossSlamTimer += Time.deltaTime;
            if (_bossSlamTimer >= BossSlamInterval)
            {
                _bossSlamTimer = 0f;
                _bossSlamWindup = 0f;
                _bossSlamCenter = leadBoss.CachedPosition + Vector3.back * 1.2f;
                _bossSlamCenter.y = 0f;
                EnsureSlamTelegraph();
                _slamTelegraph.SetActive(true);
            }
        }

        private void SpawnBoss(int customHp = -1, string callout = "BOSS MOB!")
        {
            if (customHp < 0 || customHp == _bossHP) _bossSpawned = true;
            if (enemyPool == null || config == null) return;
            int hp = Mathf.Max(8, customHp > 0 ? customHp : _bossHP);
            Vector3 origin = spawnLine != null ? spawnLine.position : transform.position + Vector3.back * 1.8f;
            float xOff = Random.Range(-1.4f, 1.4f);
            GameObject obj = enemyPool.Get(new Vector3(xOff, origin.y, origin.z), Quaternion.Euler(0f, 180f, 0f));
            if (obj == null || !obj.TryGetComponent<UnitAgent>(out var boss)) return;

            boss.Initialize(UnitAgent.Team.Enemy, enemyPool, config, gameManager, feedbackManager, hp, 3);
            boss.ConfigureAsEnemyRole(hp, 3, config.enemySpeed * 0.56f, true, new Vector3(2.05f, 2.05f, 2.05f));
            boss.ConfigureEnemyCombatProfile(2.1f, 1.2f, 6.8f, true);
            boss.SetBodyTint(new Color(0.88f, 0.14f, 0.36f));
            _activeBosses.Add(boss);
            _bossSlamTimer = 1.6f;
            feedbackManager?.ShowWorldPopup(origin + Vector3.up * 2.2f, callout, new Color(1f, 0.35f, 0.55f));
            feedbackManager?.OnPlayerDefenseHit(origin, 0);
        }

        private void EnsureSlamTelegraph()
        {
            if (_slamTelegraph != null) return;
            _slamTelegraph = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _slamTelegraph.name = "BossSlamTelegraph";
            Destroy(_slamTelegraph.GetComponent<Collider>());
            var rend = _slamTelegraph.GetComponent<Renderer>();
            Material template = baseRenderer != null ? baseRenderer.sharedMaterial : null;
            Material mat = RuntimeMaterials.Get(new Color(1f, 0.18f, 0.15f), template, 1.2f);
            if (mat != null) rend.sharedMaterial = mat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _slamTelegraph.SetActive(false);
        }

        private void DoBossSlam()
        {
            if (_slamTelegraph != null) _slamTelegraph.SetActive(false);
            int count = Physics.OverlapSphereNonAlloc(_bossSlamCenter + Vector3.up * 0.5f, BossSlamRadius, _slamBuffer, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                if (_slamBuffer[i] == null || !_slamBuffer[i].TryGetComponent<UnitAgent>(out var u)) continue;
                if (u.UnitTeam != UnitAgent.Team.Friendly || u.IsConsumed || u.IsDying) continue;
                u.TakeClashDamage(u.IsChampion ? 3 : 2);
                Vector3 away = u.CachedPosition - _bossSlamCenter;
                away.y = 0f;
                if (!u.IsDying && away.sqrMagnitude > 0.0001f) u.ApplyExternalPush(away.normalized * 6f, 0.2f);
            }
            feedbackManager?.OnRockSmash(_bossSlamCenter);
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
            if (gameManager == null || config == null) return;
            if (!other.TryGetComponent<UnitAgent>(out var unit)) return;
            if (unit.UnitTeam != UnitAgent.Team.Friendly || unit.IsConsumed || unit.IsDying) return;

            if (gameManager.IsVictorySurge)
            {
                int loot = unit.IsChampion ? 6 : 4;
                Vector3 hitPos = unit.transform.position;
                unit.Consume();
                gameManager.RegisterLootExtraction(loot, hitPos);
                return;
            }

            if (!gameManager.IsPlaying) return;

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
                string shieldTag = _shieldLayersTotal > 1 ? $"SHIELD {_shieldLayersTotal - _shieldLayersBroken}/{_shieldLayersTotal}! " : "SHIELD! ";
                worldHpText.text = _isCollapsing ? "LOOTING!" : (_shieldActive ? $"{shieldTag}{_currentHP}/{_maxHP}" : $"{_currentHP} / {_maxHP}");
            }

            if (frontHpText != null)
            {
                frontHpText.text = _isCollapsing ? "LOOT!" : _currentHP.ToString();
                frontHpText.color = _shieldActive ? new Color(0.86f, 0.56f, 1f) : (_isCollapsing ? new Color(1f, 0.88f, 0.28f) : Color.white);
            }
        }

        private void TriggerHitJuice()
        {
            _hitFlashTimer = 0.10f;
        }
    }
}

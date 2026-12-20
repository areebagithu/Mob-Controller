using System.Collections;
using TMPro;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Eco Swarm signature twist: absorbs friendly guardians to restore a polluted patch,
    /// award bonus cleansing energy, open shortcuts (Level 3), or weaken the Boss Shield (Level 5).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class RestorationGate : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private EcoSwarmConfig config;
        [SerializeField] private UpgradeData restorationUpgrade;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private FeedbackManager feedbackManager;
        [SerializeField] private EnemyBase enemyBase;
        [SerializeField] private BlockerObstacle linkedBridgeBlocker;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private Renderer gateRenderer;
        [SerializeField] private Renderer patchRenderer;
        [SerializeField] private Transform[] sproutObjects;

        [Header("Visual Transition")]
        [SerializeField] private Color pollutedPatchColor = new Color(0.30f, 0.27f, 0.25f);
        [SerializeField] private Color restoredPatchColor = new Color(0.22f, 0.78f, 0.32f);
        [SerializeField] private Color gatePendingColor = new Color(0.14f, 0.80f, 0.42f, 0.78f);
        [SerializeField] private Color gateRestoredColor = new Color(0.34f, 0.95f, 0.58f, 0.85f);
        [SerializeField] private float sproutGrowDuration = 0.45f;

        private int _absorbedCount;
        private int _requiredUnits = 10;
        private int _bonusEnergy = 20;
        private bool _isRestored;
        private float _pulseTimer;
        private Vector3 _baseScale = Vector3.one;
        private Vector3[] _sproutTargetScales;

        public void Configure(
            EcoSwarmConfig cfg,
            UpgradeData restoreUpg,
            GameManager gm,
            FeedbackManager fb,
            EnemyBase baseRef,
            BlockerObstacle bridgeBlocker,
            Renderer patchRend,
            Transform[] sprouts)
        {
            config = cfg;
            restorationUpgrade = restoreUpg;
            gameManager = gm;
            feedbackManager = fb;
            enemyBase = baseRef;
            linkedBridgeBlocker = bridgeBlocker;
            patchRenderer = patchRend;
            sproutObjects = sprouts;

            ApplyUpgradeValues();
            InitVisuals();
            RefreshLabel();
        }

        private void Awake()
        {
            _baseScale = transform.localScale;
            ApplyUpgradeValues();
            InitVisuals();
            RefreshLabel();
        }

        private void Update()
        {
            if (_pulseTimer > 0f)
            {
                _pulseTimer = Mathf.Max(0f, _pulseTimer - Time.deltaTime);
                float t = _pulseTimer / 0.14f;
                float swell = Mathf.Sin(t * Mathf.PI) * 0.09f;
                transform.localScale = _baseScale * (1f + swell);
            }
            else if (transform.localScale != _baseScale)
            {
                transform.localScale = _baseScale;
            }
        }

        private void ApplyUpgradeValues()
        {
            int restoreLv = SaveSystem.Data.upgradeLevels[2];
            int reduction = restorationUpgrade != null
                ? Mathf.RoundToInt(restorationUpgrade.ValueAt(restoreLv))
                : restoreLv;

            int baseReq = config != null ? config.restoreRequiredUnits : 10;
            _requiredUnits = Mathf.Max(4, baseReq - reduction);

            int baseBonus = config != null ? config.restoreBonusEnergy : 20;
            _bonusEnergy = baseBonus + (restoreLv * 10);
        }

        private void InitVisuals()
        {
            if (patchRenderer != null) MaterialTintUtility.SetColor(patchRenderer, pollutedPatchColor);
            if (gateRenderer != null) MaterialTintUtility.SetColor(gateRenderer, gatePendingColor);

            if (sproutObjects != null && sproutObjects.Length > 0)
            {
                _sproutTargetScales = new Vector3[sproutObjects.Length];
                for (int i = 0; i < sproutObjects.Length; i++)
                {
                    if (sproutObjects[i] != null)
                    {
                        if (sproutObjects[i].localScale != Vector3.zero)
                        {
                            _sproutTargetScales[i] = sproutObjects[i].localScale;
                        }
                        else
                        {
                            _sproutTargetScales[i] = Vector3.one;
                        }
                        sproutObjects[i].localScale = Vector3.zero;
                    }
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isRestored || gameManager == null || !gameManager.IsPlaying) return;

            if (!other.TryGetComponent<UnitAgent>(out var unit)) return;
            if (unit.UnitTeam != UnitAgent.Team.Friendly || unit.IsConsumed) return;

            unit.Consume();
            _absorbedCount++;
            _pulseTimer = 0.14f;
            if (gateRenderer != null)
            {
                float progress = Mathf.Clamp01((float)_absorbedCount / Mathf.Max(1, _requiredUnits));
                MaterialTintUtility.SetColor(gateRenderer, Color.Lerp(gatePendingColor, gateRestoredColor, progress * 0.85f));
            }
            RefreshLabel();

            feedbackManager?.OnRestoreProgress(transform.position + Vector3.up * 0.8f, _absorbedCount, _requiredUnits);

            if (_absorbedCount >= _requiredUnits)
            {
                CompleteRestoration();
            }
        }

        private void CompleteRestoration()
        {
            _isRestored = true;
            RefreshLabel();

            if (gateRenderer != null) MaterialTintUtility.SetColor(gateRenderer, gateRestoredColor);
            StartCoroutine(AnimatePatchRestoration());

            if (linkedBridgeBlocker != null)
            {
                linkedBridgeBlocker.OpenShortcut();
            }

            if (enemyBase != null)
            {
                enemyBase.BreakShieldLayer();
            }

            gameManager.HealPlayerBase(1);
            SpawnRestorationReinforcements();
            gameManager.RegisterPatchRestored(_bonusEnergy);
            feedbackManager?.OnPatchRestored(
                patchRenderer != null ? patchRenderer.transform.position + Vector3.up * 1.1f : transform.position,
                _bonusEnergy);
        }

        private IEnumerator AnimatePatchRestoration()
        {
            float elapsed = 0f;
            float duration = Mathf.Max(0.1f, sproutGrowDuration);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (patchRenderer != null)
                {
                    MaterialTintUtility.SetColor(patchRenderer, Color.Lerp(pollutedPatchColor, restoredPatchColor, t));
                }

                if (sproutObjects != null && _sproutTargetScales != null)
                {
                    for (int i = 0; i < sproutObjects.Length; i++)
                    {
                        if (sproutObjects[i] != null)
                        {
                            sproutObjects[i].localScale = Vector3.Lerp(Vector3.zero, _sproutTargetScales[i], t);
                        }
                    }
                }
                yield return null;
            }
        }

        private void SpawnRestorationReinforcements()
        {
            GameObject poolGo = GameObject.Find("FriendlyPool");
            if (poolGo == null || !poolGo.TryGetComponent<ObjectPool>(out var pool)) return;

            var crowdMgr = FindFirstObjectByType<CrowdFormationManager>();
            int count = crowdMgr != null ? crowdMgr.ReserveAvailableSlots(3) : 3;
            for (int i = 0; i < count; i++)
            {
                Vector3 pos = transform.position + new Vector3((i - 1) * 0.65f, 0f, 0.7f);
                pos.y = 0.5f;
                GameObject unitObj = pool.Get(pos, Quaternion.identity);
                if (unitObj.TryGetComponent<UnitAgent>(out var unit))
                {
                    unit.Initialize(UnitAgent.Team.Friendly, pool, config, gameManager, feedbackManager, 2, 1, false);
                    gameManager.RegisterGuardianSpawned();
                }
            }
        }

        private void RefreshLabel()
        {
            if (labelText == null) return;
            labelText.text = _isRestored ? "RESTORED!\n+1 HP" : $"RESTORE\n{_absorbedCount}/{_requiredUnits}";
        }
    }
}

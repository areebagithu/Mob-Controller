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
        [SerializeField] private Color pollutedPatchColor = new Color(0.42f, 0.40f, 0.37f);
        [SerializeField] private Color restoredPatchColor = new Color(0.24f, 0.72f, 0.30f);
        [SerializeField] private Color gatePendingColor = new Color(0.92f, 0.68f, 0.16f);
        [SerializeField] private Color gateRestoredColor = new Color(0.20f, 0.80f, 0.45f);
        [SerializeField] private float sproutGrowDuration = 0.45f;

        private int _absorbedCount;
        private int _requiredUnits = 10;
        private int _bonusEnergy = 20;
        private bool _isRestored;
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
            ApplyUpgradeValues();
            InitVisuals();
            RefreshLabel();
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
            if (patchRenderer != null) patchRenderer.material.color = pollutedPatchColor;
            if (gateRenderer != null) gateRenderer.material.color = gatePendingColor;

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

            if (gateRenderer != null) gateRenderer.material.color = gateRestoredColor;
            StartCoroutine(AnimatePatchRestoration());

            if (linkedBridgeBlocker != null)
            {
                linkedBridgeBlocker.OpenShortcut();
            }

            if (enemyBase != null)
            {
                enemyBase.WeakenBossShield();
            }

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
                    patchRenderer.material.color = Color.Lerp(pollutedPatchColor, restoredPatchColor, t);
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

        private void RefreshLabel()
        {
            if (labelText == null) return;
            labelText.text = _isRestored ? "RESTORED!" : $"RESTORE\n{_absorbedCount}/{_requiredUnits}";
        }
    }
}

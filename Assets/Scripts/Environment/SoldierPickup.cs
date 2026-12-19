using TMPro;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Collectible battlefield squad pickup allowing the player to recruit different friendly
    /// soldier types (Rock, Water, Vine, Leaf) directly into their marching crowd.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SoldierPickup : MonoBehaviour
    {
        [SerializeField] private UnitAgent.GuardianType guardianType = UnitAgent.GuardianType.Rock;
        [SerializeField] private int recruitCount = 3;
        [SerializeField] private EcoSwarmConfig config;
        [SerializeField] private ObjectPool recruitPool;
        [SerializeField] private CrowdFormationManager crowdManager;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private FeedbackManager feedbackManager;
        [SerializeField] private TMP_Text labelText;

        private bool _collected;
        private Transform _visualSpin;

        public void Configure(
            UnitAgent.GuardianType type,
            int count,
            EcoSwarmConfig cfg,
            ObjectPool pool,
            CrowdFormationManager crowd,
            GameManager gm,
            FeedbackManager fb,
            TMP_Text label,
            Transform spinVisual = null)
        {
            guardianType = type;
            recruitCount = Mathf.Max(1, count);
            config = cfg;
            recruitPool = pool;
            crowdManager = crowd;
            gameManager = gm;
            feedbackManager = fb;
            labelText = label;
            _visualSpin = spinVisual;
            _collected = false;

            if (labelText != null)
            {
                labelText.text = $"+{recruitCount} {guardianType.ToString().ToUpper()}";
            }
        }

        private void Update()
        {
            if (!_collected && _visualSpin != null)
            {
                _visualSpin.Rotate(0f, 55f * Time.deltaTime, 0f, Space.Self);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected || gameManager == null || !gameManager.IsPlaying || recruitPool == null)
            {
                return;
            }

            if (!other.TryGetComponent<UnitAgent>(out var unit) || unit.UnitTeam != UnitAgent.Team.Friendly || unit.IsConsumed)
            {
                return;
            }

            _collected = true;
            int toSpawn = crowdManager != null ? crowdManager.ReserveAvailableSlots(recruitCount) : recruitCount;

            for (int i = 0; i < toSpawn; i++)
            {
                float angle = (i / (float)Mathf.Max(1, toSpawn)) * Mathf.PI * 2f;
                Vector3 offset = new Vector3(Mathf.Cos(angle) * 0.55f, 0f, Mathf.Sin(angle) * 0.45f);
                Vector3 spawnPos = new Vector3(transform.position.x, unit.transform.position.y, transform.position.z) + offset;

                GameObject obj = recruitPool.Get(spawnPos, Quaternion.identity);
                if (obj.TryGetComponent<UnitAgent>(out var spawned))
                {
                    spawned.Initialize(
                        UnitAgent.Team.Friendly,
                        recruitPool,
                        config,
                        gameManager,
                        feedbackManager,
                        1,
                        1,
                        false);
                    spawned.CopyTriggeredGatesFrom(unit);
                    gameManager.RegisterGuardianSpawned();
                }
            }

            feedbackManager?.OnGateTriggered(transform.position + Vector3.up * 0.9f, $"+{toSpawn} {guardianType.ToString().ToUpper()}!");
            gameObject.SetActive(false);
        }
    }
}

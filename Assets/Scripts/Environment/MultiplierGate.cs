using System.Collections;
using TMPro;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Multiplies (x2, x3) or adds (+5, +10) friendly guardians passing through the gate.
    /// Marks entering units and clones with gate ID so units never double-trigger.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class MultiplierGate : MonoBehaviour
    {
        public enum GateOperation
        {
            Multiply,
            Add
        }

        [Header("Gate Rule")]
        [SerializeField] private GateOperation operation = GateOperation.Multiply;
        [SerializeField] private int value = 2;
        [SerializeField] private float cloneSpreadX = 0.35f;
        [SerializeField] private float cloneOffsetZ = 0.2f;

        [Header("Optional Lateral Movement")]
        [SerializeField] private bool isMovingGate = false;
        [SerializeField] private float moveSpeed = 1.6f;
        [SerializeField] private float moveRange = 2.0f;

        [Header("Scene References")]
        [SerializeField] private EcoSwarmConfig config;
        [SerializeField] private ObjectPool friendlyPool;
        [SerializeField] private CrowdFormationManager crowdManager;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private FeedbackManager feedbackManager;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private Renderer gateRenderer;

        private Rigidbody _rb;
        private LateralOscillator _oscillator;
        private Color _baseColor = Color.white;
        private Vector3 _baseScale;
        private float _pulseTimer;
        private float _pulseDuration = 0.14f;
        private float _shimmerOffset;

        public void Configure(
            GateOperation op,
            int gateValue,
            bool moving,
            float speed,
            float range,
            EcoSwarmConfig cfg,
            ObjectPool pool,
            GameManager gm,
            FeedbackManager fb)
        {
            operation = op;
            value = gateValue;
            isMovingGate = moving;
            moveSpeed = speed;
            moveRange = range;
            config = cfg;
            friendlyPool = pool;
            gameManager = gm;
            feedbackManager = fb;

            if (_rb == null) _rb = GetComponent<Rigidbody>();
            if (_rb != null)
            {
                _rb.useGravity = false;
                _rb.isKinematic = !isMovingGate;
                _rb.constraints = RigidbodyConstraints.FreezePositionY
                                | RigidbodyConstraints.FreezePositionZ
                                | RigidbodyConstraints.FreezeRotation;
            }

            _oscillator.Configure(transform.position.x, isMovingGate, moveSpeed, moveRange);
            _baseScale = transform.localScale;
            if (gateRenderer != null)
            {
                _baseColor = MaterialTintUtility.GetSharedColor(gateRenderer, Color.white);
            }
            RefreshLabel();
        }

        private void Awake()
        {
            _baseScale = transform.localScale;
            _rb = GetComponent<Rigidbody>();
            _shimmerOffset = (Mathf.Abs(GetInstanceID()) % 32) * 0.35f;
            if (crowdManager == null) crowdManager = FindFirstObjectByType<CrowdFormationManager>();
            _oscillator.Configure(transform.position.x, isMovingGate, moveSpeed, moveRange);

            if (gateRenderer != null)
            {
                _baseColor = MaterialTintUtility.GetSharedColor(gateRenderer, Color.white);
            }

            RefreshLabel();
        }

        private void OnValidate()
        {
            RefreshLabel();
        }

        private void Update()
        {
            if (_pulseTimer > 0f)
            {
                _pulseTimer = Mathf.Max(0f, _pulseTimer - Time.deltaTime);
                float t = _pulseTimer / _pulseDuration;
                float swell = Mathf.Sin(t * Mathf.PI);
                transform.localScale = new Vector3(
                    _baseScale.x * (1f + 0.08f * swell),
                    _baseScale.y * (1f + 0.12f * swell),
                    _baseScale.z * (1f + 0.15f * swell));
                if (gateRenderer != null)
                {
                    Color flashColor = new Color(1f, 1f, 1f, Mathf.Max(0.75f, _baseColor.a));
                    MaterialTintUtility.SetColor(gateRenderer, Color.Lerp(_baseColor, flashColor, t * 0.72f));
                }
            }
            else if (gameManager != null && gameManager.IsPlaying)
            {
                transform.localScale = _baseScale;
                if (gateRenderer != null)
                {
                    float shimmer = (Mathf.Sin(Time.time * 3.4f + _shimmerOffset) * 0.5f + 0.5f) * 0.16f;
                    Color pulseTint = new Color(0.82f, 0.98f, 1f, _baseColor.a);
                    MaterialTintUtility.SetColor(gateRenderer, Color.Lerp(_baseColor, pulseTint, shimmer));
                }
            }
        }

        private void FixedUpdate()
        {
            _oscillator.Step(_rb, gameManager != null && gameManager.IsPlaying);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (gameManager == null || !gameManager.IsPlaying || config == null)
            {
                return;
            }

            if (!other.TryGetComponent<UnitAgent>(out var unit))
            {
                return;
            }

            ObjectPool spawnPool = unit.OwnerPool != null ? unit.OwnerPool : friendlyPool;
            if (spawnPool == null)
            {
                return;
            }

            if (unit.UnitTeam != UnitAgent.Team.Friendly || unit.IsConsumed)
            {
                return;
            }

            int gateId = GetInstanceID();
            if (unit.HasTriggeredGate(gateId))
            {
                return;
            }

            unit.MarkGateTriggered(gateId);

            int requestedClones = operation == GateOperation.Multiply
                ? Mathf.Max(0, value - 1)
                : Mathf.Max(0, value);
            int clonesToSpawn = crowdManager != null
                ? crowdManager.ReserveAvailableSlots(requestedClones)
                : requestedClones;

            for (int i = 0; i < clonesToSpawn; i++)
            {
                float xJitter = Random.Range(-cloneSpreadX, cloneSpreadX);
                float zJitter = Random.Range(0.05f, cloneOffsetZ);
                Vector3 spawnPos = unit.transform.position + new Vector3(xJitter, 0f, zJitter);

                GameObject cloneObj = spawnPool.Get(spawnPos, Quaternion.identity);
                if (cloneObj.TryGetComponent<UnitAgent>(out var clone))
                {
                    clone.Initialize(
                        UnitAgent.Team.Friendly,
                        spawnPool,
                        config,
                        gameManager,
                        feedbackManager,
                        unit.SpawnBaseHP,
                        unit.SpawnBaseDamage,
                        unit.IsChampion);
                    clone.CopyTriggeredGatesFrom(unit);
                    gameManager.RegisterGuardianSpawned();
                }
            }

            TriggerGateJuice();
            feedbackManager?.OnGateTriggered(transform.position + Vector3.up * 0.9f, GetDisplayLabel());
        }

        private string GetDisplayLabel()
        {
            return operation == GateOperation.Multiply ? $"x{value}" : $"+{value}";
        }

        private void RefreshLabel()
        {
            if (labelText != null)
            {
                labelText.text = GetDisplayLabel();
            }
        }

        private void TriggerGateJuice()
        {
            _pulseDuration = config != null ? Mathf.Max(0.10f, config.hitFlashDuration * 1.6f) : 0.14f;
            _pulseTimer = _pulseDuration;
        }
    }
}

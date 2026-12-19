using System.Collections.Generic;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Controls movement, gate-trigger memory, strength/champion stats, and mutual combat.
    /// Uses Rigidbody.linearVelocity in FixedUpdate (never transform.position).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class UnitAgent : MonoBehaviour
    {
        public enum Team
        {
            Friendly,
            Enemy
        }

        [SerializeField] private Team team = Team.Friendly;
        [SerializeField] private float laneCorrectionStrength = 8f;
        [SerializeField] private Renderer bodyRenderer;

        private Rigidbody _rb;
        private ObjectPool _ownerPool;
        private EcoSwarmConfig _config;
        private GameManager _gameManager;
        private FeedbackManager _feedbackManager;

        private readonly HashSet<int> _triggeredGateIds = new HashSet<int>();
        private float _moveSpeed;
        private int _hp = 1;
        private int _baseDamage = 1;
        private bool _isChampion;
        private bool _isConsumed;
        private Vector3 _defaultScale;
        private Color _defaultColor;
        private bool _cachedDefaults;

        public Team UnitTeam => team;
        public bool IsConsumed => _isConsumed;
        public int CurrentHP => _hp;
        public int BaseDamage => _baseDamage;
        public bool IsChampion => _isChampion;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.useGravity = false;
            _rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            CacheVisualDefaults();
        }

        private void CacheVisualDefaults()
        {
            if (_cachedDefaults) return;
            _cachedDefaults = true;
            _defaultScale = transform.localScale;
            if (bodyRenderer == null) bodyRenderer = GetComponent<Renderer>();
            if (bodyRenderer != null && bodyRenderer.sharedMaterial != null)
            {
                _defaultColor = bodyRenderer.sharedMaterial.color;
            }
        }

        /// <summary>
        /// Resets pooled state before launching onto the battlefield.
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

            _hp = Mathf.Max(1, hp);
            _baseDamage = Mathf.Max(1, baseDamage);
            _isChampion = isChampion;
            _isConsumed = false;
            _triggeredGateIds.Clear();

            _moveSpeed = team == Team.Friendly ? config.guardianSpeed : config.enemySpeed;

            transform.localScale = isChampion ? _defaultScale * 1.4f : _defaultScale;
            if (bodyRenderer != null)
            {
                bodyRenderer.material.color = isChampion ? new Color(1f, 0.82f, 0.22f) : _defaultColor;
            }

            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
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

        /// <summary>
        /// Reduces unit HP during unit-vs-unit combat and pools the unit if HP reaches 0.
        /// </summary>
        public bool TakeClashDamage(int dmg)
        {
            if (_isConsumed) return true;
            _hp -= dmg;
            if (_hp <= 0)
            {
                Consume();
                return true;
            }
            return false;
        }

        public void Consume()
        {
            if (_isConsumed) return;

            _isConsumed = true;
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

        private void FixedUpdate()
        {
            if (_isConsumed || _gameManager == null || !_gameManager.IsPlaying)
            {
                _rb.linearVelocity = Vector3.zero;
                return;
            }

            float zDir = team == Team.Friendly ? 1f : -1f;
            float xCorrection = 0f;

            if (_config != null)
            {
                float limit = _config.laneBoundaryX;
                if (_rb.position.x > limit) xCorrection = -laneCorrectionStrength;
                else if (_rb.position.x < -limit) xCorrection = laneCorrectionStrength;
            }

            _rb.linearVelocity = new Vector3(xCorrection, 0f, zDir * _moveSpeed);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isConsumed || _gameManager == null || !_gameManager.IsPlaying)
            {
                return;
            }

            if (!other.TryGetComponent<UnitAgent>(out var otherUnit))
            {
                return;
            }

            // Only the Friendly unit resolves pair collision so mutual combat executes once.
            if (team != Team.Friendly || otherUnit.team == team || otherUnit.IsConsumed)
            {
                return;
            }

            Vector3 midpoint = (transform.position + otherUnit.transform.position) * 0.5f;
            int clash = Mathf.Min(_hp, otherUnit._hp);

            TakeClashDamage(clash);
            bool enemyDied = otherUnit.TakeClashDamage(clash);

            if (enemyDied)
            {
                _gameManager.RegisterEnemyDefeated();
            }
            _feedbackManager?.OnUnitClash(midpoint);
        }
    }
}

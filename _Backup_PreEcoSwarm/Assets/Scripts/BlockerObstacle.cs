using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Lane obstacle (static divider, Level 3 blocked bridge, or Level 4 moving industrial barrier).
    /// Blocks units on that lane until opened (e.g. when a RestorationGate clears a polluted bridge).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(Rigidbody))]
    public class BlockerObstacle : MonoBehaviour
    {
        [SerializeField] private bool isMoving = false;
        [SerializeField] private float moveSpeed = 1.8f;
        [SerializeField] private float moveRange = 2.4f;

        private Rigidbody _rb;
        private float _startX;
        private float _moveDir = 1f;
        private GameManager _gameManager;
        private FeedbackManager _feedbackManager;

        public void Configure(
            bool moving,
            float speed,
            float range,
            GameManager gameManager,
            FeedbackManager feedbackManager)
        {
            isMoving = moving;
            moveSpeed = speed;
            moveRange = range;
            _gameManager = gameManager;
            _feedbackManager = feedbackManager;
            _startX = transform.position.x;

            if (_rb == null) _rb = GetComponent<Rigidbody>();
            if (_rb != null)
            {
                _rb.useGravity = false;
                _rb.isKinematic = !isMoving;
                _rb.constraints = RigidbodyConstraints.FreezePositionY
                                | RigidbodyConstraints.FreezePositionZ
                                | RigidbodyConstraints.FreezeRotation;
            }
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _startX = transform.position.x;
        }

        private void FixedUpdate()
        {
            if (!isMoving || _rb == null || _gameManager == null || !_gameManager.IsPlaying)
            {
                if (_rb != null && !_rb.isKinematic)
                {
                    _rb.linearVelocity = Vector3.zero;
                }
                return;
            }

            float offset = _rb.position.x - _startX;
            if (offset >= moveRange) _moveDir = -1f;
            else if (offset <= -moveRange) _moveDir = 1f;

            _rb.linearVelocity = new Vector3(_moveDir * moveSpeed, 0f, 0f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_gameManager == null || !_gameManager.IsPlaying)
            {
                return;
            }

            if (!other.TryGetComponent<UnitAgent>(out var unit) || unit.IsConsumed)
            {
                return;
            }

            Vector3 hitPos = unit.transform.position;
            unit.Consume();
            _feedbackManager?.OnUnitClash(hitPos);
        }

        /// <summary>
        /// Opens a blocked shortcut (e.g., Level 3 Riverbank bridge restored).
        /// </summary>
        public void OpenShortcut()
        {
            gameObject.SetActive(false);
        }
    }
}

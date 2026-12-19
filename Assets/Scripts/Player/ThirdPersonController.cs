using UnityEngine;
using UnityEngine.InputSystem;

namespace EcoSwarm
{
    /// <summary>
    /// Third-person humanoid adventure character controller using Unity's CharacterController
    /// and New Input System (Move, Jump, Sprint). Supports camera-relative movement, smooth
    /// acceleration/deceleration, smooth turn rotation, ground sphere check, coyote time, and gravity.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class ThirdPersonController : MonoBehaviour
    {
        [Header("Input & Camera")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private ThirdPersonAnimatorBridge animatorBridge;
        [SerializeField] private FeedbackManager feedbackManager;

        [Header("Movement Tuning")]
        [SerializeField] private float walkSpeed = 5.2f;
        [SerializeField] private float sprintSpeed = 8.8f;
        [SerializeField] private float acceleration = 28f;
        [SerializeField] private float deceleration = 34f;
        [SerializeField] private float airControlFactor = 0.65f;
        [SerializeField] private float rotationSmoothTime = 0.09f;

        [Header("Jump, Gravity & Ground Detection")]
        [SerializeField] private float jumpHeight = 1.65f;
        [SerializeField] private float gravity = -22f;
        [SerializeField] private float groundedStickForce = -2.2f;
        [SerializeField] private float maxFallSpeed = -32f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.12f;
        [SerializeField] private float groundCheckOffset = 0.12f;
        [SerializeField] private float groundCheckRadius = 0.30f;
        [SerializeField] private LayerMask groundMask = ~0;

        private CharacterController _cc;
        private InputAction _moveAction;
        private InputAction _jumpAction;
        private InputAction _sprintAction;

        private float _currentSpeed;
        private float _verticalVelocity;
        private float _turnVelocity;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private bool _isGrounded;
        private bool _wasGrounded;
        private Vector3 _lastMoveDir = Vector3.forward;

        public bool IsGrounded => _isGrounded;
        public float CurrentHorizontalSpeed => _currentSpeed;
        public float VerticalVelocity => _verticalVelocity;

        public void Configure(InputActionAsset asset, Transform camTransform, FeedbackManager fb)
        {
            inputActions = asset;
            cameraTransform = camTransform;
            feedbackManager = fb;
            BindActions();
        }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (animatorBridge == null) animatorBridge = GetComponent<ThirdPersonAnimatorBridge>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;

            int playerLayer = LayerMask.NameToLayer("Player");
            int gateLayer = LayerMask.NameToLayer("GateTrigger");
            if (groundMask == ~0)
            {
                int mask = ~0;
                if (playerLayer >= 0) mask &= ~(1 << playerLayer);
                if (gateLayer >= 0) mask &= ~(1 << gateLayer);
                groundMask = mask;
            }
        }

        private void OnEnable()
        {
            BindActions();
        }

        private void OnDisable()
        {
            _moveAction?.Disable();
            _jumpAction?.Disable();
            _sprintAction?.Disable();
        }

        private void BindActions()
        {
            if (inputActions == null) return;
            var map = inputActions.FindActionMap("Player", false);
            if (map == null) return;

            _moveAction = map.FindAction("Move", false);
            _jumpAction = map.FindAction("Jump", false);
            _sprintAction = map.FindAction("Sprint", false);

            _moveAction?.Enable();
            _jumpAction?.Enable();
            _sprintAction?.Enable();
        }

        private void Update()
        {
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            UpdateGroundDetection();
            HandleMovementAndRotation();
            HandleJumpAndGravity();

            Vector3 horizMove = _lastMoveDir * _currentSpeed;
            Vector3 motion = new Vector3(horizMove.x, _verticalVelocity, horizMove.z) * Time.deltaTime;
            _cc.Move(motion);

            bool sprinting = _sprintAction != null && _sprintAction.IsPressed() && _currentSpeed > walkSpeed + 0.5f;
            animatorBridge?.UpdateStates(_currentSpeed, _verticalVelocity, _isGrounded, sprinting);
        }

        private void UpdateGroundDetection()
        {
            _wasGrounded = _isGrounded;
            Vector3 spherePos = transform.position + Vector3.up * (groundCheckRadius - groundCheckOffset);
            bool sphereHit = Physics.CheckSphere(spherePos, groundCheckRadius, groundMask, QueryTriggerInteraction.Ignore);
            _isGrounded = (_cc.isGrounded || sphereHit) && _verticalVelocity <= 1.2f;

            if (_isGrounded)
            {
                _coyoteTimer = coyoteTime;
                if (!_wasGrounded && _verticalVelocity < -3.0f)
                {
                    animatorBridge?.TriggerLand(_verticalVelocity);
                }
            }
            else
            {
                _coyoteTimer = Mathf.Max(0f, _coyoteTimer - Time.deltaTime);
            }
        }

        private void HandleMovementAndRotation()
        {
            Vector2 moveInput = _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
            bool hasInput = moveInput.sqrMagnitude > 0.01f;
            bool sprintHeld = _sprintAction != null && _sprintAction.IsPressed();

            float targetSpeed = 0f;
            if (hasInput)
            {
                float inputMag = Mathf.Clamp01(moveInput.magnitude);
                targetSpeed = (sprintHeld ? sprintSpeed : walkSpeed) * inputMag;
            }

            float accelRate = hasInput ? acceleration : deceleration;
            if (!_isGrounded) accelRate *= airControlFactor;
            _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpeed, accelRate * Time.deltaTime);

            if (!hasInput) return;

            Vector3 camForward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
            Vector3 camRight = cameraTransform != null ? cameraTransform.right : Vector3.right;
            camForward.y = 0f;
            camRight.y = 0f;
            if (camForward.sqrMagnitude < 0.0001f) camForward = Vector3.forward;
            if (camRight.sqrMagnitude < 0.0001f) camRight = Vector3.right;
            camForward.Normalize();
            camRight.Normalize();

            Vector3 desiredDir = (camForward * moveInput.y + camRight * moveInput.x);
            if (desiredDir.sqrMagnitude > 0.0001f)
            {
                desiredDir.Normalize();
                _lastMoveDir = desiredDir;

                float targetAngle = Mathf.Atan2(desiredDir.x, desiredDir.z) * Mathf.Rad2Deg;
                float smoothAngle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref _turnVelocity, rotationSmoothTime);
                transform.rotation = Quaternion.Euler(0f, smoothAngle, 0f);
            }
        }

        private void HandleJumpAndGravity()
        {
            if (_jumpAction != null && _jumpAction.WasPressedThisFrame())
            {
                _jumpBufferTimer = jumpBufferTime;
            }
            else
            {
                _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - Time.deltaTime);
            }

            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                _isGrounded = false;
                animatorBridge?.TriggerJump();
            }

            if (_isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = groundedStickForce;
            }
            else
            {
                _verticalVelocity = Mathf.Max(maxFallSpeed, _verticalVelocity + gravity * Time.deltaTime);
            }
        }
    }
}

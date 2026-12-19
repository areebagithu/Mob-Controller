using UnityEngine;
using UnityEngine.InputSystem;

namespace EcoSwarm
{
    /// <summary>
    /// Third-person orbit and follow camera using Unity's New Input System (Player/Look + scroll zoom),
    /// smooth damping, adjustable sensitivity/distance, and SphereCast anti-clipping collision avoidance.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Target & Framing")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.45f, 0f);
        [SerializeField] private Vector3 shoulderOffset = new Vector3(0.32f, 0f, 0f);

        [Header("Input (New Input System)")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private float mouseSensitivity = 0.16f;
        [SerializeField] private float gamepadSensitivity = 140f;
        [SerializeField] private bool lockCursorInPlay = false;

        [Header("Distance, Pitch & Smoothing")]
        [SerializeField] private float defaultDistance = 5.6f;
        [SerializeField] private float minDistance = 2.2f;
        [SerializeField] private float maxDistance = 11.5f;
        [SerializeField] private float zoomStep = 0.75f;
        [SerializeField] private float minPitch = -22f;
        [SerializeField] private float maxPitch = 68f;
        [SerializeField] private float initialYaw = 0f;
        [SerializeField] private float initialPitch = 18f;
        [SerializeField] private float followSmoothTime = 0.05f;
        [SerializeField] private float rotationSmoothTime = 0.04f;

        [Header("Collision & Anti-Clipping")]
        [SerializeField] private float collisionRadius = 0.28f;
        [SerializeField] private float collisionBuffer = 0.14f;
        [SerializeField] private float pullInSpeed = 24f;
        [SerializeField] private float springOutSpeed = 8f;
        [SerializeField] private LayerMask collisionMask = ~0;

        private InputAction _lookAction;
        private Vector3 _smoothedPivotPos;
        private Vector3 _pivotVelocity;
        private float _targetYaw;
        private float _targetPitch;
        private float _currentYaw;
        private float _currentPitch;
        private float _yawVelocity;
        private float _pitchVelocity;
        private float _desiredDistance;
        private float _currentDistance;
        private float _shakeIntensity;
        private float _shakeTimer;
        private float _shakeDuration;

        public float Yaw => _currentYaw;

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            if (target != null)
            {
                _smoothedPivotPos = target.position + pivotOffset;
            }
        }

        public void ConfigureInput(InputActionAsset asset)
        {
            inputActions = asset;
            BindInputActions();
        }

        public void SetCollisionMask(LayerMask mask) => collisionMask = mask;

        public void AddShake(float intensity, float duration)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeDuration = Mathf.Max(0.05f, duration);
            _shakeTimer = _shakeDuration;
        }

        private void Awake()
        {
            _targetYaw = initialYaw;
            _targetPitch = Mathf.Clamp(initialPitch, minPitch, maxPitch);
            _currentYaw = _targetYaw;
            _currentPitch = _targetPitch;
            _desiredDistance = Mathf.Clamp(defaultDistance, minDistance, maxDistance);
            _currentDistance = _desiredDistance;

            // Ensure trigger layers or Player never clip camera unnecessarily
            int playerLayer = LayerMask.NameToLayer("Player");
            int friendlyLayer = LayerMask.NameToLayer("FriendlyUnit");
            int enemyLayer = LayerMask.NameToLayer("EnemyUnit");
            int gateLayer = LayerMask.NameToLayer("GateTrigger");
            if (collisionMask == ~0)
            {
                int mask = ~0;
                if (playerLayer >= 0) mask &= ~(1 << playerLayer);
                if (friendlyLayer >= 0) mask &= ~(1 << friendlyLayer);
                if (enemyLayer >= 0) mask &= ~(1 << enemyLayer);
                if (gateLayer >= 0) mask &= ~(1 << gateLayer);
                collisionMask = mask;
            }
        }

        private void OnEnable()
        {
            BindInputActions();
            if (lockCursorInPlay && Application.isPlaying)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void OnDisable()
        {
            _lookAction?.Disable();
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void Start()
        {
            if (target != null)
            {
                _smoothedPivotPos = target.position + pivotOffset;
            }
        }

        private void BindInputActions()
        {
            if (inputActions == null) return;
            var map = inputActions.FindActionMap("Player", false);
            if (map == null) return;
            _lookAction = map.FindAction("Look", false);
            _lookAction?.Enable();
        }

        private void LateUpdate()
        {
            if (target == null) return;

            HandleCursorToggle();
            HandleOrbitAndZoomInput();

            _currentYaw = Mathf.SmoothDampAngle(_currentYaw, _targetYaw, ref _yawVelocity, rotationSmoothTime);
            _currentPitch = Mathf.SmoothDampAngle(_currentPitch, _targetPitch, ref _pitchVelocity, rotationSmoothTime);

            Vector3 targetPivot = target.position + pivotOffset;
            _smoothedPivotPos = Vector3.SmoothDamp(_smoothedPivotPos, targetPivot, ref _pivotVelocity, followSmoothTime);

            Quaternion orbitRot = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
            Vector3 pivotWithShoulder = _smoothedPivotPos + (orbitRot * shoulderOffset);
            Vector3 desiredDir = orbitRot * Vector3.back;

            // SphereCast anti-clipping collision detection against terrain, walls, and buildings
            float targetDist = _desiredDistance;
            if (Physics.SphereCast(pivotWithShoulder, collisionRadius, desiredDir, out RaycastHit hit, _desiredDistance, collisionMask, QueryTriggerInteraction.Ignore))
            {
                targetDist = Mathf.Max(0.45f, hit.distance - collisionBuffer);
            }

            float lerpSpeed = targetDist < _currentDistance ? pullInSpeed : springOutSpeed;
            _currentDistance = Mathf.Lerp(_currentDistance, targetDist, 1f - Mathf.Exp(-lerpSpeed * Time.unscaledDeltaTime));

            Vector3 finalPos = pivotWithShoulder + desiredDir * _currentDistance;
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.unscaledDeltaTime;
                float damper = Mathf.Clamp01(_shakeTimer / _shakeDuration);
                finalPos += Random.insideUnitSphere * (_shakeIntensity * damper);
                if (_shakeTimer <= 0f) _shakeIntensity = 0f;
            }

            transform.SetPositionAndRotation(finalPos, orbitRot);
        }

        private void HandleCursorToggle()
        {
            if (!lockCursorInPlay || Keyboard.current == null) return;
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                bool locked = Cursor.lockState == CursorLockMode.Locked;
                Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = locked;
            }
        }

        private void HandleOrbitAndZoomInput()
        {
            Vector2 look = _lookAction != null ? _lookAction.ReadValue<Vector2>() : Vector2.zero;

            if (Mouse.current != null)
            {
                // Orbit freely when cursor is locked, or while holding Right/Left mouse drag
                bool usingGamepadStick = Gamepad.current != null && Gamepad.current.rightStick.ReadValue().sqrMagnitude > 0.01f;
                bool mouseOrbitAllowed = !lockCursorInPlay
                    ? (Mouse.current.rightButton.isPressed || Cursor.lockState == CursorLockMode.Locked)
                    : (Cursor.lockState == CursorLockMode.Locked);

                if (usingGamepadStick)
                {
                    _targetYaw += look.x * gamepadSensitivity * Time.unscaledDeltaTime;
                    _targetPitch -= look.y * gamepadSensitivity * Time.unscaledDeltaTime;
                }
                else if (mouseOrbitAllowed)
                {
                    _targetYaw += look.x * mouseSensitivity;
                    _targetPitch -= look.y * mouseSensitivity;
                }

                float scrollY = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.01f)
                {
                    _desiredDistance = Mathf.Clamp(_desiredDistance - Mathf.Sign(scrollY) * zoomStep, minDistance, maxDistance);
                }
            }
            else if (look.sqrMagnitude > 0.001f)
            {
                _targetYaw += look.x * gamepadSensitivity * Time.unscaledDeltaTime;
                _targetPitch -= look.y * gamepadSensitivity * Time.unscaledDeltaTime;
            }

            _targetPitch = Mathf.Clamp(_targetPitch, minPitch, maxPitch);
        }
    }
}

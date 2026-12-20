using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Ensures the top-down battle lane remains fully visible across Portrait 9:16,
    /// tall 9:20 mobile screens, and 1:1 / landscape editor previews without clipping lane borders.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PortraitCameraAdapter : MonoBehaviour
    {
        [SerializeField] private float referenceHalfWidthAtOrigin = 8.4f;
        [SerializeField] private float baseDistance = 33.4f;
        [SerializeField] private float minVerticalFov = 50f;
        [SerializeField] private float maxVerticalFov = 68f;

        private Camera _cam;
        private float _lastAspect = -1f;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            ApplyFraming();
        }

        private void Update()
        {
            if (_cam != null && !Mathf.Approximately(_cam.aspect, _lastAspect))
            {
                ApplyFraming();
            }
        }

        public void ApplyFraming()
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            float aspect = Mathf.Max(0.40f, _cam.aspect);
            _lastAspect = aspect;

            // Compute minimum vertical FOV so horizontal half-width covers the battle lane cleanly in 9:16 portrait
            float requiredHorizHalfAngle = Mathf.Atan(referenceHalfWidthAtOrigin / Mathf.Max(10f, baseDistance));
            float requiredVertHalfAngle = Mathf.Atan(Mathf.Tan(requiredHorizHalfAngle) / aspect);
            float targetFov = requiredVertHalfAngle * 2f * Mathf.Rad2Deg;
            _cam.fieldOfView = Mathf.Clamp(targetFov, minVerticalFov, maxVerticalFov);
        }
    }
}

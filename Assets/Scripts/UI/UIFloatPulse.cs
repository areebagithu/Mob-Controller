using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Gentle unscaled bobbing and breathing pulse for menu logos and hero Play CTAs.
    /// </summary>
    public class UIFloatPulse : MonoBehaviour
    {
        [SerializeField] private float bobAmplitude = 7f;
        [SerializeField] private float bobSpeed = 2.0f;
        [SerializeField] private float pulseAmplitude = 0.03f;
        [SerializeField] private float pulseSpeed = 2.4f;

        private RectTransform _rt;
        private Vector2 _baseAnchoredPos;
        private Vector3 _baseScale = Vector3.one;
        private bool _cached;

        private void Awake()
        {
            CacheDefaults();
        }

        private void OnEnable()
        {
            CacheDefaults();
        }

        private void CacheDefaults()
        {
            if (_cached) return;
            _cached = true;
            _rt = GetComponent<RectTransform>();
            if (_rt != null) _baseAnchoredPos = _rt.anchoredPosition;
            _baseScale = transform.localScale;
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            if (_rt != null && bobAmplitude > 0.01f)
            {
                _rt.anchoredPosition = _baseAnchoredPos + new Vector2(0f, Mathf.Sin(t * bobSpeed) * bobAmplitude);
            }
            if (pulseAmplitude > 0.001f)
            {
                float s = 1f + Mathf.Sin(t * pulseSpeed) * pulseAmplitude;
                transform.localScale = _baseScale * s;
            }
        }
    }
}

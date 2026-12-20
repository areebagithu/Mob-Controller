using TMPro;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Smoothly animates integer currency/score counts with unscaled time,
    /// punches the currency icon, plays subtle coin ticks, and spawns floating delta numbers.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class UIAnimatedCounter : MonoBehaviour
    {
        [SerializeField] private float rollDuration = 0.48f;
        [SerializeField] private RectTransform iconToPunch;
        [SerializeField] private bool playCoinTicks = true;
        [SerializeField] private bool showFloatingDelta = true;

        private TMP_Text _label;
        private string _prefix = string.Empty;
        private string _suffix = string.Empty;
        private float _currentValue;
        private int _targetValue;
        private bool _initialized;
        private float _iconPunchTimer;
        private Vector3 _iconBaseScale = Vector3.one;
        private int _lastTickDisplayed;

        public void SetIconToPunch(RectTransform rt)
        {
            iconToPunch = rt;
            if (rt != null) _iconBaseScale = rt.localScale;
        }

        private void Awake()
        {
            _label = GetComponent<TMP_Text>();
            if (iconToPunch != null) _iconBaseScale = iconToPunch.localScale;
        }

        public void SetValue(int target, string prefix = "", string suffix = "", bool instant = false)
        {
            if (_label == null) _label = GetComponent<TMP_Text>();
            _prefix = prefix ?? string.Empty;
            _suffix = suffix ?? string.Empty;

            int delta = target - _targetValue;
            _targetValue = target;

            if (instant || !_initialized || !gameObject.activeInHierarchy)
            {
                _initialized = true;
                _currentValue = target;
                _lastTickDisplayed = target;
                ApplyText(target);
                return;
            }

            if (delta != 0)
            {
                _iconPunchTimer = 1f;
                if (showFloatingDelta && delta > 0)
                {
                    SpawnFloatingDelta(delta);
                }
            }
        }

        private void Update()
        {
            if (_iconPunchTimer > 0f && iconToPunch != null)
            {
                _iconPunchTimer = Mathf.Max(0f, _iconPunchTimer - Time.unscaledDeltaTime * 5.2f);
                float bump = 1f + Mathf.Sin(_iconPunchTimer * Mathf.PI) * 0.24f;
                iconToPunch.localScale = _iconBaseScale * bump;
                if (_iconPunchTimer <= 0f) iconToPunch.localScale = _iconBaseScale;
            }

            if (!_initialized || Mathf.Abs(_currentValue - _targetValue) < 0.05f) return;

            float speed = Mathf.Max(28f, Mathf.Abs(_targetValue - _currentValue) / Mathf.Max(0.12f, rollDuration) * 1.45f);
            _currentValue = Mathf.MoveTowards(_currentValue, _targetValue, speed * Time.unscaledDeltaTime);
            int rounded = Mathf.RoundToInt(_currentValue);
            ApplyText(rounded);

            if (playCoinTicks && rounded != _lastTickDisplayed)
            {
                _lastTickDisplayed = rounded;
                UIAudioManager.Instance?.PlayCoinTick();
            }
        }

        private void ApplyText(int val)
        {
            if (_label != null) _label.text = $"{_prefix}{val:N0}{_suffix}";
        }

        private void SpawnFloatingDelta(int delta)
        {
            Transform parent = transform.parent != null ? transform.parent : transform;
            var go = new GameObject("FloatingCoinDelta", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(12f, -14f);
            rt.sizeDelta = new Vector2(180f, 44f);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (_label != null && _label.font != null) tmp.font = _label.font;
            tmp.text = $"+{delta:N0}";
            tmp.fontSize = 24f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.45f, 1f, 0.52f);
            tmp.outlineWidth = 0.18f;
            tmp.outlineColor = new Color32(10, 20, 14, 240);
            tmp.raycastTarget = false;

            var anim = go.AddComponent<UIFloatingTextRise>();
            anim.Launch(rt, tmp);
        }
    }

    /// <summary>
    /// Simple self-destroying unscaled upward float and fade for floating +Coins numbers.
    /// </summary>
    public class UIFloatingTextRise : MonoBehaviour
    {
        private RectTransform _rt;
        private TMP_Text _tmp;
        private float _elapsed;
        private Vector2 _startPos;

        public void Launch(RectTransform rt, TMP_Text tmp)
        {
            _rt = rt;
            _tmp = tmp;
            _startPos = rt.anchoredPosition;
        }

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / 0.72f);
            if (_rt != null) _rt.anchoredPosition = _startPos + new Vector2(0f, -t * 36f);
            if (_tmp != null)
            {
                Color c = _tmp.color;
                c.a = 1f - t * t;
                _tmp.color = c;
            }
            if (t >= 1f) Destroy(gameObject);
        }
    }
}

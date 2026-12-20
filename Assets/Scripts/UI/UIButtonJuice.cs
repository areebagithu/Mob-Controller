using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EcoSwarm
{
    /// <summary>
    /// Responsive unscaled button motion: tactile press-down, spring-bounce overshoot on release,
    /// subtle hover highlight, and synchronized Press / Release / Semantic Click UI audio.
    /// </summary>
    [DisallowMultipleComponent]
    public class UIButtonJuice : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] private float pressedScale = 0.91f;
        [SerializeField] private float hoverScale = 1.035f;
        [SerializeField] private float bounceOvershoot = 1.07f;
        [SerializeField] private float lerpSpeed = 20f;
        [SerializeField] private UISoundKind clickSound = UISoundKind.ButtonClick;
        [SerializeField] private bool playPressReleaseAudio = true;

        private Selectable _selectable;
        private Image _graphic;
        private Color _baseColor = Color.white;
        private Vector3 _baseScale = Vector3.one;
        private float _targetMult = 1f;
        private float _bounceTimer;
        private bool _isPressed;
        private bool _isHovered;

        public void ConfigureSound(UISoundKind kind) => clickSound = kind;

        private void Awake()
        {
            _selectable = GetComponent<Selectable>();
            _graphic = GetComponent<Image>();
            if (_graphic != null) _baseColor = _graphic.color;
            // Guard against parent UIPanelTransition.StaggerEntranceRoutine scaling to 0.78f before Awake runs.
            _baseScale = Mathf.Approximately(transform.localScale.x, 0.78f) ? Vector3.one : transform.localScale;
        }

        private void OnEnable()
        {
            _isPressed = false;
            _isHovered = false;
            _targetMult = 1f;
            _bounceTimer = 0f;
            transform.localScale = _baseScale;
            if (_graphic != null) _graphic.color = _baseColor;
        }

        private void Update()
        {
            float desiredMult = _targetMult;
            if (_bounceTimer > 0f)
            {
                _bounceTimer = Mathf.Max(0f, _bounceTimer - Time.unscaledDeltaTime * 5.5f);
                desiredMult += Mathf.Sin(_bounceTimer * Mathf.PI) * (bounceOvershoot - 1f);
            }

            Vector3 desired = _baseScale * desiredMult;
            if ((transform.localScale - desired).sqrMagnitude > 0.00001f)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, desired, Mathf.Min(1f, Time.unscaledDeltaTime * lerpSpeed));
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_selectable != null && !_selectable.interactable)
            {
                UIAudioManager.Instance?.PlayLocked();
                _bounceTimer = 0.35f;
                return;
            }
            _isPressed = true;
            _bounceTimer = 0f;
            _targetMult = pressedScale;
            if (_graphic != null) _graphic.color = Color.Lerp(_baseColor, new Color(0.84f, 0.88f, 0.92f, _baseColor.a), 0.35f);
            if (playPressReleaseAudio) UIAudioManager.Instance?.PlayPress();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            bool wasPressed = _isPressed;
            _isPressed = false;
            _targetMult = _isHovered ? hoverScale : 1f;
            if (_graphic != null) _graphic.color = _isHovered ? Color.Lerp(_baseColor, Color.white, 0.12f) : _baseColor;
            if (wasPressed)
            {
                _bounceTimer = 1f;
                if (playPressReleaseAudio) UIAudioManager.Instance?.PlayRelease();
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_selectable != null && !_selectable.interactable) return;
            _isHovered = true;
            if (!_isPressed)
            {
                _targetMult = hoverScale;
                if (_graphic != null) _graphic.color = Color.Lerp(_baseColor, Color.white, 0.12f);
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            if (!_isPressed)
            {
                _targetMult = 1f;
                if (_graphic != null) _graphic.color = _baseColor;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_selectable != null && !_selectable.interactable) return;
            if (clickSound != UISoundKind.None)
            {
                UIAudioManager.Instance?.Play(clickSound);
            }
            FeedbackManager.TriggerVibration();
        }
    }
}

using System;
using System.Collections;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Smooth unscaled OutBack pop/fade entrance, optional backdrop fade, animated close exit,
    /// staggered child entrance reveal, and synchronized Panel Open/Close UI audio.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UIPanelTransition : MonoBehaviour
    {
        [SerializeField] private float duration = 0.24f;
        [SerializeField] private float startScale = 0.88f;
        [SerializeField] private CanvasGroup backdropGroup;
        [SerializeField] private bool playAudioOnOpen = true;
        [SerializeField] private Transform[] staggeredItems;

        private CanvasGroup _canvasGroup;
        private float _elapsed;
        private bool _animatingIn;
        private bool _animatingOut;
        private Vector3 _baseScale = Vector3.one;
        private Coroutine _staggerCoroutine;

        public void SetStaggerItems(Transform[] items) => staggeredItems = items;
        public void SetBackdrop(CanvasGroup bg) => backdropGroup = bg;
        public void SetPlayAudio(bool enabled) => playAudioOnOpen = enabled;

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            _baseScale = transform.localScale;
        }

        private void OnEnable()
        {
            if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
            _animatingOut = false;
            _elapsed = 0f;
            _animatingIn = true;
            _canvasGroup.alpha = 0f;
            _canvasGroup.interactable = true;
            transform.localScale = _baseScale * startScale;

            if (backdropGroup != null) backdropGroup.alpha = 0f;
            if (playAudioOnOpen) UIAudioManager.Instance?.PlayPanelOpen();

            if (staggeredItems != null && staggeredItems.Length > 0)
            {
                if (_staggerCoroutine != null) StopCoroutine(_staggerCoroutine);
                _staggerCoroutine = StartCoroutine(StaggerEntranceRoutine());
            }
        }

        private void OnDisable()
        {
            if (_staggerCoroutine != null)
            {
                StopCoroutine(_staggerCoroutine);
                _staggerCoroutine = null;
            }
            if (staggeredItems != null)
            {
                for (int i = 0; i < staggeredItems.Length; i++)
                {
                    if (staggeredItems[i] != null) staggeredItems[i].localScale = Vector3.one;
                }
            }
        }

        public void HideAnimated(Action onComplete = null)
        {
            if (!gameObject.activeInHierarchy)
            {
                onComplete?.Invoke();
                return;
            }
            if (_animatingOut) return;
            UIAudioManager.Instance?.PlayPanelClose();
            StartCoroutine(ExitRoutine(onComplete));
        }

        private void Update()
        {
            if (!_animatingIn || _animatingOut) return;

            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.06f, duration));
            float fade = 1f - Mathf.Pow(1f - t, 3f);
            float overshoot = 1f + 0.045f * Mathf.Sin(t * Mathf.PI);

            _canvasGroup.alpha = fade;
            transform.localScale = Vector3.Lerp(_baseScale * startScale, _baseScale, fade) * overshoot;
            if (backdropGroup != null) backdropGroup.alpha = fade;

            if (t >= 1f)
            {
                _canvasGroup.alpha = 1f;
                transform.localScale = _baseScale;
                if (backdropGroup != null) backdropGroup.alpha = 1f;
                _animatingIn = false;
            }
        }

        private IEnumerator StaggerEntranceRoutine()
        {
            for (int i = 0; i < staggeredItems.Length; i++)
            {
                if (staggeredItems[i] != null) staggeredItems[i].localScale = Vector3.one * 0.78f;
            }

            for (int i = 0; i < staggeredItems.Length; i++)
            {
                Transform item = staggeredItems[i];
                if (item == null) continue;
                float t = 0f;
                const float itemDur = 0.14f;
                while (t < itemDur)
                {
                    t += Time.unscaledDeltaTime;
                    float k = Mathf.Clamp01(t / itemDur);
                    float s = Mathf.Lerp(0.78f, 1.0f, 1f - Mathf.Pow(1f - k, 2f)) + Mathf.Sin(k * Mathf.PI) * 0.05f;
                    item.localScale = Vector3.one * s;
                    yield return null;
                }
                item.localScale = Vector3.one;
                yield return new WaitForSecondsRealtime(0.025f);
            }
            _staggerCoroutine = null;
        }

        private IEnumerator ExitRoutine(Action onComplete)
        {
            _animatingOut = true;
            _animatingIn = false;
            if (_canvasGroup != null) _canvasGroup.interactable = false;

            float t = 0f;
            const float exitDur = 0.15f;
            while (t < exitDur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / exitDur);
                if (_canvasGroup != null) _canvasGroup.alpha = 1f - k;
                if (backdropGroup != null) backdropGroup.alpha = 1f - k;
                transform.localScale = Vector3.Lerp(_baseScale, _baseScale * 0.90f, k);
                yield return null;
            }

            _animatingOut = false;
            gameObject.SetActive(false);
            onComplete?.Invoke();
        }
    }
}

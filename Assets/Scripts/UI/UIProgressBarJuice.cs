using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSwarm
{
    /// <summary>
    /// Smoothly animates Slider progress, flashes scale at 25/50/75/100% milestones,
    /// and plays an optional milestone sound chime when full.
    /// </summary>
    [RequireComponent(typeof(Slider))]
    public class UIProgressBarJuice : MonoBehaviour
    {
        [SerializeField] private float fillSpeed = 2.6f;
        [SerializeField] private bool playFullMilestoneAudio;

        private Slider _slider;
        private float _targetVal;
        private int _lastQuartile = -1;
        private float _pulseTimer;
        private Vector3 _baseScale = Vector3.one;
        private bool _hasTarget;

        private void Awake()
        {
            _slider = GetComponent<Slider>();
            _baseScale = transform.localScale;
        }

        public void SetTargetNormalized(float normalized01, bool instant = false)
        {
            if (_slider == null) _slider = GetComponent<Slider>();
            float clamped = Mathf.Clamp01(normalized01);
            float scaled = _slider.minValue + (_slider.maxValue - _slider.minValue) * clamped;
            _targetVal = scaled;
            _hasTarget = true;

            int quartile = Mathf.FloorToInt(clamped * 4f);
            if (!instant && _lastQuartile >= 0 && quartile > _lastQuartile)
            {
                _pulseTimer = 1f;
                if (playFullMilestoneAudio && quartile >= 4)
                {
                    UIAudioManager.Instance?.PlayMilestone();
                }
            }
            _lastQuartile = quartile;

            if (instant) _slider.value = scaled;
        }

        private void Update()
        {
            if (_hasTarget && _slider != null)
            {
                float span = Mathf.Max(0.01f, _slider.maxValue - _slider.minValue);
                _slider.value = Mathf.MoveTowards(_slider.value, _targetVal, span * fillSpeed * Time.unscaledDeltaTime);
            }

            if (_pulseTimer > 0f)
            {
                _pulseTimer = Mathf.Max(0f, _pulseTimer - Time.unscaledDeltaTime * 5f);
                transform.localScale = _baseScale * (1f + Mathf.Sin(_pulseTimer * Mathf.PI) * 0.08f);
                if (_pulseTimer <= 0f) transform.localScale = _baseScale;
            }
        }
    }

    /// <summary>
    /// Spawns unscaled Canvas-space coin/star confetti bursts for Victory, Reward Claims, and Upgrades.
    /// </summary>
    public class UICoinBurstEffect : MonoBehaviour
    {
        private class ParticleItem
        {
            public RectTransform rt;
            public Image img;
            public Vector2 startPos;
            public Vector2 velocity;
            public RectTransform target;
            public float elapsed;
            public float duration;
            public float spin;
            public bool flyToTarget;
        }

        [SerializeField] private Sprite coinSprite;
        [SerializeField] private Sprite starSprite;

        private readonly List<ParticleItem> _active = new List<ParticleItem>();

        public void ConfigureSprites(Sprite coin, Sprite star)
        {
            coinSprite = coin;
            starSprite = star;
        }

        public void BurstConfetti(Vector2 originLocalPos, int count = 18)
        {
            for (int i = 0; i < count; i++)
            {
                bool useStar = (i % 2 == 0) && starSprite != null;
                Sprite spr = useStar ? starSprite : coinSprite;
                if (spr == null) continue;

                float angle = Random.Range(0f, Mathf.PI * 2f);
                float speed = Random.Range(240f, 640f);
                SpawnParticle(
                    spr,
                    originLocalPos + Random.insideUnitCircle * 28f,
                    new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) + 0.35f) * speed,
                    null,
                    Random.Range(0.75f, 1.25f),
                    Random.Range(-280f, 280f),
                    false,
                    useStar ? new Color(1f, 0.92f, 0.45f) : Color.white,
                    Random.Range(30f, 48f));
            }
        }

        public void FlyCoinsToTarget(RectTransform source, RectTransform target, int count = 8)
        {
            if (coinSprite == null || source == null || target == null) return;
            Vector2 localOrigin = WorldToLocal(source.position);
            for (int i = 0; i < count; i++)
            {
                Vector2 offset = Random.insideUnitCircle * 65f;
                SpawnParticle(
                    coinSprite,
                    localOrigin + offset,
                    offset * 2.2f,
                    target,
                    0.50f + i * 0.045f,
                    Random.Range(-220f, 220f),
                    true,
                    Color.white,
                    44f);
            }
            UIAudioManager.Instance?.PlayCoinCollect();
        }

        private void SpawnParticle(Sprite sprite, Vector2 start, Vector2 vel, RectTransform target, float dur, float spin, bool flyToTarget, Color tint, float size)
        {
            var go = new GameObject("UIParticle", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = start;
            rt.sizeDelta = new Vector2(size, size);

            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.color = tint;
            img.raycastTarget = false;

            _active.Add(new ParticleItem
            {
                rt = rt,
                img = img,
                startPos = start,
                velocity = vel,
                target = target,
                duration = dur,
                spin = spin,
                flyToTarget = flyToTarget
            });
        }

        private void Update()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var p = _active[i];
                p.elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(p.elapsed / Mathf.Max(0.05f, p.duration));

                if (p.rt != null)
                {
                    if (p.flyToTarget && p.target != null)
                    {
                        Vector2 dest = WorldToLocal(p.target.position);
                        Vector2 mid = Vector2.Lerp(p.startPos, dest, 0.45f) + p.velocity * 0.25f;
                        Vector2 a = Vector2.Lerp(p.startPos, mid, t);
                        Vector2 b = Vector2.Lerp(mid, dest, t);
                        p.rt.anchoredPosition = Vector2.Lerp(a, b, t);
                    }
                    else
                    {
                        p.velocity.y -= 920f * Time.unscaledDeltaTime;
                        p.rt.anchoredPosition += p.velocity * Time.unscaledDeltaTime;
                    }
                    p.rt.Rotate(0f, 0f, p.spin * Time.unscaledDeltaTime);
                    p.rt.localScale = Vector3.one * (p.flyToTarget ? Mathf.Lerp(1f, 0.65f, t) : Mathf.Lerp(1f, 0.45f, t));
                }

                if (p.img != null && !p.flyToTarget)
                {
                    Color c = p.img.color;
                    c.a = 1f - Mathf.Pow(t, 2.2f);
                    p.img.color = c;
                }

                if (t >= 1f)
                {
                    if (p.rt != null) Destroy(p.rt.gameObject);
                    _active.RemoveAt(i);
                }
            }
        }

        private Vector2 WorldToLocal(Vector3 worldPos)
        {
            if (transform is RectTransform selfRt)
            {
                return selfRt.InverseTransformPoint(worldPos);
            }
            return Vector2.zero;
        }
    }
}

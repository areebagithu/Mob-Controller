using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Factory Press: a heavy crusher that shakes and drops a shadow before slamming down on anything under it.
    /// strength = seconds between slams, phase = start offset (so two presses can alternate).
    /// </summary>
    public class FactoryPressHazard : LaneHazard
    {
        private enum PressState { Up, Warning, Slam, Down, Rise }

        private const float WarningTime = 0.65f;
        private const float SlamTime = 0.1f;
        private const float DownTime = 0.5f;
        private const float RiseTime = 0.45f;
        private const float UpY = 3.3f;
        private const float DownY = 0.75f;

        private Transform _head;
        private Transform _shadow;
        private PressState _state = PressState.Up;
        private float _timer;
        private float _interval;
        private Vector3 _shadowBaseScale;

        protected override void Build(Material template)
        {
            _interval = Mathf.Max(1.8f, strength);
            _timer = -Mathf.Abs(phase);

            Material steel = RuntimeMaterials.Get(new Color(0.36f, 0.38f, 0.42f), template);
            Material hazard = RuntimeMaterials.Get(new Color(1f, 0.78f, 0.15f), template);
            Material shadowMat = RuntimeMaterials.Get(new Color(0.08f, 0.06f, 0.06f), template);

            float half = width * 0.5f + 0.18f;
            RuntimeMaterials.Prim(PrimitiveType.Cube, "Pillar_L", transform, new Vector3(-half, 2.1f, 0f), Vector3.zero, new Vector3(0.3f, 4.2f, 0.4f), steel);
            RuntimeMaterials.Prim(PrimitiveType.Cube, "Pillar_R", transform, new Vector3(half, 2.1f, 0f), Vector3.zero, new Vector3(0.3f, 4.2f, 0.4f), steel);
            RuntimeMaterials.Prim(PrimitiveType.Cube, "TopBeam", transform, new Vector3(0f, 4.25f, 0f), Vector3.zero, new Vector3(width + 0.7f, 0.3f, 0.5f), steel);

            _head = new GameObject("PressHead").transform;
            _head.SetParent(transform, false);
            _head.localPosition = new Vector3(0f, UpY, 0f);
            RuntimeMaterials.Prim(PrimitiveType.Cube, "Block", _head, Vector3.zero, Vector3.zero, new Vector3(width, 1.1f, depth), steel);
            RuntimeMaterials.Prim(PrimitiveType.Cube, "Stripe", _head, new Vector3(0f, -0.2f, -depth * 0.51f), Vector3.zero, new Vector3(width * 0.96f, 0.22f, 0.04f), hazard);

            _shadow = RuntimeMaterials.Prim(PrimitiveType.Cube, "Shadow", transform, new Vector3(0f, 0.03f, 0f), Vector3.zero, new Vector3(width, 0.02f, depth), shadowMat).transform;
            _shadowBaseScale = _shadow.localScale;
            _shadow.localScale = Vector3.Scale(_shadowBaseScale, new Vector3(0.4f, 1f, 0.4f));
        }

        private void Update()
        {
            if (!IsLive)
            {
                return;
            }

            _timer += Time.deltaTime;
            switch (_state)
            {
                case PressState.Up:
                    if (_timer >= _interval - WarningTime) { _state = PressState.Warning; _timer = 0f; }
                    break;

                case PressState.Warning:
                {
                    float t = Mathf.Clamp01(_timer / WarningTime);
                    float shake = Mathf.Sin(_timer * 70f) * 0.06f * t;
                    _head.localPosition = new Vector3(shake, UpY + 0.15f * t, 0f);
                    _shadow.localScale = Vector3.Scale(_shadowBaseScale, new Vector3(Mathf.Lerp(0.4f, 1f, t), 1f, Mathf.Lerp(0.4f, 1f, t)));
                    if (_timer >= WarningTime) { _state = PressState.Slam; _timer = 0f; }
                    break;
                }

                case PressState.Slam:
                {
                    float t = Mathf.Clamp01(_timer / SlamTime);
                    _head.localPosition = new Vector3(0f, Mathf.Lerp(UpY + 0.15f, DownY, t * t), 0f);
                    if (_timer >= SlamTime)
                    {
                        _head.localPosition = new Vector3(0f, DownY, 0f);
                        Crush();
                        _state = PressState.Down;
                        _timer = 0f;
                    }
                    break;
                }

                case PressState.Down:
                    if (_timer >= DownTime) { _state = PressState.Rise; _timer = 0f; }
                    break;

                case PressState.Rise:
                {
                    float t = Mathf.Clamp01(_timer / RiseTime);
                    _head.localPosition = new Vector3(0f, Mathf.Lerp(DownY, UpY, Mathf.SmoothStep(0f, 1f, t)), 0f);
                    _shadow.localScale = Vector3.Scale(_shadowBaseScale, new Vector3(Mathf.Lerp(1f, 0.4f, t), 1f, Mathf.Lerp(1f, 0.4f, t)));
                    if (_timer >= RiseTime) { _state = PressState.Up; _timer = WarningTime + SlamTime + DownTime + RiseTime; }
                    break;
                }
            }
        }

        private void Crush()
        {
            Vector3 center = transform.position + Vector3.up * 0.6f;
            int count = Physics.OverlapBoxNonAlloc(center, new Vector3(width * 0.5f, 0.8f, depth * 0.5f), OverlapBuffer, transform.rotation, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                if (OverlapBuffer[i] == null || !OverlapBuffer[i].TryGetComponent<UnitAgent>(out var unit)) continue;
                if (unit.IsConsumed || unit.IsDying) continue;
                unit.TakeClashDamage(unit.IsChampion ? 3 : 99);
            }
            feedbackManager?.OnHazardSlam(transform.position);
        }
    }
}

using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Toxic Pool: damages guardians standing in it (strength = damage ticks per second).
    /// A Water guardian wading through cleanses it for good.
    /// </summary>
    public class ToxicPoolHazard : LaneHazard
    {
        private Transform _pool;
        private Renderer _poolRenderer;
        private Transform[] _bubbles;
        private float _tickTimer;
        private bool _cleansed;
        private float _cleanseAnim = -1f;
        private Vector3 _poolBaseScale;

        protected override void Build(Material template)
        {
            AddTrigger(new Vector3(0f, 0.5f, 0f), new Vector3(width, 1f, depth));
            Material sludge = RuntimeMaterials.Get(new Color(0.45f, 0.85f, 0.15f), template, 0.6f);
            Material bubble = RuntimeMaterials.Get(new Color(0.65f, 1f, 0.3f), template, 0.8f);

            _pool = RuntimeMaterials.Prim(PrimitiveType.Cylinder, "ToxicPuddle", transform, new Vector3(0f, 0.03f, 0f), Vector3.zero, new Vector3(width, 0.03f, depth), sludge).transform;
            _poolRenderer = _pool.GetComponent<Renderer>();
            _poolBaseScale = _pool.localScale;

            _bubbles = new Transform[5];
            for (int i = 0; i < _bubbles.Length; i++)
            {
                _bubbles[i] = RuntimeMaterials.Prim(PrimitiveType.Sphere, $"Bubble_{i}", transform,
                    new Vector3(Random.Range(-width * 0.35f, width * 0.35f), 0.1f, Random.Range(-depth * 0.3f, depth * 0.3f)),
                    Vector3.zero, Vector3.one * 0.18f, bubble).transform;
            }

            var lbl = new GameObject("ToxicLabel");
            lbl.transform.SetParent(transform, false);
            lbl.transform.localPosition = new Vector3(0f, 1.0f, -0.1f);
            lbl.transform.localRotation = Quaternion.Euler(34f, 0f, 0f);
            var tmp = lbl.AddComponent<TMPro.TextMeshPro>();
            tmp.text = "TOXIC\n(WATER CLEANS)";
            tmp.fontSize = 2.6f;
            tmp.fontStyle = TMPro.FontStyles.Bold;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = new Color(0.75f, 1f, 0.35f);
            tmp.GetComponent<RectTransform>().sizeDelta = new Vector2(3.4f, 1.2f);
        }

        private void Update()
        {
            if (_cleanseAnim >= 0f)
            {
                _cleanseAnim += Time.deltaTime;
                float t = Mathf.Clamp01(_cleanseAnim / 0.6f);
                _pool.localScale = Vector3.Scale(_poolBaseScale, new Vector3(1f - t, 1f, 1f - t));
                if (t >= 1f) gameObject.SetActive(false);
                return;
            }

            // Bubbles rise and pop
            for (int i = 0; i < _bubbles.Length; i++)
            {
                float cycle = Mathf.Repeat(Time.time * 0.9f + i * 0.37f, 1f);
                Vector3 p = _bubbles[i].localPosition;
                _bubbles[i].localPosition = new Vector3(p.x, 0.05f + cycle * 0.35f, p.z);
                _bubbles[i].localScale = Vector3.one * (0.12f + Mathf.Sin(cycle * Mathf.PI) * 0.12f);
            }

            if (!IsLive || _cleansed) return;

            _tickTimer += Time.deltaTime;
            float interval = 1f / Mathf.Max(0.3f, strength);
            if (_tickTimer < interval) return;
            _tickTimer = 0f;

            Vector3 center = transform.position + Vector3.up * 0.5f;
            int count = Physics.OverlapBoxNonAlloc(center, new Vector3(width * 0.5f, 0.6f, depth * 0.5f), OverlapBuffer, transform.rotation, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                if (OverlapBuffer[i] == null || !OverlapBuffer[i].TryGetComponent<UnitAgent>(out var unit)) continue;
                if (unit.UnitTeam != UnitAgent.Team.Friendly || unit.IsConsumed || unit.IsDying) continue;
                if (unit.Type == UnitAgent.GuardianType.Water) continue;
                unit.TakeClashDamage(1);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_cleansed || !IsLive) return;
            if (!other.TryGetComponent<UnitAgent>(out var unit)) return;
            if (unit.UnitTeam != UnitAgent.Team.Friendly || unit.IsConsumed || unit.Type != UnitAgent.GuardianType.Water) return;

            _cleansed = true;
            _cleanseAnim = 0f;
            if (_poolRenderer != null) MaterialTintUtility.SetColor(_poolRenderer, new Color(0.3f, 0.75f, 1f));
            feedbackManager?.OnWaterSplash(transform.position);
            feedbackManager?.ShowWorldPopup(transform.position + Vector3.up * 1.2f, "CLEANSED! +5", new Color(0.4f, 0.9f, 1f));
            gameManager?.AddRunBonusEnergy(5);
        }
    }
}

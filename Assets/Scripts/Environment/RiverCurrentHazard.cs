using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// River Current: pushes every non-Water unit sideways while it wades through. Scrolling chevrons show the direction.
    /// strength = sideways speed (negative pushes left).
    /// </summary>
    public class RiverCurrentHazard : LaneHazard
    {
        private Transform[] _chevrons;
        private float _dir;

        protected override void Build(Material template)
        {
            _dir = strength >= 0f ? 1f : -1f;
            AddTrigger(new Vector3(0f, 0.6f, 0f), new Vector3(width, 1.2f, depth));

            Material water = RuntimeMaterials.Get(new Color(0.22f, 0.68f, 0.95f), template);
            Material foam = RuntimeMaterials.Get(new Color(0.85f, 0.97f, 1f), template, 0.4f);
            RuntimeMaterials.Prim(PrimitiveType.Cube, "CurrentWater", transform, new Vector3(0f, 0.03f, 0f), Vector3.zero, new Vector3(width, 0.06f, depth), water);

            int n = Mathf.Max(3, Mathf.RoundToInt(width / 1.3f));
            _chevrons = new Transform[n];
            for (int i = 0; i < n; i++)
            {
                var chev = new GameObject($"Chevron_{i}").transform;
                chev.SetParent(transform, false);
                RuntimeMaterials.Prim(PrimitiveType.Cube, "ArmA", chev, new Vector3(-0.12f * _dir, 0f, 0.16f), new Vector3(0f, 40f * _dir, 0f), new Vector3(0.1f, 0.03f, 0.5f), foam);
                RuntimeMaterials.Prim(PrimitiveType.Cube, "ArmB", chev, new Vector3(-0.12f * _dir, 0f, -0.16f), new Vector3(0f, -40f * _dir, 0f), new Vector3(0.1f, 0.03f, 0.5f), foam);
                _chevrons[i] = chev;
            }
        }

        private void Update()
        {
            if (_chevrons == null) return;
            float span = width;
            float offset = Mathf.Repeat(Time.time * Mathf.Abs(strength) * 0.45f, span / _chevrons.Length);
            for (int i = 0; i < _chevrons.Length; i++)
            {
                float x = -span * 0.5f + (i * span / _chevrons.Length) + offset;
                x = _dir > 0 ? x : -x;
                _chevrons[i].localPosition = new Vector3(Mathf.Clamp(x, -span * 0.5f, span * 0.5f), 0.08f, ((i % 2) - 0.5f) * depth * 0.3f);
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (!IsLive) return;
            if (!other.TryGetComponent<UnitAgent>(out var unit) || unit.IsConsumed || unit.IsDying) return;
            if (unit.UnitTeam == UnitAgent.Team.Friendly && unit.Type == UnitAgent.GuardianType.Water) return; // Water guardians ride the current
            unit.ApplyExternalPush(new Vector3(strength, 0f, 0f), 0.1f);
        }
    }
}

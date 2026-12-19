using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Ultra-lightweight world-space billboard health bar using 2 primitive quads (no UGUI Canvas rebuilds).
    /// Displays automatically when a unit takes damage or has high max HP (>= 4).
    /// </summary>
    public class UnitHealthBar : MonoBehaviour
    {
        private GameObject _barRoot;
        private Transform _fillPivot;
        private Renderer _fillRenderer;
        private Camera _cam;
        private Color _fillColor = new Color(0.24f, 0.90f, 0.36f);
        private float _heightOffset = 1.65f;
        private bool _built;

        private static Material _sharedBarMat;
        private static Mesh _sharedQuadMesh;

        public void Configure(bool isFriendly, bool isLeaderOrBoss, float heightOffset = 1.65f)
        {
            _heightOffset = heightOffset;
            _fillColor = isLeaderOrBoss
                ? new Color(1.0f, 0.78f, 0.16f)
                : (isFriendly ? new Color(0.24f, 0.92f, 0.38f) : new Color(0.96f, 0.25f, 0.22f));

            EnsureBarBuilt();
            if (_fillRenderer != null)
            {
                MaterialTintUtility.SetColor(_fillRenderer, _fillColor);
            }
        }

        public void UpdateHealth(int currentHP, int maxHP)
        {
            if (_barRoot == null) return;

            bool shouldShow = currentHP > 0 && (currentHP < maxHP || maxHP >= 4);
            if (_barRoot.activeSelf != shouldShow)
            {
                _barRoot.SetActive(shouldShow);
            }

            if (shouldShow && _fillPivot != null)
            {
                float ratio = Mathf.Clamp01((float)currentHP / Mathf.Max(1, maxHP));
                _fillPivot.localScale = new Vector3(ratio, 1f, 1f);
            }
        }

        public void Hide()
        {
            if (_barRoot != null && _barRoot.activeSelf)
            {
                _barRoot.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (_barRoot == null || !_barRoot.activeSelf) return;
            if (_cam == null) _cam = Camera.main;
            if (_cam != null)
            {
                _barRoot.transform.rotation = _cam.transform.rotation;
            }
        }

        private void EnsureBarBuilt()
        {
            if (_built) return;
            _built = true;

            if (_sharedBarMat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
                if (sh == null) sh = Shader.Find("Unlit/Color");
                _sharedBarMat = new Material(sh) { enableInstancing = true };
            }
            if (_sharedQuadMesh == null)
            {
                _sharedQuadMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            }

            _barRoot = new GameObject("UnitHPBar");
            _barRoot.transform.SetParent(transform, false);
            _barRoot.transform.localPosition = new Vector3(0f, _heightOffset, 0f);

            var bg = new GameObject("Bg");
            bg.transform.SetParent(_barRoot.transform, false);
            bg.transform.localScale = new Vector3(0.92f, 0.14f, 1f);
            bg.AddComponent<MeshFilter>().sharedMesh = _sharedQuadMesh;
            var bgRend = bg.AddComponent<MeshRenderer>();
            bgRend.sharedMaterial = _sharedBarMat;
            bgRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MaterialTintUtility.SetColor(bgRend, new Color(0.10f, 0.12f, 0.14f));

            var pivotObj = new GameObject("FillPivot");
            pivotObj.transform.SetParent(_barRoot.transform, false);
            pivotObj.transform.localPosition = new Vector3(-0.43f, 0f, -0.01f);
            _fillPivot = pivotObj.transform;

            var fill = new GameObject("Fill");
            fill.transform.SetParent(_fillPivot, false);
            fill.transform.localPosition = new Vector3(0.43f, 0f, 0f);
            fill.transform.localScale = new Vector3(0.86f, 0.09f, 1f);
            fill.AddComponent<MeshFilter>().sharedMesh = _sharedQuadMesh;
            _fillRenderer = fill.AddComponent<MeshRenderer>();
            _fillRenderer.sharedMaterial = _sharedBarMat;
            _fillRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            _barRoot.SetActive(false);
        }
    }
}

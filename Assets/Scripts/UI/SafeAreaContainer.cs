using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Adjusts RectTransform anchors dynamically to Screen.safeArea on portrait/notched mobile screens.
    /// Recomputes only when screen size or safeArea changes.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaContainer : MonoBehaviour
    {
        private RectTransform _rect;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreen;

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
            ApplySafeArea();
        }

        private void Update()
        {
            if (Screen.safeArea != _lastSafeArea || Screen.width != _lastScreen.x || Screen.height != _lastScreen.y)
            {
                ApplySafeArea();
            }
        }

        public void ApplySafeArea()
        {
            if (_rect == null) _rect = GetComponent<RectTransform>();
            Rect safe = Screen.safeArea;
            int sw = Mathf.Max(1, Screen.width);
            int sh = Mathf.Max(1, Screen.height);

            _lastSafeArea = safe;
            _lastScreen = new Vector2Int(sw, sh);

            Vector2 min = new Vector2(Mathf.Clamp01(safe.position.x / sw), Mathf.Clamp01(safe.position.y / sh));
            Vector2 max = new Vector2(Mathf.Clamp01((safe.position.x + safe.size.x) / sw), Mathf.Clamp01((safe.position.y + safe.size.y) / sh));
            _rect.anchorMin = min;
            _rect.anchorMax = max;
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }
    }
}

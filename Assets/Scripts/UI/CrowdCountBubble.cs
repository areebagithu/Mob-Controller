using TMPro;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Big floating number above the guardian crowd. It follows the crowd, punches and flashes green
    /// when the crowd grows (gates, pipes) and shakes red when it shrinks.
    /// </summary>
    public class CrowdCountBubble : MonoBehaviour
    {
        private CrowdFormationManager _crowd;
        private GameManager _gameManager;
        private Camera _cam;
        private Transform _root;
        private TextMeshPro _text;
        private Vector3 _pos;
        private Vector3 _vel;
        private float _shown;
        private int _target;
        private float _punch;
        private float _shake;
        private Color _flashColor = Color.white;
        private float _flash;

        public void Bind(CrowdFormationManager crowd, GameManager gameManager)
        {
            _crowd = crowd;
            _gameManager = gameManager;
            _cam = Camera.main;

            var bubbleGo = new GameObject("CrowdCountBubble");
            _text = bubbleGo.AddComponent<TextMeshPro>();
            _root = _text.transform;
            _text.fontSize = 7f;
            _text.fontStyle = FontStyles.Bold;
            _text.alignment = TextAlignmentOptions.Center;
            _text.color = Color.white;
            _text.outlineWidth = 0.25f;
            _text.outlineColor = new Color32(14, 52, 26, 255);
            _text.GetComponent<RectTransform>().sizeDelta = new Vector2(5f, 2f);
            _root.gameObject.SetActive(false);

            if (_crowd != null) _crowd.OnCrowdStateChanged += HandleCrowdChanged;
        }

        private void OnDestroy()
        {
            if (_crowd != null) _crowd.OnCrowdStateChanged -= HandleCrowdChanged;
            if (_root != null) Destroy(_root.gameObject);
        }

        private void HandleCrowdChanged(int count, int max, CrowdFormationManager.FormationMode mode)
        {
            if (count > _target)
            {
                _punch = 1f;
                _flash = 1f;
                _flashColor = new Color(0.55f, 1f, 0.45f);
            }
            else if (count < _target)
            {
                _shake = Mathf.Max(_shake, 0.6f);
                _flash = Mathf.Max(_flash, 0.6f);
                _flashColor = new Color(1f, 0.45f, 0.4f);
            }
            _target = count;
        }

        private void LateUpdate()
        {
            if (_root == null || _crowd == null) return;
            bool playing = _gameManager == null || _gameManager.IsPlaying || _gameManager.IsVictorySurge;

            if (!playing || !_crowd.TryGetCrowdCenter(out Vector3 center, out float frontZ) || _target <= 0)
            {
                if (_root.gameObject.activeSelf) _root.gameObject.SetActive(false);
                _shown = 0f;
                return;
            }

            Vector3 desired = new Vector3(center.x, 2.6f, Mathf.Lerp(center.z, frontZ, 0.35f));
            if (!_root.gameObject.activeSelf)
            {
                _root.gameObject.SetActive(true);
                _pos = desired;
                _vel = Vector3.zero;
            }
            _pos = Vector3.SmoothDamp(_pos, desired, ref _vel, 0.12f);

            // Count rolls quickly toward the real number
            _shown = Mathf.MoveTowards(_shown, _target, Mathf.Max(8f, Mathf.Abs(_target - _shown) * 10f) * Time.deltaTime);
            _text.text = Mathf.RoundToInt(_shown).ToString();

            _punch = Mathf.MoveTowards(_punch, 0f, Time.deltaTime * 5f);
            _shake = Mathf.MoveTowards(_shake, 0f, Time.deltaTime * 4f);
            _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime * 3f);

            float scale = 1f + Mathf.Sin(_punch * Mathf.PI) * 0.35f + Mathf.Clamp01(_target / 120f) * 0.35f;
            Vector3 shakeOffset = _shake > 0f ? new Vector3(Mathf.Sin(Time.time * 60f) * 0.12f * _shake, 0f, 0f) : Vector3.zero;
            _root.position = _pos + shakeOffset;
            _root.localScale = Vector3.one * scale;
            if (_cam == null) _cam = Camera.main;
            if (_cam != null) _root.rotation = _cam.transform.rotation;
            _text.color = Color.Lerp(Color.white, _flashColor, _flash);
        }
    }
}

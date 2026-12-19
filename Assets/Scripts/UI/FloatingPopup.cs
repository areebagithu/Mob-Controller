using TMPro;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Pooled world-space floating text popup (e.g. x2, +5, RESTORED! +20, -1).
    /// Returns to its ObjectPool when lifetime finishes to avoid GC allocations.
    /// </summary>
    public class FloatingPopup : MonoBehaviour, IPoolable
    {
        [SerializeField] private float floatSpeed = 1.4f;
        [SerializeField] private float lifetime = 0.75f;
        [SerializeField] private TextMeshPro tmp;

        private ObjectPool _ownerPool;
        private Color _startColor;
        private float _elapsed;
        private Camera _cam;

        private void Awake()
        {
            if (tmp == null)
            {
                tmp = GetComponent<TextMeshPro>();
            }
            if (tmp == null)
            {
                tmp = gameObject.AddComponent<TextMeshPro>();
            }
        }

        public void OnSpawnedFromPool()
        {
            _elapsed = 0f;
        }

        public void OnReturnedToPool()
        {
            _elapsed = 0f;
        }

        public void Setup(string text, Color color, ObjectPool ownerPool, Camera cam)
        {
            _ownerPool = ownerPool;
            _cam = cam != null ? cam : Camera.main;

            if (tmp == null)
            {
                tmp = gameObject.AddComponent<TextMeshPro>();
            }

            tmp.text = text;
            tmp.fontSize = 4.2f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = color;

            _startColor = color;
            _elapsed = 0f;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            transform.position += Vector3.up * (floatSpeed * Time.deltaTime);

            if (_cam != null)
            {
                transform.rotation = _cam.transform.rotation;
            }

            if (tmp != null)
            {
                float alpha = Mathf.Clamp01(1f - (_elapsed / lifetime));
                tmp.color = new Color(_startColor.r, _startColor.g, _startColor.b, alpha);
            }

            if (_elapsed >= lifetime)
            {
                if (_ownerPool != null)
                {
                    _ownerPool.Return(gameObject);
                }
                else
                {
                    gameObject.SetActive(false);
                }
            }
        }
    }
}

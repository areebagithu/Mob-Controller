using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Reusable lateral Rigidbody oscillation helper shared across moving gates, obstacles, and future hazards.
    /// </summary>
    public struct LateralOscillator
    {
        private float _startX;
        private float _moveDir;

        public bool IsMoving { get; private set; }
        public float Speed { get; private set; }
        public float Range { get; private set; }

        public void Configure(float startX, bool isMoving, float speed, float range)
        {
            _startX = startX;
            _moveDir = 1f;
            IsMoving = isMoving;
            Speed = Mathf.Max(0f, speed);
            Range = Mathf.Max(0.05f, range);
        }

        public void Step(Rigidbody rb, bool canMove)
        {
            if (rb == null) return;

            if (!IsMoving || !canMove)
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                }
                return;
            }

            float offset = rb.position.x - _startX;
            if (offset >= Range) _moveDir = -1f;
            else if (offset <= -Range) _moveDir = 1f;

            rb.linearVelocity = new Vector3(_moveDir * Speed, 0f, 0f);
        }
    }

    /// <summary>
    /// Zero-allocation URP/Standard color tinting via MaterialPropertyBlock to avoid runtime Material copies.
    /// </summary>
    public static class MaterialTintUtility
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");
        private static MaterialPropertyBlock _sharedBlock;

        public static Color GetSharedColor(Renderer renderer, Color fallback)
        {
            if (renderer == null || renderer.sharedMaterial == null) return fallback;
            Material mat = renderer.sharedMaterial;
            if (mat.HasProperty(BaseColorId)) return mat.GetColor(BaseColorId);
            if (mat.HasProperty(LegacyColorId)) return mat.GetColor(LegacyColorId);
            return fallback;
        }

        public static void SetColor(Renderer renderer, Color color)
        {
            if (renderer == null) return;
            if (_sharedBlock == null) _sharedBlock = new MaterialPropertyBlock();

            renderer.GetPropertyBlock(_sharedBlock);
            _sharedBlock.SetColor(BaseColorId, color);
            _sharedBlock.SetColor(LegacyColorId, color);
            renderer.SetPropertyBlock(_sharedBlock);
        }
    }
}

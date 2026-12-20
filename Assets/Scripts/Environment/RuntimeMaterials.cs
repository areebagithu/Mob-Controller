using System.Collections.Generic;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Creates (and caches) simple coloured materials at runtime by copying an existing project material,
    /// so the shader is guaranteed to be included in WebGL / mobile builds.
    /// </summary>
    public static class RuntimeMaterials
    {
        private static readonly Dictionary<int, Material> _cache = new Dictionary<int, Material>();
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        public static Material Get(Color color, Material template, float emission = 0f)
        {
            int key = color.GetHashCode() ^ (template != null ? template.GetInstanceID() * 31 : 7) ^ emission.GetHashCode();
            if (_cache.TryGetValue(key, out var cached) && cached != null) return cached;

            Material mat = null;
            if (template != null)
            {
                mat = new Material(template);
            }
            else
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) sh = Shader.Find("Standard");
                if (sh != null) mat = new Material(sh);
            }
            if (mat == null) return null;

            mat.name = $"Runtime_{ColorUtility.ToHtmlStringRGB(color)}";
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, color);
            if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, color);
            if (emission > 0f && mat.HasProperty(EmissionId))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor(EmissionId, color * emission);
            }
            mat.enableInstancing = true;
            _cache[key] = mat;
            return mat;
        }

        public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            Object.Destroy(go.GetComponent<Collider>());
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
    }
}

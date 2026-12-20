using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace EcoSwarm.EditorTools
{
    /// <summary>
    /// Reusable low-poly mesh, GPU-instanced material, LODGroup, and terrain texture factory
    /// shared across all medieval fantasy biome builders (Green Valley, Dark Forest, Desert, Castle).
    /// </summary>
    public static class LowPolyEnvFactory
    {
        public static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        public static Material EnsureLitMaterial(string path, Color color, float metallic = 0f, float smoothness = 0.22f, Color? emission = null, bool transparent = false)
        {
            EnsureFolder(Path.GetDirectoryName(path).Replace("\\", "/"));
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.SetColor("_BaseColor", color);
            mat.SetColor("_Color", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.enableInstancing = true;

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }

            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.renderQueue = 3000;
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static Mesh SaveMeshAsset(string path, Mesh mesh)
        {
            EnsureFolder(Path.GetDirectoryName(path).Replace("\\", "/"));
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                existing.vertices = mesh.vertices;
                existing.triangles = mesh.triangles;
                existing.normals = mesh.normals;
                existing.uv = mesh.uv;
                existing.RecalculateBounds();
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }

            AssetDatabase.CreateAsset(mesh, path);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        public static Mesh MakeFlatShaded(List<Vector3> verts, List<int> tris, string name)
        {
            var flatVerts = new Vector3[tris.Count];
            var flatTris = new int[tris.Count];
            var flatUvs = new Vector2[tris.Count];

            for (int i = 0; i < tris.Count; i++)
            {
                flatVerts[i] = verts[tris[i]];
                flatTris[i] = i;
                flatUvs[i] = new Vector2(flatVerts[i].x, flatVerts[i].z);
            }

            var mesh = new Mesh { name = name };
            mesh.vertices = flatVerts;
            mesh.triangles = flatTris;
            mesh.uv = flatUvs;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh BuildGableRoofMesh(string name, float width = 1.2f, float height = 0.7f, float length = 1.2f)
        {
            float hw = width * 0.5f;
            float hl = length * 0.5f;
            var v = new List<Vector3>
            {
                new Vector3(-hw, 0f, -hl),    // 0 front-left
                new Vector3(hw, 0f, -hl),     // 1 front-right
                new Vector3(0f, height, -hl), // 2 front-peak
                new Vector3(-hw, 0f, hl),     // 3 back-left
                new Vector3(hw, 0f, hl),      // 4 back-right
                new Vector3(0f, height, hl)   // 5 back-peak
            };
            var t = new List<int>
            {
                0, 2, 1,        // front gable
                3, 4, 5,        // back gable
                0, 3, 5, 0, 5, 2, // left slope
                1, 2, 5, 1, 5, 4, // right slope
                0, 1, 4, 0, 4, 3  // bottom
            };
            return MakeFlatShaded(v, t, name);
        }

        public static Mesh BuildFacetedConeMesh(string name, int sides = 7, float radius = 0.5f, float height = 1f)
        {
            var v = new List<Vector3>
            {
                new Vector3(0f, height, 0f), // 0 tip
                new Vector3(0f, 0f, 0f)      // 1 base center
            };
            for (int i = 0; i < sides; i++)
            {
                float ang = (i / (float)sides) * Mathf.PI * 2f;
                v.Add(new Vector3(Mathf.Cos(ang) * radius, 0f, Mathf.Sin(ang) * radius));
            }

            var t = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                int curr = 2 + i;
                int next = 2 + ((i + 1) % sides);
                // Side face (CCW outward)
                t.Add(curr);
                t.Add(0);
                t.Add(next);
                // Base cap
                t.Add(1);
                t.Add(curr);
                t.Add(next);
            }
            return MakeFlatShaded(v, t, name);
        }

        public static Mesh BuildFacetedSphereMesh(string name, int seed, float noiseAmp, Vector3 scale)
        {
            // Subdivided octahedron / icosphere-like faceted hull
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var baseVerts = new List<Vector3>
            {
                new Vector3(-1,  t,  0).normalized, new Vector3( 1,  t,  0).normalized,
                new Vector3(-1, -t,  0).normalized, new Vector3( 1, -t,  0).normalized,
                new Vector3( 0, -1,  t).normalized, new Vector3( 0,  1,  t).normalized,
                new Vector3( 0, -1, -t).normalized, new Vector3( 0,  1, -t).normalized,
                new Vector3( t,  0, -1).normalized, new Vector3( t,  0,  1).normalized,
                new Vector3(-t,  0, -1).normalized, new Vector3(-t,  0,  1).normalized
            };

            var tris = new List<int>
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };

            // One midpoint subdivision for rich low-poly facets (80 faces)
            var midCache = new Dictionary<long, int>();
            int GetMid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
                if (midCache.TryGetValue(key, out int idx)) return idx;
                Vector3 mid = ((baseVerts[a] + baseVerts[b]) * 0.5f).normalized;
                idx = baseVerts.Count;
                baseVerts.Add(mid);
                midCache[key] = idx;
                return idx;
            }

            var subTris = new List<int>(tris.Count * 4);
            for (int i = 0; i < tris.Count; i += 3)
            {
                int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                int ab = GetMid(a, b);
                int bc = GetMid(b, c);
                int ca = GetMid(c, a);
                subTris.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }

            for (int i = 0; i < baseVerts.Count; i++)
            {
                Vector3 p = baseVerts[i];
                float n = Mathf.PerlinNoise((p.x * 2.1f) + seed * 3.7f, (p.z * 2.1f) + p.y * 1.9f);
                float disp = 1f + (n - 0.5f) * 2f * noiseAmp;
                baseVerts[i] = new Vector3(p.x * disp * scale.x, p.y * disp * scale.y, p.z * disp * scale.z);
            }

            return MakeFlatShaded(baseVerts, subTris, name);
        }

        public static Mesh BuildMountainPeakMesh(string name, int seed)
        {
            // Jagged 7-sided mountain peak with mid-ridge ring
            int sides = 7;
            var v = new List<Vector3>();
            v.Add(new Vector3(0.08f, 1.0f, -0.05f)); // 0 summit

            for (int i = 0; i < sides; i++)
            {
                float a = (i / (float)sides) * Mathf.PI * 2f;
                float rJitter = 0.42f + Mathf.PerlinNoise(i * 1.9f + seed, seed * 0.7f) * 0.22f;
                float hJitter = 0.42f + Mathf.PerlinNoise(seed * 1.3f, i * 2.3f) * 0.22f;
                v.Add(new Vector3(Mathf.Cos(a) * rJitter, hJitter, Mathf.Sin(a) * rJitter));
            }

            for (int i = 0; i < sides; i++)
            {
                float a = ((i + 0.35f) / (float)sides) * Mathf.PI * 2f;
                float rJitter = 0.85f + Mathf.PerlinNoise(i * 2.7f + seed, 5.1f) * 0.32f;
                v.Add(new Vector3(Mathf.Cos(a) * rJitter, 0f, Mathf.Sin(a) * rJitter));
            }

            var t = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                int midA = 1 + i;
                int midB = 1 + ((i + 1) % sides);
                int botA = 1 + sides + i;
                int botB = 1 + sides + ((i + 1) % sides);

                t.Add(midA); t.Add(0); t.Add(midB);
                t.Add(botA); t.Add(midA); t.Add(midB);
                t.Add(botA); t.Add(midB); t.Add(botB);
            }
            return MakeFlatShaded(v, t, name);
        }

        public static GameObject AddChildPart(Transform parent, string name, PrimitiveType primitive, Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat, bool keepCollider = false)
        {
            GameObject go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            var rend = go.GetComponent<Renderer>();
            if (rend != null && mat != null) rend.sharedMaterial = mat;
            return go;
        }

        public static GameObject AddCustomMeshPart(Transform parent, string name, Mesh mesh, Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        public static void SetShadowCasting(GameObject root, UnityEngine.Rendering.ShadowCastingMode mode)
        {
            if (root == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = mode;
            }
        }

        public static void ConfigureTwoTierLOD(GameObject root, Renderer[] lod0Renderers, Renderer[] lod1Renderers, float lod0Transition = 0.25f, float cullTransition = 0.04f)
        {
            var lodGroup = root.GetComponent<LODGroup>();
            if (lodGroup == null) lodGroup = root.AddComponent<LODGroup>();
            var lods = new LOD[]
            {
                new LOD(lod0Transition, lod0Renderers),
                new LOD(cullTransition, lod1Renderers)
            };
            lodGroup.SetLODs(lods);
            lodGroup.RecalculateBounds();
        }

        public static Texture2D CreateProceduralTileTexture(string pngPath, Color baseColor, Color accentColor, int seed, int size = 128)
        {
            EnsureFolder(Path.GetDirectoryName(pngPath).Replace("\\", "/"));
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    // Seamless periodic noise approximation
                    float n1 = Mathf.PerlinNoise(u * 8f + seed * 3.1f, v * 8f + seed * 1.7f);
                    float n2 = Mathf.PerlinNoise(u * 20f + seed * 7.3f, v * 20f + seed * 5.9f);
                    float blend = Mathf.Clamp01((n1 * 0.65f + n2 * 0.35f - 0.32f) * 1.35f);
                    Color c = Color.Lerp(baseColor, accentColor, blend);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();

            byte[] pngBytes = tex.EncodeToPNG();
            File.WriteAllBytes(pngPath, pngBytes);
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(pngPath) as TextureImporter;
            if (importer != null)
            {
            importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 256;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(pngPath);
        }

        public static TerrainLayer EnsureTerrainLayer(string assetPath, Texture2D diffuseTex, float tileSize = 10f)
        {
            EnsureFolder(Path.GetDirectoryName(assetPath).Replace("\\", "/"));
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(assetPath);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, assetPath);
            }
            layer.diffuseTexture = diffuseTex;
            layer.tileSize = new Vector2(tileSize, tileSize);
            layer.metallic = 0f;
            layer.smoothness = 0.08f;
            EditorUtility.SetDirty(layer);
            return layer;
        }
    }
}

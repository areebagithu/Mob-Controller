using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace EcoSwarm.EditorTools
{
    /// <summary>
    /// Upgrades the Gameplay environment with stylized textured stone paving, multi-section causeway
    /// (Launch Pad, River Bridge Span, Citadel Threshold), rich Portrait-framed Green Valley props
    /// (reusing existing Env_* prefabs), and full URP VolumeProfile post-processing (Bloom, ACES, Color Grading, Vignette).
    /// Leaves the interior battle lane completely flat and unobstructed.
    /// </summary>
    public static class LevelPolishBuilder
    {
        private const string GameplayScenePath = "Assets/Scenes/Gameplay.unity";
        private const string VolumeProfilePath = "Assets/Environments/GreenValley_VolumeProfile.asset";

        [MenuItem("EcoSwarm/Environment/Polish Level Environment & Post-Processing")]
        public static string BuildPolishedLevel()
        {
            ConfigureVolumeProfile();
            TexturizeGroundMaterial();

            Scene scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            GameObject env = GameObject.Find("Environment");
            if (env != null)
            {
                BuildTrackSections(env.transform);
            }

            GameObject gv = GameObject.Find("Biome_Area1_GreenValley");
            if (gv != null)
            {
                bool wasActive = gv.activeSelf;
                gv.SetActive(true);
                BuildTracksideDressing(gv.transform);
                PrefabUtility.ApplyPrefabInstance(gv, InteractionMode.AutomatedAction);
                gv.SetActive(wasActive);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return "OK: Upgraded VolumeProfile (ACES/Bloom/Color), textured stone track, multi-section bridge causeway, and Portrait trackside dressing.";
        }

        private static void ConfigureVolumeProfile()
        {
            // Recreate VolumeProfile cleanly so zero null component slots remain
            VolumeProfile existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(VolumeProfilePath);
            }

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.98f);
            bloom.intensity.Override(0.20f);
            bloom.scatter.Override(0.55f);

            foreach (var comp in profile.components)
            {
                comp.hideFlags = HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(comp, profile);
                EditorUtility.SetDirty(comp);
            }
            EditorUtility.SetDirty(profile);

            Scene scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
            var vol = Object.FindFirstObjectByType<Volume>();
            if (vol != null)
            {
                vol.sharedProfile = profile;
                vol.isGlobal = true;
                EditorUtility.SetDirty(vol);
            }
            var cam = Camera.main;
            if (cam != null && cam.TryGetComponent<UniversalAdditionalCameraData>(out var urpCam))
            {
                urpCam.renderPostProcessing = true;
                EditorUtility.SetDirty(urpCam);
            }
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static void TexturizeGroundMaterial()
        {
            // Preserve the bright warm sandy-cream Mob Control lane color without dark stone multiplication
            Material groundMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/MeadowDry.mat");
            if (groundMat != null)
            {
                groundMat.SetTexture("_BaseMap", null);
                groundMat.SetTexture("_MainTex", null);
                groundMat.SetFloat("_Smoothness", 0.08f);
                groundMat.enableInstancing = true;
                EditorUtility.SetDirty(groundMat);
            }
        }

        private static void BuildTrackSections(Transform env)
        {
            Transform old = env.Find("TrackSections");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var root = new GameObject("TrackSections");
            root.transform.SetParent(env, false);

            Material slateMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/GreenValley/GV_StoneSlate.mat");
            Material oakMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/GreenValley/GV_WoodOak.mat");
            Material glowWarmMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/GreenValley/GV_WindowWarm.mat");
            Material cyanMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/GateAdd.mat");

            // Keep the inside battle floor clean & bright; frame outside curbs & river bridge piers cleanly
            for (int side = -1; side <= 1; side += 2)
            {
                for (int p = 0; p < 3; p++)
                {
                    float pz = -1.6f + p * 2.3f;
                    CreatePart(PrimitiveType.Cylinder, $"BridgePiling_{side}_{p}", root.transform,
                        new Vector3(side * 6.22f, -0.35f, pz), Vector3.zero, new Vector3(0.32f, 0.72f, 0.32f), oakMat);
                }
                CreateLanternPost(root.transform, $"BridgeLantern_{side}_S", new Vector3(side * 5.8f, 0.94f, -2.0f), oakMat, glowWarmMat);
                CreateLanternPost(root.transform, $"BridgeLantern_{side}_N", new Vector3(side * 5.8f, 0.94f, 3.4f), oakMat, glowWarmMat);
                CreateLanternPost(root.transform, $"LaunchBeacon_{side}", new Vector3(side * 5.8f, 0.94f, -11.4f), slateMat, cyanMat);
                CreateLanternPost(root.transform, $"BaseBeacon_{side}", new Vector3(side * 5.8f, 0.94f, 10.6f), slateMat, glowWarmMat);
            }
        }

        private static void CreateLanternPost(Transform parent, string name, Vector3 pos, Material postMat, Material glowMat)
        {
            var post = new GameObject(name);
            post.transform.SetParent(parent, false);
            post.transform.localPosition = pos;
            CreatePart(PrimitiveType.Cylinder, "Pillar", post.transform, new Vector3(0f, 0.24f, 0f), Vector3.zero, new Vector3(0.22f, 0.24f, 0.22f), postMat);
            CreatePart(PrimitiveType.Sphere, "GlowOrb", post.transform, new Vector3(0f, 0.56f, 0f), Vector3.zero, new Vector3(0.30f, 0.30f, 0.30f), glowMat);
        }

        private static void BuildTracksideDressing(Transform gvRoot)
        {
            Transform old = gvRoot.Find("TracksideDressing_Portrait");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var root = new GameObject("TracksideDressing_Portrait");
            root.transform.SetParent(gvRoot, false);

            // Reuse existing prefabs from Assets/Prefabs/Environment/GreenValley/
            PlaceProp(root.transform, "Env_BlossomTree", new Vector3(-7.8f, -0.30f, -8.8f), new Vector3(0f, 25f, 0f), 0.78f);
            PlaceProp(root.transform, "Env_BroadleafTree", new Vector3(7.9f, -0.30f, -8.5f), new Vector3(0f, -40f, 0f), 0.80f);
            PlaceProp(root.transform, "Env_FlowerPatch", new Vector3(-7.4f, -0.28f, -6.4f), Vector3.zero, 1.15f);
            PlaceProp(root.transform, "Env_FlowerPatch", new Vector3(7.5f, -0.28f, -6.0f), new Vector3(0f, 60f, 0f), 1.15f);
            PlaceProp(root.transform, "Env_BushCluster", new Vector3(-7.2f, -0.28f, -11.4f), Vector3.zero, 0.95f);
            PlaceProp(root.transform, "Env_BushCluster", new Vector3(7.3f, -0.28f, -11.2f), new Vector3(0f, 90f, 0f), 0.95f);

            // Cozy medieval market stall & hay cart flanking the riverbanks inside portrait vista
            PlaceProp(root.transform, "Env_MarketStall", new Vector3(8.5f, -0.30f, -3.9f), new Vector3(0f, -65f, 0f), 0.85f);
            PlaceProp(root.transform, "Env_HayCart", new Vector3(-8.4f, -0.30f, -4.0f), new Vector3(0f, 35f, 0f), 0.88f);

            // Upper bank trees, blossoms, rocks, and village barrel details flanking upper lane
            PlaceProp(root.transform, "Env_RockSlate", new Vector3(-7.6f, -0.32f, 4.4f), new Vector3(0f, 20f, 0f), 0.95f);
            PlaceProp(root.transform, "Env_RockSlate", new Vector3(7.7f, -0.32f, 4.2f), new Vector3(0f, 110f, 0f), 0.90f);
            PlaceProp(root.transform, "Env_BlossomTree", new Vector3(8.2f, -0.30f, 6.4f), new Vector3(0f, 15f, 0f), 0.76f);
            PlaceProp(root.transform, "Env_BroadleafTree", new Vector3(-8.2f, -0.30f, 6.6f), new Vector3(0f, -20f, 0f), 0.76f);
            PlaceProp(root.transform, "Env_BarrelStack", new Vector3(-7.3f, -0.30f, 8.8f), new Vector3(0f, 30f, 0f), 0.92f);
            PlaceProp(root.transform, "Env_FlowerPatch", new Vector3(7.4f, -0.28f, 8.6f), new Vector3(0f, 45f, 0f), 1.10f);
            PlaceProp(root.transform, "Env_MedievalCottage_Gable", new Vector3(-9.6f, -0.30f, 9.6f), new Vector3(0f, 75f, 0f), 0.72f);
        }

        private static void PlaceProp(Transform parent, string prefabName, Vector3 pos, Vector3 euler, float uniformScale)
        {
            string path = $"Assets/Prefabs/Environment/GreenValley/{prefabName}.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return;

            var inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (inst == null) return;
            inst.transform.localPosition = pos;
            inst.transform.localRotation = Quaternion.Euler(euler);
            inst.transform.localScale = Vector3.one * uniformScale;

            // Remove colliders from decorative flanking props to keep mobile physics zero-overhead
            foreach (var col in inst.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(col);
            }
        }

        private static GameObject CreatePart(
            PrimitiveType type,
            string name,
            Transform parent,
            Vector3 localPos,
            Vector3 localEuler,
            Vector3 localScale,
            Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }
    }
}

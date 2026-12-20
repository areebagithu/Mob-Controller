using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EcoSwarm.EditorTools
{
    /// <summary>
    /// Phase 5: Creates clean, low-poly, GPU-instanced & 2-tier LODGroup stage backdrops
    /// for Lv 3 (Riverbank Sunset), Lv 4 (Industrial Smog Edge), and Lv 5 (Purified Citadel),
    /// while preserving Biome_Area1_GreenValley for Lv 1-2.
    /// </summary>
    public static class StageBackdropBuilder
    {
        private const string GameplayScenePath = "Assets/Scenes/Gameplay.unity";
        private const string MatRoot = "Assets/Materials/StageBackdrops";
        private const string PrefabRoot = "Assets/Prefabs/Environment/StageBackdrops";
        private const string MeshRoot = "Assets/Environments/Meshes/StageBackdrops";

        [MenuItem("EcoSwarm/Phase 5/Build Stage Backdrops (Lv 3-5)")]
        public static string BuildAllBackdrops()
        {
            Scene scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            LowPolyEnvFactory.EnsureFolder(MatRoot);
            LowPolyEnvFactory.EnsureFolder(PrefabRoot);
            LowPolyEnvFactory.EnsureFolder(MeshRoot);

            Mesh peakMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Environments/Meshes/GreenValley/LP_Mountain.asset")
                ?? LowPolyEnvFactory.SaveMeshAsset($"{MeshRoot}/SB_Peak.asset", LowPolyEnvFactory.BuildMountainPeakMesh("SB_Peak", 11));
            Mesh crownMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Environments/Meshes/GreenValley/LP_Crown.asset")
                ?? LowPolyEnvFactory.SaveMeshAsset($"{MeshRoot}/SB_Crown.asset", LowPolyEnvFactory.BuildFacetedSphereMesh("SB_Crown", 17, 0.18f, Vector3.one));
            Mesh coneMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Environments/Meshes/GreenValley/LP_Cone7.asset")
                ?? LowPolyEnvFactory.SaveMeshAsset($"{MeshRoot}/SB_Cone7.asset", LowPolyEnvFactory.BuildFacetedConeMesh("SB_Cone7", 7, 0.55f, 1.0f));
            Mesh crystalMesh = LowPolyEnvFactory.SaveMeshAsset($"{MeshRoot}/SB_Crystal.asset", LowPolyEnvFactory.BuildFacetedConeMesh("SB_Crystal", 6, 0.45f, 1.4f));

            GameObject gv = GameObject.Find("Biome_Area1_GreenValley");
            if (gv != null) gv.SetActive(true);

            GameObject lv3 = BuildRiverbankSunset(peakMesh, crownMesh, coneMesh);
            GameObject lv4 = BuildIndustrialSmogEdge(peakMesh, coneMesh);
            GameObject lv5 = BuildPurifiedCitadel(peakMesh, crystalMesh, crownMesh);

            lv3.SetActive(false);
            lv4.SetActive(false);
            lv5.SetActive(false);

            // Bind all 4 backdrops onto LevelManager in Gameplay.unity
            var lm = Object.FindFirstObjectByType<LevelManager>();
            if (lm != null)
            {
                var so = new SerializedObject(lm);
                SetRef(so, "backdropGreenValley", gv);
                SetRef(so, "backdropRiverbank", lv3);
                SetRef(so, "backdropIndustrial", lv4);
                SetRef(so, "backdropCitadel", lv5);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return "OK: Built Stage 3-5 LODGroup + GPU-instanced Backdrops & wired LevelManager in Gameplay.unity.";
        }

        private static void SetRef(SerializedObject so, string propName, Object target)
        {
            var p = so.FindProperty(propName);
            if (p != null) p.objectReferenceValue = target;
        }

        private static GameObject BuildRiverbankSunset(Mesh peakMesh, Mesh crownMesh, Mesh coneMesh)
        {
            var groundMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB3_BankGround.mat", new Color(0.42f, 0.58f, 0.46f), 0f, 0.14f);
            var waterMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB3_AquaRiver.mat", new Color(0.18f, 0.72f, 0.88f, 0.88f), 0.1f, 0.72f, new Color(0.05f, 0.25f, 0.34f), transparent: true);
            var sandstoneMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB3_Sandstone.mat", new Color(0.76f, 0.56f, 0.40f), 0f, 0.18f);
            var woodMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB3_PierWood.mat", new Color(0.46f, 0.31f, 0.19f), 0f, 0.16f);
            var canopyMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB3_SunsetLeaf.mat", new Color(0.30f, 0.70f, 0.42f), 0f, 0.20f);
            var goldReedMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB3_GoldenReed.mat", new Color(0.86f, 0.72f, 0.28f), 0f, 0.22f);

            var root = RecreateBackdropRoot("Backdrop_Lv3_RiverbankSunset");

            // Outer ground apron (wide flanks outside lane x = +/- 6)
            CreateFlankPlane(root.transform, "BankPlain", groundMat, y: -0.45f);

            // Flowing twin parallel canals flanking left & right of battle lane
            LowPolyEnvFactory.AddChildPart(root.transform, "Canal_Left", PrimitiveType.Cube, new Vector3(-11.2f, -0.34f, 0f), Vector3.zero, new Vector3(8.5f, 0.22f, 52f), waterMat);
            LowPolyEnvFactory.AddChildPart(root.transform, "Canal_Right", PrimitiveType.Cube, new Vector3(11.2f, -0.34f, 0f), Vector3.zero, new Vector3(8.5f, 0.22f, 52f), waterMat);

            // Stylized pier decks, sunset pines, reed clusters, and warm sandstone ridges
            float[] zSlots = { -11f, -5.5f, 0f, 5.5f, 11f, 16.5f };
            for (int i = 0; i < zSlots.Length; i++)
            {
                float z = zSlots[i];
                int side = i % 2 == 0 ? -1 : 1;

                // Wooden river pier extending beside the canal
                var pier = new GameObject($"RiverPier_{i}");
                pier.transform.SetParent(root.transform, false);
                pier.transform.localPosition = new Vector3(side * 7.6f, -0.10f, z);
                var p0 = LowPolyEnvFactory.AddChildPart(pier.transform, "Deck", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(2.8f, 0.16f, 1.8f), woodMat).GetComponent<Renderer>();
                var p1 = LowPolyEnvFactory.AddChildPart(pier.transform, "PostA", PrimitiveType.Cylinder, new Vector3(-1.1f, -0.15f, -0.7f), Vector3.zero, new Vector3(0.18f, 0.45f, 0.18f), woodMat).GetComponent<Renderer>();
                var p2 = LowPolyEnvFactory.AddChildPart(pier.transform, "PostB", PrimitiveType.Cylinder, new Vector3(-1.1f, -0.15f, 0.7f), Vector3.zero, new Vector3(0.18f, 0.45f, 0.18f), woodMat).GetComponent<Renderer>();
                LowPolyEnvFactory.ConfigureTwoTierLOD(pier, new[] { p0, p1, p2 }, new[] { p0 });

                // Sunset lakeside tree + reed tuft on opposite bank
                AddLodTree(root.transform, $"BankTree_{i}", new Vector3(-side * 16.5f, -0.35f, z + 1.2f), 1.4f + (i % 3) * 0.25f, woodMat, canopyMat, coneMesh, crownMesh);
                AddLodReedCluster(root.transform, $"Reed_{i}", new Vector3(side * 15.8f, -0.35f, z - 1.5f), goldReedMat, coneMesh);
            }

            // Distant horizon sandstone cliffs
            AddHorizonRing(root.transform, peakMesh, sandstoneMat, 22f, 8.5f, 7);

            LowPolyEnvFactory.SetShadowCasting(root, UnityEngine.Rendering.ShadowCastingMode.On);
            return SaveAsPrefab(root, $"{PrefabRoot}/Backdrop_Lv3_RiverbankSunset.prefab");
        }

        private static GameObject BuildIndustrialSmogEdge(Mesh peakMesh, Mesh coneMesh)
        {
            var groundMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB4_AshGround.mat", new Color(0.28f, 0.30f, 0.33f), 0f, 0.12f);
            var steelMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB4_DarkSteel.mat", new Color(0.22f, 0.24f, 0.28f), 0.55f, 0.42f);
            var brickMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB4_FactoryWall.mat", new Color(0.42f, 0.24f, 0.22f), 0f, 0.15f);
            var hazardMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB4_HazardYellow.mat", new Color(0.92f, 0.72f, 0.14f), 0.1f, 0.30f);
            var sludgeMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB4_SludgeGlow.mat", new Color(0.56f, 0.20f, 0.68f), 0f, 0.55f, new Color(0.30f, 0.08f, 0.40f));
            var cragMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB4_SlateCrag.mat", new Color(0.24f, 0.25f, 0.29f), 0f, 0.15f);

            var root = RecreateBackdropRoot("Backdrop_Lv4_IndustrialSmogEdge");
            CreateFlankPlane(root.transform, "AshPlain", groundMat, y: -0.45f);

            // Toxic drainage trenches outside the lane
            LowPolyEnvFactory.AddChildPart(root.transform, "Trench_Left", PrimitiveType.Cube, new Vector3(-9.8f, -0.36f, 2f), Vector3.zero, new Vector3(4.2f, 0.18f, 44f), sludgeMat);
            LowPolyEnvFactory.AddChildPart(root.transform, "Trench_Right", PrimitiveType.Cube, new Vector3(9.8f, -0.36f, 2f), Vector3.zero, new Vector3(4.2f, 0.18f, 44f), sludgeMat);

            float[] zSlots = { -9f, -1f, 7f, 15f };
            for (int i = 0; i < zSlots.Length; i++)
            {
                float z = zSlots[i];
                for (int side = -1; side <= 1; side += 2)
                {
                    var shed = new GameObject($"RefineryUnit_{side}_{i}");
                    shed.transform.SetParent(root.transform, false);
                    shed.transform.localPosition = new Vector3(side * 14.5f, -0.40f, z);

                    var rMain = LowPolyEnvFactory.AddChildPart(shed.transform, "Warehouse", PrimitiveType.Cube, new Vector3(0f, 1.5f, 0f), Vector3.zero, new Vector3(4.2f, 3.0f, 3.6f), brickMat).GetComponent<Renderer>();
                    var rRoof = LowPolyEnvFactory.AddChildPart(shed.transform, "Roof", PrimitiveType.Cube, new Vector3(0f, 3.15f, 0f), Vector3.zero, new Vector3(4.6f, 0.32f, 4.0f), steelMat).GetComponent<Renderer>();
                    var rStack = LowPolyEnvFactory.AddChildPart(shed.transform, "Chimney", PrimitiveType.Cylinder, new Vector3(-side * 1.1f, 4.6f, 0.6f), Vector3.zero, new Vector3(0.68f, 1.9f, 0.68f), steelMat).GetComponent<Renderer>();
                    var rCollar = LowPolyEnvFactory.AddChildPart(shed.transform, "HazardCollar", PrimitiveType.Cylinder, new Vector3(-side * 1.1f, 6.2f, 0.6f), Vector3.zero, new Vector3(0.78f, 0.20f, 0.78f), hazardMat).GetComponent<Renderer>();
                    var rDrum = LowPolyEnvFactory.AddChildPart(shed.transform, "Drum", PrimitiveType.Cylinder, new Vector3(-side * 2.7f, 0.55f, -1.0f), Vector3.zero, new Vector3(0.65f, 0.55f, 0.65f), hazardMat).GetComponent<Renderer>();

                    LowPolyEnvFactory.ConfigureTwoTierLOD(shed, new[] { rMain, rRoof, rStack, rCollar, rDrum }, new[] { rMain, rStack });
                }
            }

            // Craggy industrial waste mountains behind base
            AddHorizonRing(root.transform, peakMesh, cragMat, 24f, 10f, 7);

            LowPolyEnvFactory.SetShadowCasting(root, UnityEngine.Rendering.ShadowCastingMode.On);
            return SaveAsPrefab(root, $"{PrefabRoot}/Backdrop_Lv4_IndustrialSmogEdge.prefab");
        }

        private static GameObject BuildPurifiedCitadel(Mesh peakMesh, Mesh crystalMesh, Mesh crownMesh)
        {
            var groundMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB5_ObsidianGround.mat", new Color(0.20f, 0.16f, 0.24f), 0.1f, 0.25f);
            var citadelStoneMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB5_CitadelStone.mat", new Color(0.30f, 0.25f, 0.36f), 0.1f, 0.30f);
            var crimsonPylonMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB5_CrimsonCore.mat", new Color(0.92f, 0.20f, 0.42f), 0.2f, 0.65f, new Color(0.70f, 0.12f, 0.35f));
            var crystalGlowMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB5_PurifiedCrystal.mat", new Color(0.22f, 0.94f, 0.72f), 0.2f, 0.70f, new Color(0.10f, 0.48f, 0.38f));
            var spireCapMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB5_GoldTrim.mat", new Color(0.94f, 0.78f, 0.26f), 0.55f, 0.55f);

            var root = RecreateBackdropRoot("Backdrop_Lv5_PurifiedCitadel");
            CreateFlankPlane(root.transform, "CitadelPlain", groundMat, y: -0.45f);

            // Flanking citadel bastion walls + energy crystals outside lane
            float[] zSlots = { -10f, -2f, 6f, 14f };
            for (int i = 0; i < zSlots.Length; i++)
            {
                float z = zSlots[i];
                for (int side = -1; side <= 1; side += 2)
                {
                    var tower = new GameObject($"CitadelBastion_{side}_{i}");
                    tower.transform.SetParent(root.transform, false);
                    tower.transform.localPosition = new Vector3(side * 12.8f, -0.40f, z);

                    var rWall = LowPolyEnvFactory.AddChildPart(tower.transform, "Bastion", PrimitiveType.Cube, new Vector3(0f, 2.2f, 0f), Vector3.zero, new Vector3(3.4f, 4.4f, 3.4f), citadelStoneMat).GetComponent<Renderer>();
                    var rCrown = LowPolyEnvFactory.AddChildPart(tower.transform, "GoldCap", PrimitiveType.Cube, new Vector3(0f, 4.55f, 0f), Vector3.zero, new Vector3(3.7f, 0.32f, 3.7f), spireCapMat).GetComponent<Renderer>();
                    var spireMat = i >= 2 ? crimsonPylonMat : crystalGlowMat;
                    var rSpire = LowPolyEnvFactory.AddCustomMeshPart(tower.transform, "SpireCrystal", crystalMesh, new Vector3(0f, 4.7f, 0f), Vector3.zero, new Vector3(2.2f, 2.8f, 2.2f), spireMat).GetComponent<Renderer>();

                    LowPolyEnvFactory.ConfigureTwoTierLOD(tower, new[] { rWall, rCrown, rSpire }, new[] { rWall, rSpire });

                    // Flanking glowing purified tree-crystal next to nearer bastions
                    if (i % 2 == 0)
                    {
                        var orb = new GameObject($"SanctuaryCrystal_{side}_{i}");
                        orb.transform.SetParent(root.transform, false);
                        orb.transform.localPosition = new Vector3(side * 8.4f, -0.25f, z + 1.4f);
                        var rPed = LowPolyEnvFactory.AddChildPart(orb.transform, "Pedestal", PrimitiveType.Cylinder, new Vector3(0f, 0.35f, 0f), Vector3.zero, new Vector3(0.95f, 0.35f, 0.95f), citadelStoneMat).GetComponent<Renderer>();
                        var rGem = LowPolyEnvFactory.AddCustomMeshPart(orb.transform, "GemCrown", crownMesh, new Vector3(0f, 1.35f, 0f), Vector3.zero, new Vector3(1.1f, 1.25f, 1.1f), crystalGlowMat).GetComponent<Renderer>();
                        LowPolyEnvFactory.ConfigureTwoTierLOD(orb, new[] { rPed, rGem }, new[] { rGem });
                    }
                }
            }

            // Dramatic citadel mountain ring behind the Boss Core
            AddHorizonRing(root.transform, peakMesh, citadelStoneMat, 25f, 11.5f, 8);

            LowPolyEnvFactory.SetShadowCasting(root, UnityEngine.Rendering.ShadowCastingMode.On);
            return SaveAsPrefab(root, $"{PrefabRoot}/Backdrop_Lv5_PurifiedCitadel.prefab");
        }

        private static GameObject RecreateBackdropRoot(string name)
        {
            GameObject existing = GameObject.Find(name);
            if (existing != null) Object.DestroyImmediate(existing);
            return new GameObject(name);
        }

        private static void CreateFlankPlane(Transform parent, string name, Material mat, float y)
        {
            // Left and right ground skirts starting right outside lane borders (+/- 6.0)
            LowPolyEnvFactory.AddChildPart(parent, name + "_L", PrimitiveType.Cube, new Vector3(-28f, y, 2f), Vector3.zero, new Vector3(44f, 0.4f, 86f), mat);
            LowPolyEnvFactory.AddChildPart(parent, name + "_R", PrimitiveType.Cube, new Vector3(28f, y, 2f), Vector3.zero, new Vector3(44f, 0.4f, 86f), mat);
            LowPolyEnvFactory.AddChildPart(parent, name + "_Back", PrimitiveType.Cube, new Vector3(0f, y, 36f), Vector3.zero, new Vector3(100f, 0.4f, 40f), mat);
        }

        private static void AddLodTree(Transform parent, string name, Vector3 pos, float scale, Material trunkMat, Material leafMat, Mesh coneMesh, Mesh crownMesh)
        {
            var tree = new GameObject(name);
            tree.transform.SetParent(parent, false);
            tree.transform.localPosition = pos;
            tree.transform.localScale = Vector3.one * scale;

            var rTrunk = LowPolyEnvFactory.AddChildPart(tree.transform, "Trunk", PrimitiveType.Cylinder, new Vector3(0f, 0.7f, 0f), Vector3.zero, new Vector3(0.32f, 0.7f, 0.32f), trunkMat).GetComponent<Renderer>();
            var rLeaf = LowPolyEnvFactory.AddCustomMeshPart(tree.transform, "Foliage", crownMesh, new Vector3(0f, 1.9f, 0f), Vector3.zero, new Vector3(1.5f, 1.4f, 1.5f), leafMat).GetComponent<Renderer>();
            LowPolyEnvFactory.ConfigureTwoTierLOD(tree, new[] { rTrunk, rLeaf }, new[] { rLeaf });
        }

        private static void AddLodReedCluster(Transform parent, string name, Vector3 pos, Material mat, Mesh coneMesh)
        {
            var reeds = new GameObject(name);
            reeds.transform.SetParent(parent, false);
            reeds.transform.localPosition = pos;

            var r0 = LowPolyEnvFactory.AddCustomMeshPart(reeds.transform, "ReedA", coneMesh, Vector3.zero, Vector3.zero, new Vector3(0.45f, 1.35f, 0.45f), mat).GetComponent<Renderer>();
            var r1 = LowPolyEnvFactory.AddCustomMeshPart(reeds.transform, "ReedB", coneMesh, new Vector3(0.4f, 0f, 0.3f), new Vector3(8f, 0f, -6f), new Vector3(0.38f, 1.05f, 0.38f), mat).GetComponent<Renderer>();
            LowPolyEnvFactory.ConfigureTwoTierLOD(reeds, new[] { r0, r1 }, new[] { r0 });
        }

        private static void AddHorizonRing(Transform parent, Mesh peakMesh, Material mat, float baseZ, float heightScale, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float t = count <= 1 ? 0.5f : (float)i / (count - 1);
                float x = Mathf.Lerp(-36f, 36f, t);
                float z = baseZ + (i % 2 == 0 ? 4f : 0f);
                var peak = new GameObject($"HorizonPeak_{i}");
                peak.transform.SetParent(parent, false);
                peak.transform.localPosition = new Vector3(x, -0.5f, z);
                var rPeak = LowPolyEnvFactory.AddCustomMeshPart(peak.transform, "PeakMesh", peakMesh, Vector3.zero, new Vector3(0f, i * 37f, 0f), new Vector3(8.5f, heightScale + (i % 3) * 2.2f, 8.5f), mat).GetComponent<Renderer>();
                LowPolyEnvFactory.ConfigureTwoTierLOD(peak, new[] { rPeak }, new[] { rPeak }, 0.15f, 0.01f);
            }
        }

        private static GameObject SaveAsPrefab(GameObject sceneObj, string path)
        {
            PrefabUtility.SaveAsPrefabAssetAndConnect(sceneObj, path, InteractionMode.AutomatedAction);
            return sceneObj;
        }
    }
}

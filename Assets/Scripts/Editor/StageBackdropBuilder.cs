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

            GameObject oldGv = GameObject.Find("Biome_Area1_GreenValley");
            if (oldGv != null) oldGv.SetActive(false);

            GameObject lv1 = BuildSunnyKingdomLv1(peakMesh, crownMesh, coneMesh);
            GameObject lv2 = BuildPastelCourtyard(peakMesh, crownMesh);
            GameObject lv3 = BuildRiverbankSunset(peakMesh, crownMesh, coneMesh);
            GameObject lv4 = BuildIndustrialSmogEdge(peakMesh, crownMesh, coneMesh);
            GameObject lv5 = BuildPurifiedCitadel(peakMesh, crystalMesh, crownMesh);

            lv1.SetActive(true);
            lv2.SetActive(false);
            lv3.SetActive(false);
            lv4.SetActive(false);
            lv5.SetActive(false);

            // Bind all 5 cute backdrops onto LevelManager in Gameplay.unity
            var lm = Object.FindFirstObjectByType<LevelManager>();
            if (lm != null)
            {
                var so = new SerializedObject(lm);
                SetRef(so, "backdropGreenValley", lv1);
                SetRef(so, "backdropPastelCourtyard", lv2);
                SetRef(so, "backdropRiverbank", lv3);
                SetRef(so, "backdropIndustrial", lv4);
                SetRef(so, "backdropCitadel", lv5);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return "OK: Built 5 cute distinct LODGroup + GPU-instanced Backdrops & wired LevelManager in Gameplay.unity.";
        }

        private static GameObject BuildSunnyKingdomLv1(Mesh peakMesh, Mesh crownMesh, Mesh coneMesh)
        {
            // Cute storybook meadow + cottage keeps + puffy lime-emerald trees + turquoise brook (matches Lv 2-5 polish)
            var meadowLawnMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB1_SunnyLawn.mat", new Color(0.46f, 0.86f, 0.34f), 0f, 0.14f);
            var brookMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB1_SkyBrook.mat", new Color(0.22f, 0.84f, 0.96f, 0.88f), 0.1f, 0.78f, new Color(0.06f, 0.28f, 0.38f), transparent: true);
            var cottageCreamMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB1_CreamStone.mat", new Color(0.98f, 0.94f, 0.84f), 0f, 0.16f);
            var coralRoofMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB1_CoralRoof.mat", new Color(0.96f, 0.44f, 0.30f), 0f, 0.22f);
            var oakWoodMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB1_WarmOak.mat", new Color(0.62f, 0.40f, 0.22f), 0f, 0.18f);
            var leafLimeMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB1_LimeCanopy.mat", new Color(0.36f, 0.88f, 0.32f), 0f, 0.22f);
            var puffMintMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB1_MintBush.mat", new Color(0.24f, 0.82f, 0.46f), 0f, 0.22f);
            var blossomPinkMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB1_PinkBlossom.mat", new Color(0.98f, 0.56f, 0.78f), 0f, 0.24f);
            var goldTrimMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB1_GoldFinial.mat", new Color(0.98f, 0.82f, 0.26f), 0.4f, 0.45f);
            var skyPeakMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB1_SkyMountain.mat", new Color(0.56f, 0.78f, 0.95f), 0f, 0.14f);

            var root = RecreateBackdropRoot("Backdrop_Lv1_SunnyKingdom");
            CreateFlankPlane(root.transform, "SunnyMeadowPlain", meadowLawnMat, y: -0.45f);

            // Cute sparkling brook running horizontally across mid-meadow flanks outside lane
            LowPolyEnvFactory.AddChildPart(root.transform, "Brook_Left", PrimitiveType.Cube, new Vector3(-16f, -0.34f, 0.8f), Vector3.zero, new Vector3(20f, 0.20f, 4.6f), brookMat);
            LowPolyEnvFactory.AddChildPart(root.transform, "Brook_Right", PrimitiveType.Cube, new Vector3(16f, -0.34f, 0.8f), Vector3.zero, new Vector3(20f, 0.20f, 4.6f), brookMat);

            // Cute wooden bridge piers framing the brook on both sides of the road
            foreach (float side in new[] { -6.15f, 6.15f })
            {
                LowPolyEnvFactory.AddChildPart(root.transform, $"BridgeRail_{side}", PrimitiveType.Cube, new Vector3(side, 0.85f, 0.8f), Vector3.zero, new Vector3(0.32f, 0.30f, 4.9f), oakWoodMat);
                LowPolyEnvFactory.AddChildPart(root.transform, $"BridgePostA_{side}", PrimitiveType.Cube, new Vector3(side, 0.65f, -1.5f), Vector3.zero, new Vector3(0.48f, 1.35f, 0.48f), oakWoodMat);
                LowPolyEnvFactory.AddChildPart(root.transform, $"BridgePostB_{side}", PrimitiveType.Cube, new Vector3(side, 0.65f, 3.1f), Vector3.zero, new Vector3(0.48f, 1.35f, 0.48f), oakWoodMat);
            }

            // Cute chunky cottage towers, puffy bushes, and blossom trees flanking the lane
            float[] zSlots = { -9.5f, -2.5f, 6.0f, 14.5f };
            for (int i = 0; i < zSlots.Length; i++)
            {
                float z = zSlots[i];
                for (int side = -1; side <= 1; side += 2)
                {
                    if (i != 1) // Leave brook crossing z = 0.8 open and airy on side 1
                    {
                        var tower = new GameObject($"StorybookTower_{side}_{i}");
                        tower.transform.SetParent(root.transform, false);
                        float tx = side * (i % 2 == 0 ? 8.8f : 9.8f);
                        tower.transform.localPosition = new Vector3(tx, -0.40f, z);

                        var rBody = LowPolyEnvFactory.AddChildPart(tower.transform, "Wall", PrimitiveType.Cube, new Vector3(0f, 1.45f, 0f), Vector3.zero, new Vector3(2.9f, 2.9f, 2.9f), cottageCreamMat).GetComponent<Renderer>();
                        var rBand = LowPolyEnvFactory.AddChildPart(tower.transform, "OakTrim", PrimitiveType.Cube, new Vector3(0f, 2.98f, 0f), Vector3.zero, new Vector3(3.15f, 0.28f, 3.15f), oakWoodMat).GetComponent<Renderer>();
                        var rRoof = LowPolyEnvFactory.AddCustomMeshPart(tower.transform, "Roof", coneMesh, new Vector3(0f, 3.12f, 0f), Vector3.zero, new Vector3(3.7f, 2.2f, 3.7f), coralRoofMat).GetComponent<Renderer>();
                        var rGold = LowPolyEnvFactory.AddChildPart(tower.transform, "Finial", PrimitiveType.Sphere, new Vector3(0f, 5.38f, 0f), Vector3.zero, Vector3.one * 0.42f, goldTrimMat).GetComponent<Renderer>();
                        LowPolyEnvFactory.ConfigureTwoTierLOD(tower, new[] { rBody, rBand, rRoof, rGold }, new[] { rBody, rRoof });
                    }

                    // Puffy stylized canopy trees & flower bushes tucked neatly along outer curbs
                    var grove = new GameObject($"MeadowPuff_{side}_{i}");
                    grove.transform.SetParent(root.transform, false);
                    grove.transform.localPosition = new Vector3(side * 6.95f, -0.35f, z + (i == 1 ? -2.2f : -2.4f));
                    var rTrunk = LowPolyEnvFactory.AddChildPart(grove.transform, "Trunk", PrimitiveType.Cylinder, new Vector3(0f, 0.55f, 0f), Vector3.zero, new Vector3(0.36f, 0.55f, 0.36f), oakWoodMat).GetComponent<Renderer>();
                    var rLeaf = LowPolyEnvFactory.AddCustomMeshPart(grove.transform, "Canopy", crownMesh, new Vector3(0f, 1.55f, 0f), Vector3.zero, new Vector3(1.65f, 1.35f, 1.65f), i % 2 == 0 ? leafLimeMat : puffMintMat).GetComponent<Renderer>();
                    var rBloom = LowPolyEnvFactory.AddCustomMeshPart(grove.transform, "Blossom", crownMesh, new Vector3(-side * 0.55f, 0.65f, -0.6f), Vector3.zero, Vector3.one * 0.72f, i % 2 == 0 ? blossomPinkMat : goldTrimMat).GetComponent<Renderer>();
                    LowPolyEnvFactory.ConfigureTwoTierLOD(grove, new[] { rTrunk, rLeaf, rBloom }, new[] { rLeaf });
                }
            }

            AddHorizonRing(root.transform, peakMesh, skyPeakMat, 24f, 7.6f, 7);
            LowPolyEnvFactory.SetShadowCasting(root, UnityEngine.Rendering.ShadowCastingMode.On);
            return SaveAsPrefab(root, $"{PrefabRoot}/Backdrop_Lv1_SunnyKingdom.prefab");
        }

        private static GameObject BuildPastelCourtyard(Mesh peakMesh, Mesh crownMesh)
        {
            var mintLawnMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB2_MintLawn.mat", new Color(0.54f, 0.88f, 0.52f), 0f, 0.14f);
            var pastelWallMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB2_PastelStone.mat", new Color(0.84f, 0.78f, 0.84f), 0f, 0.18f);
            var pastelTrimMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB2_LavenderTrim.mat", new Color(0.68f, 0.62f, 0.72f), 0f, 0.20f);
            var cloudBushMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB2_TealBush.mat", new Color(0.18f, 0.82f, 0.58f), 0f, 0.22f);
            var peachHillMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB2_PeachHill.mat", new Color(0.86f, 0.72f, 0.64f), 0f, 0.14f);

            var root = RecreateBackdropRoot("Backdrop_Lv2_PastelCourtyard");
            CreateFlankPlane(root.transform, "MintPlain", mintLawnMat, y: -0.45f);

            // Cute chunky pastel castle wall & tower bastions flanking the lane (inspired by Image 1)
            float[] towerZ = { -10f, -1f, 8f, 15.5f };
            for (int i = 0; i < towerZ.Length; i++)
            {
                float z = towerZ[i];
                for (int side = -1; side <= 1; side += 2)
                {
                    var castle = new GameObject($"PastelKeep_{side}_{i}");
                    castle.transform.SetParent(root.transform, false);
                    float xOff = side * (i % 2 == 0 ? 8.2f : 9.6f);
                    castle.transform.localPosition = new Vector3(xOff, -0.40f, z);

                    var rBase = LowPolyEnvFactory.AddChildPart(castle.transform, "TowerBody", PrimitiveType.Cube, new Vector3(0f, 1.8f, 0f), Vector3.zero, new Vector3(3.1f, 3.6f, 3.1f), pastelWallMat).GetComponent<Renderer>();
                    var rTop = LowPolyEnvFactory.AddChildPart(castle.transform, "CapBand", PrimitiveType.Cube, new Vector3(0f, 3.75f, 0f), Vector3.zero, new Vector3(3.45f, 0.42f, 3.45f), pastelTrimMat).GetComponent<Renderer>();
                    var rWall = LowPolyEnvFactory.AddChildPart(castle.transform, "SideWall", PrimitiveType.Cube, new Vector3(side * 2.2f, 1.15f, 0f), Vector3.zero, new Vector3(2.8f, 2.3f, 1.6f), pastelWallMat).GetComponent<Renderer>();
                    var rM0 = LowPolyEnvFactory.AddChildPart(castle.transform, "MerlonA", PrimitiveType.Cube, new Vector3(-1.1f, 4.18f, -1.1f), Vector3.zero, new Vector3(0.65f, 0.48f, 0.65f), pastelWallMat).GetComponent<Renderer>();
                    var rM1 = LowPolyEnvFactory.AddChildPart(castle.transform, "MerlonB", PrimitiveType.Cube, new Vector3(1.1f, 4.18f, -1.1f), Vector3.zero, new Vector3(0.65f, 0.48f, 0.65f), pastelWallMat).GetComponent<Renderer>();
                    var rM2 = LowPolyEnvFactory.AddChildPart(castle.transform, "MerlonC", PrimitiveType.Cube, new Vector3(-1.1f, 4.18f, 1.1f), Vector3.zero, new Vector3(0.65f, 0.48f, 0.65f), pastelWallMat).GetComponent<Renderer>();
                    var rM3 = LowPolyEnvFactory.AddChildPart(castle.transform, "MerlonD", PrimitiveType.Cube, new Vector3(1.1f, 4.18f, 1.1f), Vector3.zero, new Vector3(0.65f, 0.48f, 0.65f), pastelWallMat).GetComponent<Renderer>();
                    LowPolyEnvFactory.ConfigureTwoTierLOD(castle, new[] { rBase, rTop, rWall, rM0, rM1, rM2, rM3 }, new[] { rBase, rTop });

                    // Puffy cloud-like teal bush clusters beside every bastion
                    var bush = new GameObject($"PastelBush_{side}_{i}");
                    bush.transform.SetParent(root.transform, false);
                    bush.transform.localPosition = new Vector3(side * 6.8f, -0.15f, z - 2.6f);
                    var b0 = LowPolyEnvFactory.AddCustomMeshPart(bush.transform, "PuffA", crownMesh, new Vector3(0f, 0.65f, 0f), Vector3.zero, new Vector3(1.65f, 1.25f, 1.65f), cloudBushMat).GetComponent<Renderer>();
                    var b1 = LowPolyEnvFactory.AddCustomMeshPart(bush.transform, "PuffB", crownMesh, new Vector3(side * 0.9f, 0.45f, 0.6f), Vector3.zero, new Vector3(1.15f, 0.95f, 1.15f), cloudBushMat).GetComponent<Renderer>();
                    LowPolyEnvFactory.ConfigureTwoTierLOD(bush, new[] { b0, b1 }, new[] { b0 });
                }
            }

            AddHorizonRing(root.transform, peakMesh, peachHillMat, 24f, 7.5f, 7);
            LowPolyEnvFactory.SetShadowCasting(root, UnityEngine.Rendering.ShadowCastingMode.On);
            return SaveAsPrefab(root, $"{PrefabRoot}/Backdrop_Lv2_PastelCourtyard.prefab");
        }

        private static void SetRef(SerializedObject so, string propName, Object target)
        {
            var p = so.FindProperty(propName);
            if (p != null) p.objectReferenceValue = target;
        }

        private static GameObject BuildRiverbankSunset(Mesh peakMesh, Mesh crownMesh, Mesh coneMesh)
        {
            // Inspired by Image 2: Cute Jade-Teal Pagoda towers with Magenta-Berry trim & lime puffy foliage
            var groundMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB3_BankGround.mat", new Color(0.24f, 0.36f, 0.42f), 0f, 0.14f);
            var waterMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB3_AquaRiver.mat", new Color(0.18f, 0.78f, 0.92f, 0.88f), 0.1f, 0.75f, new Color(0.05f, 0.25f, 0.34f), transparent: true);
            var jadeMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB3_JadePagoda.mat", new Color(0.22f, 0.72f, 0.54f), 0f, 0.20f);
            var magentaTrimMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB3_BerryTrim.mat", new Color(0.90f, 0.22f, 0.44f), 0f, 0.25f);
            var limeLeafMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB3_LimePuff.mat", new Color(0.48f, 0.94f, 0.38f), 0f, 0.20f);
            var woodMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB3_PierWood.mat", new Color(0.46f, 0.31f, 0.19f), 0f, 0.16f);
            var sandstoneMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB3_Sandstone.mat", new Color(0.40f, 0.62f, 0.68f), 0f, 0.14f);

            var root = RecreateBackdropRoot("Backdrop_Lv3_RiverbankSunset");
            CreateFlankPlane(root.transform, "BankPlain", groundMat, y: -0.45f);

            LowPolyEnvFactory.AddChildPart(root.transform, "Canal_Left", PrimitiveType.Cube, new Vector3(-13.8f, -0.34f, 0f), Vector3.zero, new Vector3(4.5f, 0.22f, 52f), waterMat);
            LowPolyEnvFactory.AddChildPart(root.transform, "Canal_Right", PrimitiveType.Cube, new Vector3(13.8f, -0.34f, 0f), Vector3.zero, new Vector3(4.5f, 0.22f, 52f), waterMat);

            float[] zSlots = { -9f, 0f, 9f, 16f };
            for (int i = 0; i < zSlots.Length; i++)
            {
                float z = zSlots[i];
                for (int side = -1; side <= 1; side += 2)
                {
                    var pagoda = new GameObject($"JadePagoda_{side}_{i}");
                    pagoda.transform.SetParent(root.transform, false);
                    pagoda.transform.localPosition = new Vector3(side * 9.4f, -0.40f, z);

                    var rBase = LowPolyEnvFactory.AddChildPart(pagoda.transform, "Base", PrimitiveType.Cube, new Vector3(0f, 1.3f, 0f), Vector3.zero, new Vector3(3.0f, 2.6f, 3.0f), jadeMat).GetComponent<Renderer>();
                    var rTrim1 = LowPolyEnvFactory.AddChildPart(pagoda.transform, "BerryBand1", PrimitiveType.Cube, new Vector3(0f, 2.75f, 0f), Vector3.zero, new Vector3(3.45f, 0.35f, 3.45f), magentaTrimMat).GetComponent<Renderer>();
                    var rTop = LowPolyEnvFactory.AddChildPart(pagoda.transform, "UpperTier", PrimitiveType.Cube, new Vector3(0f, 3.85f, 0f), Vector3.zero, new Vector3(2.2f, 1.85f, 2.2f), jadeMat).GetComponent<Renderer>();
                    var rTrim2 = LowPolyEnvFactory.AddChildPart(pagoda.transform, "BerryBand2", PrimitiveType.Cube, new Vector3(0f, 4.92f, 0f), Vector3.zero, new Vector3(2.55f, 0.28f, 2.55f), magentaTrimMat).GetComponent<Renderer>();
                    LowPolyEnvFactory.ConfigureTwoTierLOD(pagoda, new[] { rBase, rTrim1, rTop, rTrim2 }, new[] { rBase, rTop });

                    AddLodTree(root.transform, $"LimeTree_{side}_{i}", new Vector3(side * 6.9f, -0.35f, z - 2.6f), 1.35f, woodMat, limeLeafMat, coneMesh, crownMesh);
                }
            }

            AddHorizonRing(root.transform, peakMesh, sandstoneMat, 24f, 8.2f, 7);
            LowPolyEnvFactory.SetShadowCasting(root, UnityEngine.Rendering.ShadowCastingMode.On);
            return SaveAsPrefab(root, $"{PrefabRoot}/Backdrop_Lv3_RiverbankSunset.prefab");
        }

        private static GameObject BuildIndustrialSmogEdge(Mesh peakMesh, Mesh crownMesh, Mesh coneMesh)
        {
            // Cute stylized Coral & Sky-Slate Toy Fortress with bright lilac energy canals
            var groundMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB4_AshGround.mat", new Color(0.42f, 0.64f, 0.72f), 0f, 0.14f);
            var steelMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB4_DarkSteel.mat", new Color(0.32f, 0.46f, 0.62f), 0.25f, 0.36f);
            var coralMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB4_FactoryWall.mat", new Color(0.94f, 0.50f, 0.38f), 0f, 0.18f);
            var creamMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB4_CreamTrim.mat", new Color(0.96f, 0.91f, 0.80f), 0f, 0.16f);
            var hazardMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB4_HazardYellow.mat", new Color(0.98f, 0.80f, 0.20f), 0.1f, 0.32f);
            var sludgeMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB4_SludgeGlow.mat", new Color(0.68f, 0.38f, 0.94f), 0f, 0.60f, new Color(0.28f, 0.12f, 0.42f));
            var cragMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB4_SlateCrag.mat", new Color(0.56f, 0.68f, 0.84f), 0f, 0.14f);

            var root = RecreateBackdropRoot("Backdrop_Lv4_IndustrialSmogEdge");
            CreateFlankPlane(root.transform, "AshPlain", groundMat, y: -0.45f);

            LowPolyEnvFactory.AddChildPart(root.transform, "Trench_Left", PrimitiveType.Cube, new Vector3(-9.4f, -0.36f, 2f), Vector3.zero, new Vector3(3.6f, 0.18f, 44f), sludgeMat);
            LowPolyEnvFactory.AddChildPart(root.transform, "Trench_Right", PrimitiveType.Cube, new Vector3(9.4f, -0.36f, 2f), Vector3.zero, new Vector3(3.6f, 0.18f, 44f), sludgeMat);

            float[] zSlots = { -9f, -1f, 7f, 15f };
            for (int i = 0; i < zSlots.Length; i++)
            {
                float z = zSlots[i];
                for (int side = -1; side <= 1; side += 2)
                {
                    var shed = new GameObject($"ToyBastion_{side}_{i}");
                    shed.transform.SetParent(root.transform, false);
                    shed.transform.localPosition = new Vector3(side * 13.8f, -0.40f, z);

                    var rMain = LowPolyEnvFactory.AddChildPart(shed.transform, "Hall", PrimitiveType.Cube, new Vector3(0f, 1.45f, 0f), Vector3.zero, new Vector3(3.8f, 2.9f, 3.4f), creamMat).GetComponent<Renderer>();
                    var rRoof = LowPolyEnvFactory.AddChildPart(shed.transform, "Roof", PrimitiveType.Cube, new Vector3(0f, 3.05f, 0f), Vector3.zero, new Vector3(4.2f, 0.42f, 3.8f), coralMat).GetComponent<Renderer>();
                    var rStack = LowPolyEnvFactory.AddChildPart(shed.transform, "Turret", PrimitiveType.Cylinder, new Vector3(-side * 0.9f, 4.3f, 0.5f), Vector3.zero, new Vector3(0.75f, 1.4f, 0.75f), steelMat).GetComponent<Renderer>();
                    var rCollar = LowPolyEnvFactory.AddChildPart(shed.transform, "GoldRing", PrimitiveType.Cylinder, new Vector3(-side * 0.9f, 5.5f, 0.5f), Vector3.zero, new Vector3(0.86f, 0.22f, 0.86f), hazardMat).GetComponent<Renderer>();
                    var rDrum = LowPolyEnvFactory.AddCustomMeshPart(shed.transform, "CuteBush", crownMesh, new Vector3(-side * 2.4f, 0.85f, -1.0f), Vector3.zero, new Vector3(1.4f, 1.1f, 1.4f), hazardMat).GetComponent<Renderer>();

                    LowPolyEnvFactory.ConfigureTwoTierLOD(shed, new[] { rMain, rRoof, rStack, rCollar, rDrum }, new[] { rMain, rRoof });
                }
            }

            AddHorizonRing(root.transform, peakMesh, cragMat, 24f, 9.2f, 7);
            LowPolyEnvFactory.SetShadowCasting(root, UnityEngine.Rendering.ShadowCastingMode.On);
            return SaveAsPrefab(root, $"{PrefabRoot}/Backdrop_Lv4_IndustrialSmogEdge.prefab");
        }

        private static GameObject BuildPurifiedCitadel(Mesh peakMesh, Mesh crystalMesh, Mesh crownMesh)
        {
            var groundMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB5_ObsidianGround.mat", new Color(0.46f, 0.38f, 0.62f), 0.1f, 0.22f);
            var citadelStoneMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB5_CitadelStone.mat", new Color(0.78f, 0.70f, 0.88f), 0.1f, 0.28f);
            var crimsonPylonMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB5_CrimsonCore.mat", new Color(0.96f, 0.26f, 0.52f), 0.2f, 0.65f, new Color(0.55f, 0.10f, 0.30f));
            var crystalGlowMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB5_PurifiedCrystal.mat", new Color(0.26f, 0.96f, 0.76f), 0.2f, 0.70f, new Color(0.10f, 0.48f, 0.38f));
            var spireCapMat = LowPolyEnvFactory.EnsureLitMaterial($"{MatRoot}/SB5_GoldTrim.mat", new Color(0.98f, 0.82f, 0.28f), 0.55f, 0.55f);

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

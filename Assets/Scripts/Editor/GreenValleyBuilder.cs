using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using EcoSwarm;

namespace EcoSwarm.EditorTools
{
    /// <summary>
    /// Builds Area 1: Green Valley — sculpted multi-layer Unity Terrain, winding river & bridges,
    /// designed medieval village, farms, windmill hill, low-poly trees/rocks/mountains, LODs,
    /// GPU instancing, colliders, URP post-processing, and Gameplay.unity integration.
    /// </summary>
    public static class GreenValleyBuilder
    {
        private const string MeshDir = "Assets/Environments/Meshes/GreenValley";
        private const string MatDir = "Assets/Materials/GreenValley";
        private const string PrefabDir = "Assets/Prefabs/Environment/GreenValley";
        private const string TerrainDir = "Assets/Environments/Terrain";
        private const string BiomePrefabPath = "Assets/Prefabs/Environment/Biome_Area1_GreenValley.prefab";

        private static readonly Vector3 TerrainOrigin = new Vector3(-90f, -0.55f, -72f);
        private static readonly Vector3 TerrainSize = new Vector3(180f, 26f, 180f);

        private struct MaterialPalette
        {
            public Material WoodDark, WoodOak, WoodPlank;
            public Material PlasterCream, ThatchStraw, RoofTerracotta, RoofMoss;
            public Material StoneWall, StoneSlate, MountainRock, SnowCap;
            public Material PineGreen, LeafBright, LeafBlossom, BushGreen;
            public Material FlowerPink, FlowerGold, GrassBlade;
            public Material WaterRiver, DirtSoil, EmberGlow, IronMetal, WindowWarm, SailCloth, RedCloth;
        }

        private struct MeshKit
        {
            public Mesh GableRoof, Cone7, Boulder, Crown, Mountain, Bush, GrassTuft;
        }

        public static string BuildAll()
        {
            MaterialPalette mats = CreateMaterials();
            MeshKit meshes = CreateMeshes();
            var prefabs = CreateAllPrefabs(mats, meshes);

            TerrainData terrainData = BuildTerrainData();
            ConfigureRenderPipelineAndPostFX();

            // Clean rebuild inside active Gameplay.unity scene
            GameObject existingBiome = GameObject.Find("Biome_Area1_GreenValley");
            if (existingBiome != null)
            {
                Undo.DestroyObjectImmediate(existingBiome);
            }

            // Disable old flat placeholder backdrop safely without deleting user history
            DisableIfFound("OuterMeadow_L");
            DisableIfFound("OuterMeadow_R");
            DisableIfFound("DamagedNatureProps");

            var biomeRoot = new GameObject("Biome_Area1_GreenValley");
            BuildTerrainObject(biomeRoot.transform, terrainData);
            BuildRiverSurface(biomeRoot.transform, mats.WaterRiver);
            BuildBattleLaneBridgeAndPalisade(biomeRoot.transform, mats, meshes);
            PopulateDesignedGreenValley(biomeRoot.transform, prefabs);

            // Save reusable biome prefab (note: Terrain references GreenValley_TerrainData.asset cleanly)
            PrefabUtility.SaveAsPrefabAssetAndConnect(biomeRoot, BiomePrefabPath, InteractionMode.AutomatedAction);

            // Re-wire LevelManager.backdropGreenValley so level switching keeps the rebuilt biome
            var lm = UnityEngine.Object.FindFirstObjectByType<LevelManager>();
            if (lm != null)
            {
                var lmSo = new SerializedObject(lm);
                lmSo.FindProperty("backdropGreenValley").objectReferenceValue = biomeRoot;
                lmSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // Ensure Ground stays clean on Ground layer with crisp packed-earth road tint
            var groundGo = GameObject.Find("Ground");
            if (groundGo != null)
            {
                int groundLayer = LayerMask.NameToLayer("Ground");
                if (groundLayer >= 0) groundGo.layer = groundLayer;
            }

            EnableGpuInstancingAndOptimizeTextures();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.Refresh();

            return "OK: Built Area 1 (Green Valley) for Top-Down Mob Control & saved Gameplay.unity.";
        }

        private static void DisableIfFound(string name)
        {
            var go = GameObject.Find(name);
            if (go != null)
            {
                go.SetActive(false);
                EditorUtility.SetDirty(go);
            }
        }

        private static MaterialPalette CreateMaterials()
        {
            return new MaterialPalette
            {
                WoodDark = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_WoodDark.mat", new Color(0.30f, 0.19f, 0.11f), 0f, 0.15f),
                WoodOak = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_WoodOak.mat", new Color(0.49f, 0.31f, 0.17f), 0f, 0.18f),
                WoodPlank = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_WoodPlank.mat", new Color(0.66f, 0.46f, 0.27f), 0f, 0.22f),
                PlasterCream = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_PlasterCream.mat", new Color(0.92f, 0.87f, 0.74f), 0f, 0.12f),
                ThatchStraw = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_ThatchStraw.mat", new Color(0.84f, 0.69f, 0.32f), 0f, 0.14f),
                RoofTerracotta = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_RoofTerracotta.mat", new Color(0.79f, 0.35f, 0.22f), 0f, 0.20f),
                RoofMoss = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_RoofMoss.mat", new Color(0.46f, 0.34f, 0.22f), 0f, 0.18f),
                StoneWall = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_StoneWall.mat", new Color(0.64f, 0.63f, 0.60f), 0f, 0.14f),
                StoneSlate = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_StoneSlate.mat", new Color(0.43f, 0.45f, 0.60f), 0f, 0.22f),
                MountainRock = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_MountainRock.mat", new Color(0.47f, 0.46f, 0.56f), 0f, 0.14f),
                SnowCap = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_SnowCap.mat", new Color(0.94f, 0.96f, 0.99f), 0f, 0.25f),
                PineGreen = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_PineGreen.mat", new Color(0.24f, 0.58f, 0.25f), 0f, 0.18f),
                LeafBright = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_LeafBright.mat", new Color(0.46f, 0.77f, 0.22f), 0f, 0.20f),
                LeafBlossom = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_LeafBlossom.mat", new Color(0.93f, 0.48f, 0.66f), 0f, 0.22f),
                BushGreen = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_BushGreen.mat", new Color(0.32f, 0.66f, 0.22f), 0f, 0.18f),
                FlowerPink = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_FlowerPink.mat", new Color(0.95f, 0.56f, 0.80f), 0f, 0.25f),
                FlowerGold = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_FlowerGold.mat", new Color(0.98f, 0.82f, 0.22f), 0f, 0.25f),
                GrassBlade = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_GrassBlade.mat", new Color(0.36f, 0.70f, 0.20f), 0f, 0.15f),
                WaterRiver = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_WaterRiver.mat", new Color(0.14f, 0.69f, 0.84f, 0.82f), 0.10f, 0.86f, null, true),
                DirtSoil = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_DirtSoil.mat", new Color(0.42f, 0.28f, 0.17f), 0f, 0.10f),
                EmberGlow = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_EmberGlow.mat", new Color(1f, 0.48f, 0.12f), 0f, 0.4f, new Color(1.4f, 0.5f, 0.1f)),
                IronMetal = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_IronMetal.mat", new Color(0.24f, 0.25f, 0.28f), 0.55f, 0.45f),
                WindowWarm = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_WindowWarm.mat", new Color(1f, 0.84f, 0.42f), 0f, 0.4f, new Color(0.85f, 0.62f, 0.22f)),
                SailCloth = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_SailCloth.mat", new Color(0.96f, 0.93f, 0.84f), 0f, 0.12f),
                RedCloth = LowPolyEnvFactory.EnsureLitMaterial($"{MatDir}/GV_RedCloth.mat", new Color(0.84f, 0.24f, 0.22f), 0f, 0.16f)
            };
        }

        private static MeshKit CreateMeshes()
        {
            return new MeshKit
            {
                GableRoof = LowPolyEnvFactory.SaveMeshAsset($"{MeshDir}/LP_GableRoof.asset", LowPolyEnvFactory.BuildGableRoofMesh("LP_GableRoof", 1.18f, 0.72f, 1.16f)),
                Cone7 = LowPolyEnvFactory.SaveMeshAsset($"{MeshDir}/LP_Cone7.asset", LowPolyEnvFactory.BuildFacetedConeMesh("LP_Cone7", 7, 0.52f, 1f)),
                Boulder = LowPolyEnvFactory.SaveMeshAsset($"{MeshDir}/LP_Boulder.asset", LowPolyEnvFactory.BuildFacetedSphereMesh("LP_Boulder", 11, 0.24f, new Vector3(1f, 0.82f, 0.95f))),
                Crown = LowPolyEnvFactory.SaveMeshAsset($"{MeshDir}/LP_Crown.asset", LowPolyEnvFactory.BuildFacetedSphereMesh("LP_Crown", 23, 0.15f, new Vector3(1f, 0.92f, 1f))),
                Mountain = LowPolyEnvFactory.SaveMeshAsset($"{MeshDir}/LP_Mountain.asset", LowPolyEnvFactory.BuildMountainPeakMesh("LP_Mountain", 37)),
                Bush = LowPolyEnvFactory.SaveMeshAsset($"{MeshDir}/LP_Bush.asset", LowPolyEnvFactory.BuildFacetedSphereMesh("LP_Bush", 41, 0.20f, new Vector3(1.1f, 0.72f, 1.1f))),
                GrassTuft = LowPolyEnvFactory.SaveMeshAsset($"{MeshDir}/LP_GrassTuft.asset", BuildGrassTuftMesh())
            };
        }

        private static Mesh BuildGrassTuftMesh()
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i < 4; i++)
            {
                float ang = i * Mathf.PI * 0.25f;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                Vector3 lean = new Vector3(-dir.z, 0f, dir.x) * 0.10f;
                int b = v.Count;
                v.Add(-dir * 0.14f);
                v.Add(dir * 0.14f);
                v.Add(Vector3.up * (0.42f + (i % 2) * 0.12f) + lean);
                t.AddRange(new[] { b, b + 2, b + 1, b, b + 1, b + 2 });
            }
            return LowPolyEnvFactory.MakeFlatShaded(v, t, "LP_GrassTuft");
        }

        private static Dictionary<string, GameObject> CreateAllPrefabs(MaterialPalette m, MeshKit k)
        {
            LowPolyEnvFactory.EnsureFolder(PrefabDir);
            var map = new Dictionary<string, GameObject>();

            map["CottageGable"] = SavePrefab("Env_MedievalCottage_Gable", BuildGableCottage(m, k));
            map["CottageAFrame"] = SavePrefab("Env_MedievalCottage_AFrame", BuildAFrameCottage(m, k));
            map["Windmill"] = SavePrefab("Env_MedievalWindmill", BuildWindmill(m, k));
            map["FarmPlot"] = SavePrefab("Env_FarmPlot", BuildFarmPlot(m));
            map["Bridge"] = SavePrefab("Env_WoodenBridge", BuildWoodenBridge(m));
            map["PineTree"] = SavePrefab("Env_PineTree", BuildPineTree(m, k));
            map["BroadleafTree"] = SavePrefab("Env_BroadleafTree", BuildBroadleafTree(m, k, false));
            map["BlossomTree"] = SavePrefab("Env_BlossomTree", BuildBroadleafTree(m, k, true));
            map["RockSlate"] = SavePrefab("Env_RockSlate", BuildRock(m, k));
            map["Bush"] = SavePrefab("Env_BushCluster", BuildBush(m, k));
            map["Flowers"] = SavePrefab("Env_FlowerPatch", BuildFlowerPatch(m, k));
            map["Grass"] = SavePrefab("Env_GrassTuft", BuildGrassTuft(m, k));
            map["HayCart"] = SavePrefab("Env_HayCart", BuildHayCart(m));
            map["Campfire"] = SavePrefab("Env_CampfireSpot", BuildCampfire(m, k));
            map["MarketStall"] = SavePrefab("Env_MarketStall", BuildMarketStall(m));
            map["BarrelStack"] = SavePrefab("Env_BarrelStack", BuildBarrelStack(m));
            map["Fence"] = SavePrefab("Env_FenceSection", BuildFence(m));
            map["Mountain"] = SavePrefab("Env_MountainPeak", BuildMountain(m, k));

            return map;
        }

        private static GameObject SavePrefab(string name, GameObject tempRoot)
        {
            string path = $"{PrefabDir}/{name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(tempRoot, path);
            UnityEngine.Object.DestroyImmediate(tempRoot);
            return prefab;
        }

        private static GameObject BuildGableCottage(MaterialPalette m, MeshKit k)
        {
            var root = new GameObject("Env_MedievalCottage_Gable");
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.5f, 0f);
            col.size = new Vector3(3.6f, 3.0f, 4.4f);

            var lod0 = new List<Renderer>();
            var lod1 = new List<Renderer>();

            var stoneBase = LowPolyEnvFactory.AddChildPart(root.transform, "Foundation", PrimitiveType.Cube, new Vector3(0f, 0.25f, 0f), Vector3.zero, new Vector3(3.6f, 0.5f, 4.4f), m.StoneWall).GetComponent<Renderer>();
            var body = LowPolyEnvFactory.AddChildPart(root.transform, "Walls", PrimitiveType.Cube, new Vector3(0f, 1.45f, 0f), Vector3.zero, new Vector3(3.4f, 2.0f, 4.1f), m.PlasterCream).GetComponent<Renderer>();
            var roof = LowPolyEnvFactory.AddCustomMeshPart(root.transform, "Roof", k.GableRoof, new Vector3(0f, 2.40f, 0f), Vector3.zero, new Vector3(3.45f, 2.45f, 4.0f), m.RoofTerracotta).GetComponent<Renderer>();
            var chimney = LowPolyEnvFactory.AddChildPart(root.transform, "Chimney", PrimitiveType.Cube, new Vector3(0.95f, 3.25f, -0.8f), Vector3.zero, new Vector3(0.55f, 1.6f, 0.55f), m.StoneWall).GetComponent<Renderer>();
            lod1.AddRange(new[] { stoneBase, body, roof, chimney });
            lod0.AddRange(lod1);

            // Detail timbers, door, windows (LOD0 only)
            float[] xBeams = { -1.71f, 0f, 1.71f };
            foreach (float x in xBeams)
            {
                lod0.Add(LowPolyEnvFactory.AddChildPart(root.transform, "BeamZ", PrimitiveType.Cube, new Vector3(x, 1.45f, 0f), Vector3.zero, new Vector3(0.16f, 2.02f, 4.16f), m.WoodDark).GetComponent<Renderer>());
            }
            lod0.Add(LowPolyEnvFactory.AddChildPart(root.transform, "CrossBeam", PrimitiveType.Cube, new Vector3(0f, 1.95f, 0f), Vector3.zero, new Vector3(3.5f, 0.16f, 4.18f), m.WoodDark).GetComponent<Renderer>());
            lod0.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Door", PrimitiveType.Cube, new Vector3(0f, 1.0f, -2.08f), Vector3.zero, new Vector3(0.85f, 1.35f, 0.12f), m.WoodOak).GetComponent<Renderer>());
            lod0.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Win_L", PrimitiveType.Cube, new Vector3(-1.73f, 1.45f, -0.8f), Vector3.zero, new Vector3(0.08f, 0.55f, 0.55f), m.WindowWarm).GetComponent<Renderer>());
            lod0.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Win_R", PrimitiveType.Cube, new Vector3(1.73f, 1.45f, -0.8f), Vector3.zero, new Vector3(0.08f, 0.55f, 0.55f), m.WindowWarm).GetComponent<Renderer>());
            lod0.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Step", PrimitiveType.Cube, new Vector3(0f, 0.12f, -2.4f), Vector3.zero, new Vector3(1.2f, 0.24f, 0.6f), m.StoneWall).GetComponent<Renderer>());

            LowPolyEnvFactory.ConfigureTwoTierLOD(root, lod0.ToArray(), lod1.ToArray(), 0.22f, 0.03f);
            return root;
        }

        private static GameObject BuildAFrameCottage(MaterialPalette m, MeshKit k)
        {
            var root = new GameObject("Env_MedievalCottage_AFrame");
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.6f, 0f);
            col.size = new Vector3(3.8f, 3.2f, 4.2f);

            var lod0 = new List<Renderer>();
            var lod1 = new List<Renderer>();

            var deck = LowPolyEnvFactory.AddChildPart(root.transform, "Deck", PrimitiveType.Cube, new Vector3(0f, 0.2f, 0f), Vector3.zero, new Vector3(3.8f, 0.4f, 4.2f), m.WoodDark).GetComponent<Renderer>();
            var roof = LowPolyEnvFactory.AddCustomMeshPart(root.transform, "AFrameBody", k.GableRoof, new Vector3(0f, 0.38f, 0f), Vector3.zero, new Vector3(3.4f, 4.1f, 3.7f), m.ThatchStraw).GetComponent<Renderer>();
            var spine = LowPolyEnvFactory.AddChildPart(root.transform, "SpineLog", PrimitiveType.Cylinder, new Vector3(0f, 3.35f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.24f, 2.25f, 0.24f), m.WoodDark).GetComponent<Renderer>();
            lod1.AddRange(new[] { deck, roof, spine });
            lod0.AddRange(lod1);

            lod0.Add(LowPolyEnvFactory.AddChildPart(root.transform, "FrontPlanks", PrimitiveType.Cube, new Vector3(0f, 1.2f, -2.02f), Vector3.zero, new Vector3(2.2f, 1.7f, 0.14f), m.WoodOak).GetComponent<Renderer>());
            lod0.Add(LowPolyEnvFactory.AddChildPart(root.transform, "DoorFrame", PrimitiveType.Cube, new Vector3(0f, 1.0f, -2.10f), Vector3.zero, new Vector3(0.9f, 1.3f, 0.12f), m.WoodDark).GetComponent<Renderer>());
            lod0.Add(LowPolyEnvFactory.AddChildPart(root.transform, "WindowGlow", PrimitiveType.Cube, new Vector3(0f, 2.35f, -2.06f), Vector3.zero, new Vector3(0.45f, 0.45f, 0.10f), m.WindowWarm).GetComponent<Renderer>());
            lod0.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Horn_L", PrimitiveType.Cube, new Vector3(-0.22f, 3.65f, -2.12f), new Vector3(0f, 0f, 32f), new Vector3(0.14f, 0.75f, 0.14f), m.WoodDark).GetComponent<Renderer>());
            lod0.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Horn_R", PrimitiveType.Cube, new Vector3(0.22f, 3.65f, -2.12f), new Vector3(0f, 0f, -32f), new Vector3(0.14f, 0.75f, 0.14f), m.WoodDark).GetComponent<Renderer>());

            LowPolyEnvFactory.ConfigureTwoTierLOD(root, lod0.ToArray(), lod1.ToArray(), 0.22f, 0.03f);
            return root;
        }

        private static GameObject BuildWindmill(MaterialPalette m, MeshKit k)
        {
            var root = new GameObject("Env_MedievalWindmill");
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 3.5f, 0f);
            col.size = new Vector3(3.2f, 7.0f, 3.2f);

            var lod0 = new List<Renderer>();
            var lod1 = new List<Renderer>();

            var stone = LowPolyEnvFactory.AddChildPart(root.transform, "StoneBase", PrimitiveType.Cylinder, new Vector3(0f, 1.2f, 0f), Vector3.zero, new Vector3(3.2f, 1.2f, 3.2f), m.StoneWall).GetComponent<Renderer>();
            var body = LowPolyEnvFactory.AddChildPart(root.transform, "TimberTower", PrimitiveType.Cylinder, new Vector3(0f, 3.6f, 0f), Vector3.zero, new Vector3(2.5f, 1.4f, 2.5f), m.PlasterCream).GetComponent<Renderer>();
            var roof = LowPolyEnvFactory.AddCustomMeshPart(root.transform, "RoofCap", k.Cone7, new Vector3(0f, 4.95f, 0f), Vector3.zero, new Vector3(3.0f, 2.1f, 3.0f), m.RoofTerracotta).GetComponent<Renderer>();
            lod1.AddRange(new[] { stone, body, roof });
            lod0.AddRange(lod1);

            lod0.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Balcony", PrimitiveType.Cylinder, new Vector3(0f, 2.4f, 0f), Vector3.zero, new Vector3(3.5f, 0.12f, 3.5f), m.WoodOak).GetComponent<Renderer>());
            lod0.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Door", PrimitiveType.Cube, new Vector3(0f, 0.85f, -1.55f), Vector3.zero, new Vector3(0.85f, 1.4f, 0.2f), m.WoodDark).GetComponent<Renderer>());

            var sailsPivot = new GameObject("SailsPivot");
            sailsPivot.transform.SetParent(root.transform, false);
            sailsPivot.transform.localPosition = new Vector3(0f, 4.45f, -1.38f);
            sailsPivot.AddComponent<AmbientPropMotion>().Configure(AmbientPropMotion.MotionType.SpinLocalZ, 38f);

            var hub = LowPolyEnvFactory.AddChildPart(sailsPivot.transform, "Hub", PrimitiveType.Cylinder, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.45f, 0.30f, 0.45f), m.WoodDark).GetComponent<Renderer>();
            lod1.Add(hub);
            lod0.Add(hub);

            for (int i = 0; i < 4; i++)
            {
                var bladeRoot = new GameObject($"Blade_{i}");
                bladeRoot.transform.SetParent(sailsPivot.transform, false);
                bladeRoot.transform.localRotation = Quaternion.Euler(0f, 0f, i * 90f);

                var spar = LowPolyEnvFactory.AddChildPart(bladeRoot.transform, "Spar", PrimitiveType.Cube, new Vector3(0f, 1.45f, -0.05f), Vector3.zero, new Vector3(0.14f, 2.9f, 0.12f), m.WoodDark).GetComponent<Renderer>();
                var sail = LowPolyEnvFactory.AddChildPart(bladeRoot.transform, "Sail", PrimitiveType.Cube, new Vector3(0.38f, 1.75f, -0.04f), Vector3.zero, new Vector3(0.68f, 2.1f, 0.05f), m.SailCloth).GetComponent<Renderer>();
                lod0.Add(spar);
                lod0.Add(sail);
                lod1.Add(sail);
            }

            LowPolyEnvFactory.ConfigureTwoTierLOD(root, lod0.ToArray(), lod1.ToArray(), 0.18f, 0.02f);
            return root;
        }

        private static GameObject BuildFarmPlot(MaterialPalette m)
        {
            var root = new GameObject("Env_FarmPlot");
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.2f, 0f);
            col.size = new Vector3(5.4f, 0.4f, 4.4f);

            var allRenderers = new List<Renderer>();
            allRenderers.Add(LowPolyEnvFactory.AddChildPart(root.transform, "SoilBed", PrimitiveType.Cube, new Vector3(0f, 0.08f, 0f), Vector3.zero, new Vector3(5.0f, 0.16f, 4.0f), m.DirtSoil).GetComponent<Renderer>());

            for (int row = 0; row < 4; row++)
            {
                float rz = -1.25f + row * 0.85f;
                allRenderers.Add(LowPolyEnvFactory.AddChildPart(root.transform, $"Furrow_{row}", PrimitiveType.Cube, new Vector3(0f, 0.19f, rz), Vector3.zero, new Vector3(4.4f, 0.14f, 0.40f), m.WoodOak).GetComponent<Renderer>());
                for (int c = -3; c <= 3; c++)
                {
                    Material cropMat = (row % 2 == 0) ? m.LeafBright : m.ThatchStraw;
                    allRenderers.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Crop", PrimitiveType.Sphere, new Vector3(c * 0.62f, 0.34f, rz), Vector3.zero, new Vector3(0.38f, 0.32f, 0.38f), cropMat).GetComponent<Renderer>());
                }
            }

            // Perimeter fence posts & rails
            float[] fenceZ = { -2.1f, 2.1f };
            foreach (float z in fenceZ)
            {
                allRenderers.Add(LowPolyEnvFactory.AddChildPart(root.transform, "RailH", PrimitiveType.Cube, new Vector3(0f, 0.55f, z), Vector3.zero, new Vector3(5.2f, 0.10f, 0.08f), m.WoodOak).GetComponent<Renderer>());
                for (int p = -2; p <= 2; p++)
                {
                    allRenderers.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Post", PrimitiveType.Cube, new Vector3(p * 1.25f, 0.45f, z), Vector3.zero, new Vector3(0.14f, 0.90f, 0.14f), m.WoodDark).GetComponent<Renderer>());
                }
            }

            // Hay bales corner
            allRenderers.Add(LowPolyEnvFactory.AddChildPart(root.transform, "HayBale_1", PrimitiveType.Cylinder, new Vector3(-2.9f, 0.38f, -1.6f), new Vector3(0f, 0f, 90f), new Vector3(0.68f, 0.45f, 0.68f), m.ThatchStraw).GetComponent<Renderer>());
            allRenderers.Add(LowPolyEnvFactory.AddChildPart(root.transform, "HayBale_2", PrimitiveType.Cylinder, new Vector3(-2.9f, 0.38f, -0.7f), new Vector3(0f, 15f, 90f), new Vector3(0.68f, 0.45f, 0.68f), m.ThatchStraw).GetComponent<Renderer>());

            LowPolyEnvFactory.ConfigureTwoTierLOD(root, allRenderers.ToArray(), allRenderers.ToArray(), 0.25f, 0.03f);
            LowPolyEnvFactory.SetShadowCasting(root, ShadowCastingMode.Off);
            return root;
        }

        private static GameObject BuildWoodenBridge(MaterialPalette m)
        {
            var root = new GameObject("Env_WoodenBridge");
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.55f, 0f);
            col.size = new Vector3(3.2f, 0.45f, 7.6f);

            var lod0 = new List<Renderer>();
            var lod1 = new List<Renderer>();

            // Arch beams
            var beamL = LowPolyEnvFactory.AddChildPart(root.transform, "Beam_L", PrimitiveType.Cube, new Vector3(-1.45f, 0.42f, 0f), Vector3.zero, new Vector3(0.24f, 0.34f, 7.8f), m.WoodDark).GetComponent<Renderer>();
            var beamR = LowPolyEnvFactory.AddChildPart(root.transform, "Beam_R", PrimitiveType.Cube, new Vector3(1.45f, 0.42f, 0f), Vector3.zero, new Vector3(0.24f, 0.34f, 7.8f), m.WoodDark).GetComponent<Renderer>();
            lod1.AddRange(new[] { beamL, beamR });
            lod0.AddRange(lod1);

            // 11 wooden plank boards slight arch curve
            for (int i = 0; i < 11; i++)
            {
                float t = (i / 10f) - 0.5f;
                float pz = t * 7.2f;
                float archY = 0.66f - (t * t * 1.35f);
                float tiltX = t * 22f;
                var plank = LowPolyEnvFactory.AddChildPart(root.transform, $"Plank_{i}", PrimitiveType.Cube, new Vector3(0f, archY, pz), new Vector3(tiltX, 0f, 0f), new Vector3(3.15f, 0.14f, 0.60f), (i % 2 == 0) ? m.WoodPlank : m.WoodOak).GetComponent<Renderer>();
                lod0.Add(plank);
                if (i % 2 == 0) lod1.Add(plank);
            }

            // Corner posts & side handrails
            float[] px = { -1.52f, 1.52f };
            float[] pzPosts = { -3.4f, 0f, 3.4f };
            foreach (float x in px)
            {
                lod0.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Handrail", PrimitiveType.Cube, new Vector3(x, 1.25f, 0f), Vector3.zero, new Vector3(0.14f, 0.14f, 7.1f), m.WoodOak).GetComponent<Renderer>());
                foreach (float z in pzPosts)
                {
                    lod0.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Post", PrimitiveType.Cube, new Vector3(x, 0.72f, z), Vector3.zero, new Vector3(0.22f, 1.45f, 0.22f), m.WoodDark).GetComponent<Renderer>());
                }
            }

            LowPolyEnvFactory.ConfigureTwoTierLOD(root, lod0.ToArray(), lod1.ToArray(), 0.22f, 0.03f);
            return root;
        }

        private static GameObject BuildPineTree(MaterialPalette m, MeshKit k)
        {
            var root = new GameObject("Env_PineTree");
            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1.8f, 0f);
            col.radius = 0.45f;
            col.height = 3.6f;

            var trunk = LowPolyEnvFactory.AddChildPart(root.transform, "Trunk", PrimitiveType.Cylinder, new Vector3(0f, 0.9f, 0f), Vector3.zero, new Vector3(0.45f, 0.9f, 0.45f), m.WoodDark).GetComponent<Renderer>();
            var t1 = LowPolyEnvFactory.AddCustomMeshPart(root.transform, "Tier_1", k.Cone7, new Vector3(0f, 1.35f, 0f), Vector3.zero, new Vector3(2.4f, 1.8f, 2.4f), m.PineGreen).GetComponent<Renderer>();
            var t2 = LowPolyEnvFactory.AddCustomMeshPart(root.transform, "Tier_2", k.Cone7, new Vector3(0f, 2.35f, 0f), new Vector3(0f, 25f, 0f), new Vector3(1.9f, 1.65f, 1.9f), m.PineGreen).GetComponent<Renderer>();
            var t3 = LowPolyEnvFactory.AddCustomMeshPart(root.transform, "Tier_3", k.Cone7, new Vector3(0f, 3.30f, 0f), new Vector3(0f, 50f, 0f), new Vector3(1.35f, 1.55f, 1.35f), m.PineGreen).GetComponent<Renderer>();

            LowPolyEnvFactory.ConfigureTwoTierLOD(root, new[] { trunk, t1, t2, t3 }, new[] { trunk, t1, t3 }, 0.22f, 0.03f);
            return root;
        }

        private static GameObject BuildBroadleafTree(MaterialPalette m, MeshKit k, bool withBlossoms)
        {
            var root = new GameObject(withBlossoms ? "Env_BlossomTree" : "Env_BroadleafTree");
            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1.8f, 0f);
            col.radius = 0.50f;
            col.height = 3.6f;

            var trunk = LowPolyEnvFactory.AddChildPart(root.transform, "Trunk", PrimitiveType.Cylinder, new Vector3(0f, 1.25f, 0f), Vector3.zero, new Vector3(0.55f, 1.25f, 0.55f), m.WoodOak).GetComponent<Renderer>();
            var b1 = LowPolyEnvFactory.AddChildPart(root.transform, "Branch_L", PrimitiveType.Cylinder, new Vector3(-0.45f, 2.15f, 0.1f), new Vector3(0f, 0f, 30f), new Vector3(0.28f, 0.7f, 0.28f), m.WoodOak).GetComponent<Renderer>();
            var b2 = LowPolyEnvFactory.AddChildPart(root.transform, "Branch_R", PrimitiveType.Cylinder, new Vector3(0.42f, 2.20f, -0.1f), new Vector3(0f, 0f, -26f), new Vector3(0.25f, 0.65f, 0.25f), m.WoodOak).GetComponent<Renderer>();

            var cMain = LowPolyEnvFactory.AddCustomMeshPart(root.transform, "CrownMain", k.Crown, new Vector3(0f, 3.25f, 0f), Vector3.zero, new Vector3(1.55f, 1.30f, 1.55f), m.LeafBright).GetComponent<Renderer>();
            Material sideMat = withBlossoms ? m.LeafBlossom : m.LeafBright;
            var cL = LowPolyEnvFactory.AddCustomMeshPart(root.transform, "CrownLeft", k.Crown, new Vector3(-0.92f, 2.65f, 0.2f), new Vector3(0f, 40f, 0f), new Vector3(0.95f, 0.85f, 0.95f), sideMat).GetComponent<Renderer>();
            var cR = LowPolyEnvFactory.AddCustomMeshPart(root.transform, "CrownRight", k.Crown, new Vector3(0.88f, 2.75f, -0.15f), new Vector3(0f, 95f, 0f), new Vector3(0.92f, 0.85f, 0.92f), sideMat).GetComponent<Renderer>();

            LowPolyEnvFactory.ConfigureTwoTierLOD(root, new[] { trunk, b1, b2, cMain, cL, cR }, new[] { trunk, cMain, cL, cR }, 0.22f, 0.03f);
            return root;
        }

        private static GameObject BuildRock(MaterialPalette m, MeshKit k)
        {
            var root = new GameObject("Env_RockSlate");
            var mf = root.AddComponent<MeshFilter>();
            mf.sharedMesh = k.Boulder;
            var mr = root.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m.StoneSlate;
            var col = root.AddComponent<MeshCollider>();
            col.sharedMesh = k.Boulder;
            col.convex = true;

            LowPolyEnvFactory.ConfigureTwoTierLOD(root, new[] { mr }, new[] { mr }, 0.25f, 0.03f);
            return root;
        }

        private static GameObject BuildBush(MaterialPalette m, MeshKit k)
        {
            var root = new GameObject("Env_BushCluster");
            var r1 = LowPolyEnvFactory.AddCustomMeshPart(root.transform, "Main", k.Bush, new Vector3(0f, 0.40f, 0f), Vector3.zero, new Vector3(0.85f, 0.78f, 0.85f), m.BushGreen).GetComponent<Renderer>();
            var r2 = LowPolyEnvFactory.AddCustomMeshPart(root.transform, "Side", k.Bush, new Vector3(0.50f, 0.30f, 0.20f), new Vector3(0f, 60f, 0f), new Vector3(0.58f, 0.52f, 0.58f), m.LeafBright).GetComponent<Renderer>();
            LowPolyEnvFactory.ConfigureTwoTierLOD(root, new[] { r1, r2 }, new[] { r1 }, 0.22f, 0.04f);
            LowPolyEnvFactory.SetShadowCasting(root, ShadowCastingMode.Off);
            return root;
        }

        private static GameObject BuildFlowerPatch(MaterialPalette m, MeshKit k)
        {
            var root = new GameObject("Env_FlowerPatch");
            var lod0 = new List<Renderer>();
            var tuft = LowPolyEnvFactory.AddCustomMeshPart(root.transform, "BaseGrass", k.GrassTuft, Vector3.zero, Vector3.zero, Vector3.one * 1.1f, m.GrassBlade).GetComponent<Renderer>();
            lod0.Add(tuft);
            Vector3[] offsets = { new Vector3(-0.22f, 0.32f, 0.14f), new Vector3(0.24f, 0.36f, -0.10f), new Vector3(0.02f, 0.28f, 0.25f) };
            for (int i = 0; i < offsets.Length; i++)
            {
                lod0.Add(LowPolyEnvFactory.AddChildPart(root.transform, $"Bloom_{i}", PrimitiveType.Sphere, offsets[i], Vector3.zero, new Vector3(0.24f, 0.16f, 0.24f), i % 2 == 0 ? m.FlowerPink : m.FlowerGold).GetComponent<Renderer>());
            }
            LowPolyEnvFactory.ConfigureTwoTierLOD(root, lod0.ToArray(), new[] { tuft }, 0.18f, 0.04f);
            LowPolyEnvFactory.SetShadowCasting(root, ShadowCastingMode.Off);
            return root;
        }

        private static GameObject BuildGrassTuft(MaterialPalette m, MeshKit k)
        {
            var root = new GameObject("Env_GrassTuft");
            var mr = LowPolyEnvFactory.AddCustomMeshPart(root.transform, "Blades", k.GrassTuft, Vector3.zero, Vector3.zero, Vector3.one, m.GrassBlade).GetComponent<Renderer>();
            LowPolyEnvFactory.ConfigureTwoTierLOD(root, new[] { mr }, new[] { mr }, 0.16f, 0.04f);
            LowPolyEnvFactory.SetShadowCasting(root, ShadowCastingMode.Off);
            return root;
        }

        private static GameObject BuildHayCart(MaterialPalette m)
        {
            var root = new GameObject("Env_HayCart");
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.7f, 0f);
            col.size = new Vector3(1.6f, 1.3f, 2.3f);

            var r = new List<Renderer>();
            r.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Bed", PrimitiveType.Cube, new Vector3(0f, 0.55f, 0f), Vector3.zero, new Vector3(1.45f, 0.24f, 2.2f), m.WoodOak).GetComponent<Renderer>());
            r.Add(LowPolyEnvFactory.AddChildPart(root.transform, "HayRoll", PrimitiveType.Cylinder, new Vector3(0f, 1.05f, 0.05f), new Vector3(90f, 0f, 0f), new Vector3(1.1f, 0.75f, 1.1f), m.ThatchStraw).GetComponent<Renderer>());
            r.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Shaft_L", PrimitiveType.Cube, new Vector3(-0.45f, 0.45f, -1.45f), new Vector3(-12f, 0f, 0f), new Vector3(0.10f, 0.10f, 1.1f), m.WoodDark).GetComponent<Renderer>());
            r.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Shaft_R", PrimitiveType.Cube, new Vector3(0.45f, 0.45f, -1.45f), new Vector3(-12f, 0f, 0f), new Vector3(0.10f, 0.10f, 1.1f), m.WoodDark).GetComponent<Renderer>());
            foreach (float wx in new[] { -0.82f, 0.82f })
            {
                r.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Wheel", PrimitiveType.Cylinder, new Vector3(wx, 0.42f, 0.1f), new Vector3(0f, 0f, 90f), new Vector3(0.84f, 0.09f, 0.84f), m.WoodDark).GetComponent<Renderer>());
            }
            LowPolyEnvFactory.ConfigureTwoTierLOD(root, r.ToArray(), r.ToArray(), 0.20f, 0.03f);
            return root;
        }

        private static GameObject BuildCampfire(MaterialPalette m, MeshKit k)
        {
            var root = new GameObject("Env_CampfireSpot");
            var col = root.AddComponent<SphereCollider>();
            col.center = new Vector3(0f, 0.45f, 0f);
            col.radius = 0.9f;

            var r = new List<Renderer>();
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                r.Add(LowPolyEnvFactory.AddCustomMeshPart(root.transform, $"Stone_{i}", k.Boulder, new Vector3(Mathf.Cos(a) * 0.65f, 0.16f, Mathf.Sin(a) * 0.65f), new Vector3(0f, i * 45f, 0f), Vector3.one * 0.26f, m.StoneWall).GetComponent<Renderer>());
            }
            r.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Embers", PrimitiveType.Sphere, new Vector3(0f, 0.18f, 0f), Vector3.zero, new Vector3(0.65f, 0.35f, 0.65f), m.EmberGlow).GetComponent<Renderer>());
            r.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Tripod_L", PrimitiveType.Cylinder, new Vector3(-0.45f, 0.72f, 0f), new Vector3(0f, 0f, -25f), new Vector3(0.08f, 0.85f, 0.08f), m.WoodDark).GetComponent<Renderer>());
            r.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Tripod_R", PrimitiveType.Cylinder, new Vector3(0.45f, 0.72f, 0f), new Vector3(0f, 0f, 25f), new Vector3(0.08f, 0.85f, 0.08f), m.WoodDark).GetComponent<Renderer>());
            r.Add(LowPolyEnvFactory.AddChildPart(root.transform, "TopBar", PrimitiveType.Cylinder, new Vector3(0f, 1.38f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.07f, 0.65f, 0.07f), m.WoodDark).GetComponent<Renderer>());
            r.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Cauldron", PrimitiveType.Sphere, new Vector3(0f, 0.78f, 0f), Vector3.zero, new Vector3(0.55f, 0.45f, 0.55f), m.IronMetal).GetComponent<Renderer>());

            LowPolyEnvFactory.ConfigureTwoTierLOD(root, r.ToArray(), r.ToArray(), 0.20f, 0.03f);
            LowPolyEnvFactory.SetShadowCasting(root, ShadowCastingMode.Off);
            return root;
        }

        private static GameObject BuildMarketStall(MaterialPalette m)
        {
            var root = new GameObject("Env_MarketStall");
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.25f, 0f);
            col.size = new Vector3(3.2f, 2.5f, 2.0f);

            var r = new List<Renderer>();
            r.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Counter", PrimitiveType.Cube, new Vector3(0f, 0.55f, -0.45f), Vector3.zero, new Vector3(2.9f, 1.1f, 0.85f), m.WoodOak).GetComponent<Renderer>());
            foreach (float x in new[] { -1.4f, 1.4f })
            {
                foreach (float z in new[] { -0.8f, 0.8f })
                {
                    r.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Post", PrimitiveType.Cube, new Vector3(x, 1.2f, z), Vector3.zero, new Vector3(0.16f, 2.4f, 0.16f), m.WoodDark).GetComponent<Renderer>());
                }
            }
            for (int s = 0; s < 5; s++)
            {
                float sx = -1.28f + s * 0.64f;
                r.Add(LowPolyEnvFactory.AddChildPart(root.transform, $"Canopy_{s}", PrimitiveType.Cube, new Vector3(sx, 2.38f, 0f), new Vector3(14f, 0f, 0f), new Vector3(0.64f, 0.12f, 2.15f), s % 2 == 0 ? m.RedCloth : m.SailCloth).GetComponent<Renderer>());
            }
            LowPolyEnvFactory.ConfigureTwoTierLOD(root, r.ToArray(), r.ToArray(), 0.20f, 0.03f);
            return root;
        }

        private static GameObject BuildBarrelStack(MaterialPalette m)
        {
            var root = new GameObject("Env_BarrelStack");
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.5f, 0f);
            col.size = new Vector3(1.4f, 1.0f, 1.4f);

            var r = new List<Renderer>();
            r.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Barrel_1", PrimitiveType.Cylinder, new Vector3(-0.35f, 0.42f, 0f), Vector3.zero, new Vector3(0.62f, 0.42f, 0.62f), m.WoodOak).GetComponent<Renderer>());
            r.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Barrel_2", PrimitiveType.Cylinder, new Vector3(0.36f, 0.42f, 0.25f), Vector3.zero, new Vector3(0.62f, 0.42f, 0.62f), m.WoodOak).GetComponent<Renderer>());
            r.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Crate", PrimitiveType.Cube, new Vector3(0.15f, 0.35f, -0.48f), new Vector3(0f, 18f, 0f), new Vector3(0.68f, 0.68f, 0.68f), m.WoodPlank).GetComponent<Renderer>());
            LowPolyEnvFactory.ConfigureTwoTierLOD(root, r.ToArray(), r.ToArray(), 0.18f, 0.04f);
            LowPolyEnvFactory.SetShadowCasting(root, ShadowCastingMode.Off);
            return root;
        }

        private static GameObject BuildFence(MaterialPalette m)
        {
            var root = new GameObject("Env_FenceSection");
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.45f, 0f);
            col.size = new Vector3(3.2f, 0.9f, 0.25f);

            var r = new List<Renderer>();
            r.Add(LowPolyEnvFactory.AddChildPart(root.transform, "RailTop", PrimitiveType.Cube, new Vector3(0f, 0.68f, 0f), Vector3.zero, new Vector3(3.2f, 0.12f, 0.09f), m.WoodOak).GetComponent<Renderer>());
            r.Add(LowPolyEnvFactory.AddChildPart(root.transform, "RailBot", PrimitiveType.Cube, new Vector3(0f, 0.36f, 0f), Vector3.zero, new Vector3(3.2f, 0.12f, 0.09f), m.WoodOak).GetComponent<Renderer>());
            foreach (float px in new[] { -1.5f, 0f, 1.5f })
            {
                r.Add(LowPolyEnvFactory.AddChildPart(root.transform, "Post", PrimitiveType.Cube, new Vector3(px, 0.48f, 0f), Vector3.zero, new Vector3(0.16f, 0.96f, 0.16f), m.WoodDark).GetComponent<Renderer>());
            }
            LowPolyEnvFactory.ConfigureTwoTierLOD(root, r.ToArray(), r.ToArray(), 0.16f, 0.03f);
            LowPolyEnvFactory.SetShadowCasting(root, ShadowCastingMode.Off);
            return root;
        }

        private static GameObject BuildMountain(MaterialPalette m, MeshKit k)
        {
            var root = new GameObject("Env_MountainPeak");
            var mf = root.AddComponent<MeshFilter>();
            mf.sharedMesh = k.Mountain;
            var mr = root.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m.MountainRock;
            var col = root.AddComponent<MeshCollider>();
            col.sharedMesh = k.Mountain;
            col.convex = true;

            LowPolyEnvFactory.ConfigureTwoTierLOD(root, new[] { mr }, new[] { mr }, 0.12f, 0.01f);
            return root;
        }

        // =========================================================================
        // TERRAIN SCULPTING & MULTI-LAYER PAINTING
        // =========================================================================

        private static float RiverCenterZ(float wx)
        {
            return 0.6f + Mathf.Sin(wx * 0.08f) * 3.4f;
        }

        private static float SampleWorldY(float wx, float wz)
        {
            // Keep battle lane recessed cleanly below Ground (Y=0) so Terrain never covers units/lane
            if (Mathf.Abs(wx) < 5.75f && wz >= -15.5f && wz <= 15.5f)
            {
                return -0.60f;
            }

            // Keep South Village Plaza & Northern Frontier Dark Forest Trail flat and walkable
            if ((Mathf.Abs(wx) <= 12f && wz >= -24f && wz < -15.5f) ||
                (Mathf.Abs(wx) <= 8.5f && wz > 15.5f && wz <= 36f))
            {
                return -0.06f;
            }

            float y = -0.06f;

            // Gentle Windmill Hill (-26, 14.5)
            float dxW = (wx - (-26.5f)) / 14f;
            float dzW = (wz - 15.5f) / 14f;
            float dWind = dxW * dxW + dzW * dzW;
            if (dWind < 1f) y += Mathf.Pow(1f - dWind, 2f) * 2.2f;

            // Gentle East Hilltop (+31, 18)
            float dxE = (wx - 31f) / 15f;
            float dzE = (wz - 18f) / 14f;
            float dEast = dxE * dxE + dzE * dzE;
            if (dEast < 1f) y += Mathf.Pow(1f - dEast, 2f) * 1.7f;

            // Outer valley rolling rim rising for foothills behind mountains (preserve North Frontier corridor!)
            float radial = Mathf.Sqrt((wx * wx * 0.65f) + (Mathf.Max(0f, wz - 6f) * Mathf.Max(0f, wz - 6f) * 0.9f));
            if (radial > 38f && !(Mathf.Abs(wx) <= 10.5f && wz >= 14f && wz <= 36f))
            {
                float rimT = Mathf.Clamp01((radial - 38f) / 42f);
                y += rimT * rimT * 10.5f;
            }
            // Subtle organic meadow undulation far from buildable village pads & North corridor
            if ((Mathf.Abs(wx) > 26f || wz > 22f) && !(Mathf.Abs(wx) <= 10.5f && wz >= 14f && wz <= 36f))
            {
                y += (Mathf.PerlinNoise(wx * 0.05f + 12f, wz * 0.05f + 4f) - 0.5f) * 0.85f;
            }

            // Winding River Channel Cut (tapers smoothly near |wx| > 56 so terrain perimeter stays solid!)
            float distRiver = Mathf.Abs(wz - RiverCenterZ(wx));
            float bankFade = 1f - Mathf.Clamp01((Mathf.Abs(wx) - 46f) / 14f);
            if (distRiver < 3.8f && bankFade > 0.01f)
            {
                float riverT = Mathf.SmoothStep(1f, 0f, distRiver / 3.8f) * bankFade;
                y = Mathf.Min(y, -0.06f) - riverT * 1.25f;
            }

            return y;
        }

        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * t);
        }

        private static TerrainData BuildTerrainData()
        {
            LowPolyEnvFactory.EnsureFolder(TerrainDir);

            Texture2D texGrass = LowPolyEnvFactory.CreateProceduralTileTexture($"{TerrainDir}/GV_GrassTile.png", new Color(0.35f, 0.66f, 0.19f), new Color(0.45f, 0.76f, 0.23f), 3);
            Texture2D texRoad = LowPolyEnvFactory.CreateProceduralTileTexture($"{TerrainDir}/GV_DirtRoadTile.png", new Color(0.71f, 0.51f, 0.30f), new Color(0.80f, 0.60f, 0.37f), 9);
            Texture2D texSand = LowPolyEnvFactory.CreateProceduralTileTexture($"{TerrainDir}/GV_RiverSandTile.png", new Color(0.78f, 0.70f, 0.49f), new Color(0.62f, 0.56f, 0.41f), 17);
            Texture2D texStone = LowPolyEnvFactory.CreateProceduralTileTexture($"{TerrainDir}/GV_StoneTile.png", new Color(0.43f, 0.47f, 0.52f), new Color(0.35f, 0.39f, 0.46f), 27);

            var layers = new TerrainLayer[]
            {
                LowPolyEnvFactory.EnsureTerrainLayer($"{TerrainDir}/TL_GV_Grass.terrainlayer", texGrass, 12f),
                LowPolyEnvFactory.EnsureTerrainLayer($"{TerrainDir}/TL_GV_Road.terrainlayer", texRoad, 8f),
                LowPolyEnvFactory.EnsureTerrainLayer($"{TerrainDir}/TL_GV_Sand.terrainlayer", texSand, 9f),
                LowPolyEnvFactory.EnsureTerrainLayer($"{TerrainDir}/TL_GV_Stone.terrainlayer", texStone, 14f)
            };

            string tdPath = $"{TerrainDir}/GreenValley_TerrainData.asset";
            TerrainData td = AssetDatabase.LoadAssetAtPath<TerrainData>(tdPath);
            if (td == null)
            {
                td = new TerrainData();
                AssetDatabase.CreateAsset(td, tdPath);
            }

            td.heightmapResolution = 129;
            td.alphamapResolution = 128;
            td.baseMapResolution = 128;
            td.size = TerrainSize;
            td.terrainLayers = layers;

            int res = td.heightmapResolution;
            float[,] heights = new float[res, res];
            for (int z = 0; z < res; z++)
            {
                float wz = TerrainOrigin.z + (z / (float)(res - 1)) * TerrainSize.z;
                for (int x = 0; x < res; x++)
                {
                    float wx = TerrainOrigin.x + (x / (float)(res - 1)) * TerrainSize.x;
                    float wy = SampleWorldY(wx, wz);
                    heights[z, x] = Mathf.Clamp01((wy - TerrainOrigin.y) / TerrainSize.y);
                }
            }
            td.SetHeights(0, 0, heights);

            // Designed village & frontier road network connecting South Plaza, Villages, Bridges, and North Frontier
            var roadSegs = new (Vector2 a, Vector2 b)[]
            {
                (new Vector2(0f, -22f), new Vector2(0f, -13f)),
                (new Vector2(0f, -18f), new Vector2(-14.5f, -10.8f)),
                (new Vector2(0f, -18f), new Vector2(13.5f, -10.5f)),
                (new Vector2(-24f, -15f), new Vector2(-15.5f, -7.5f)),
                (new Vector2(-15.5f, -7.5f), new Vector2(-16f, 2.5f)),
                (new Vector2(-16f, 2.5f), new Vector2(-18f, 11f)),
                (new Vector2(-18f, 11f), new Vector2(-24.5f, 14.5f)),
                (new Vector2(-15.5f, -7.5f), new Vector2(-6.5f, -2.5f)),
                (new Vector2(22f, -15f), new Vector2(14f, -8f)),
                (new Vector2(14f, -8f), new Vector2(16f, 4f)),
                (new Vector2(16f, 4f), new Vector2(17f, 12f)),
                (new Vector2(17f, 12f), new Vector2(6.5f, 8f)),
                (new Vector2(14f, -8f), new Vector2(6.5f, -3f)),
                (new Vector2(0f, 13.5f), new Vector2(0f, 32f)),
                (new Vector2(-14f, 14f), new Vector2(0f, 19f)),
                (new Vector2(14f, 12f), new Vector2(0f, 19f))
            };

            int aRes = td.alphamapResolution;
            float[,,] alpha = new float[aRes, aRes, 4];
            for (int z = 0; z < aRes; z++)
            {
                float wz = TerrainOrigin.z + (z / (float)(aRes - 1)) * TerrainSize.z;
                for (int x = 0; x < aRes; x++)
                {
                    float wx = TerrainOrigin.x + (x / (float)(aRes - 1)) * TerrainSize.x;
                    Vector2 p = new Vector2(wx, wz);

                    float wy = SampleWorldY(wx, wz);
                    float distRiver = Mathf.Abs(wz - RiverCenterZ(wx));

                    float minRoad = 999f;
                    for (int s = 0; s < roadSegs.Length; s++)
                    {
                        minRoad = Mathf.Min(minRoad, DistToSegment(p, roadSegs[s].a, roadSegs[s].b));
                    }

                    float roadW = Mathf.Clamp01(1f - Mathf.Max(0f, minRoad - 1.35f) / 1.15f);
                    float sandW = distRiver < 4.5f ? Mathf.Clamp01(1f - Mathf.Max(0f, distRiver - 2.6f) / 1.8f) : 0f;
                    float stoneW = wy > 2.6f ? Mathf.Clamp01((wy - 2.6f) / 3.5f) : 0f;

                    float grassW = Mathf.Max(0.05f, 1f - Mathf.Clamp01(roadW + sandW + stoneW));
                    float sum = grassW + roadW + sandW + stoneW;
                    alpha[z, x, 0] = grassW / sum;
                    alpha[z, x, 1] = roadW / sum;
                    alpha[z, x, 2] = sandW / sum;
                    alpha[z, x, 3] = stoneW / sum;
                }
            }
            td.SetAlphamaps(0, 0, alpha);
            EditorUtility.SetDirty(td);
            return td;
        }

        private static void BuildTerrainObject(Transform parent, TerrainData td)
        {
            var go = Terrain.CreateTerrainGameObject(td);
            go.name = "GreenValleyTerrain";
            go.transform.SetParent(parent, false);
            go.transform.position = TerrainOrigin;

            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0) go.layer = groundLayer;

            var t = go.GetComponent<Terrain>();
            t.drawTreesAndFoliage = false;
            t.shadowCastingMode = ShadowCastingMode.Off;
            t.heightmapPixelError = 10f;
            t.basemapDistance = 45f;
        }

        private static void BuildRiverSurface(Transform parent, Material waterMat)
        {
            // Curved ribbon mesh following RiverCenterZ so water spans cleanly across the valley bed!
            int segs = 42;
            float minX = -86f, maxX = 86f;
            float halfW = 3.2f;
            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[(segs + 1) * 2];
            var tris = new int[segs * 6];

            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float x = Mathf.Lerp(minX, maxX, t);
                float z = RiverCenterZ(x);
                verts[i * 2] = new Vector3(x, 0f, z - halfW);
                verts[i * 2 + 1] = new Vector3(x, 0f, z + halfW);
                uvs[i * 2] = new Vector2(t * 10f, 0f);
                uvs[i * 2 + 1] = new Vector2(t * 10f, 1f);

                if (i < segs)
                {
                    int b = i * 2;
                    int ti = i * 6;
                    tris[ti] = b; tris[ti + 1] = b + 1; tris[ti + 2] = b + 2;
                    tris[ti + 3] = b + 1; tris[ti + 4] = b + 3; tris[ti + 5] = b + 2;
                }
            }

            var mesh = new Mesh { name = "LP_GreenValleyRiver" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Mesh savedWaterMesh = LowPolyEnvFactory.SaveMeshAsset($"{MeshDir}/LP_GreenValleyRiver.asset", mesh);

            var riverGo = new GameObject("GreenValleyRiver");
            riverGo.transform.SetParent(parent, false);
            riverGo.transform.localPosition = new Vector3(0f, -0.46f, 0f);
            riverGo.AddComponent<MeshFilter>().sharedMesh = savedWaterMesh;
            var mr = riverGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = waterMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            riverGo.AddComponent<AmbientPropMotion>().Configure(AmbientPropMotion.MotionType.BobVertical, 1.5f, 0.03f);
        }

        private static void BuildBattleLaneBridgeAndPalisade(Transform parent, MaterialPalette m, MeshKit k)
        {
            var laneProps = new GameObject("BattleRoadLandmarks");
            laneProps.transform.SetParent(parent, false);

            // River bridge parapet rails & stone abutments flanking the playable lane at z = [-1.4, +2.6]
            foreach (float side in new[] { -6.15f, 6.15f })
            {
                LowPolyEnvFactory.AddChildPart(laneProps.transform, "BridgeAbutment", PrimitiveType.Cube, new Vector3(side, 0.35f, 0.6f), Vector3.zero, new Vector3(0.75f, 1.8f, 4.4f), m.StoneWall);
                LowPolyEnvFactory.AddChildPart(laneProps.transform, "BridgeRail", PrimitiveType.Cube, new Vector3(side, 1.32f, 0.6f), Vector3.zero, new Vector3(0.28f, 0.24f, 4.6f), m.WoodOak);
                LowPolyEnvFactory.AddChildPart(laneProps.transform, "BridgePost_S", PrimitiveType.Cube, new Vector3(side, 0.9f, -1.6f), Vector3.zero, new Vector3(0.42f, 1.9f, 0.42f), m.WoodDark);
                LowPolyEnvFactory.AddChildPart(laneProps.transform, "BridgePost_N", PrimitiveType.Cube, new Vector3(side, 0.9f, 2.8f), Vector3.zero, new Vector3(0.42f, 1.9f, 0.42f), m.WoodDark);
            }

            // Wooden lantern banners along lane outer curbs (visual only — zero interference with cannon/units)
            float[] postZ = { -11.5f, -6.5f, 7.2f };
            foreach (float z in postZ)
            {
                foreach (float side in new[] { -6.35f, 6.35f })
                {
                    LowPolyEnvFactory.AddChildPart(laneProps.transform, "RoadTorchPost", PrimitiveType.Cylinder, new Vector3(side, 1.15f, z), Vector3.zero, new Vector3(0.20f, 1.15f, 0.20f), m.WoodDark);
                    LowPolyEnvFactory.AddChildPart(laneProps.transform, "LanternGlow", PrimitiveType.Sphere, new Vector3(side, 2.38f, z), Vector3.zero, Vector3.one * 0.34f, m.EmberGlow);
                }
            }

            // Medieval Wooden Palisade backdrop framing behind EnemyBase (z = 14.6..15.2)
            for (int i = -9; i <= 9; i++)
            {
                float px = i * 1.05f;
                float h = 2.6f + (Mathf.Abs(i) % 2) * 0.45f;
                LowPolyEnvFactory.AddChildPart(laneProps.transform, $"PalisadeLog_{i}", PrimitiveType.Cylinder, new Vector3(px, h * 0.5f, 15.2f), Vector3.zero, new Vector3(0.48f, h * 0.5f, 0.48f), m.WoodDark);
            }
            foreach (float tx in new[] { -9.6f, 9.6f })
            {
                LowPolyEnvFactory.AddChildPart(laneProps.transform, "WatchTower", PrimitiveType.Cylinder, new Vector3(tx, 2.1f, 14.6f), Vector3.zero, new Vector3(2.1f, 2.1f, 2.1f), m.StoneWall);
                LowPolyEnvFactory.AddCustomMeshPart(laneProps.transform, "TowerRoof", k.Cone7, new Vector3(tx, 4.15f, 14.6f), Vector3.zero, new Vector3(2.6f, 1.9f, 2.6f), m.RoofTerracotta);
            }
        }

        private static void PopulateDesignedGreenValley(Transform parent, Dictionary<string, GameObject> prefabs)
        {
            var village = new GameObject("Village_And_Farms");
            village.transform.SetParent(parent, false);

            var nature = new GameObject("Trees_Rocks_Flowers");
            nature.transform.SetParent(parent, false);

            var mountains = new GameObject("Horizon_Mountains");
            mountains.transform.SetParent(parent, false);

            void Place(string key, Transform group, float wx, float wz, float rotY = 0f, float scale = 1f, float yOffset = 0f)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[key], group);
                float wy = SampleWorldY(wx, wz) + yOffset;
                inst.transform.position = new Vector3(wx, wy, wz);
                inst.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
                inst.transform.localScale = Vector3.one * scale;
            }

            void PlaceAtY(string key, Transform group, float wx, float wz, float fixedY, float rotY = 0f, Vector3? nonUniformScale = null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[key], group);
                inst.transform.position = new Vector3(wx, fixedY, wz);
                inst.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
                inst.transform.localScale = nonUniformScale ?? Vector3.one;
            }

            // --- WEST BANK: Farming & Windmill Village ---
            // Fixed bank-level Y (-0.28f) so bridge plank arch crowns proudly over water (-0.46f)
            PlaceAtY("Bridge", village.transform, -14.2f, RiverCenterZ(-14.2f), -0.28f, -11f, new Vector3(1.05f, 1.15f, 1.10f));
            Place("CottageGable", village.transform, -14.5f, -10.8f, 28f, 1.05f);
            Place("CottageAFrame", village.transform, -22.5f, -6.8f, 45f, 1.05f);
            Place("HayCart", village.transform, -10.8f, -6.8f, 35f, 1.0f);
            Place("BarrelStack", village.transform, -11.5f, -10.2f, 15f, 1.05f);
            Place("Campfire", village.transform, -18.5f, -8.2f, 0f, 1.0f);
            Place("Fence", village.transform, -10.5f, -13.2f, 0f, 1.0f);

            Place("FarmPlot", village.transform, -14.2f, 7.6f, 4f, 1.0f);
            Place("FarmPlot", village.transform, -21.8f, 7.2f, -6f, 0.95f);
            Place("Windmill", village.transform, -20.5f, 14.8f, 148f, 1.15f, -0.15f);
            Place("BarrelStack", village.transform, -17.2f, 12.8f, -30f, 1.0f);

            // --- EAST BANK: Riverside Hamlet & Market ---
            PlaceAtY("Bridge", village.transform, 14.2f, RiverCenterZ(14.2f), -0.28f, 11f, new Vector3(1.05f, 1.15f, 1.10f));
            Place("CottageAFrame", village.transform, 13.5f, -10.5f, -32f, 1.08f);
            Place("Campfire", village.transform, 9.6f, -7.8f, 20f, 1.0f);
            Place("HayCart", village.transform, 18.2f, -7.2f, -45f, 1.0f);
            Place("MarketStall", village.transform, 12.6f, 9.8f, -20f, 1.05f);
            Place("CottageGable", village.transform, 20.5f, 11.8f, -38f, 1.05f);
            Place("CottageAFrame", village.transform, 26.5f, 7.2f, -55f, 1.0f);
            Place("BarrelStack", village.transform, 15.6f, 11.5f, 10f, 1.05f);
            Place("Fence", village.transform, 11.5f, -13.0f, 0f, 1.0f);
            Place("Fence", village.transform, 20.8f, 1.0f, 14f, 1.0f);

            // --- HAND-DESIGNED TREES, BOULDERS, BUSHES & WILDFLOWERS ---
            // Framing West & East village edges (avoiding roads)
            (float x, float z, string key, float s)[] trees =
            {
                (-9.2f, -2.8f, "BroadleafTree", 0.95f), (-11.2f, 12.5f, "PineTree", 1.15f),
                (-20.5f, -13.5f, "PineTree", 1.10f), (-28.5f, -1.5f, "BroadleafTree", 1.2f),
                (-31.5f, 6.0f, "BlossomTree", 1.15f), (-32.0f, 18.5f, "PineTree", 1.25f),
                (-20.5f, 18.0f, "PineTree", 1.15f), (-13.5f, 16.5f, "BroadleafTree", 1.0f),
                (9.2f, -2.5f, "BlossomTree", 0.95f), (10.5f, 14.5f, "PineTree", 1.12f),
                (20.5f, -13.0f, "PineTree", 1.15f), (24.5f, -4.5f, "BroadleafTree", 1.15f),
                (29.5f, 13.5f, "PineTree", 1.25f), (34.0f, 4.0f, "BroadleafTree", 1.20f),
                (23.5f, 19.5f, "BlossomTree", 1.15f), (16.5f, 18.5f, "PineTree", 1.10f),
                // Northern ridge forest line behind factory
                (-16f, 24f, "PineTree", 1.35f), (-7f, 22f, "BroadleafTree", 1.20f),
                (7f, 22f, "PineTree", 1.25f), (16f, 24f, "PineTree", 1.35f),
                (-36f, 25f, "PineTree", 1.4f), (36f, 25f, "PineTree", 1.4f)
            };
            foreach (var tr in trees)
            {
                Place(tr.key, nature.transform, tr.x, tr.z, (Mathf.Abs(tr.x * 13f) % 360f), tr.s);
            }

            // Faceted Purple-Slate Boulders along riverbanks & village borders
            (float x, float z, float s)[] rocks =
            {
                (-8.5f, -1.5f, 1.1f), (-12.5f, 3.8f, 1.4f), (-21.0f, -2.0f, 1.7f),
                (-28.0f, 10.5f, 1.6f), (-10.2f, 10.2f, 1.0f), (8.4f, 6.2f, 1.2f),
                (12.2f, -1.2f, 1.5f), (21.5f, 4.8f, 1.6f), (25.5f, -9.8f, 1.4f),
                (9.0f, 15.8f, 1.3f), (-9.0f, 15.8f, 1.3f)
            };
            foreach (var rk in rocks)
            {
                Place("RockSlate", nature.transform, rk.x, rk.z, (rk.x * 29f) % 360f, rk.s);
            }

            // Hand-designed botanical clusters flanking cottages, river approaches, and roads (zero random placement)
            (float x, float z, string key, float ry, float sc)[] designedFlora =
            {
                // Village Plaza & Cottage Borders
                (-12.2f, -11.5f, "Flowers", 15f, 1.1f), (-16.8f, -10.5f, "Bush", 40f, 1.05f),
                (-19.5f, -5.0f, "Flowers", 70f, 1.15f), (-24.5f, -8.5f, "Grass", 10f, 1.2f),
                (-8.6f, -10.2f, "Flowers", 120f, 1.05f), (-3.2f, -16.8f, "Flowers", 25f, 1.15f),
                (3.4f, -16.8f, "Flowers", 65f, 1.15f), (11.2f, -11.2f, "Flowers", 90f, 1.1f),
                (16.2f, -9.8f, "Bush", 130f, 1.05f), (19.5f, -5.8f, "Grass", 45f, 1.15f),
                // West & East Wooden Bridge Approaches
                (-12.5f, -4.6f, "Bush", 20f, 1.1f), (-15.8f, -0.4f, "Grass", 80f, 1.2f),
                (-12.4f, 0.2f, "Flowers", 140f, 1.1f), (12.4f, 1.2f, "Bush", 55f, 1.1f),
                (16.0f, 5.8f, "Grass", 110f, 1.2f), (12.4f, 6.2f, "Flowers", 15f, 1.1f),
                // Farm & Windmill Overlook Perimeter
                (-11.4f, 6.8f, "Bush", 85f, 1.05f), (-17.5f, 9.8f, "Flowers", 35f, 1.15f),
                (-24.2f, 12.8f, "Grass", 150f, 1.25f), (-23.2f, 17.0f, "Bush", 190f, 1.1f),
                (-15.5f, 15.2f, "Flowers", 210f, 1.15f),
                // East Market & Hamlet Hedges
                (10.2f, 11.4f, "Flowers", 45f, 1.15f), (15.2f, 8.2f, "Bush", 170f, 1.0f),
                (22.6f, 13.8f, "Flowers", 95f, 1.1f), (25.0f, 9.4f, "Grass", 200f, 1.2f),
                (18.0f, 16.5f, "Bush", 240f, 1.1f),
                // Northern Frontier Gateway Borders (Framing the road toward Dark Forest)
                (-5.6f, 19.2f, "Bush", 30f, 1.15f), (5.6f, 19.2f, "Bush", 115f, 1.15f),
                (-5.4f, 22.8f, "Flowers", 60f, 1.15f), (5.4f, 22.8f, "Flowers", 140f, 1.15f),
                (-6.2f, 27.5f, "Grass", 80f, 1.25f), (6.2f, 27.5f, "Grass", 160f, 1.25f),
                (-9.5f, 25.0f, "PineTree", 20f, 1.15f), (9.5f, 25.0f, "PineTree", 75f, 1.15f)
            };
            foreach (var f in designedFlora)
            {
                Place(f.key, nature.transform, f.x, f.z, f.ry, f.sc);
            }

            // --- HORIZON LOW-POLY MOUNTAINS RING ---
            (float x, float z, float sx, float sy, float sz)[] peaks =
            {
                (-56f, 26f, 18f, 20f, 16f), (-42f, 40f, 20f, 30f, 18f), (-26f, 46f, 24f, 36f, 20f),
                (-9f, 50f, 22f, 28f, 19f), (9f, 49f, 25f, 38f, 21f), (27f, 45f, 21f, 31f, 18f),
                (44f, 38f, 20f, 25f, 17f), (57f, 24f, 18f, 21f, 16f),
                (-34f, 34f, 14f, 16f, 14f), (0f, 42f, 17f, 21f, 15f), (34f, 33f, 15f, 18f, 14f),
                (-50f, 6f, 16f, 17f, 15f), (-48f, -14f, 15f, 14f, 14f),
                (50f, 4f, 16f, 17f, 15f), (48f, -14f, 15f, 14f, 14f)
            };
            foreach (var pk in peaks)
            {
                PlaceAtY("Mountain", mountains.transform, pk.x, pk.z, SampleWorldY(pk.x, pk.z) - 1.5f, (pk.x * 17f) % 360f, new Vector3(pk.sx, pk.sy, pk.sz));
            }
        }

        private static void EnableGpuInstancingAndOptimizeTextures()
        {
            foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (mat != null && !mat.enableInstancing)
                {
                    mat.enableInstancing = true;
                    EditorUtility.SetDirty(mat);
                }
            }

            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Environments/Terrain" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                if (imp != null && (imp.maxTextureSize > 256 || imp.textureCompression == TextureImporterCompression.Uncompressed))
                {
                    imp.maxTextureSize = 256;
                    imp.textureCompression = TextureImporterCompression.Compressed;
                    imp.SaveAndReimport();
                }
            }
        }

        private static void ConfigureRenderPipelineAndPostFX()
        {
            int pcIdx = Array.IndexOf(QualitySettings.names, "PC");
            if (pcIdx >= 0) QualitySettings.SetQualityLevel(pcIdx, true);

            var pcAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if (pcAsset != null)
            {
                pcAsset.shadowDistance = 120f;
                pcAsset.msaaSampleCount = 4;
                EditorUtility.SetDirty(pcAsset);
            }

            var sun = UnityEngine.Object.FindFirstObjectByType<Light>();
            if (sun != null && sun.type == LightType.Directional)
            {
                sun.color = new Color(1f, 0.95f, 0.84f);
                sun.intensity = 1.55f;
                sun.transform.rotation = Quaternion.Euler(46f, -34f, 0f);
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.88f;
                EditorUtility.SetDirty(sun);
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.78f, 0.94f);
            RenderSettings.ambientEquatorColor = new Color(0.54f, 0.62f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.30f, 0.22f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.73f, 0.88f, 0.96f);
            RenderSettings.fogDensity = 0.0036f;

            // Create / configure URP Post-Processing Volume
            string volPath = "Assets/Environments/GreenValley_VolumeProfile.asset";
            LowPolyEnvFactory.EnsureFolder("Assets/Environments");
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(volPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, volPath);
            }

            if (!profile.TryGet<Bloom>(out var bloom)) bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true; bloom.threshold.value = 0.98f;
            bloom.intensity.overrideState = true; bloom.intensity.value = 0.20f;
            bloom.scatter.overrideState = true; bloom.scatter.value = 0.55f;
            if (profile.TryGet<Tonemapping>(out _)) profile.Remove<Tonemapping>();
            if (profile.TryGet<ColorAdjustments>(out _)) profile.Remove<ColorAdjustments>();

            EditorUtility.SetDirty(profile);

            var volGo = GameObject.Find("GreenValleyPostVolume");
            if (volGo == null) volGo = new GameObject("GreenValleyPostVolume");
            var vol = volGo.GetComponent<Volume>() ?? volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
            EditorUtility.SetDirty(volGo);

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.backgroundColor = new Color(0.68f, 0.86f, 0.96f);
                var uac = cam.GetComponent<UniversalAdditionalCameraData>() ?? cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                uac.renderPostProcessing = true;
                uac.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                EditorUtility.SetDirty(cam.gameObject);
            }
        }

    }
}

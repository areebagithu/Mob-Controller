using TMPro;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Dynamically constructs the selected level (Levels 1-5 from Assignment 2) from LevelData ScriptableObjects,
    /// including framed gate pillars, restoration patches with tree sprouts, and obstacle blockers.
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        [Header("Level Assets (1..5)")]
        [SerializeField] private LevelData[] levels;

        [Header("Scene & Config References")]
        [SerializeField] private EcoSwarmConfig config;
        [SerializeField] private UpgradeData restorationUpgrade;
        [SerializeField] private ObjectPool friendlyPool;
        [SerializeField] private ObjectPool rockPool;
        [SerializeField] private ObjectPool waterPool;
        [SerializeField] private ObjectPool vinePool;
        [SerializeField] private ObjectPool enemyPool;
        [SerializeField] private CrowdFormationManager crowdManager;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private FeedbackManager feedbackManager;
        [SerializeField] private EnemyBase enemyBase;
        [SerializeField] private Renderer groundRenderer;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Light directionalLight;

        [Header("Materials & Font")]
        [SerializeField] private Material multGateMat;
        [SerializeField] private Material addGateMat;
        [SerializeField] private Material restoreGateMat;
        [SerializeField] private Material patchMat;
        [SerializeField] private Material trunkMat;
        [SerializeField] private Material leafMat;
        [SerializeField] private Material blockerMat;
        [SerializeField] private Material weakRockMat;
        [SerializeField] private Material sludgeMat;
        [SerializeField] private Material gateFrameMat;
        [SerializeField] private Material stoneWallMat;
        [SerializeField] private Material riverFordMat;
        [SerializeField] private Material bannerRedMat;
        [SerializeField] private TMP_FontAsset labelFont;

        [Header("Dynamic Containers & Stage Backdrops")]
        [SerializeField] private Transform dynamicLevelRoot;
        [SerializeField] private GameObject backdropGreenValley;
        [SerializeField] private GameObject backdropPastelCourtyard;
        [SerializeField] private GameObject backdropRiverbank;
        [SerializeField] private GameObject backdropIndustrial;
        [SerializeField] private GameObject backdropCitadel;

        public LevelData ActiveLevel { get; private set; }
        public int TotalLevels => levels != null ? levels.Length : 0;

        private void Awake()
        {
            if (levels == null || levels.Length == 0) return;

            GameSession.TotalLevels = levels.Length;
            SaveSystem.EnsureLevelCapacity(levels.Length);

            int index = Mathf.Clamp(GameSession.SelectedLevelIndex, 1, levels.Length);
            ActiveLevel = levels[index - 1];
            BuildLevel(ActiveLevel);
        }

        private void BuildLevel(LevelData level)
        {
            if (level == null) return;

            ApplyStageAtmosphere(level);
            if (enemyBase != null) enemyBase.ConfigureFromLevel(level);

            if (dynamicLevelRoot == null)
            {
                dynamicLevelRoot = new GameObject("DynamicLevelLayout").transform;
            }

            for (int i = dynamicLevelRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(dynamicLevelRoot.GetChild(i).gameObject);
            }

            BlockerObstacle bridgeBlocker = null;
            for (int i = 0; i < level.blockers.Count; i++)
            {
                var spec = level.blockers[i];
                var blocker = CreateBlocker(spec, dynamicLevelRoot);
                if (spec.openedByRestore) bridgeBlocker = blocker;
            }

            for (int i = 0; i < level.multiplierGates.Count; i++)
            {
                CreateMultiplierGate(level.multiplierGates[i], dynamicLevelRoot);
            }

            for (int i = 0; i < level.restorationGates.Count; i++)
            {
                var rSpec = level.restorationGates[i];
                CreateRestorationGate(rSpec, i + 1, dynamicLevelRoot, rSpec.opensBridgeBlocker ? bridgeBlocker : null);
            }

            for (int i = 0; i < level.soldierPickups.Count; i++)
            {
                CreateSoldierPickup(level.soldierPickups[i], dynamicLevelRoot);
            }
            for (int i = 0; i < level.energyPickups.Count; i++)
            {
                CreateEnergyPickup(level.energyPickups[i], dynamicLevelRoot);
            }

            var motes = new GameObject("AmbientMotes");
            motes.transform.SetParent(dynamicLevelRoot, false);
            motes.transform.position = new Vector3(0f, 2.2f, 1f);
            motes.AddComponent<AmbientMotes>().Build(level.levelIndex, leafMat);

            if (level.pipes != null)
            {
                for (int i = 0; i < level.pipes.Count; i++)
                {
                    CreatePipe(level.pipes[i], dynamicLevelRoot);
                }
            }

            if (level.hazards != null)
            {
                for (int i = 0; i < level.hazards.Count; i++)
                {
                    CreateHazard(level.hazards[i], dynamicLevelRoot);
                }
            }

            if (level.enableTwinOutposts)
            {
                CreateTwinOutpost(-2.75f, level, dynamicLevelRoot, "EnemyOutpost_Left");
                CreateTwinOutpost(2.75f, level, dynamicLevelRoot, "EnemyOutpost_Right");
            }
        }

        private void CreateTwinOutpost(float xPos, LevelData level, Transform parent, string outpostName)
        {
            if (enemyPool == null)
            {
                var poolGo = GameObject.Find("EnemyPool");
                if (poolGo != null) enemyPool = poolGo.GetComponent<ObjectPool>();
            }

            var root = new GameObject(outpostName);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(xPos, 0f, level.outpostZ);

            var outpost = root.AddComponent<EnemyOutpost>();
            Material bodyMat = bannerRedMat != null ? bannerRedMat : blockerMat;
            Material roofMat = stoneWallMat != null ? stoneWallMat : gateFrameMat;
            Material accentMat = gateFrameMat != null ? gateFrameMat : trunkMat;
            outpost.Configure(
                level.outpostMaxHP,
                level.outpostSpawnInterval,
                level.outpostWaveSize,
                config,
                enemyPool,
                gameManager,
                feedbackManager,
                enemyBase,
                bodyMat,
                roofMat,
                accentMat,
                labelFont);
        }

        private void ApplyStageAtmosphere(LevelData level)
        {
            if (groundRenderer != null) MaterialTintUtility.SetColor(groundRenderer, level.groundColor);
            if (mainCamera != null) mainCamera.backgroundColor = level.skyColor;

            if (directionalLight == null) directionalLight = FindFirstObjectByType<Light>();
            if (directionalLight != null && level.sunColor.a > 0.01f)
            {
                directionalLight.color = level.sunColor;
                if (level.sunIntensity > 0.05f) directionalLight.intensity = level.sunIntensity;
            }

            if (level.ambientTint.a > 0.01f)
            {
                RenderSettings.ambientLight = level.ambientTint;
            }

            if (level.fogDensity > 0.0001f)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = level.fogColor.a > 0.01f ? level.fogColor : level.skyColor;
                RenderSettings.fogDensity = level.fogDensity;
            }
            else
            {
                RenderSettings.fog = false;
            }

            if (level.curbBorderColor.a > 0.01f)
            {
                TintEnvironmentObject("Environment/Border_Left", level.curbBorderColor);
                TintEnvironmentObject("Environment/Border_Right", level.curbBorderColor);
            }

            SwitchStageBackdrop(level.levelIndex);
        }

        private void SwitchStageBackdrop(int levelIndex)
        {
            if (backdropGreenValley != null) backdropGreenValley.SetActive(levelIndex <= 1 || (levelIndex == 2 && backdropPastelCourtyard == null));
            if (backdropPastelCourtyard != null) backdropPastelCourtyard.SetActive(levelIndex == 2);
            if (backdropRiverbank != null) backdropRiverbank.SetActive(levelIndex == 3);
            if (backdropIndustrial != null) backdropIndustrial.SetActive(levelIndex == 4);
            if (backdropCitadel != null) backdropCitadel.SetActive(levelIndex >= 5);
        }

        private static void TintEnvironmentObject(string hierarchyPath, Color color)
        {
            GameObject go = GameObject.Find(hierarchyPath);
            if (go != null && go.TryGetComponent<Renderer>(out var rend))
            {
                MaterialTintUtility.SetColor(rend, color);
            }
        }

        private BlockerObstacle CreateBlocker(LevelData.BlockerSpec spec, Transform parent)
        {
            var root = new GameObject(string.IsNullOrEmpty(spec.blockerName) ? "Blocker" : spec.blockerName);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(spec.x, 0.7f, spec.z);
            ApplyLayerIfExists(root, "Obstacle");

            Vector3 colSize = new Vector3(spec.width, 1.4f, Mathf.Max(0.6f, spec.depth));
            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = colSize;

            var rb = root.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = !spec.isMoving;

            Material woodMat = trunkMat != null ? trunkMat : blockerMat;
            Material stoneMat = stoneWallMat != null ? stoneWallMat : blockerMat;
            Material waterMat = riverFordMat != null ? riverFordMat : multGateMat;
            Material spikeMat = gateFrameMat != null ? gateFrameMat : woodMat;
            Material redMat = bannerRedMat != null ? bannerRedMat : blockerMat;

            GameObject brokenBridgeVis = null;
            GameObject repairedBridgeVis = null;

            switch (spec.category)
            {
                case BlockerObstacle.ObstacleCategory.SmallPollutionObstacle:
                    var sludge = CreateVisualPrim(PrimitiveType.Cylinder, "SludgeMound", root.transform, new Vector3(0f, -0.35f, 0f), Vector3.zero, new Vector3(spec.width, 0.45f, spec.depth), sludgeMat != null ? sludgeMat : blockerMat);
                    break;

                case BlockerObstacle.ObstacleCategory.WeakRockObstacle:
                    CreateVisualPrim(PrimitiveType.Cube, "WeakRock", root.transform, Vector3.zero, Vector3.zero, new Vector3(spec.width, 1.25f, spec.depth), weakRockMat != null ? weakRockMat : stoneMat);
                    break;

                case BlockerObstacle.ObstacleCategory.LargeRock:
                    CreateVisualPrim(PrimitiveType.Sphere, "Boulder_Main", root.transform, new Vector3(0f, 0.05f, 0f), new Vector3(12f, 25f, 0f), new Vector3(spec.width * 0.92f, 1.55f, spec.depth * 1.1f), stoneMat);
                    CreateVisualPrim(PrimitiveType.Sphere, "Boulder_Side", root.transform, new Vector3(-spec.width * 0.30f, -0.15f, 0.12f), Vector3.zero, new Vector3(spec.width * 0.55f, 1.1f, spec.depth * 0.85f), weakRockMat != null ? weakRockMat : stoneMat);
                    break;

                case BlockerObstacle.ObstacleCategory.WoodenBarricade:
                    for (int row = 0; row < 3; row++)
                    {
                        CreateVisualPrim(PrimitiveType.Cylinder, $"Log_{row}", root.transform, new Vector3(0f, -0.32f + row * 0.42f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.36f, spec.width * 0.48f, 0.36f), woodMat);
                    }
                    CreateVisualPrim(PrimitiveType.Cube, "Brace_L", root.transform, new Vector3(-spec.width * 0.32f, 0.1f, -0.15f), new Vector3(20f, 0f, 0f), new Vector3(0.20f, 1.35f, 0.18f), spikeMat);
                    CreateVisualPrim(PrimitiveType.Cube, "Brace_R", root.transform, new Vector3(spec.width * 0.32f, 0.1f, -0.15f), new Vector3(20f, 0f, 0f), new Vector3(0.20f, 1.35f, 0.18f), spikeMat);
                    break;

                case BlockerObstacle.ObstacleCategory.DestructibleCrateBarricade:
                    CreateVisualPrim(PrimitiveType.Cube, "Crate_1", root.transform, new Vector3(-0.42f, -0.15f, 0f), new Vector3(0f, 14f, 0f), new Vector3(0.85f, 0.85f, 0.85f), woodMat);
                    CreateVisualPrim(PrimitiveType.Cube, "Crate_2", root.transform, new Vector3(0.45f, -0.15f, 0.08f), new Vector3(0f, -18f, 0f), new Vector3(0.80f, 0.80f, 0.80f), woodMat);
                    CreateVisualPrim(PrimitiveType.Cylinder, "Keg_Top", root.transform, new Vector3(0f, 0.55f, 0f), Vector3.zero, new Vector3(0.62f, 0.38f, 0.62f), spikeMat);
                    break;

                case BlockerObstacle.ObstacleCategory.StoneWall:
                    CreateVisualPrim(PrimitiveType.Cube, "WallBase", root.transform, Vector3.zero, Vector3.zero, new Vector3(spec.width, 1.5f, spec.depth), stoneMat);
                    for (int m = -1; m <= 1; m++)
                    {
                        CreateVisualPrim(PrimitiveType.Cube, $"Merlon_{m}", root.transform, new Vector3(m * (spec.width * 0.32f), 0.92f, 0f), Vector3.zero, new Vector3(spec.width * 0.22f, 0.36f, spec.depth * 0.95f), stoneMat);
                    }
                    CreateVisualPrim(PrimitiveType.Cube, "BannerL", root.transform, new Vector3(-spec.width * 0.26f, 0.2f, -spec.depth * 0.54f), Vector3.zero, new Vector3(0.32f, 0.85f, 0.06f), multGateMat);
                    CreateVisualPrim(PrimitiveType.Cube, "BannerR", root.transform, new Vector3(spec.width * 0.26f, 0.2f, -spec.depth * 0.54f), Vector3.zero, new Vector3(0.32f, 0.85f, 0.06f), multGateMat);
                    break;

                case BlockerObstacle.ObstacleCategory.BrokenBridge:
                    brokenBridgeVis = new GameObject("BrokenBridgeVisuals");
                    brokenBridgeVis.transform.SetParent(root.transform, false);
                    CreateVisualPrim(PrimitiveType.Cube, "RavineWater", brokenBridgeVis.transform, new Vector3(0f, -0.60f, 0f), Vector3.zero, new Vector3(spec.width, 0.14f, spec.depth * 1.15f), waterMat);
                    CreateVisualPrim(PrimitiveType.Cube, "Stub_S", brokenBridgeVis.transform, new Vector3(0f, -0.40f, -spec.depth * 0.42f), new Vector3(10f, 0f, 0f), new Vector3(spec.width * 0.9f, 0.18f, spec.depth * 0.35f), woodMat);
                    CreateVisualPrim(PrimitiveType.Cube, "Stub_N", brokenBridgeVis.transform, new Vector3(0f, -0.40f, spec.depth * 0.42f), new Vector3(-10f, 0f, 0f), new Vector3(spec.width * 0.9f, 0.18f, spec.depth * 0.35f), woodMat);

                    repairedBridgeVis = new GameObject("RepairedBridgeVisuals");
                    repairedBridgeVis.transform.SetParent(root.transform, false);
                    CreateVisualPrim(PrimitiveType.Cube, "WalkDeck", repairedBridgeVis.transform, new Vector3(0f, -0.46f, 0f), Vector3.zero, new Vector3(spec.width * 0.95f, 0.22f, spec.depth * 1.15f), woodMat);
                    CreateVisualPrim(PrimitiveType.Cube, "Rail_L", repairedBridgeVis.transform, new Vector3(-spec.width * 0.46f, -0.10f, 0f), Vector3.zero, new Vector3(0.14f, 0.55f, spec.depth * 1.15f), spikeMat);
                    CreateVisualPrim(PrimitiveType.Cube, "Rail_R", repairedBridgeVis.transform, new Vector3(spec.width * 0.46f, -0.10f, 0f), Vector3.zero, new Vector3(0.14f, 0.55f, spec.depth * 1.15f), spikeMat);
                    break;

                case BlockerObstacle.ObstacleCategory.RiverCrossing:
                    var stream = CreateVisualPrim(PrimitiveType.Cube, "FordStream", root.transform, new Vector3(0f, -0.60f, 0f), Vector3.zero, new Vector3(spec.width, 0.16f, spec.depth), waterMat);
                    stream.AddComponent<AmbientPropMotion>().Configure(AmbientPropMotion.MotionType.BobVertical, 2.2f, 0.025f);
                    for (int s = -1; s <= 1; s++)
                    {
                        CreateVisualPrim(PrimitiveType.Cylinder, $"SteppingStone_{s}", root.transform, new Vector3(s * (spec.width * 0.26f), -0.50f, (s % 2) * 0.25f), Vector3.zero, new Vector3(0.58f, 0.14f, 0.52f), stoneMat);
                    }
                    break;

                case BlockerObstacle.ObstacleCategory.SpikedBarrier:
                    CreateVisualPrim(PrimitiveType.Cylinder, "CrossBeam", root.transform, new Vector3(0f, -0.22f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.24f, spec.width * 0.48f, 0.24f), woodMat);
                    for (int sp = -2; sp <= 2; sp++)
                    {
                        CreateVisualPrim(PrimitiveType.Cylinder, $"Spike_{sp}", root.transform, new Vector3(sp * (spec.width * 0.20f), 0.12f, -0.05f), new Vector3(-42f, 0f, 0f), new Vector3(0.16f, 0.85f, 0.16f), spikeMat);
                    }
                    break;

                case BlockerObstacle.ObstacleCategory.EnemyDefensiveStructure:
                    CreateVisualPrim(PrimitiveType.Cube, "TowerLogs", root.transform, new Vector3(0f, 0.35f, 0f), Vector3.zero, new Vector3(spec.width * 0.85f, 2.1f, spec.depth * 0.85f), woodMat);
                    CreateVisualPrim(PrimitiveType.Cube, "TowerDeck", root.transform, new Vector3(0f, 1.50f, 0f), Vector3.zero, new Vector3(spec.width * 0.96f, 0.25f, spec.depth * 0.96f), spikeMat);
                    CreateVisualPrim(PrimitiveType.Cube, "WarBanner", root.transform, new Vector3(0f, 0.75f, -spec.depth * 0.46f), Vector3.zero, new Vector3(0.55f, 1.0f, 0.08f), redMat);
                    break;

                case BlockerObstacle.ObstacleCategory.EnemyBlock:
                    Material crimsonBlock = RuntimeMaterials.Get(new Color(0.86f, 0.14f, 0.20f), redMat, 0.22f);
                    Material darkTrim = RuntimeMaterials.Get(new Color(0.45f, 0.06f, 0.10f), redMat, 0.15f);
                    CreateVisualPrim(PrimitiveType.Cube, "EnemyBlockBody", root.transform, new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(spec.width, 1.38f, spec.depth), crimsonBlock);
                    CreateVisualPrim(PrimitiveType.Cube, "EnemyBlockBase", root.transform, new Vector3(0f, -0.58f, 0f), Vector3.zero, new Vector3(spec.width * 1.05f, 0.16f, spec.depth * 1.05f), darkTrim);
                    break;

                default:
                    var solid = CreateVisualPrim(PrimitiveType.Cube, "Visual", root.transform, Vector3.zero, Vector3.zero, new Vector3(spec.width, 1.3f, spec.depth), blockerMat);
                    CreateVisualPrim(PrimitiveType.Cube, "TopCap", root.transform, new Vector3(0f, 0.70f, 0f), Vector3.zero, new Vector3(spec.width * 0.96f, 0.14f, spec.depth * 0.96f), spikeMat);
                    break;
            }

            TMP_Text statusTmp = null;
            if (spec.category != BlockerObstacle.ObstacleCategory.SolidBarrier)
            {
                var lblObj = new GameObject("StatusLabel");
                lblObj.transform.SetParent(root.transform, false);
                float labelY = spec.category == BlockerObstacle.ObstacleCategory.EnemyDefensiveStructure ? 2.15f : (spec.category == BlockerObstacle.ObstacleCategory.EnemyBlock ? 0.35f : 1.05f);
                float labelZ = spec.category == BlockerObstacle.ObstacleCategory.EnemyBlock ? -(spec.depth * 0.54f) : -0.15f;
                lblObj.transform.localPosition = new Vector3(0f, labelY, labelZ);
                lblObj.transform.localRotation = Quaternion.Euler(spec.category == BlockerObstacle.ObstacleCategory.EnemyBlock ? 18f : 34f, 0f, 0f);
                statusTmp = lblObj.AddComponent<TextMeshPro>();
                if (labelFont != null) statusTmp.font = labelFont;
                statusTmp.fontSize = spec.category == BlockerObstacle.ObstacleCategory.EnemyBlock ? 6.8f : 3.2f;
                statusTmp.fontStyle = FontStyles.Bold;
                statusTmp.alignment = TextAlignmentOptions.Center;
                if (spec.category == BlockerObstacle.ObstacleCategory.EnemyBlock)
                {
                    statusTmp.outlineWidth = 0.22f;
                    statusTmp.outlineColor = new Color32(36, 4, 8, 245);
                }
                statusTmp.color = spec.category switch
                {
                    BlockerObstacle.ObstacleCategory.RiverCrossing => new Color(0.28f, 0.92f, 1f),
                    BlockerObstacle.ObstacleCategory.BrokenBridge => new Color(1f, 0.78f, 0.25f),
                    BlockerObstacle.ObstacleCategory.SpikedBarrier => new Color(1f, 0.42f, 0.32f),
                    BlockerObstacle.ObstacleCategory.EnemyDefensiveStructure => new Color(1f, 0.35f, 0.35f),
                    BlockerObstacle.ObstacleCategory.StoneWall => new Color(1f, 0.88f, 0.35f),
                    _ => Color.white
                };
                statusTmp.GetComponent<RectTransform>().sizeDelta = new Vector2(3.8f, 1.4f);
            }

            int defaultHp = spec.category switch
            {
                BlockerObstacle.ObstacleCategory.WeakRockObstacle => 3,
                BlockerObstacle.ObstacleCategory.WoodenBarricade => 5,
                BlockerObstacle.ObstacleCategory.DestructibleCrateBarricade => 4,
                BlockerObstacle.ObstacleCategory.LargeRock => 8,
                BlockerObstacle.ObstacleCategory.StoneWall => 6,
                BlockerObstacle.ObstacleCategory.BrokenBridge => 4,
                BlockerObstacle.ObstacleCategory.SpikedBarrier => 6,
                BlockerObstacle.ObstacleCategory.EnemyDefensiveStructure => 10,
                _ => 3
            };
            int resolvedHp = spec.maxHealth > 0 ? spec.maxHealth : defaultHp;

            var obstacle = root.AddComponent<BlockerObstacle>();
            if (brokenBridgeVis != null || repairedBridgeVis != null)
            {
                obstacle.BindBridgeVisuals(brokenBridgeVis, repairedBridgeVis);
            }
            obstacle.Configure(spec.isMoving, spec.moveSpeed, spec.moveRange, gameManager, feedbackManager, spec.category, resolvedHp, statusTmp, spec.requiredCrowdSize, crowdManager);
            if (spec.openedByRestore) obstacle.LockUntilRestored();
            return obstacle;
        }

        private GameObject CreateVisualPrim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            Destroy(go.GetComponent<Collider>());
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private void CreateMultiplierGate(LevelData.GateSpec spec, Transform parent)
        {
            var root = new GameObject(string.IsNullOrEmpty(spec.labelName) ? "MultiplierGate" : spec.labelName);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(spec.x, 0.8f, spec.z);
            ApplyLayerIfExists(root, "GateTrigger");

            Vector3 boxSize = new Vector3(2.9f, 1.5f, 0.30f);
            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = boxSize;

            var rb = root.AddComponent<Rigidbody>();
            rb.useGravity = false;

            var vis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            vis.name = "Visual";
            vis.transform.SetParent(root.transform, false);
            vis.transform.localScale = boxSize;
            Destroy(vis.GetComponent<Collider>());
            Material mat = spec.operation == MultiplierGate.GateOperation.Multiply ? multGateMat : addGateMat;
            if (mat != null) vis.GetComponent<Renderer>().sharedMaterial = mat;

            CreateNatureGateFrame(root.transform, boxSize.x, boxSize.y, false);

            var labelObj = new GameObject("Label");
            labelObj.transform.SetParent(root.transform, false);
            labelObj.transform.localPosition = new Vector3(0f, 0.18f, -0.26f);
            labelObj.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);
            var tmp = labelObj.AddComponent<TextMeshPro>();
            if (labelFont != null) tmp.font = labelFont;
            tmp.fontSize = 8.2f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.outlineWidth = 0.18f;
            tmp.outlineColor = new Color32(12, 24, 34, 235);
            tmp.GetComponent<RectTransform>().sizeDelta = new Vector2(4f, 2f);

            // Subtle holographic threshold strip flush on the lane under the gate
            CreateVisualPrim(PrimitiveType.Cube, "ThresholdStrip", root.transform, new Vector3(0f, -boxSize.y * 0.5f + 0.02f, 0f), Vector3.zero, new Vector3(boxSize.x, 0.04f, 0.22f), mat);

            var gate = root.AddComponent<MultiplierGate>();
            SetPrivateField(gate, "labelText", tmp);
            SetPrivateField(gate, "gateRenderer", vis.GetComponent<Renderer>());
            gate.Configure(spec.operation, spec.value, spec.isMoving, spec.moveSpeed, spec.moveRange, config, friendlyPool, gameManager, feedbackManager);
        }

        private void CreateRestorationGate(LevelData.RestoreSpec spec, int idx, Transform parent, BlockerObstacle bridgeBlocker)
        {
            var patchObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            patchObj.name = $"PollutedPatch_{idx}";
            patchObj.transform.SetParent(parent, false);
            patchObj.transform.position = new Vector3(spec.patchX, 0.04f, spec.patchZ);
            patchObj.transform.localScale = new Vector3(3.5f, 0.08f, 4.1f);
            Destroy(patchObj.GetComponent<Collider>());
            Renderer patchRend = patchObj.GetComponent<Renderer>();
            if (patchMat != null) patchRend.sharedMaterial = patchMat;

            Transform[] sprouts = new Transform[4];
            Vector3[] offsets =
            {
                new Vector3(-1.05f, 0.04f, 0.9f),
                new Vector3(1.05f, 0.04f, 0.9f),
                new Vector3(-0.9f, 0.04f, 1.85f),
                new Vector3(0.9f, 0.04f, 1.85f)
            };
            for (int i = 0; i < 4; i++)
            {
                var tree = new GameObject($"Sprout_{idx}_{i + 1}");
                tree.transform.SetParent(parent, false);
                tree.transform.position = new Vector3(spec.patchX, 0.04f, spec.patchZ) + offsets[i];

                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.transform.SetParent(tree.transform, false);
                trunk.transform.localPosition = new Vector3(0f, 0.35f, 0f);
                trunk.transform.localScale = new Vector3(0.18f, 0.36f, 0.18f);
                Destroy(trunk.GetComponent<Collider>());
                if (trunkMat != null) trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;

                var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                crown.transform.SetParent(tree.transform, false);
                crown.transform.localPosition = new Vector3(0f, 0.88f, 0f);
                crown.transform.localScale = new Vector3(0.82f, 0.82f, 0.82f);
                Destroy(crown.GetComponent<Collider>());
                if (leafMat != null) crown.GetComponent<Renderer>().sharedMaterial = leafMat;

                sprouts[i] = tree.transform;
            }

            var root = new GameObject($"Gate_Restore_{idx}");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(spec.gateX, 0.8f, spec.gateZ);
            ApplyLayerIfExists(root, "GateTrigger");

            Vector3 boxSize = new Vector3(2.8f, 1.5f, 0.30f);
            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = boxSize;

            var rb = root.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;

            var vis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            vis.name = "Visual";
            vis.transform.SetParent(root.transform, false);
            vis.transform.localScale = boxSize;
            Destroy(vis.GetComponent<Collider>());
            if (restoreGateMat != null) vis.GetComponent<Renderer>().sharedMaterial = restoreGateMat;

            CreateNatureGateFrame(root.transform, boxSize.x, boxSize.y, true);

            var labelObj = new GameObject("Label");
            labelObj.transform.SetParent(root.transform, false);
            labelObj.transform.localPosition = new Vector3(0f, 0.18f, -0.26f);
            labelObj.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);
            var tmp = labelObj.AddComponent<TextMeshPro>();
            if (labelFont != null) tmp.font = labelFont;
            tmp.fontSize = 4.6f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.outlineWidth = 0.18f;
            tmp.outlineColor = new Color32(10, 32, 18, 235);
            tmp.GetComponent<RectTransform>().sizeDelta = new Vector2(4f, 2.2f);

            CreateVisualPrim(PrimitiveType.Cube, "ThresholdStrip", root.transform, new Vector3(0f, -boxSize.y * 0.5f + 0.02f, 0f), Vector3.zero, new Vector3(boxSize.x, 0.04f, 0.22f), restoreGateMat);

            var gate = root.AddComponent<RestorationGate>();
            SetPrivateField(gate, "labelText", tmp);
            SetPrivateField(gate, "gateRenderer", vis.GetComponent<Renderer>());
            gate.Configure(config, restorationUpgrade, gameManager, feedbackManager, enemyBase, bridgeBlocker, patchRend, sprouts);
        }

        private void CreateNatureGateFrame(Transform parent, float width, float height, bool isRestoreGate)
        {
            float halfW = width * 0.5f + 0.10f;
            Material woodMat = trunkMat != null ? trunkMat : gateFrameMat;
            Material canopyMat = leafMat != null ? leafMat : gateFrameMat;

            // Wooden gate posts, metallic cap collars & timber lintel
            CreateFramePiece("Post_L", parent, new Vector3(-halfW, 0f, 0f), new Vector3(0.24f, height + 0.22f, 0.44f), woodMat);
            CreateFramePiece("Post_R", parent, new Vector3(halfW, 0f, 0f), new Vector3(0.24f, height + 0.22f, 0.44f), woodMat);
            CreateFramePiece("TopBar", parent, new Vector3(0f, height * 0.5f + 0.10f, 0f), new Vector3(width + 0.44f, 0.22f, 0.48f), woodMat);

            Material accentMat = isRestoreGate ? restoreGateMat : multGateMat;
            CreateFramePiece("BaseCollar_L", parent, new Vector3(-halfW, -height * 0.5f + 0.04f, 0f), new Vector3(0.36f, 0.16f, 0.56f), gateFrameMat != null ? gateFrameMat : woodMat);
            CreateFramePiece("BaseCollar_R", parent, new Vector3(halfW, -height * 0.5f + 0.04f, 0f), new Vector3(0.36f, 0.16f, 0.56f), gateFrameMat != null ? gateFrameMat : woodMat);
            CreateFramePiece("TopAccentStrip", parent, new Vector3(0f, height * 0.5f + 0.22f, -0.06f), new Vector3(width + 0.18f, 0.08f, 0.36f), accentMat != null ? accentMat : canopyMat);

            // Low-poly leafy foliage clusters on the nature archway
            float topY = height * 0.5f + 0.26f;
            CreateFoliageCluster("LeafLeft", parent, new Vector3(-halfW, topY, 0f), isRestoreGate ? 0.58f : 0.44f, canopyMat);
            CreateFoliageCluster("LeafRight", parent, new Vector3(halfW, topY, 0f), isRestoreGate ? 0.58f : 0.44f, canopyMat);
            if (isRestoreGate)
            {
                CreateFoliageCluster("LeafCenter", parent, new Vector3(0f, topY + 0.08f, 0f), 0.52f, canopyMat);
            }
        }

        private void CreateFoliageCluster(string name, Transform parent, Vector3 localPos, float size, Material mat)
        {
            var leaf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            leaf.name = name;
            leaf.transform.SetParent(parent, false);
            leaf.transform.localPosition = localPos;
            leaf.transform.localScale = new Vector3(size * 1.2f, size * 0.85f, size);
            Destroy(leaf.GetComponent<Collider>());
            if (mat != null) leaf.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private void CreateFramePiece(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = name;
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = localPos;
            piece.transform.localScale = localScale;
            Destroy(piece.GetComponent<Collider>());
            if (mat != null) piece.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private void CreateSoldierPickup(LevelData.PickupSpec spec, Transform parent)
        {
            var root = new GameObject(string.IsNullOrEmpty(spec.labelName) ? $"Pickup_{spec.guardianType}" : spec.labelName);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(spec.x, 0.7f, spec.z);
            ApplyLayerIfExists(root, "GateTrigger");

            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.95f;

            var vis = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            vis.name = "PickupDisc";
            vis.transform.SetParent(root.transform, false);
            vis.transform.localScale = new Vector3(1.1f, 0.20f, 1.1f);
            Destroy(vis.GetComponent<Collider>());
            Material pickMat = spec.guardianType switch
            {
                UnitAgent.GuardianType.Rock => weakRockMat != null ? weakRockMat : multGateMat,
                UnitAgent.GuardianType.Water => multGateMat,
                _ => addGateMat
            };
            if (pickMat != null) vis.GetComponent<Renderer>().sharedMaterial = pickMat;

            var lblObj = new GameObject("PickupLabel");
            lblObj.transform.SetParent(root.transform, false);
            lblObj.transform.localPosition = new Vector3(0f, 0.95f, -0.1f);
            lblObj.transform.localRotation = Quaternion.Euler(34f, 0f, 0f);
            var tmp = lblObj.AddComponent<TextMeshPro>();
            if (labelFont != null) tmp.font = labelFont;
            tmp.fontSize = 4.2f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.GetComponent<RectTransform>().sizeDelta = new Vector2(3.6f, 1.4f);

            ObjectPool pool = spec.guardianType switch
            {
                UnitAgent.GuardianType.Rock => rockPool != null ? rockPool : friendlyPool,
                UnitAgent.GuardianType.Water => waterPool != null ? waterPool : friendlyPool,
                UnitAgent.GuardianType.Vine => vinePool != null ? vinePool : friendlyPool,
                _ => friendlyPool
            };

            var pickup = root.AddComponent<SoldierPickup>();
            pickup.Configure(spec.guardianType, spec.count, config, pool, crowdManager, gameManager, feedbackManager, tmp, vis.transform);
        }

        private void CreatePipe(LevelData.PipeSpec spec, Transform parent)
        {
            var root = new GameObject(string.IsNullOrEmpty(spec.pipeName) ? "RootPipe" : spec.pipeName);
            root.transform.SetParent(parent, false);
            Material template = leafMat != null ? leafMat : (trunkMat != null ? trunkMat : blockerMat);
            Material body = RuntimeMaterials.Get(new Color(0.24f, 0.62f, 0.34f), template);
            Material band = RuntimeMaterials.Get(new Color(0.98f, 0.78f, 0.25f), template, 0.25f);
            var pipe = root.AddComponent<MobPipe>();
            pipe.Configure(
                new Vector3(spec.entryX, 0f, spec.entryZ),
                new Vector3(spec.exitX, 0f, spec.exitZ),
                spec.multiplier > 0 ? spec.multiplier : 2,
                spec.travelTime > 0f ? spec.travelTime : 0.9f,
                config,
                gameManager,
                feedbackManager,
                crowdManager,
                friendlyPool,
                body,
                band,
                labelFont);
        }

        private void CreateHazard(LevelData.HazardSpec spec, Transform parent)
        {
            var root = new GameObject(string.IsNullOrEmpty(spec.hazardName) ? spec.kind.ToString() : spec.hazardName);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(spec.x, 0f, spec.z);
            Material template = blockerMat != null ? blockerMat : gateFrameMat;

            LaneHazard hazard = spec.kind switch
            {
                LevelData.HazardKind.RiverCurrent => root.AddComponent<RiverCurrentHazard>(),
                LevelData.HazardKind.FactoryPress => root.AddComponent<FactoryPressHazard>(),
                _ => root.AddComponent<ToxicPoolHazard>()
            };
            float defaultStrength = spec.kind switch
            {
                LevelData.HazardKind.RiverCurrent => 3f,
                LevelData.HazardKind.FactoryPress => 3.2f,
                _ => 1f
            };
            hazard.Setup(gameManager, feedbackManager, spec.width, spec.depth,
                Mathf.Abs(spec.strength) > 0.001f ? spec.strength : defaultStrength, spec.phase, template);
        }

        private void CreateEnergyPickup(LevelData.EnergyPickupSpec spec, Transform parent)
        {
            var root = new GameObject(string.IsNullOrEmpty(spec.labelName) ? "EnergyPickup" : spec.labelName);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(spec.x, 0.55f, spec.z);
            ApplyLayerIfExists(root, "GateTrigger");

            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(1.15f, 1.2f, 1.15f);

            var rb = root.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;

            Material template = leafMat != null ? leafMat : (trunkMat != null ? trunkMat : blockerMat);
            Material goldOrbMat = RuntimeMaterials.Get(new Color(1f, 0.84f, 0.14f), template, 0.35f);
            Material goldRimMat = RuntimeMaterials.Get(new Color(0.95f, 0.62f, 0.08f), template, 0.55f);

            var visGroup = new GameObject("SpinOrb");
            visGroup.transform.SetParent(root.transform, false);

            var orb = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            orb.name = "CoinDisc";
            orb.transform.SetParent(visGroup.transform, false);
            orb.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            orb.transform.localScale = new Vector3(0.74f, 0.11f, 0.74f);
            Destroy(orb.GetComponent<Collider>());
            orb.GetComponent<Renderer>().sharedMaterial = goldOrbMat;

            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "EnergyCore";
            core.transform.SetParent(visGroup.transform, false);
            core.transform.localScale = new Vector3(0.42f, 0.42f, 0.42f);
            Destroy(core.GetComponent<Collider>());
            core.GetComponent<Renderer>().sharedMaterial = goldRimMat;

            var baseRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseRing.name = "Pad";
            baseRing.transform.SetParent(root.transform, false);
            baseRing.transform.localPosition = new Vector3(0f, -0.50f, 0f);
            baseRing.transform.localScale = new Vector3(0.95f, 0.05f, 0.95f);
            Destroy(baseRing.GetComponent<Collider>());
            baseRing.GetComponent<Renderer>().sharedMaterial = goldRimMat;

            var labelObj = new GameObject("Label");
            labelObj.transform.SetParent(root.transform, false);
            labelObj.transform.localPosition = new Vector3(0f, 0.82f, -0.1f);
            labelObj.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);
            var tmp = labelObj.AddComponent<TextMeshPro>();
            if (labelFont != null) tmp.font = labelFont;
            tmp.fontSize = 3.6f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.92f, 0.35f);
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color32(36, 20, 4, 240);
            tmp.GetComponent<RectTransform>().sizeDelta = new Vector2(3.4f, 1.2f);

            int amount = spec.energyAmount > 0 ? spec.energyAmount : 10;
            var pickup = root.AddComponent<EnergyPickup>();
            pickup.Configure(amount, gameManager, feedbackManager, tmp, visGroup.transform);
        }

        private static void ApplyLayerIfExists(GameObject target, string layerName)
        {
            int layer = LayerMask.NameToLayer(layerName);
            if (layer >= 0) target.layer = layer;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            field?.SetValue(target, value);
        }
    }
}

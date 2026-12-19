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
        [SerializeField] private GameManager gameManager;
        [SerializeField] private FeedbackManager feedbackManager;
        [SerializeField] private EnemyBase enemyBase;
        [SerializeField] private Renderer groundRenderer;
        [SerializeField] private Camera mainCamera;

        [Header("Materials & Font")]
        [SerializeField] private Material multGateMat;
        [SerializeField] private Material addGateMat;
        [SerializeField] private Material restoreGateMat;
        [SerializeField] private Material patchMat;
        [SerializeField] private Material trunkMat;
        [SerializeField] private Material leafMat;
        [SerializeField] private Material blockerMat;
        [SerializeField] private Material gateFrameMat;
        [SerializeField] private TMP_FontAsset labelFont;

        [Header("Dynamic Containers")]
        [SerializeField] private Transform dynamicLevelRoot;

        public LevelData ActiveLevel { get; private set; }
        public int TotalLevels => levels != null ? levels.Length : 0;

        private void Awake()
        {
            if (levels == null || levels.Length == 0) return;

            int index = Mathf.Clamp(GameSession.SelectedLevelIndex, 1, levels.Length);
            ActiveLevel = levels[index - 1];
            BuildLevel(ActiveLevel);
        }

        private void BuildLevel(LevelData level)
        {
            if (level == null) return;

            if (groundRenderer != null) groundRenderer.material.color = level.groundColor;
            if (mainCamera != null) mainCamera.backgroundColor = level.skyColor;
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
        }

        private BlockerObstacle CreateBlocker(LevelData.BlockerSpec spec, Transform parent)
        {
            var root = new GameObject(string.IsNullOrEmpty(spec.blockerName) ? "Blocker" : spec.blockerName);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(spec.x, 0.7f, spec.z);

            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(spec.width, 1.4f, spec.depth);

            var rb = root.AddComponent<Rigidbody>();
            rb.useGravity = false;

            var vis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            vis.name = "Visual";
            vis.transform.SetParent(root.transform, false);
            vis.transform.localScale = new Vector3(spec.width, 1.4f, spec.depth);
            Destroy(vis.GetComponent<Collider>());
            if (blockerMat != null) vis.GetComponent<Renderer>().sharedMaterial = blockerMat;

            // Top warning cap
            var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cap.name = "TopCap";
            cap.transform.SetParent(root.transform, false);
            cap.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            cap.transform.localScale = new Vector3(spec.width * 0.96f, 0.14f, spec.depth * 0.96f);
            Destroy(cap.GetComponent<Collider>());
            if (gateFrameMat != null) cap.GetComponent<Renderer>().sharedMaterial = gateFrameMat;

            var obstacle = root.AddComponent<BlockerObstacle>();
            obstacle.Configure(spec.isMoving, spec.moveSpeed, spec.moveRange, gameManager, feedbackManager);
            return obstacle;
        }

        private void CreateMultiplierGate(LevelData.GateSpec spec, Transform parent)
        {
            var root = new GameObject(string.IsNullOrEmpty(spec.labelName) ? "MultiplierGate" : spec.labelName);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(spec.x, 0.8f, spec.z);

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
            if (mat != null) vis.GetComponent<Renderer>().material = new Material(mat);

            CreateGateFrame(root.transform, boxSize.x, boxSize.y);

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
            tmp.GetComponent<RectTransform>().sizeDelta = new Vector2(4f, 2f);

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
            if (patchMat != null) patchRend.material = new Material(patchMat);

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
            if (restoreGateMat != null) vis.GetComponent<Renderer>().material = new Material(restoreGateMat);

            CreateGateFrame(root.transform, boxSize.x, boxSize.y);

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
            tmp.GetComponent<RectTransform>().sizeDelta = new Vector2(4f, 2.2f);

            var gate = root.AddComponent<RestorationGate>();
            SetPrivateField(gate, "labelText", tmp);
            SetPrivateField(gate, "gateRenderer", vis.GetComponent<Renderer>());
            gate.Configure(config, restorationUpgrade, gameManager, feedbackManager, enemyBase, bridgeBlocker, patchRend, sprouts);
        }

        private void CreateGateFrame(Transform parent, float width, float height)
        {
            float halfW = width * 0.5f + 0.08f;
            CreateFramePiece("Post_L", parent, new Vector3(-halfW, 0f, 0f), new Vector3(0.20f, height + 0.18f, 0.42f));
            CreateFramePiece("Post_R", parent, new Vector3(halfW, 0f, 0f), new Vector3(0.20f, height + 0.18f, 0.42f));
            CreateFramePiece("TopBar", parent, new Vector3(0f, height * 0.5f + 0.08f, 0f), new Vector3(width + 0.36f, 0.20f, 0.44f));
        }

        private void CreateFramePiece(string name, Transform parent, Vector3 localPos, Vector3 localScale)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = name;
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = localPos;
            piece.transform.localScale = localScale;
            Destroy(piece.GetComponent<Collider>());
            if (gateFrameMat != null) piece.GetComponent<Renderer>().sharedMaterial = gateFrameMat;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            field?.SetValue(target, value);
        }
    }
}

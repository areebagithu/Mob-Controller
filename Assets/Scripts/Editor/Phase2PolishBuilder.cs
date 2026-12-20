using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EcoSwarm.EditorTools
{
    /// <summary>
    /// Builds Phase 2 scene geometry and VFX: Cannon Track Rail, wheel hub spokes & rail bogie rollers,
    /// Muzzle Flash & Muzzle ParticleSystem, and cleans disabled legacy environment placeholders.
    /// </summary>
    public static class Phase2PolishBuilder
    {
        private const string GameplayScenePath = "Assets/Scenes/Gameplay.unity";

        [MenuItem("EcoSwarm/Phase 2/Build Cannon Track Rail & Muzzle VFX")]
        public static string BuildPhase2()
        {
            Scene scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            Material steelMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/BlockerSteel.mat");
            Material curbMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/CurbTrim.mat");
            Material woodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/DeadWood.mat");
            Material wheelMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/WheelDark.mat");
            Material hazardMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/HazardYellow.mat");
            Material cyanMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/GateAdd.mat");
            Material goldMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/TitanGold.mat");

            Material muzzleFlashMat = EnsureMuzzleFlashMaterial();
            Material muzzleParticleMat = EnsureParticleMaterial();

            GameObject env = GameObject.Find("Environment");
            if (env != null)
            {
                CleanLegacyEnvPlaceholders(env.transform);
                BuildCannonTrackRail(env.transform, steelMat, curbMat, woodMat, hazardMat, cyanMat);
            }

            GameObject playerCannon = GameObject.Find("PlayerCannon");
            if (playerCannon != null)
            {
                UpgradePlayerCannonVisuals(playerCannon, steelMat, wheelMat, goldMat, muzzleFlashMat, muzzleParticleMat);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return "OK: Built CannonTrackRail, Wheel spokes/rollers, MuzzleFlash & MuzzleParticles in Gameplay.unity.";
        }

        private static void CleanLegacyEnvPlaceholders(Transform env)
        {
            string[] legacy = { "OuterMeadow_L", "OuterMeadow_R", "DamagedNatureProps" };
            for (int i = 0; i < legacy.Length; i++)
            {
                Transform child = env.Find(legacy[i]);
                if (child != null && !child.gameObject.activeSelf)
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }
        }

        private static void BuildCannonTrackRail(
            Transform env,
            Material steelMat,
            Material curbMat,
            Material woodMat,
            Material hazardMat,
            Material cyanMat)
        {
            Transform existing = env.Find("CannonTrackRail");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var trackRoot = new GameObject("CannonTrackRail");
            trackRoot.transform.SetParent(env, false);
            trackRoot.transform.position = new Vector3(0f, 0f, -11.40f);

            // Track bed flush over Ground (Ground top is Y=0.0)
            CreatePart(PrimitiveType.Cube, "TrackBed", trackRoot.transform,
                new Vector3(0f, 0.018f, 0f), Vector3.zero, new Vector3(9.8f, 0.036f, 1.56f),
                curbMat != null ? curbMat : woodMat);

            // Glowing center guide groove
            CreatePart(PrimitiveType.Cube, "CenterGuide", trackRoot.transform,
                new Vector3(0f, 0.038f, 0f), Vector3.zero, new Vector3(8.8f, 0.012f, 0.14f),
                cyanMat != null ? cyanMat : hazardMat);

            // Front and rear steel guide rails
            CreatePart(PrimitiveType.Cube, "Rail_Front", trackRoot.transform,
                new Vector3(0f, 0.055f, 0.56f), Vector3.zero, new Vector3(9.4f, 0.065f, 0.13f),
                steelMat);
            CreatePart(PrimitiveType.Cube, "Rail_Back", trackRoot.transform,
                new Vector3(0f, 0.055f, -0.56f), Vector3.zero, new Vector3(9.4f, 0.065f, 0.13f),
                steelMat);

            // Sleepers beneath the rails
            Material sleeperMat = woodMat != null ? woodMat : curbMat;
            for (int i = -5; i <= 5; i++)
            {
                float x = i * 0.84f;
                CreatePart(PrimitiveType.Cube, $"Sleeper_{i + 6}", trackRoot.transform,
                    new Vector3(x, 0.028f, 0f), Vector3.zero, new Vector3(0.22f, 0.04f, 1.38f),
                    sleeperMat);
            }

            // Track end bumpers at x = +/- 4.82 (match horizontal drag limits cleanly)
            BuildEndBumper("Bumper_L", trackRoot.transform, -4.82f, steelMat, hazardMat);
            BuildEndBumper("Bumper_R", trackRoot.transform, 4.82f, steelMat, hazardMat);
        }

        private static void BuildEndBumper(string name, Transform parent, float x, Material steelMat, Material hazardMat)
        {
            var bumper = new GameObject(name);
            bumper.transform.SetParent(parent, false);
            bumper.transform.localPosition = new Vector3(x, 0.14f, 0f);

            CreatePart(PrimitiveType.Cube, "Block", bumper.transform,
                Vector3.zero, Vector3.zero, new Vector3(0.28f, 0.24f, 1.48f), steelMat);
            CreatePart(PrimitiveType.Cube, "HazardCap", bumper.transform,
                new Vector3(0f, 0.13f, 0f), Vector3.zero, new Vector3(0.30f, 0.06f, 1.50f), hazardMat);
        }

        private static void UpgradePlayerCannonVisuals(
            GameObject playerCannon,
            Material steelMat,
            Material wheelMat,
            Material goldMat,
            Material muzzleFlashMat,
            Material muzzleParticleMat)
        {
            playerCannon.transform.position = new Vector3(0f, 0.50f, -11.40f);
            Transform visual = playerCannon.transform.Find("CannonVisual");
            if (visual == null) return;

            visual.localScale = Vector3.one;
            visual.localRotation = Quaternion.identity;

            // Add visible hubcaps + spokes to Wheel_L / Wheel_R so rotation is clearly readable
            AddWheelHubDetails(visual.Find("Wheel_L"), isLeft: true, steelMat, goldMat);
            AddWheelHubDetails(visual.Find("Wheel_R"), isLeft: false, steelMat, goldMat);

            // Track carriage skirt & front/back steel rail rollers
            Transform oldSkirt = visual.Find("CarriageSkirt");
            if (oldSkirt != null) Object.DestroyImmediate(oldSkirt.gameObject);
            CreatePart(PrimitiveType.Cube, "CarriageSkirt", visual,
                new Vector3(0f, -0.32f, 0f), Vector3.zero, new Vector3(1.18f, 0.14f, 1.24f),
                steelMat);

            Transform rollerF = CreateOrReplaceRoller(visual, "RailRoller_Front", new Vector3(0f, -0.38f, 0.56f), wheelMat, goldMat);
            Transform rollerB = CreateOrReplaceRoller(visual, "RailRoller_Back", new Vector3(0f, -0.38f, -0.56f), wheelMat, goldMat);

            // Muzzle flash visual & forward burst particles on MuzzlePoint
            Transform muzzlePoint = playerCannon.transform.Find("MuzzlePoint");
            Transform muzzleFlashTf = null;
            ParticleSystem muzzlePs = null;

            if (muzzlePoint != null)
            {
                muzzlePoint.localPosition = new Vector3(0f, 0.20f, 1.46f);

                Transform oldFlash = muzzlePoint.Find("MuzzleFlash");
                if (oldFlash != null) Object.DestroyImmediate(oldFlash.gameObject);
                var flashObj = CreatePart(PrimitiveType.Sphere, "MuzzleFlash", muzzlePoint,
                    new Vector3(0f, 0f, 0.12f), Vector3.zero, new Vector3(0.74f, 0.64f, 0.85f),
                    muzzleFlashMat);
                flashObj.SetActive(false);
                muzzleFlashTf = flashObj.transform;

                Transform oldPs = muzzlePoint.Find("MuzzleParticles");
                if (oldPs != null) Object.DestroyImmediate(oldPs.gameObject);
                var psObj = new GameObject("MuzzleParticles");
                psObj.transform.SetParent(muzzlePoint, false);
                psObj.transform.localPosition = new Vector3(0f, 0f, 0.08f);
                muzzlePs = psObj.AddComponent<ParticleSystem>();

                var main = muzzlePs.main;
                main.playOnAwake = false;
                main.loop = false;
                main.maxParticles = 140;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.30f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 8.5f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.gravityModifier = 0.25f;

                var emission = muzzlePs.emission;
                emission.enabled = false;

                var shape = muzzlePs.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 24f;
                shape.radius = 0.16f;

                var col = muzzlePs.colorOverLifetime;
                col.enabled = true;
                Gradient grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.28f, 0.95f, 1f), 0.45f), new GradientColorKey(new Color(0.4f, 1f, 0.55f), 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
                col.color = grad;

                var psRend = psObj.GetComponent<ParticleSystemRenderer>();
                if (muzzleParticleMat != null) psRend.sharedMaterial = muzzleParticleMat;
            }

            // Wire CannonController serialized fields directly
            var controller = playerCannon.GetComponent<CannonController>();
            if (controller != null)
            {
                var so = new SerializedObject(controller);
                var wL = so.FindProperty("wheelLeft");
                var wR = so.FindProperty("wheelRight");
                var rF = so.FindProperty("railRollerFront");
                var rB = so.FindProperty("railRollerBack");
                var mf = so.FindProperty("muzzleFlashVisual");
                var mp = so.FindProperty("muzzleParticles");

                if (wL != null) wL.objectReferenceValue = visual.Find("Wheel_L");
                if (wR != null) wR.objectReferenceValue = visual.Find("Wheel_R");
                if (rF != null) rF.objectReferenceValue = rollerF;
                if (rB != null) rB.objectReferenceValue = rollerB;
                if (mf != null) mf.objectReferenceValue = muzzleFlashTf;
                if (mp != null) mp.objectReferenceValue = muzzlePs;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void AddWheelHubDetails(Transform wheel, bool isLeft, Material steelMat, Material goldMat)
        {
            if (wheel == null) return;
            Transform oldHub = wheel.Find("Hub");
            if (oldHub != null) Object.DestroyImmediate(oldHub.gameObject);
            Transform oldSpoke = wheel.Find("Spoke");
            if (oldSpoke != null) Object.DestroyImmediate(oldSpoke.gameObject);

            float outY = isLeft ? 0.58f : -0.58f;
            CreatePart(PrimitiveType.Cylinder, "Hub", wheel,
                new Vector3(0f, outY, 0f), Vector3.zero, new Vector3(0.46f, 0.55f, 0.46f),
                steelMat);
            CreatePart(PrimitiveType.Cube, "Spoke", wheel,
                new Vector3(0f, outY * 1.15f, 0f), Vector3.zero, new Vector3(0.84f, 0.42f, 0.16f),
                goldMat != null ? goldMat : steelMat);
        }

        private static Transform CreateOrReplaceRoller(Transform visual, string name, Vector3 localPos, Material wheelMat, Material goldMat)
        {
            Transform existing = visual.Find(name);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var roller = CreatePart(PrimitiveType.Cylinder, name, visual,
                localPos, new Vector3(90f, 0f, 0f), new Vector3(0.24f, 0.12f, 0.24f),
                wheelMat);
            CreatePart(PrimitiveType.Cube, "RollerSpoke", roller.transform,
                Vector3.zero, Vector3.zero, new Vector3(0.90f, 1.12f, 0.24f),
                goldMat != null ? goldMat : wheelMat);
            return roller.transform;
        }

        private static Material EnsureMuzzleFlashMaterial()
        {
            const string path = "Assets/Materials/MuzzleFlash.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) shader = Shader.Find("Unlit/Color");
                mat = new Material(shader);
                mat.color = new Color(0.65f, 0.98f, 1f, 0.9f);
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        private static Material EnsureParticleMaterial()
        {
            const string path = "Assets/Materials/MuzzleParticles.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
                mat = new Material(shader);
                mat.color = Color.white;
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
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

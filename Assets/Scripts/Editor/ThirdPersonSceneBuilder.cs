using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace EcoSwarm.EditorTools
{
    /// <summary>
    /// Safely backs up Gameplay.unity, creates ThirdPersonAdventure.unity, builds AC_ThirdPersonHero
    /// Animator Controller (Idle, Walk, Run, Jump, Fall, Land), builds the articulated Humanoid Hero
    /// prefab, switches EventSystem to InputSystemUIInputModule, and wires ThirdPersonController + ThirdPersonCamera.
    /// </summary>
    public static class ThirdPersonSceneBuilder
    {
        public static string BuildAll()
        {
            LowPolyEnvFactory.EnsureFolder("Assets/Scenes/Backups");
            LowPolyEnvFactory.EnsureFolder("Assets/Animations/Characters");
            LowPolyEnvFactory.EnsureFolder("Assets/Prefabs/Characters");
            LowPolyEnvFactory.EnsureFolder("Assets/Materials/Hero");

            // 1. Project Safety: Backup original Gameplay.unity and create dedicated ThirdPersonAdventure.unity
            string srcScene = "Assets/Scenes/Gameplay.unity";
            string backupScene = "Assets/Scenes/Backups/Gameplay_TopDown_Backup.unity";
            string tpScene = "Assets/Scenes/ThirdPersonAdventure.unity";

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backupScene) == null)
            {
                AssetDatabase.CopyAsset(srcScene, backupScene);
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(tpScene) == null)
            {
                AssetDatabase.CopyAsset(srcScene, tpScene);
            }

            // Ensure ThirdPersonAdventure is in Build Settings without removing MainMenu or Gameplay
            var buildScenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool hasTp = false;
            foreach (var s in buildScenes) if (s.path == tpScene) { hasTp = true; break; }
            if (!hasTp)
            {
                buildScenes.Add(new EditorBuildSettingsScene(tpScene, true));
                EditorBuildSettings.scenes = buildScenes.ToArray();
            }

            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(tpScene, OpenSceneMode.Single);

            // 2. Build Animator Controller with all 6 Third-Person states
            AnimatorController heroAc = BuildHeroAnimator("Assets/Animations/Characters/AC_ThirdPersonHero.controller");

            // 3. Build articulated Stylized Humanoid Hero Prefab
            InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            GameObject heroPrefab = BuildHeroPrefab(heroAc, inputAsset);

            // 4. Disable old top-down vehicle in ThirdPersonAdventure (never delete!) & place Hero
            var oldCannon = GameObject.Find("PlayerCannon");
            if (oldCannon != null)
            {
                oldCannon.SetActive(false);
                EditorUtility.SetDirty(oldCannon);
            }

            var existingHero = GameObject.Find("ThirdPersonHero");
            if (existingHero != null) Object.DestroyImmediate(existingHero);

            var heroInstance = (GameObject)PrefabUtility.InstantiatePrefab(heroPrefab);
            heroInstance.name = "ThirdPersonHero";
            heroInstance.transform.position = new Vector3(0f, 0.08f, -11.4f);
            heroInstance.transform.rotation = Quaternion.identity;

            // Wire camera + feedback + input
            Camera mainCam = Camera.main;
            var fb = Object.FindFirstObjectByType<FeedbackManager>();
            if (mainCam != null)
            {
                var tpCam = mainCam.GetComponent<ThirdPersonCamera>() ?? mainCam.gameObject.AddComponent<ThirdPersonCamera>();
                tpCam.SetTarget(heroInstance.transform);
                tpCam.ConfigureInput(inputAsset);
                EditorUtility.SetDirty(tpCam);

                var tpCtrl = heroInstance.GetComponent<ThirdPersonController>();
                tpCtrl.Configure(inputAsset, mainCam.transform, fb);
                EditorUtility.SetDirty(heroInstance);
            }

            // 5. Upgrade EventSystem to InputSystemUIInputModule in ThirdPersonAdventure
            var es = Object.FindFirstObjectByType<EventSystem>();
            if (es != null)
            {
                var legacyMod = es.GetComponent<StandaloneInputModule>();
                if (legacyMod != null) Object.DestroyImmediate(legacyMod);
                var uiMod = es.GetComponent<InputSystemUIInputModule>() ?? es.gameObject.AddComponent<InputSystemUIInputModule>();
                if (inputAsset != null) uiMod.actionsAsset = inputAsset;
                EditorUtility.SetDirty(es.gameObject);
            }

            // 6. Add gentle wooden exploration ramps over Left/Right lane curbs so Hero can freely explore Green Valley!
            BuildValleyExplorationRamps();

            // 7. Update HUD Controls Hint for Third-Person Adventure controls
            var hintObj = GameObject.Find("HintText");
            if (hintObj != null && hintObj.TryGetComponent<TMP_Text>(out var hintTmp))
            {
                hintTmp.text = "WASD: MOVE  |  SHIFT: SPRINT  |  SPACE: JUMP\nRMB / MOUSE: ORBIT CAMERA  |  SCROLL: ZOOM";
                EditorUtility.SetDirty(hintObj);
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            return "OK: Backed up Gameplay.unity, created ThirdPersonAdventure.unity, built AC_ThirdPersonHero + PF_ThirdPersonHero + ThirdPersonCamera + exploration ramps.";
        }

        private static AnimatorController BuildHeroAnimator(string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);

            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            ac.AddParameter("VerticalVelocity", AnimatorControllerParameterType.Float);
            ac.AddParameter("IsSprinting", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Land", AnimatorControllerParameterType.Trigger);

            var sm = ac.layers[0].stateMachine;
            var idle = sm.AddState("Idle");
            var walk = sm.AddState("Walk");
            var run = sm.AddState("Run");
            var jump = sm.AddState("Jump");
            var fall = sm.AddState("Fall");
            var land = sm.AddState("Land");
            sm.defaultState = idle;

            var tIdleWalk = idle.AddTransition(walk);
            tIdleWalk.AddCondition(AnimatorConditionMode.Greater, 0.25f, "Speed");
            tIdleWalk.duration = 0.12f;

            var tWalkIdle = walk.AddTransition(idle);
            tWalkIdle.AddCondition(AnimatorConditionMode.Less, 0.20f, "Speed");
            tWalkIdle.duration = 0.12f;

            var tWalkRun = walk.AddTransition(run);
            tWalkRun.AddCondition(AnimatorConditionMode.If, 0f, "IsSprinting");
            tWalkRun.duration = 0.14f;

            var tRunWalk = run.AddTransition(walk);
            tRunWalk.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsSprinting");
            tRunWalk.duration = 0.14f;

            var tAnyJump = sm.AddAnyStateTransition(jump);
            tAnyJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");
            tAnyJump.duration = 0.06f;

            var tJumpFall = jump.AddTransition(fall);
            tJumpFall.AddCondition(AnimatorConditionMode.Less, -0.3f, "VerticalVelocity");
            tJumpFall.duration = 0.12f;

            var tAnyFall = sm.AddAnyStateTransition(fall);
            tAnyFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
            tAnyFall.AddCondition(AnimatorConditionMode.Less, -2.5f, "VerticalVelocity");
            tAnyFall.duration = 0.12f;

            var tFallLand = fall.AddTransition(land);
            tFallLand.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            tFallLand.duration = 0.06f;

            var tJumpLand = jump.AddTransition(land);
            tJumpLand.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            tJumpLand.duration = 0.06f;

            var tLandIdle = land.AddTransition(idle);
            tLandIdle.hasExitTime = true;
            tLandIdle.exitTime = 0.85f;
            tLandIdle.duration = 0.10f;

            EditorUtility.SetDirty(ac);
            return ac;
        }

        private static GameObject BuildHeroPrefab(AnimatorController heroAc, InputActionAsset inputAsset)
        {
            string matDir = "Assets/Materials/Hero";
            Material mSkin = LowPolyEnvFactory.EnsureLitMaterial($"{matDir}/Hero_Skin.mat", new Color(0.95f, 0.78f, 0.63f), 0f, 0.18f);
            Material mTunic = LowPolyEnvFactory.EnsureLitMaterial($"{matDir}/Hero_TunicBlue.mat", new Color(0.18f, 0.44f, 0.82f), 0.08f, 0.25f);
            Material mCape = LowPolyEnvFactory.EnsureLitMaterial($"{matDir}/Hero_CapeRoyal.mat", new Color(0.12f, 0.28f, 0.64f), 0f, 0.15f);
            Material mLeather = LowPolyEnvFactory.EnsureLitMaterial($"{matDir}/Hero_Leather.mat", new Color(0.42f, 0.25f, 0.13f), 0f, 0.20f);
            Material mSteel = LowPolyEnvFactory.EnsureLitMaterial($"{matDir}/Hero_ArmorSteel.mat", new Color(0.68f, 0.72f, 0.78f), 0.65f, 0.50f);
            Material mGold = LowPolyEnvFactory.EnsureLitMaterial($"{matDir}/Hero_GoldTrim.mat", new Color(0.95f, 0.76f, 0.22f), 0.55f, 0.48f);
            Material mHair = LowPolyEnvFactory.EnsureLitMaterial($"{matDir}/Hero_Hair.mat", new Color(0.76f, 0.55f, 0.22f), 0f, 0.18f);

            var root = new GameObject("PF_ThirdPersonHero");
            root.tag = "Player";

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.82f;
            cc.radius = 0.36f;
            cc.center = new Vector3(0f, 0.91f, 0f);
            cc.stepOffset = 0.46f;
            cc.slopeLimit = 48f;

            var ctrl = root.AddComponent<ThirdPersonController>();
            var animBridge = root.AddComponent<ThirdPersonAnimatorBridge>();

            var modelMount = new GameObject("HumanoidModel_DropFbxHere");
            modelMount.transform.SetParent(root.transform, false);
            var animator = modelMount.AddComponent<Animator>();
            animator.runtimeAnimatorController = heroAc;
            animator.applyRootMotion = false;

            // Articulated Humanoid Limb Hierarchy (animated cleanly by ThirdPersonAnimatorBridge!)
            var hips = new GameObject("Hips").transform;
            hips.SetParent(modelMount.transform, false);
            hips.localPosition = new Vector3(0f, 0.88f, 0f);

            var torso = new GameObject("TorsoPivot").transform;
            torso.SetParent(hips, false);

            LowPolyEnvFactory.AddChildPart(torso, "Chest", PrimitiveType.Cube, new Vector3(0f, 0.28f, 0f), Vector3.zero, new Vector3(0.48f, 0.52f, 0.28f), mTunic);
            LowPolyEnvFactory.AddChildPart(torso, "Belt", PrimitiveType.Cube, new Vector3(0f, 0.04f, 0f), Vector3.zero, new Vector3(0.50f, 0.11f, 0.30f), mLeather);
            LowPolyEnvFactory.AddChildPart(torso, "Buckle", PrimitiveType.Cube, new Vector3(0f, 0.04f, 0.16f), Vector3.zero, new Vector3(0.14f, 0.12f, 0.04f), mGold);
            LowPolyEnvFactory.AddChildPart(torso, "Cape", PrimitiveType.Cube, new Vector3(0f, 0.12f, -0.18f), new Vector3(8f, 0f, 0f), new Vector3(0.46f, 0.78f, 0.06f), mCape);
            LowPolyEnvFactory.AddChildPart(torso, "Pauldron_L", PrimitiveType.Sphere, new Vector3(-0.32f, 0.48f, 0f), Vector3.zero, new Vector3(0.24f, 0.18f, 0.24f), mSteel);
            LowPolyEnvFactory.AddChildPart(torso, "Pauldron_R", PrimitiveType.Sphere, new Vector3(0.32f, 0.48f, 0f), Vector3.zero, new Vector3(0.24f, 0.18f, 0.24f), mSteel);
            LowPolyEnvFactory.AddChildPart(torso, "BackShield", PrimitiveType.Cylinder, new Vector3(-0.08f, 0.30f, -0.23f), new Vector3(90f, 0f, 0f), new Vector3(0.52f, 0.05f, 0.52f), mSteel);
            LowPolyEnvFactory.AddChildPart(torso, "ShieldRim", PrimitiveType.Cylinder, new Vector3(-0.08f, 0.30f, -0.25f), new Vector3(90f, 0f, 0f), new Vector3(0.28f, 0.05f, 0.28f), mGold);

            // Head & Crest
            LowPolyEnvFactory.AddChildPart(torso, "Head", PrimitiveType.Sphere, new Vector3(0f, 0.74f, 0.02f), Vector3.zero, new Vector3(0.34f, 0.36f, 0.34f), mSkin);
            LowPolyEnvFactory.AddChildPart(torso, "Helmet", PrimitiveType.Sphere, new Vector3(0f, 0.80f, 0.0f), Vector3.zero, new Vector3(0.38f, 0.30f, 0.38f), mHair);
            LowPolyEnvFactory.AddChildPart(torso, "HelmCrest", PrimitiveType.Cube, new Vector3(0f, 0.94f, -0.02f), new Vector3(-12f, 0f, 0f), new Vector3(0.08f, 0.16f, 0.34f), mGold);

            // Articulated Arms
            var armL = new GameObject("ArmLeftPivot").transform;
            armL.SetParent(torso, false);
            armL.localPosition = new Vector3(-0.33f, 0.46f, 0f);
            LowPolyEnvFactory.AddChildPart(armL, "UpperArm", PrimitiveType.Capsule, new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.15f, 0.25f, 0.15f), mSkin);
            LowPolyEnvFactory.AddChildPart(armL, "Bracer", PrimitiveType.Cube, new Vector3(0f, -0.32f, 0f), Vector3.zero, new Vector3(0.17f, 0.20f, 0.17f), mLeather);

            var armR = new GameObject("ArmRightPivot").transform;
            armR.SetParent(torso, false);
            armR.localPosition = new Vector3(0.33f, 0.46f, 0f);
            LowPolyEnvFactory.AddChildPart(armR, "UpperArm", PrimitiveType.Capsule, new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.15f, 0.25f, 0.15f), mSkin);
            LowPolyEnvFactory.AddChildPart(armR, "Bracer", PrimitiveType.Cube, new Vector3(0f, -0.32f, 0f), Vector3.zero, new Vector3(0.17f, 0.20f, 0.17f), mLeather);
            LowPolyEnvFactory.AddChildPart(armR, "SwordHilt", PrimitiveType.Cube, new Vector3(0f, -0.45f, 0.16f), new Vector3(72f, 0f, 0f), new Vector3(0.18f, 0.06f, 0.06f), mGold);
            LowPolyEnvFactory.AddChildPart(armR, "SwordBlade", PrimitiveType.Cube, new Vector3(0f, -0.48f, 0.50f), new Vector3(72f, 0f, 0f), new Vector3(0.05f, 0.65f, 0.10f), mSteel);

            // Articulated Legs
            var legL = new GameObject("LegLeftPivot").transform;
            legL.SetParent(hips, false);
            legL.localPosition = new Vector3(-0.14f, 0f, 0f);
            LowPolyEnvFactory.AddChildPart(legL, "LegMesh", PrimitiveType.Capsule, new Vector3(0f, -0.38f, 0f), Vector3.zero, new Vector3(0.18f, 0.36f, 0.18f), mLeather);
            LowPolyEnvFactory.AddChildPart(legL, "Boot", PrimitiveType.Cube, new Vector3(0f, -0.78f, 0.04f), Vector3.zero, new Vector3(0.19f, 0.18f, 0.28f), mLeather);

            var legR = new GameObject("LegRightPivot").transform;
            legR.SetParent(hips, false);
            legR.localPosition = new Vector3(0.14f, 0f, 0f);
            LowPolyEnvFactory.AddChildPart(legR, "LegMesh", PrimitiveType.Capsule, new Vector3(0f, -0.38f, 0f), Vector3.zero, new Vector3(0.18f, 0.36f, 0.18f), mLeather);
            LowPolyEnvFactory.AddChildPart(legR, "Boot", PrimitiveType.Cube, new Vector3(0f, -0.78f, 0.04f), Vector3.zero, new Vector3(0.19f, 0.18f, 0.28f), mLeather);

            animBridge.BindParts(animator, hips, torso, armL, armR, legL, legR);
            ctrl.Configure(inputAsset, null, null);

            string prefabPath = "Assets/Prefabs/Characters/PF_ThirdPersonHero.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildValleyExplorationRamps()
        {
            var existing = GameObject.Find("ExplorationRamps");
            if (existing != null) Object.DestroyImmediate(existing);

            var rampsRoot = new GameObject("ExplorationRamps");
            Material woodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/GreenValley/GV_WoodOak.mat")
                            ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/DeadWood.mat");

            // Connect Battle Road cleanly out onto West & East Green Valley dirt roads & South meadow
            (Vector3 pos, Vector3 euler, Vector3 scale)[] ramps =
            {
                (new Vector3(-6.2f, 0.38f, -3.2f), new Vector3(0f, 0f, 22f), new Vector3(2.4f, 0.18f, 2.8f)),
                (new Vector3(-5.4f, 0.38f, -3.2f), new Vector3(0f, 0f, -22f), new Vector3(1.8f, 0.18f, 2.8f)),
                (new Vector3(6.2f, 0.38f, -3.2f), new Vector3(0f, 0f, -22f), new Vector3(2.4f, 0.18f, 2.8f)),
                (new Vector3(5.4f, 0.38f, -3.2f), new Vector3(0f, 0f, 22f), new Vector3(1.8f, 0.18f, 2.8f)),
                (new Vector3(0f, -0.05f, -15.4f), new Vector3(-8f, 0f, 0f), new Vector3(6.5f, 0.22f, 2.2f))
            };

            for (int i = 0; i < ramps.Length; i++)
            {
                var r = LowPolyEnvFactory.AddChildPart(rampsRoot.transform, $"WalkRamp_{i}", PrimitiveType.Cube, ramps[i].pos, ramps[i].euler, ramps[i].scale, woodMat, keepCollider: true);
                int groundLayer = LayerMask.NameToLayer("Ground");
                if (groundLayer >= 0) r.layer = groundLayer;
            }
            EditorUtility.SetDirty(rampsRoot);
        }
    }
}

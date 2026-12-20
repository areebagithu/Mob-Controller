using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace EcoSwarm.EditorTools
{
    /// <summary>
    /// Builds real AnimationClips (Idle, Run, Jump, Punch, Jab, Hit, Defeat with AnimationEvents),
    /// compiles AC_SwarmUnit.controller with smooth blend transitions, and wires all 5 pooled unit prefabs.
    /// </summary>
    public static class SwarmAnimatorBuilder
    {
        private const string AnimFolder = "Assets/Animations/Swarm";
        private const string ControllerPath = AnimFolder + "/AC_SwarmUnit.controller";

        private static readonly string[] TargetPrefabs =
        {
            "Assets/Prefabs/FriendlyGuardian.prefab",
            "Assets/Prefabs/RockGuardian.prefab",
            "Assets/Prefabs/WaterGuardian.prefab",
            "Assets/Prefabs/VineGuardian.prefab",
            "Assets/Prefabs/EnemyPolluter.prefab"
        };

        [MenuItem("EcoSwarm/Animations/Build Swarm Animator & Upgrade Unit Prefabs")]
        public static string BuildAll()
        {
            LowPolyEnvFactory.EnsureFolder(AnimFolder);

            AnimationClip idleClip = BuildIdleClip();
            AnimationClip runClip = BuildRunClip();
            AnimationClip jumpClip = BuildJumpClip();
            AnimationClip punchClip = BuildPunchClip();
            AnimationClip jabClip = BuildJabClip();
            AnimationClip hitClip = BuildHitClip();
            AnimationClip defeatClip = BuildDefeatClip();

            AnimatorController ctrl = BuildController(idleClip, runClip, jumpClip, punchClip, jabClip, hitClip, defeatClip);

            int wiredCount = 0;
            foreach (string prefabPath in TargetPrefabs)
            {
                if (UpgradeUnitPrefab(prefabPath, ctrl))
                {
                    wiredCount++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return $"OK: Built AC_SwarmUnit (7 clips + AnimationEvents) and wired {wiredCount}/5 pooled unit prefabs.";
        }

        private static AnimatorController BuildController(
            AnimationClip idle,
            AnimationClip run,
            AnimationClip jump,
            AnimationClip punch,
            AnimationClip jab,
            AnimationClip hit,
            AnimationClip defeat)
        {
            AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (existing != null) AssetDatabase.DeleteAsset(ControllerPath);

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("CombatMode", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("AttackIndex", AnimatorControllerParameterType.Int);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Die", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState stIdle = sm.AddState("Idle", new Vector3(260, 0, 0));
            stIdle.motion = idle;
            sm.defaultState = stIdle;

            AnimatorState stRun = sm.AddState("Run", new Vector3(520, 0, 0));
            stRun.motion = run;

            AnimatorState stJump = sm.AddState("Jump", new Vector3(520, -140, 0));
            stJump.motion = jump;

            AnimatorState stPunch = sm.AddState("Punch", new Vector3(300, 140, 0));
            stPunch.motion = punch;

            AnimatorState stJab = sm.AddState("Jab", new Vector3(540, 140, 0));
            stJab.motion = jab;

            AnimatorState stHit = sm.AddState("Hit", new Vector3(40, 140, 0));
            stHit.motion = hit;

            AnimatorState stDefeat = sm.AddState("Defeat", new Vector3(40, -140, 0));
            stDefeat.motion = defeat;

            // Smooth locomotion Idle <-> Run
            var toRun = stIdle.AddTransition(stRun);
            toRun.hasExitTime = false;
            toRun.duration = 0.12f;
            toRun.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");

            var toIdle = stRun.AddTransition(stIdle);
            toIdle.hasExitTime = false;
            toIdle.duration = 0.14f;
            toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");

            // Jump trigger -> Run / Idle
            var anyToJump = sm.AddAnyStateTransition(stJump);
            anyToJump.hasExitTime = false;
            anyToJump.duration = 0.06f;
            anyToJump.canTransitionToSelf = false;
            anyToJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

            var jumpToRun = stJump.AddTransition(stRun);
            jumpToRun.hasExitTime = true;
            jumpToRun.exitTime = 0.85f;
            jumpToRun.duration = 0.10f;
            jumpToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");

            var jumpToIdle = stJump.AddTransition(stIdle);
            jumpToIdle.hasExitTime = true;
            jumpToIdle.exitTime = 0.85f;
            jumpToIdle.duration = 0.10f;
            jumpToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");

            // Attack transitions (Punch = 0, Jab = 1)
            AddAttackTransition(sm, stPunch, 0);
            AddAttackTransition(sm, stJab, 1);
            AddReturnFromAction(stPunch, stRun, stIdle, 0.82f, 0.10f);
            AddReturnFromAction(stJab, stRun, stIdle, 0.82f, 0.08f);

            // Hit flinch reaction
            var anyToHit = sm.AddAnyStateTransition(stHit);
            anyToHit.hasExitTime = false;
            anyToHit.duration = 0.04f;
            anyToHit.canTransitionToSelf = false;
            anyToHit.AddCondition(AnimatorConditionMode.If, 0f, "Hit");
            AddReturnFromAction(stHit, stRun, stIdle, 0.80f, 0.10f);

            // Stylized Defeat collapse
            var anyToDie = sm.AddAnyStateTransition(stDefeat);
            anyToDie.hasExitTime = false;
            anyToDie.duration = 0.05f;
            anyToDie.canTransitionToSelf = false;
            anyToDie.AddCondition(AnimatorConditionMode.If, 0f, "Die");

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static void AddAttackTransition(AnimatorStateMachine sm, AnimatorState targetState, int attackVariant)
        {
            var tr = sm.AddAnyStateTransition(targetState);
            tr.hasExitTime = false;
            tr.duration = 0.06f;
            tr.canTransitionToSelf = false;
            tr.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            tr.AddCondition(AnimatorConditionMode.Equals, attackVariant, "AttackIndex");
        }

        private static void AddReturnFromAction(AnimatorState actionState, AnimatorState runState, AnimatorState idleState, float exitTime, float duration)
        {
            var toRun = actionState.AddTransition(runState);
            toRun.hasExitTime = true;
            toRun.exitTime = exitTime;
            toRun.duration = duration;
            toRun.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");

            var toIdle = actionState.AddTransition(idleState);
            toIdle.hasExitTime = true;
            toIdle.exitTime = exitTime;
            toIdle.duration = duration;
            toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");
        }

        private static AnimationClip BuildIdleClip()
        {
            var clip = CreateClip("Anim_Unit_Idle", loop: true);
            SetCurve(clip, "Torso", typeof(Transform), "localPosition.y", (0f, 0f), (0.45f, 0.05f), (0.9f, 0f));
            SetCurve(clip, "Arm_L", typeof(Transform), "localEulerAnglesRaw.x", (0f, 22f), (0.45f, 30f), (0.9f, 22f));
            SetCurve(clip, "Arm_R", typeof(Transform), "localEulerAnglesRaw.x", (0f, 30f), (0.45f, 22f), (0.9f, 30f));
            return SaveClip(clip, "Anim_Unit_Idle.anim");
        }

        private static AnimationClip BuildRunClip()
        {
            var clip = CreateClip("Anim_Unit_Run", loop: true);
            SetCurve(clip, "Torso", typeof(Transform), "localPosition.y", (0f, 0f), (0.11f, 0.14f), (0.22f, 0f), (0.33f, 0.14f), (0.44f, 0f));
            SetCurve(clip, "Torso", typeof(Transform), "localEulerAnglesRaw.x", (0f, 9f), (0.22f, 12f), (0.44f, 9f));
            SetCurve(clip, "Torso", typeof(Transform), "localEulerAnglesRaw.z", (0f, -6f), (0.22f, 6f), (0.44f, -6f));
            SetCurve(clip, "Arm_L", typeof(Transform), "localEulerAnglesRaw.x", (0f, -25f), (0.22f, 68f), (0.44f, -25f));
            SetCurve(clip, "Arm_R", typeof(Transform), "localEulerAnglesRaw.x", (0f, 68f), (0.22f, -25f), (0.44f, 68f));
            return SaveClip(clip, "Anim_Unit_Run.anim");
        }

        private static AnimationClip BuildJumpClip()
        {
            var clip = CreateClip("Anim_Unit_Jump", loop: false);
            SetCurve(clip, "Torso", typeof(Transform), "localPosition.y", (0f, 0f), (0.16f, 0.65f), (0.36f, 0f));
            SetCurve(clip, "Torso", typeof(Transform), "localScale.y", (0f, 0.90f), (0.12f, 1.18f), (0.28f, 1.0f), (0.36f, 0.92f));
            SetCurve(clip, "Arm_L", typeof(Transform), "localEulerAnglesRaw.x", (0f, 28f), (0.16f, -110f), (0.36f, 28f));
            SetCurve(clip, "Arm_R", typeof(Transform), "localEulerAnglesRaw.x", (0f, 28f), (0.16f, -110f), (0.36f, 28f));
            return SaveClip(clip, "Anim_Unit_Jump.anim");
        }

        private static AnimationClip BuildPunchClip()
        {
            var clip = CreateClip("Anim_Unit_Punch", loop: false);
            SetCurve(clip, "Torso", typeof(Transform), "localPosition.z", (0f, 0f), (0.07f, -0.10f), (0.16f, 0.28f), (0.34f, 0f));
            SetCurve(clip, "Torso", typeof(Transform), "localEulerAnglesRaw.y", (0f, 0f), (0.07f, 20f), (0.16f, -24f), (0.34f, 0f));
            SetCurve(clip, "Arm_R", typeof(Transform), "localPosition.z", (0f, 0.14f), (0.07f, -0.05f), (0.16f, 0.62f), (0.34f, 0.14f));
            SetCurve(clip, "Arm_R", typeof(Transform), "localEulerAnglesRaw.x", (0f, 28f), (0.07f, -20f), (0.16f, 88f), (0.34f, 28f));
            SetCurve(clip, "Arm_L", typeof(Transform), "localEulerAnglesRaw.x", (0f, 28f), (0.16f, 10f), (0.34f, 28f));

            AnimationUtility.SetAnimationEvents(clip, new[]
            {
                new AnimationEvent { time = 0.16f, functionName = "OnAnimationAttackHit" }
            });
            return SaveClip(clip, "Anim_Unit_Punch.anim");
        }

        private static AnimationClip BuildJabClip()
        {
            var clip = CreateClip("Anim_Unit_Jab", loop: false);
            SetCurve(clip, "Torso", typeof(Transform), "localPosition.z", (0f, 0f), (0.10f, 0.24f), (0.26f, 0f));
            SetCurve(clip, "Torso", typeof(Transform), "localEulerAnglesRaw.y", (0f, 0f), (0.10f, 18f), (0.26f, 0f));
            SetCurve(clip, "Arm_L", typeof(Transform), "localPosition.z", (0f, 0.14f), (0.10f, 0.64f), (0.26f, 0.14f));
            SetCurve(clip, "Arm_L", typeof(Transform), "localEulerAnglesRaw.x", (0f, 28f), (0.10f, 92f), (0.26f, 28f));

            AnimationUtility.SetAnimationEvents(clip, new[]
            {
                new AnimationEvent { time = 0.10f, functionName = "OnAnimationAttackHit" }
            });
            return SaveClip(clip, "Anim_Unit_Jab.anim");
        }

        private static AnimationClip BuildHitClip()
        {
            var clip = CreateClip("Anim_Unit_Hit", loop: false);
            SetCurve(clip, "Torso", typeof(Transform), "localPosition.z", (0f, 0f), (0.06f, -0.18f), (0.20f, 0f));
            SetCurve(clip, "Torso", typeof(Transform), "localEulerAnglesRaw.x", (0f, 0f), (0.06f, -24f), (0.20f, 0f));
            SetCurve(clip, "Arm_L", typeof(Transform), "localEulerAnglesRaw.z", (0f, 18f), (0.06f, 52f), (0.20f, 18f));
            SetCurve(clip, "Arm_R", typeof(Transform), "localEulerAnglesRaw.z", (0f, 342f), (0.06f, 308f), (0.20f, 342f));
            return SaveClip(clip, "Anim_Unit_Hit.anim");
        }

        private static AnimationClip BuildDefeatClip()
        {
            var clip = CreateClip("Anim_Unit_Defeat", loop: false);
            SetCurve(clip, "Torso", typeof(Transform), "localEulerAnglesRaw.x", (0f, 0f), (0.14f, -45f), (0.28f, -86f));
            SetCurve(clip, "Torso", typeof(Transform), "localPosition.y", (0f, 0f), (0.28f, -0.35f));
            SetCurve(clip, "Torso", typeof(Transform), "localScale.x", (0f, 1f), (0.28f, 0.35f));
            SetCurve(clip, "Torso", typeof(Transform), "localScale.y", (0f, 1f), (0.28f, 0.35f));
            SetCurve(clip, "Torso", typeof(Transform), "localScale.z", (0f, 1f), (0.28f, 0.35f));

            AnimationUtility.SetAnimationEvents(clip, new[]
            {
                new AnimationEvent { time = 0.27f, functionName = "OnAnimationDefeatComplete" }
            });
            return SaveClip(clip, "Anim_Unit_Defeat.anim");
        }

        private static bool UpgradeUnitPrefab(string prefabPath, AnimatorController ctrl)
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
            if (prefabRoot == null) return false;

            Transform visualRoot = prefabRoot.transform.Find("VisualRoot");
            if (visualRoot == null)
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
                return false;
            }

            // Ensure EnemyPolluter has matching Arm_L & Arm_R for Punch/Jab animations
            EnsureArmIfMissing(visualRoot, "Arm_L", new Vector3(-0.56f, 0.15f, 0.14f), new Vector3(28f, 0f, 18f));
            EnsureArmIfMissing(visualRoot, "Arm_R", new Vector3(0.56f, 0.15f, 0.14f), new Vector3(28f, 0f, 342f));

            Animator anim = visualRoot.GetComponent<Animator>();
            if (anim == null) anim = visualRoot.gameObject.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            CharacterAnimatorDriver driver = visualRoot.GetComponent<CharacterAnimatorDriver>();
            if (driver == null) driver = visualRoot.gameObject.AddComponent<CharacterAnimatorDriver>();

            UnitAgent unitAgent = prefabRoot.GetComponent<UnitAgent>();
            if (unitAgent != null)
            {
                var drvSo = new SerializedObject(driver);
                drvSo.FindProperty("animator").objectReferenceValue = anim;
                drvSo.FindProperty("ownerUnit").objectReferenceValue = unitAgent;
                drvSo.ApplyModifiedPropertiesWithoutUndo();

                var uaSo = new SerializedObject(unitAgent);
                uaSo.FindProperty("animatorDriver").objectReferenceValue = driver;
                uaSo.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
            PrefabUtility.UnloadPrefabContents(prefabRoot);
            return true;
        }

        private static void EnsureArmIfMissing(Transform visualRoot, string armName, Vector3 localPos, Vector3 localEuler)
        {
            if (visualRoot.Find(armName) != null) return;
            Transform torso = visualRoot.Find("Torso");
            Material mat = torso != null && torso.TryGetComponent<Renderer>(out var rend) ? rend.sharedMaterial : null;
            LowPolyEnvFactory.AddChildPart(visualRoot, armName, PrimitiveType.Capsule, localPos, localEuler, new Vector3(0.30f, 0.38f, 0.30f), mat, keepCollider: false);
        }

        private static AnimationClip CreateClip(string clipName, bool loop)
        {
            var clip = new AnimationClip { name = clipName, frameRate = 60f };
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return clip;
        }

        private static void SetCurve(AnimationClip clip, string relativePath, System.Type type, string propertyName, params (float time, float value)[] keys)
        {
            var curve = new AnimationCurve();
            for (int i = 0; i < keys.Length; i++)
            {
                curve.AddKey(new Keyframe(keys[i].time, keys[i].value));
            }
            for (int i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Auto);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Auto);
            }
            clip.SetCurve(relativePath, type, propertyName, curve);
        }

        private static AnimationClip SaveClip(AnimationClip clip, string fileName)
        {
            string fullPath = $"{AnimFolder}/{fileName}";
            AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(fullPath);
            if (existing != null) AssetDatabase.DeleteAsset(fullPath);
            AssetDatabase.CreateAsset(clip, fullPath);
            return AssetDatabase.LoadAssetAtPath<AnimationClip>(fullPath);
        }
    }
}

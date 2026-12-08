using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace TA.DirectionTool.Editor
{
    /// <summary>
    /// Generates a zero-dependency procedural character, animation clips, particle VFX, and DirectionProfile
    /// so the tool can be demonstrated immediately in any clean Unity project.
    /// </summary>
    public static class DirectionSampleGenerator
    {
        public const string DefaultProfileFolder = "Assets/DirectionProfiles";
        public const string DemoFolder = "Assets/DirectionTool_Demo";

        public static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            string leaf = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        public static DirectionProfile CreateDemoSample()
        {
            EnsureFolder(DemoFolder);

            string profilePath = DemoFolder + "/DemoFighter_Direction.asset";
            var existing = AssetDatabase.LoadAssetAtPath<DirectionProfile>(profilePath);
            if (existing != null) return existing;

            var attackClip = CreateOrLoadClip(DemoFolder + "/Demo_Attack01.anim", "Demo_Attack01", isSkill: false);
            var skillClip = CreateOrLoadClip(DemoFolder + "/Demo_Skill02.anim", "Demo_Skill02", isSkill: true);

            string controllerPath = DemoFolder + "/DemoFighter_Controller.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
                var sm = controller.layers[0].stateMachine;
                var attackState = sm.AddState("Demo_Attack01");
                attackState.motion = attackClip;
                var skillState = sm.AddState("Demo_Skill02");
                skillState.motion = skillClip;
            }

            var vfxPrefab = CreateOrLoadVfxPrefab(DemoFolder + "/Demo_SlashVFX.prefab");
            var characterPrefab = CreateOrLoadCharacterPrefab(DemoFolder + "/DemoFighter.prefab", controller);

            var profile = ScriptableObject.CreateInstance<DirectionProfile>();
            profile.character = characterPrefab;
            profile.clip = attackClip;
            profile.animatorPath = "";
            profile.prefabProfile = true;
            profile.cues.Add(new DirectionCue
            {
                label = "Attack Slash VFX",
                frame = 12,
                effect = vfxPrefab,
                anchorPath = "ArmPivot/FX_Anchor",
                follow = true,
                position = Vector3.zero,
                rotation = Vector3.zero,
                scale = Vector3.one,
                lifetime = 0.8f
            });

            profile.SelectMotion(skillClip, "");
            profile.cues.Add(new DirectionCue
            {
                label = "Skill Charge Burst",
                frame = 10,
                effect = vfxPrefab,
                anchorPath = "ArmPivot/FX_Anchor",
                follow = false,
                position = new Vector3(0.4f, 0.2f, 0f),
                rotation = Vector3.zero,
                scale = Vector3.one * 1.4f,
                lifetime = 1.2f
            });

            profile.SelectMotion(attackClip, "");
            profile.ValidateAll();
            AssetDatabase.CreateAsset(profile, profilePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return profile;
        }

        public static void OpenDemoSample()
        {
            var profile = CreateDemoSample();
            if (profile != null) DirectionToolWindow.OpenProfile(profile);
        }

        static AnimationClip CreateOrLoadClip(string path, string name, bool isSkill)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip != null) return clip;

            clip = new AnimationClip { name = name, frameRate = 60f };
            float duration = isSkill ? 1.0f : 0.6f;

            // Body lunge curve
            var lungeX = isSkill
                ? new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.25f, -0.35f), new Keyframe(0.55f, 0.9f), new Keyframe(duration, 0f))
                : new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.2f, 0.45f), new Keyframe(duration, 0f));
            clip.SetCurve("Body", typeof(Transform), "localPosition.x", lungeX);

            // Arm swing curve
            var swingZ = isSkill
                ? new AnimationCurve(new Keyframe(0f, 20f), new Keyframe(0.25f, 120f), new Keyframe(0.5f, -75f), new Keyframe(duration, 20f))
                : new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.18f, -65f), new Keyframe(duration, 0f));
            clip.SetCurve("ArmPivot", typeof(Transform), "localEulerAngles.z", swingZ);

            // Toggle HitBox active window
            var hitActive = new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(isSkill ? 0.3f : 0.15f, 1f),
                new Keyframe(isSkill ? 0.65f : 0.35f, 0f),
                new Keyframe(duration, 0f));
            for (int i = 0; i < hitActive.length; i++)
                AnimationUtility.SetKeyRightTangentMode(hitActive, i, AnimationUtility.TangentMode.Constant);
            clip.SetCurve("ArmPivot/HitBox", typeof(GameObject), "m_IsActive", hitActive);

            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        static GameObject CreateOrLoadCharacterPrefab(string path, RuntimeAnimatorController controller)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var root = new GameObject("DemoFighter");
            try
            {
                var animator = root.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;

                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "Body";
                Object.DestroyImmediate(body.GetComponent<Collider>());
                body.transform.SetParent(root.transform, false);
                body.transform.localPosition = new Vector3(0f, 1f, 0f);
                body.transform.localScale = new Vector3(0.75f, 0.9f, 0.75f);

                var hurtBox = new GameObject("HurtBox");
                hurtBox.transform.SetParent(root.transform, false);
                var hurtCol = hurtBox.AddComponent<BoxCollider2D>();
                hurtCol.offset = new Vector2(0f, 1f);
                hurtCol.size = new Vector2(0.85f, 1.85f);

                var armPivot = new GameObject("ArmPivot");
                armPivot.transform.SetParent(root.transform, false);
                armPivot.transform.localPosition = new Vector3(0.35f, 1.2f, 0f);

                var armMesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
                armMesh.name = "ArmMesh";
                Object.DestroyImmediate(armMesh.GetComponent<Collider>());
                armMesh.transform.SetParent(armPivot.transform, false);
                armMesh.transform.localPosition = new Vector3(0.45f, 0f, 0f);
                armMesh.transform.localScale = new Vector3(0.9f, 0.22f, 0.22f);

                var fxAnchor = new GameObject("FX_Anchor");
                fxAnchor.transform.SetParent(armPivot.transform, false);
                fxAnchor.transform.localPosition = new Vector3(0.95f, 0f, 0f);

                var hitBox = new GameObject("HitBox");
                hitBox.transform.SetParent(armPivot.transform, false);
                hitBox.transform.localPosition = new Vector3(0.95f, 0f, 0f);
                var hitCol = hitBox.AddComponent<BoxCollider2D>();
                hitCol.size = new Vector2(0.9f, 0.7f);
                hitBox.SetActive(false);

                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        static GameObject CreateOrLoadVfxPrefab(string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var go = new GameObject("Demo_SlashVFX");
            try
            {
                var ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.duration = 0.6f;
                main.loop = false;
                main.startLifetime = 0.35f;
                main.startSpeed = 3.5f;
                main.startSize = 0.28f;
                main.startColor = new Color(0.25f, 0.85f, 0.95f, 1f);

                var emission = ps.emission;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 35f;
                shape.radius = 0.15f;

                return PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}

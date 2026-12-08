using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TA.DirectionTool.Editor.Tests
{
    public sealed class DirectionToolTests
    {
        string folder;
        DirectionProfile profile;
        GameObject effect;

        [SetUp]
        public void SetUp()
        {
            folder = "Assets/__DirectionToolTest_" + Guid.NewGuid().ToString("N");
            AssetDatabase.CreateFolder("Assets", folder.Substring(7));
            var root = new GameObject("Character");
            var anchor = new GameObject("FX_Anchor");
            anchor.transform.SetParent(root.transform);
            anchor.transform.localPosition = Vector3.right;
            var hit = new GameObject("HitBox");
            hit.transform.SetParent(root.transform);
            hit.AddComponent<BoxCollider2D>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, folder + "/Character.prefab");
            Object.DestroyImmediate(root);

            var clip = new AnimationClip { name = "Attack01", frameRate = 60 };
            clip.SetCurve("", typeof(Transform), "m_LocalPosition.x", AnimationCurve.Linear(0, 0, 1, 10));
            AssetDatabase.CreateAsset(clip, folder + "/Attack.anim");

            var fx = new GameObject("Effect");
            fx.AddComponent<ParticleSystem>();
            effect = PrefabUtility.SaveAsPrefabAsset(fx, folder + "/Effect.prefab");
            Object.DestroyImmediate(fx);

            profile = ScriptableObject.CreateInstance<DirectionProfile>();
            profile.character = prefab;
            profile.clip = clip;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(profile);
            AssetDatabase.DeleteAsset(folder);
        }

        [Test]
        public void PrefabProfileSwitchingAndJsonKeepEveryMotion()
        {
            var first = profile.clip;
            profile.cues.Add(new DirectionCue { frame = 10, effect = effect });
            var second = Object.Instantiate(first);
            second.name = "Attack02";
            AssetDatabase.CreateAsset(second, folder + "/Attack02.anim");
            profile.SelectMotion(second, "");
            Assert.That(profile.cues, Is.Empty);
            profile.cues.Add(new DirectionCue { frame = 20, anchorPath = "FX_Anchor" });
            profile.SelectMotion(first, "");
            Assert.That(profile.cues.Single().frame, Is.EqualTo(10));
            Assert.That(profile.AllMotions().Count(), Is.EqualTo(2));

            var imported = DirectionJson.Import(DirectionJson.Export(profile));
            try
            {
                imported.SelectMotion(second, "");
                Assert.That(imported.cues.Single().frame, Is.EqualTo(20));
                imported.SelectMotion(first, "");
                Assert.That(imported.cues.Single().effect, Is.SameAs(effect));
            }
            finally { Object.DestroyImmediate(imported); }
        }

        [Test]
        public void FollowAndFixedEffectsRewindDeterministically()
        {
            profile.cues.Add(new DirectionCue { frame = 30, effect = effect, anchorPath = "FX_Anchor", follow = true });
            profile.cues.Add(new DirectionCue { frame = 30, effect = effect, anchorPath = "FX_Anchor", follow = false });
            using (var preview = new DirectionPreview(profile))
            {
                preview.Seek(.49f);
                Assert.That(preview.EffectCount, Is.Zero);
                preview.Seek(.6f);
                Assert.That(preview.EffectCount, Is.EqualTo(2));
                preview.Seek(0f);
                Assert.That(preview.EffectCount, Is.Zero);
            }
        }

        [Test]
        public void GenericGeometryDiscoversHitBoxByNamingConvention()
        {
            var regions = DirectionGeometry.Discover(profile.character);
            Assert.That(regions.Any(r => r.attack && r.label == "HitBox"), Is.True);
        }
    }
}

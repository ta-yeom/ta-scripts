using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TA.DirectionTool.Editor
{
    // GUID plus local file ID also identifies animation sub-assets in an FBX.
    public static class DirectionJson
    {
        [Serializable] public sealed class AssetKey { public string guid; public long fileId; }
        [Serializable] public sealed class CueRow
        {
            public string label, anchorPath;
            public int frame;
            public bool follow;
            public Vector3 position, rotation, scale;
            public float lifetime;
            public AssetKey effect, sound;
        }
        [Serializable] public sealed class Table
        {
            public int schemaVersion;
            public AssetKey character, clip;
            public string animatorPath;
            public List<CueRow> cues = new List<CueRow>();
            public List<MotionRow> motions;
        }
        [Serializable] public sealed class MotionRow
        {
            public AssetKey clip;
            public string animatorPath;
            public List<CueRow> cues = new List<CueRow>();
        }
        [Serializable] sealed class PrefabTable
        {
            public int schemaVersion = 2;
            public AssetKey character;
            public List<MotionRow> motions = new List<MotionRow>();
        }

        public static AssetKey Key(Object asset)
        {
            if (asset == null) return new AssetKey();
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long id))
                throw new InvalidOperationException("Save the referenced asset first: " + asset.name);
            return new AssetKey { guid = guid, fileId = id };
        }

        public static T Resolve<T>(AssetKey key) where T : Object
        {
            if (key == null || string.IsNullOrEmpty(key.guid)) return null;
            var path = AssetDatabase.GUIDToAssetPath(key.guid);
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path).OfType<T>())
                if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string _, out long id) && id == key.fileId) return asset;
            throw new InvalidOperationException("Missing " + typeof(T).Name + ": " + key.guid + "/" + key.fileId);
        }

        public static string Export(DirectionProfile profile)
        {
            profile.ValidateAll();
            var table = new PrefabTable { character = Key(profile.character) };
            foreach (var motion in profile.AllMotions())
            {
                var row = new MotionRow { clip = Key(motion.clip), animatorPath = motion.animatorPath };
                foreach (var cue in motion.cues)
                    row.cues.Add(new CueRow
                    {
                        label = cue.label,
                        frame = cue.frame,
                        effect = Key(cue.effect),
                        sound = Key(cue.sound),
                        anchorPath = cue.anchorPath,
                        follow = cue.follow,
                        position = cue.position,
                        rotation = cue.rotation,
                        scale = cue.scale,
                        lifetime = cue.lifetime
                    });
                table.motions.Add(row);
            }
            return JsonUtility.ToJson(table, true);
        }

        public static DirectionProfile Import(string json)
        {
            var table = JsonUtility.FromJson<Table>(json);
            if (table == null || (table.schemaVersion != 1 && table.schemaVersion != 2))
                throw new InvalidOperationException("Unsupported or incomplete direction table.");
            var rows = table.schemaVersion == 1
                ? new List<MotionRow> { new MotionRow { clip = table.clip, animatorPath = table.animatorPath, cues = table.cues } }
                : table.motions;
            if (rows == null || rows.Count == 0) throw new InvalidOperationException("No motion rows.");
            var profile = ScriptableObject.CreateInstance<DirectionProfile>();
            try
            {
                profile.character = Resolve<GameObject>(table.character);
                foreach (var motionRow in rows)
                {
                    if (motionRow == null || motionRow.cues == null) throw new InvalidOperationException("Incomplete motion row.");
                    var motion = new DirectionMotion { clip = Resolve<AnimationClip>(motionRow.clip), animatorPath = motionRow.animatorPath ?? "" };
                    foreach (var row in motionRow.cues)
                    {
                        if (row == null) throw new InvalidOperationException("Null cue row.");
                        motion.cues.Add(new DirectionCue
                        {
                            label = row.label,
                            frame = row.frame,
                            effect = Resolve<GameObject>(row.effect),
                            sound = Resolve<AudioClip>(row.sound),
                            anchorPath = row.anchorPath,
                            follow = row.follow,
                            position = row.position,
                            rotation = row.rotation,
                            scale = row.scale,
                            lifetime = row.lifetime
                        });
                    }
                    profile.motions.Add(motion);
                }
                var active = profile.motions[0];
                profile.motions.RemoveAt(0);
                profile.clip = active.clip;
                profile.animatorPath = active.animatorPath;
                profile.cues = active.cues;
                profile.prefabProfile = true;
                profile.ValidateAll();
                return profile;
            }
            catch { Object.DestroyImmediate(profile); throw; }
        }
    }
}

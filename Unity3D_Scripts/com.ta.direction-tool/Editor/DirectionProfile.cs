using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TA.DirectionTool.Editor
{
    [Serializable]
    public sealed class DirectionCue
    {
        public string label = "Effect";
        [Min(0)] public int frame;
        public GameObject effect;
        public AudioClip sound;
        public string anchorPath = "";
        public bool follow = true;
        public Vector3 position;
        public Vector3 rotation;
        public Vector3 scale = Vector3.one;
        [Min(0.01f)] public float lifetime = 2;
        public DirectionCue Copy() => (DirectionCue)MemberwiseClone();
    }

    [Serializable]
    public sealed class DirectionMotion
    {
        public AnimationClip clip;
        public string animatorPath = "";
        public List<DirectionCue> cues = new List<DirectionCue>();
        public DirectionMotion Copy() => new DirectionMotion
        {
            clip = clip,
            animatorPath = animatorPath,
            cues = cues?.Select(c => c?.Copy()).ToList()
        };
    }

    [CreateAssetMenu(menuName = "TA/Direction Profile")]
    public sealed class DirectionProfile : ScriptableObject
    {
        public GameObject character;
        public AnimationClip clip;
        [Tooltip("Character root-relative path to the Animator receiving the clip. Empty = root.")]
        public string animatorPath = "";
        public List<DirectionCue> cues = new List<DirectionCue>();
        public List<DirectionMotion> motions = new List<DirectionMotion>();
        public bool prefabProfile;

        public IEnumerable<DirectionMotion> AllMotions()
        {
            if (clip != null) yield return new DirectionMotion { clip = clip, animatorPath = animatorPath, cues = cues };
            if (motions != null) foreach (var motion in motions) yield return motion;
        }

        public void SelectMotion(AnimationClip selected, string path)
        {
            path = path ?? "";
            if (selected == null) throw new InvalidOperationException("Animation clip is required.");
            if (clip == selected && (animatorPath ?? "") == path) return;
            if (motions == null) motions = new List<DirectionMotion>();
            var next = motions.FirstOrDefault(m => m != null && m.clip == selected && (m.animatorPath ?? "") == path);
            if (next != null) motions.Remove(next);
            if (clip != null) motions.Add(new DirectionMotion { clip = clip, animatorPath = animatorPath, cues = cues });
            clip = selected;
            animatorPath = path;
            cues = next?.cues ?? new List<DirectionCue>();
            prefabProfile = true;
        }

        public void ValidateAll()
        {
            Validate();
            var check = CreateInstance<DirectionProfile>();
            try
            {
                check.character = character;
                var keys = new HashSet<(AnimationClip, string)>();
                foreach (var motion in AllMotions())
                {
                    if (motion == null || !keys.Add((motion.clip, motion.animatorPath ?? "")))
                        throw new InvalidOperationException("Missing or duplicate motion.");
                    check.clip = motion.clip;
                    check.animatorPath = motion.animatorPath;
                    check.cues = motion.cues;
                    check.Validate();
                }
                if (keys.Count == 0) throw new InvalidOperationException("No animation motions to save.");
            }
            finally { DestroyImmediate(check); }
        }

        public void Merge(IEnumerable<DirectionProfile> sources)
        {
            var combined = AllMotions().Select(m => m.Copy()).ToList();
            foreach (var source in sources)
            {
                if (source == null || source == this) continue;
                if (source.character != character) throw new InvalidOperationException("Cannot merge different character prefabs.");
                source.ValidateAll();
                foreach (var incoming in source.AllMotions())
                {
                    if (incoming == null || incoming.cues == null) throw new InvalidOperationException("Invalid motion data.");
                    var existing = combined.FirstOrDefault(m => m.clip == incoming.clip && (m.animatorPath ?? "") == (incoming.animatorPath ?? ""));
                    if (existing == null) combined.Add(incoming.Copy());
                    else if (existing.cues.Count == 0) existing.cues = incoming.Copy().cues;
                    else if (incoming.cues.Count > 0 && (existing.cues.Count != incoming.cues.Count
                        || existing.cues.Zip(incoming.cues, (a, b) => JsonUtility.ToJson(a) == JsonUtility.ToJson(b)).Any(equal => !equal)))
                        throw new InvalidOperationException("Conflicting motion cues: " + incoming.clip.name + " / " + source.name);
                }
            }
            if (combined.Count == 0) return;
            var active = combined.FirstOrDefault(m => m.clip == clip && (m.animatorPath ?? "") == (animatorPath ?? "")) ?? combined[0];
            combined.Remove(active);
            clip = active.clip;
            animatorPath = active.animatorPath;
            cues = active.cues;
            motions = combined;
            prefabProfile = true;
        }

        public float FrameRate => clip != null && clip.frameRate > 0 ? clip.frameRate : 60;
        public float Duration => clip != null ? clip.length : 0;

        public void Validate()
        {
            if (character == null || clip == null) throw new InvalidOperationException("Character and AnimationClip are required.");
            if (Duration <= 0) throw new InvalidOperationException("The clip has no duration.");
            if (Resolve(character.transform, animatorPath) == null) throw new InvalidOperationException("Animator path does not exist: " + animatorPath);
            if (cues == null) throw new InvalidOperationException("Cue list is missing.");
            foreach (var cue in cues)
            {
                if (cue == null || cue.frame < 0 || cue.frame / FrameRate > Duration)
                    throw new InvalidOperationException("Cue frame must be inside the animation.");
                if (Resolve(character.transform, cue.anchorPath) == null)
                    throw new InvalidOperationException("Anchor path does not exist: " + cue.anchorPath);
                if (!Finite(cue.lifetime) || cue.lifetime <= 0 || !Finite(cue.position) || !Finite(cue.rotation) || !Finite(cue.scale))
                    throw new InvalidOperationException("Cue values must be finite; lifetime must be positive.");
            }
        }

        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        static bool Finite(Vector3 value) => Finite(value.x) && Finite(value.y) && Finite(value.z);
        public static Transform Resolve(Transform root, string path) => string.IsNullOrEmpty(path) ? root : root.Find(path);
    }
}

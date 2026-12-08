using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TA.DirectionTool.Editor
{
    public static class DirectionCharacterCatalog
    {
        public sealed class ClipEntry
        {
            public AnimationClip clip;
            public string animatorPath;
            public string Label => clip.name;
        }

        public static List<ClipEntry> Clips(GameObject character)
        {
            var result = new List<ClipEntry>();
            if (character == null) return result;
            foreach (var animator in character.GetComponentsInChildren<Animator>(true))
            {
                var controller = animator.runtimeAnimatorController;
                if (controller == null) continue;
                string path = AnimationUtility.CalculateTransformPath(animator.transform, character.transform);
                foreach (var clip in controller.animationClips.Where(c => c != null).Distinct())
                    result.Add(new ClipEntry { clip = clip, animatorPath = path });
            }
            return result.OrderBy(c => c.animatorPath, StringComparer.Ordinal)
                .ThenBy(c => c.clip.name, StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// Discovers all prefabs under Assets that have at least one Animator with assigned AnimationClips.
        /// </summary>
        public static List<GameObject> Characters()
        {
            var result = new List<GameObject>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;
                bool hasAnimatedController = prefab.GetComponentsInChildren<Animator>(true)
                    .Any(a => a.runtimeAnimatorController != null && a.runtimeAnimatorController.animationClips.Any(c => c != null));
                if (hasAnimatedController) result.Add(prefab);
            }
            return result.OrderBy(c => c.name, StringComparer.Ordinal)
                .ThenBy(AssetDatabase.GetAssetPath, StringComparer.Ordinal).ToList();
        }

        public static void AssignCharacter(DirectionProfile profile, GameObject character)
        {
            profile.character = character;
            var first = Clips(character).FirstOrDefault();
            profile.clip = first?.clip;
            profile.animatorPath = first?.animatorPath ?? "";
        }
    }
}

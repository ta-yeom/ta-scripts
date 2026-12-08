using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TA.DirectionTool.Editor
{
    public static class DirectionGeometry
    {
        public sealed class Region
        {
            public string label, path;
            public bool attack;
            public Type type;
        }

        /// <summary>
        /// Generic hit/hurt region discovery based on Collider2D / Collider naming conventions and Renderer fallback.
        /// </summary>
        public static List<Region> Discover(GameObject prefab)
        {
            var result = new List<Region>();
            if (prefab == null) return result;

            bool foundHurt = false;
            foreach (var box in prefab.GetComponentsInChildren<BoxCollider2D>(true))
            {
                bool isAttack = IsAttackName(box.name);
                bool isHurt = !isAttack;
                if (isHurt) foundHurt = true;
                result.Add(new Region
                {
                    label = box.name,
                    path = AnimationUtility.CalculateTransformPath(box.transform, prefab.transform),
                    attack = isAttack,
                    type = typeof(BoxCollider2D)
                });
            }

            foreach (var box in prefab.GetComponentsInChildren<BoxCollider>(true))
            {
                bool isAttack = IsAttackName(box.name);
                bool isHurt = !isAttack;
                if (isHurt) foundHurt = true;
                result.Add(new Region
                {
                    label = box.name,
                    path = AnimationUtility.CalculateTransformPath(box.transform, prefab.transform),
                    attack = isAttack,
                    type = typeof(BoxCollider)
                });
            }

            if (!foundHurt)
            {
                var renderer = prefab.GetComponentInChildren<Renderer>();
                if (renderer != null)
                {
                    result.Add(new Region
                    {
                        label = "Renderer Bounds",
                        path = AnimationUtility.CalculateTransformPath(renderer.transform, prefab.transform),
                        attack = false,
                        type = renderer.GetType()
                    });
                }
            }
            return result;
        }

        static bool IsAttackName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name.IndexOf("hit", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("attack", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("weapon", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static Bounds BoxBounds(BoxCollider2D box)
        {
            Vector2 min = box.offset - box.size * .5f, max = box.offset + box.size * .5f;
            var bounds = new Bounds(box.transform.TransformPoint(min), Vector3.zero);
            bounds.Encapsulate(box.transform.TransformPoint(new Vector3(max.x, min.y)));
            bounds.Encapsulate(box.transform.TransformPoint(new Vector3(min.x, max.y)));
            bounds.Encapsulate(box.transform.TransformPoint(max));
            return bounds;
        }

        public static bool TryRead(GameObject root, Region region, out Bounds bounds, out bool active)
        {
            bounds = default;
            active = false;
            var node = DirectionProfile.Resolve(root.transform, region.path);
            if (node == null) return false;
            var component = node.GetComponent(region.type);
            if (component is BoxCollider2D box2D)
            {
                bounds = BoxBounds(box2D);
                active = box2D.enabled && box2D.gameObject.activeInHierarchy;
                return true;
            }
            if (component is BoxCollider box3D)
            {
                bounds = box3D.bounds;
                active = box3D.enabled && box3D.gameObject.activeInHierarchy;
                return true;
            }
            if (component is Renderer renderer)
            {
                bounds = renderer.bounds;
                active = region.attack ? node.gameObject.activeSelf : node.gameObject.activeInHierarchy;
                return true;
            }
            return false;
        }
    }
}

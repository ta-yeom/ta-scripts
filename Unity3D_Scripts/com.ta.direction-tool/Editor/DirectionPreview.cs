using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TA.DirectionTool.Editor
{
    [Serializable]
    public sealed class DirectionEnvironmentLayer
    {
        public bool visible;
        public Sprite sprite;
        public Material material;
        public Color color = Color.white;
        public Vector3 position;
        public Vector3 rotation;
        public Vector3 scale = Vector3.one;
        public string sortingLayer = "Default";
        public int order;
        public SpriteDrawMode drawMode;
        public Vector2 size = Vector2.one;
        public bool flipX, flipY;

        public void ReadSceneRenderer(SpriteRenderer source, Vector3 characterPosition)
        {
            sprite = source.sprite;
            material = source.sharedMaterial;
            color = source.color;
            position = source.transform.position - characterPosition;
            position.x -= source.bounds.center.x - characterPosition.x;
            rotation = source.transform.eulerAngles;
            scale = source.transform.lossyScale;
            sortingLayer = source.sortingLayerName;
            order = source.sortingOrder;
            foreach (var group in source.GetComponentsInParent<UnityEngine.Rendering.SortingGroup>(true))
                if (group.enabled) { sortingLayer = group.sortingLayerName; order = group.sortingOrder; }
            drawMode = source.drawMode;
            size = source.size;
            flipX = source.flipX;
            flipY = source.flipY;
            visible = true;
        }
    }

    public sealed class DirectionPreview : IDisposable
    {
        sealed class EffectInstance
        {
            public DirectionCue cue;
            public GameObject root;
            public ParticleSystem[] particles;
        }

        public readonly PreviewRenderUtility renderer = new PreviewRenderUtility();
        public GameObject Character { get; private set; }
        public float Time { get; private set; }
        public int EffectCount => effects.Count;
        public IEnumerable<GameObject> EffectObjects => effects.Select(e => e.root);
        readonly DirectionProfile profile;
        readonly List<EffectInstance> effects = new List<EffectInstance>();
        readonly HashSet<DirectionCue> triggered = new HashSet<DirectionCue>();
        readonly List<GameObject> environment = new List<GameObject>();
        readonly GameObject stage;
        readonly AnimationClip clip;
        bool disposed;

        public DirectionPreview(DirectionProfile source)
        {
            profile = source;
            try
            {
                source.Validate();
                stage = new GameObject("Direction preview staging") { hideFlags = HideFlags.HideAndDontSave };
                stage.SetActive(false);
                renderer.AddSingleGO(stage);
                clip = Object.Instantiate(source.clip);
                clip.hideFlags = HideFlags.HideAndDontSave;
                AnimationUtility.SetAnimationEvents(clip, Array.Empty<AnimationEvent>());
                renderer.camera.orthographic = true;
                renderer.camera.nearClipPlane = .01f;
                renderer.camera.farClipPlane = 1000;
                renderer.camera.clearFlags = CameraClearFlags.SolidColor;
                renderer.camera.backgroundColor = new Color(.09f, .11f, .15f);
                renderer.lights[0].intensity = 1;
                renderer.ambientColor = Color.gray;
                Reset();
            }
            catch { Dispose(); throw; }
        }

        GameObject Clone(GameObject prefab)
        {
            // Clone visual/geometry components only so gameplay MonoBehaviours never run Awake in preview.
            var map = new Dictionary<Object, Object>();
            foreach (var source in prefab.GetComponentsInChildren<Transform>(true))
            {
                var go = new GameObject(source.name) { hideFlags = HideFlags.HideAndDontSave };
                go.SetActive(false);
                SceneManager.MoveGameObjectToScene(go, renderer.camera.scene);
                go.transform.SetParent(source == prefab.transform ? stage.transform : (Transform)map[source.parent], false);
                go.transform.localPosition = source.localPosition;
                go.transform.localRotation = source.localRotation;
                go.transform.localScale = source.localScale;
                go.layer = source.gameObject.layer;
                map.Add(source, go.transform);
                map.Add(source.gameObject, go);
                foreach (var component in source.GetComponents<Component>())
                {
                    if (!(component is Renderer || component is MeshFilter || component is Animator ||
                          component is ParticleSystem || component is Collider2D || component is Collider ||
                          component is UnityEngine.Rendering.SortingGroup || component is Light)) continue;
                    var copy = go.GetComponent(component.GetType());
                    if (copy == null) copy = go.AddComponent(component.GetType());
                    EditorUtility.CopySerialized(component, copy);
                    map[component] = copy;
                    if (copy is Animator animator) { animator.enabled = false; animator.fireEvents = false; }
                }
            }
            foreach (var pair in map)
            {
                if (!(pair.Value is Component component) || component is Transform) continue;
                using (var serialized = new SerializedObject(component))
                {
                    var iterator = serialized.GetIterator();
                    while (iterator.Next(true))
                    {
                        if (iterator.propertyType != SerializedPropertyType.ObjectReference || iterator.propertyPath == "m_GameObject") continue;
                        var reference = iterator.objectReferenceValue;
                        if (reference == null || EditorUtility.IsPersistent(reference) && !map.ContainsKey(reference)) continue;
                        iterator.objectReferenceValue = map.TryGetValue(reference, out var target) ? target : null;
                    }
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            var instance = (GameObject)map[prefab];
            foreach (var source in prefab.GetComponentsInChildren<Transform>(true))
                ((GameObject)map[source.gameObject]).SetActive(source.gameObject.activeSelf);
            instance.transform.SetParent(null, false);
            SceneManager.MoveGameObjectToScene(instance, renderer.camera.scene);
            instance.hideFlags = HideFlags.HideAndDontSave;
            instance.SetActive(true);
            return instance;
        }

        public void Reset()
        {
            ClearEffects();
            if (Character != null) Object.DestroyImmediate(Character);
            Character = Clone(profile.character);
            Time = 0;
            Sample(0);
            Trigger(0);
        }

        public void SetEnvironment(params DirectionEnvironmentLayer[] layers)
        {
            foreach (var item in environment) if (item != null) Object.DestroyImmediate(item);
            environment.Clear();
            foreach (var layer in layers)
            {
                if (layer == null || !layer.visible || layer.sprite == null) continue;
                var go = new GameObject("Direction environment") { hideFlags = HideFlags.HideAndDontSave };
                SceneManager.MoveGameObjectToScene(go, renderer.camera.scene);
                environment.Add(go);
                go.transform.SetPositionAndRotation(profile.character.transform.position + layer.position, Quaternion.Euler(layer.rotation));
                go.transform.localScale = layer.scale;
                var spriteRenderer = go.AddComponent<SpriteRenderer>();
                spriteRenderer.sprite = layer.sprite;
                if (layer.material != null) spriteRenderer.sharedMaterial = layer.material;
                spriteRenderer.color = layer.color;
                spriteRenderer.sortingLayerName = layer.sortingLayer;
                spriteRenderer.sortingOrder = layer.order;
                spriteRenderer.drawMode = layer.drawMode;
                spriteRenderer.size = layer.size;
                spriteRenderer.flipX = layer.flipX;
                spriteRenderer.flipY = layer.flipY;
            }
        }

        void Sample(float time)
        {
            clip.SampleAnimation(DirectionProfile.Resolve(Character.transform, profile.animatorPath).gameObject, time);
        }

        public void Seek(float time)
        {
            time = Mathf.Clamp(time, 0, profile.Duration);
            if (time < Time) Reset();
            while (Time < time)
            {
                float next = Mathf.Min(time, Time + 1f / 60f);
                foreach (var cue in profile.cues)
                {
                    float start = cue.frame / profile.FrameRate;
                    if (!triggered.Contains(cue) && start > Time && start < next) next = start;
                }
                float delta = next - Time;
                Sample(next);
                foreach (var effect in effects)
                    foreach (var particle in effect.particles)
                        if (particle != null) particle.Simulate(delta, false, false, false);
                Time = next;
                for (int i = effects.Count - 1; i >= 0; --i)
                    if (Time >= effects[i].cue.frame / profile.FrameRate + effects[i].cue.lifetime)
                    { Object.DestroyImmediate(effects[i].root); effects.RemoveAt(i); }
                Trigger(Time);
            }
        }

        void Trigger(float time)
        {
            foreach (var cue in profile.cues)
            {
                if (triggered.Contains(cue) || cue.frame / profile.FrameRate > time) continue;
                triggered.Add(cue);
                if (cue.effect == null) continue;
                var anchor = DirectionProfile.Resolve(Character.transform, cue.anchorPath);
                var instance = Clone(cue.effect);
                instance.transform.SetPositionAndRotation(anchor.TransformPoint(cue.position), anchor.rotation * Quaternion.Euler(cue.rotation));
                instance.transform.localScale = Vector3.Scale(cue.effect.transform.localScale, cue.scale);
                if (cue.follow) instance.transform.SetParent(anchor, true);
                var particles = instance.GetComponentsInChildren<ParticleSystem>(true);
                foreach (var particle in particles)
                {
                    particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                    particle.useAutoRandomSeed = false;
                    particle.randomSeed = 12345;
                    particle.Simulate(0, false, true, false);
                }
                effects.Add(new EffectInstance { cue = cue, root = instance, particles = particles });
            }
        }

        void ClearEffects()
        {
            foreach (var effect in effects) if (effect.root != null) Object.DestroyImmediate(effect.root);
            effects.Clear();
            triggered.Clear();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            ClearEffects();
            foreach (var item in environment) if (item != null) Object.DestroyImmediate(item);
            environment.Clear();
            if (Character != null) Object.DestroyImmediate(Character);
            if (clip != null) Object.DestroyImmediate(clip);
            renderer.Cleanup();
        }
    }
}

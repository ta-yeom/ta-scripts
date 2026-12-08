using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace TA.DirectionTool.Editor
{
    public sealed class DirectionToolWindow : EditorWindow
    {
        static readonly (string label, float aspect)[] AspectPresets =
        {
            ("16:9 (FHD)", 16f / 9f),
            ("Free", 0f),
            ("18:9", 18f / 9f),
            ("19.5:9", 19.5f / 9f),
            ("4:3", 4f / 3f),
            ("1:1", 1f)
        };

        [SerializeField] VisualTreeAsset visualTree;
        [SerializeField] StyleSheet styleSheet;
        [SerializeField] DirectionProfile profile;
        [SerializeField] List<DirectionProfile> drafts = new List<DirectionProfile>();
        [SerializeField] List<GameObject> registeredCharacters = new List<GameObject>();
        [SerializeField] DirectionEnvironmentLayer background = new DirectionEnvironmentLayer { position = new Vector3(0, 3, 10), order = -1000 };
        [SerializeField] DirectionEnvironmentLayer ground = new DirectionEnvironmentLayer { position = new Vector3(0, -1, 5), order = -500 };

        string saveFeedback;
        GameObject pendingCharacter;
        List<DirectionProfile> pendingProfiles;
        List<GameObject> characters = new List<GameObject>();
        List<DirectionCharacterCatalog.ClipEntry> clips = new List<DirectionCharacterCatalog.ClipEntry>();
        bool refreshCharacters = true;
        DirectionPreview preview;
        GameObject previewCharacter;
        AnimationClip previewClip;
        SerializedObject serialized;
        readonly DirectionAudio audio = new DirectionAudio();
        List<DirectionGeometry.Region> regions = new List<DirectionGeometry.Region>();
        Vector2 orbit;
        Vector3 focus;
        float zoom = 3, speed = 1;
        double lastTick;
        bool playing, loop, showHit = true, showHurt = true, soundEnabled, lockCamera;
        int aspectIndex;
        string message = "Select a character or click '데모 샘플 열기' in Advanced Settings to begin.";
        bool rebuild;
        bool uiReady;
        bool syncingUI;

        HelpBox playModeBanner;
        VisualElement mainContent;
        DropdownField characterDropdown;
        Button refreshCharactersBtn;
        VisualElement pendingProfilesContainer;
        DropdownField pendingProfileDropdown;
        VisualElement profileStatusContainer;
        Label profileStateLabel;
        TextField profilePathField;
        Label saveFeedbackLabel;

        Toggle showHitToggle;
        Toggle showHurtToggle;
        DropdownField aspectDropdown;
        Label previewResLabel;
        Button lockCameraBtn;
        Button frameCharacterBtn;
        Toggle bgVisibleToggle;
        ObjectField bgSpriteField;
        Toggle groundVisibleToggle;
        ObjectField groundSpriteField;
        IMGUIContainer previewViewport;

        DropdownField clipDropdown;
        HelpBox noClipsHelp;
        VisualElement playbackControls;
        Button playBtn;
        Button stopBtn;
        Toggle loopToggle;
        Slider speedSlider;
        VisualElement frameControls;
        SliderInt frameSlider;
        Label timeInfoLabel;
        Toggle soundToggle;

        Button addCueBtn;
        Button saveProfileBtn;
        VisualElement currentMotionContainer;
        Label currentMotionLabel;
        VisualElement motionSummaryList;
        HelpBox emptyCuesHelp;
        VisualElement cueListContainer;

        EnvironmentDetailRefs bgDetails;
        EnvironmentDetailRefs groundDetails;

        ObjectField advancedProfileField;
        ObjectField addPrefabField;
        VisualElement advancedCharacterActions;
        Label saveTargetLabel;
        Button exportJsonBtn;
        HelpBox statusHelpBox;

        struct EnvironmentDetailRefs
        {
            public Vector3Field position;
            public Vector3Field rotation;
            public Vector3Field scale;
            public DropdownField sortingLayer;
            public IntegerField order;
            public Vector2Field size;
        }

        [MenuItem("Tools/TA/Direction Tool")]
        public static void Open() => GetWindow<DirectionToolWindow>("Direction Tool");

        public static void OpenProfile(DirectionProfile selected)
        {
            var window = GetWindow<DirectionToolWindow>("Direction Tool");
            window.ActivateProfile(selected);
            window.rebuild = true;
            window.position = new Rect(80, 100, 1120, 740);
            window.Show();
        }

        void OnEnable()
        {
            minSize = new Vector2(840, 540);
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += PlayModeChanged;
            EditorApplication.projectChanged += OnProjectChanged;
            Undo.undoRedoPerformed += OnUndo;
            refreshCharacters = true;
            rebuild = true;
        }

        void OnDisable()
        {
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= PlayModeChanged;
            EditorApplication.projectChanged -= OnProjectChanged;
            Undo.undoRedoPerformed -= OnUndo;
            Release();
            serialized?.Dispose();
            serialized = null;
        }

        void OnUndo() { rebuild = true; RefreshUI(); }
        void OnProjectChanged() { refreshCharacters = true; rebuild = true; }

        void OnDestroy()
        {
            foreach (var draft in drafts)
                if (draft != null && !EditorUtility.IsPersistent(draft)) DestroyImmediate(draft);
        }

        void PlayModeChanged(PlayModeStateChange state)
        {
            Release();
            rebuild = state == PlayModeStateChange.EnteredEditMode;
            RefreshUI();
        }

        void Release()
        {
            playing = false;
            audio.Stop();
            preview?.Dispose();
            preview = null;
        }

        void Run(Action action)
        {
            try { action(); }
            catch (Exception exception)
            {
                playing = false;
                audio.Stop();
                message = exception.Message;
                Debug.LogException(exception);
                RefreshStatusUI();
            }
        }

        string ResolveAssetDirectory()
        {
            var script = MonoScript.FromScriptableObject(this);
            string scriptPath = script != null ? AssetDatabase.GetAssetPath(script) : string.Empty;
            return string.IsNullOrEmpty(scriptPath) ? string.Empty : Path.GetDirectoryName(scriptPath).Replace('\\', '/');
        }

        public void CreateGUI()
        {
            rootVisualElement.Clear();
            string dir = ResolveAssetDirectory();
            var tree = visualTree != null ? visualTree : AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(dir + "/DirectionToolWindow.uxml");
            if (tree == null)
            {
                rootVisualElement.Add(new HelpBox($"DirectionToolWindow.uxml을 찾을 수 없습니다: {dir}", HelpBoxMessageType.Error));
                return;
            }
            tree.CloneTree(rootVisualElement);

            var sheet = styleSheet != null ? styleSheet : AssetDatabase.LoadAssetAtPath<StyleSheet>(dir + "/DirectionToolWindow.uss");
            if (sheet != null && !rootVisualElement.styleSheets.Contains(sheet))
                rootVisualElement.styleSheets.Add(sheet);

            QueryElements();
            BindEvents();
            uiReady = true;
            RefreshUI();
        }

        void QueryElements()
        {
            var r = rootVisualElement;
            playModeBanner = r.Q<HelpBox>("playmode-banner");
            mainContent = r.Q<VisualElement>("main-content");

            characterDropdown = r.Q<DropdownField>("character-dropdown");
            refreshCharactersBtn = r.Q<Button>("refresh-characters-btn");
            pendingProfilesContainer = r.Q<VisualElement>("pending-profiles-container");
            pendingProfileDropdown = r.Q<DropdownField>("pending-profile-dropdown");
            profileStatusContainer = r.Q<VisualElement>("profile-status-container");
            profileStateLabel = r.Q<Label>("profile-state-label");
            profilePathField = r.Q<TextField>("profile-path-field");
            saveFeedbackLabel = r.Q<Label>("save-feedback-label");

            showHitToggle = r.Q<Toggle>("show-hit-toggle");
            showHurtToggle = r.Q<Toggle>("show-hurt-toggle");
            aspectDropdown = r.Q<DropdownField>("aspect-dropdown");
            previewResLabel = r.Q<Label>("preview-res-label");
            lockCameraBtn = r.Q<Button>("lock-camera-btn");
            frameCharacterBtn = r.Q<Button>("frame-character-btn");
            bgVisibleToggle = r.Q<Toggle>("bg-visible-toggle");
            bgSpriteField = r.Q<ObjectField>("bg-sprite-field");
            groundVisibleToggle = r.Q<Toggle>("ground-visible-toggle");
            groundSpriteField = r.Q<ObjectField>("ground-sprite-field");
            previewViewport = r.Q<IMGUIContainer>("preview-viewport");

            clipDropdown = r.Q<DropdownField>("clip-dropdown");
            noClipsHelp = r.Q<HelpBox>("no-clips-help");
            playbackControls = r.Q<VisualElement>("playback-controls");
            playBtn = r.Q<Button>("play-btn");
            stopBtn = r.Q<Button>("stop-btn");
            loopToggle = r.Q<Toggle>("loop-toggle");
            speedSlider = r.Q<Slider>("speed-slider");
            frameControls = r.Q<VisualElement>("frame-controls");
            frameSlider = r.Q<SliderInt>("frame-slider");
            timeInfoLabel = r.Q<Label>("time-info-label");
            soundToggle = r.Q<Toggle>("sound-toggle");

            addCueBtn = r.Q<Button>("add-cue-btn");
            saveProfileBtn = r.Q<Button>("save-profile-btn");
            currentMotionContainer = r.Q<VisualElement>("current-motion-container");
            currentMotionLabel = r.Q<Label>("current-motion-label");
            motionSummaryList = r.Q<VisualElement>("motion-summary-list");
            emptyCuesHelp = r.Q<HelpBox>("empty-cues-help");
            cueListContainer = r.Q<VisualElement>("cue-list");

            bgDetails = QueryEnvironmentDetails("bg");
            groundDetails = QueryEnvironmentDetails("ground");

            advancedProfileField = r.Q<ObjectField>("advanced-profile-field");
            addPrefabField = r.Q<ObjectField>("add-prefab-field");
            advancedCharacterActions = r.Q<VisualElement>("advanced-character-actions");
            saveTargetLabel = r.Q<Label>("save-target-label");
            exportJsonBtn = r.Q<Button>("export-json-btn");
            statusHelpBox = r.Q<HelpBox>("status-helpbox");

            bgSpriteField.objectType = typeof(Sprite);
            bgSpriteField.allowSceneObjects = false;
            groundSpriteField.objectType = typeof(Sprite);
            groundSpriteField.allowSceneObjects = false;
            advancedProfileField.objectType = typeof(DirectionProfile);
            advancedProfileField.allowSceneObjects = false;
            addPrefabField.objectType = typeof(GameObject);
            addPrefabField.allowSceneObjects = false;
        }

        EnvironmentDetailRefs QueryEnvironmentDetails(string prefix)
        {
            var r = rootVisualElement;
            return new EnvironmentDetailRefs
            {
                position = r.Q<Vector3Field>(prefix + "-pos-field"),
                rotation = r.Q<Vector3Field>(prefix + "-rot-field"),
                scale = r.Q<Vector3Field>(prefix + "-scale-field"),
                sortingLayer = r.Q<DropdownField>(prefix + "-layer-dropdown"),
                order = r.Q<IntegerField>(prefix + "-order-field"),
                size = r.Q<Vector2Field>(prefix + "-size-field")
            };
        }

        void BindEvents()
        {
            var r = rootVisualElement;

            characterDropdown.RegisterValueChangedCallback(_ =>
            {
                if (syncingUI) return;
                int index = characterDropdown.index;
                if (index > 0 && index - 1 < characters.Count)
                {
                    var chosen = characters[index - 1];
                    Defer(() => SelectCharacter(chosen));
                }
            });

            SetButtonIcon(refreshCharactersBtn, "Refresh", "↻");
            SetButtonIcon(stopBtn, "PreMatQuad", "■");
            UpdatePlayIcon();
            UpdateCameraLockUI();

            refreshCharactersBtn.clicked += () => { refreshCharacters = true; rebuild = true; };

            pendingProfileDropdown.RegisterValueChangedCallback(_ =>
            {
                if (syncingUI || pendingProfiles == null) return;
                int index = pendingProfileDropdown.index;
                if (index > 0 && index - 1 < pendingProfiles.Count)
                {
                    var chosen = pendingProfiles[index - 1];
                    Defer(() => ActivateProfile(chosen));
                }
            });

            showHitToggle.RegisterValueChangedCallback(evt => { showHit = evt.newValue; previewViewport.MarkDirtyRepaint(); });
            showHurtToggle.RegisterValueChangedCallback(evt => { showHurt = evt.newValue; previewViewport.MarkDirtyRepaint(); });
            aspectDropdown.choices = AspectPresets.Select(p => p.label).ToList();
            aspectDropdown.SetValueWithoutNotify(AspectPresets[aspectIndex].label);
            aspectDropdown.RegisterValueChangedCallback(_ =>
            {
                if (syncingUI) return;
                aspectIndex = Mathf.Clamp(aspectDropdown.index, 0, AspectPresets.Length - 1);
                UpdatePreviewResolutionLabel(previewViewport.contentRect);
                previewViewport.MarkDirtyRepaint();
            });
            lockCameraBtn.clicked += () => { lockCamera = !lockCamera; UpdateCameraLockUI(); };
            frameCharacterBtn.clicked += () => { if (!lockCamera) { FrameCharacter(); previewViewport.MarkDirtyRepaint(); } };

            BindEnvironmentRow(bgVisibleToggle, bgSpriteField, r.Q<Button>("bg-pick-btn"), background);
            BindEnvironmentRow(groundVisibleToggle, groundSpriteField, r.Q<Button>("ground-pick-btn"), ground);
            BindEnvironmentDetails(bgDetails, background);
            BindEnvironmentDetails(groundDetails, ground);

            previewViewport.onGUIHandler = OnPreviewViewportGUI;
            previewViewport.RegisterCallback<GeometryChangedEvent>(evt => UpdatePreviewResolutionLabel(evt.newRect));

            clipDropdown.RegisterValueChangedCallback(_ =>
            {
                if (syncingUI) return;
                int index = clipDropdown.index;
                if (index >= 0 && index < clips.Count)
                {
                    var entry = clips[index];
                    Defer(() => SelectClip(entry));
                }
            });

            playBtn.clicked += () => Run(() => { TogglePlay(); UpdatePlaybackUI(); });
            stopBtn.clicked += () => Run(() =>
            {
                playing = false;
                audio.Stop();
                preview?.Reset();
                UpdatePlaybackUI();
            });
            loopToggle.RegisterValueChangedCallback(evt => loop = evt.newValue);
            speedSlider.RegisterValueChangedCallback(evt =>
            {
                if (syncingUI) return;
                speed = evt.newValue;
                if (speed != 1) audio.Stop();
            });
            r.Q<Button>("speed-reset-btn").clicked += () =>
            {
                speed = 1;
                speedSlider.SetValueWithoutNotify(1);
            };
            frameSlider.RegisterValueChangedCallback(evt =>
            {
                if (syncingUI || preview == null || profile == null) return;
                Run(() =>
                {
                    playing = false;
                    audio.Stop();
                    preview.Seek(evt.newValue / profile.FrameRate);
                    UpdatePlaybackUI();
                });
            });
            soundToggle.RegisterValueChangedCallback(evt =>
            {
                if (syncingUI) return;
                soundEnabled = evt.newValue && audio.Supported;
                soundToggle.SetValueWithoutNotify(soundEnabled);
                audio.Stop();
            });

            addCueBtn.clicked += () => Defer(() =>
            {
                if (profile == null) return;
                Undo.RecordObject(profile, "Add direction event");
                profile.cues.Add(new DirectionCue { label = "새 이펙트", frame = CurrentFrame });
                EditorUtility.SetDirty(profile);
                rebuild = true;
                using (var data = new SerializedObject(profile))
                    data.FindProperty("cues").GetArrayElementAtIndex(profile.cues.Count - 1).isExpanded = true;
            });

            saveProfileBtn.clicked += () =>
            {
                rootVisualElement.focusController?.focusedElement?.Blur();
                Defer(SaveProfile);
            };

            advancedProfileField.RegisterValueChangedCallback(evt =>
            {
                if (syncingUI) return;
                var selected = evt.newValue as DirectionProfile;
                if (selected != profile) Defer(() => ActivateProfile(selected));
            });

            addPrefabField.RegisterValueChangedCallback(evt =>
            {
                if (syncingUI) return;
                var added = evt.newValue as GameObject;
                if (added != null)
                {
                    addPrefabField.SetValueWithoutNotify(null);
                    Defer(() => SelectCharacter(added));
                }
            });

            r.Q<Button>("merge-profiles-btn").clicked += () => Defer(MergeCharacterProfiles);
            r.Q<Button>("new-profile-btn").clicked += () => Defer(NewProfile);
            exportJsonBtn.clicked += () => Run(() => { ExportJson(); RefreshStatusUI(); });
            r.Q<Button>("import-json-btn").clicked += () => Defer(ImportJson);
            r.Q<Button>("create-demo-btn").clicked += () => Defer(() => { DirectionSampleGenerator.CreateDemoSample(); refreshCharacters = true; message = "데모 샘플을 생성했습니다: " + DirectionSampleGenerator.DemoFolder; });
            r.Q<Button>("open-demo-btn").clicked += () => Defer(DirectionSampleGenerator.OpenDemoSample);
        }

        void BindEnvironmentRow(Toggle visibleToggle, ObjectField spriteField, Button pickButton, DirectionEnvironmentLayer layer)
        {
            visibleToggle.RegisterValueChangedCallback(evt =>
            {
                if (syncingUI) return;
                layer.visible = evt.newValue;
                Defer(UpdateEnvironment);
            });
            spriteField.RegisterValueChangedCallback(evt =>
            {
                if (syncingUI) return;
                var sprite = evt.newValue as Sprite;
                if (sprite != layer.sprite)
                {
                    AssignEnvironmentSprite(layer, sprite);
                    Defer(UpdateEnvironment);
                }
            });
            pickButton.clicked += () => ShowEnvironmentImages(layer);
        }

        void BindEnvironmentDetails(EnvironmentDetailRefs refs, DirectionEnvironmentLayer layer)
        {
            refs.position.RegisterValueChangedCallback(evt => { if (syncingUI) return; layer.position = evt.newValue; Defer(UpdateEnvironment); });
            refs.rotation.RegisterValueChangedCallback(evt => { if (syncingUI) return; layer.rotation = evt.newValue; Defer(UpdateEnvironment); });
            refs.scale.RegisterValueChangedCallback(evt => { if (syncingUI) return; layer.scale = evt.newValue; Defer(UpdateEnvironment); });
            refs.sortingLayer.RegisterValueChangedCallback(evt => { if (syncingUI) return; layer.sortingLayer = evt.newValue; Defer(UpdateEnvironment); });
            refs.order.RegisterValueChangedCallback(evt => { if (syncingUI) return; layer.order = evt.newValue; Defer(UpdateEnvironment); });
            refs.size.RegisterValueChangedCallback(evt => { if (syncingUI) return; layer.size = evt.newValue; Defer(UpdateEnvironment); });
        }

        void OnPreviewViewportGUI()
        {
            Rect fullRect = previewViewport.contentRect;
            if (fullRect.width <= 1 || fullRect.height <= 1) return;
            EditorGUI.DrawRect(fullRect, new Color(.06f, .07f, .1f));
            Rect renderRect = GetAspectRect(fullRect);
            EditorGUI.DrawRect(renderRect, new Color(.09f, .11f, .15f));
            if (preview != null)
            {
                var ev = Event.current;
                if (!lockCamera && renderRect.Contains(ev.mousePosition))
                {
                    if (ev.type == EventType.ScrollWheel)
                    {
                        zoom = Mathf.Clamp(zoom * (1 + ev.delta.y * .05f), .1f, 500);
                        ev.Use();
                        previewViewport.MarkDirtyRepaint();
                    }
                    if (ev.type == EventType.MouseDrag && ev.button == 0)
                    {
                        orbit += ev.delta * .4f;
                        ev.Use();
                        previewViewport.MarkDirtyRepaint();
                    }
                }
                if (ev.type == EventType.Repaint) DrawImage(renderRect);
            }

            if (Event.current.type == EventType.Repaint && AspectPresets[aspectIndex].aspect > 0f)
            {
                Color border = new Color(.25f, .8f, .85f, .45f);
                EditorGUI.DrawRect(new Rect(renderRect.x, renderRect.y, renderRect.width, 1), border);
                EditorGUI.DrawRect(new Rect(renderRect.x, renderRect.yMax - 1, renderRect.width, 1), border);
                EditorGUI.DrawRect(new Rect(renderRect.x, renderRect.y, 1, renderRect.height), border);
                EditorGUI.DrawRect(new Rect(renderRect.xMax - 1, renderRect.y, 1, renderRect.height), border);
            }
        }

        Rect GetAspectRect(Rect outer)
        {
            float targetAspect = AspectPresets[aspectIndex].aspect;
            if (targetAspect <= 0f || outer.width <= 0f || outer.height <= 0f)
                return outer;

            float outerAspect = outer.width / outer.height;
            float w, h;
            if (outerAspect > targetAspect)
            {
                h = outer.height;
                w = h * targetAspect;
            }
            else
            {
                w = outer.width;
                h = w / targetAspect;
            }
            return new Rect(outer.x + (outer.width - w) * 0.5f, outer.y + (outer.height - h) * 0.5f, w, h);
        }

        static void SetButtonIcon(Button button, string iconName, string fallbackText)
        {
            if (button == null) return;
            button.Clear();
            var content = EditorGUIUtility.IconContent(iconName);
            if (content != null && content.image != null)
            {
                button.text = string.Empty;
                var img = new Image { image = content.image, scaleMode = ScaleMode.ScaleToFit };
                img.AddToClassList("btn-icon-image");
                button.Add(img);
            }
            else
            {
                button.text = fallbackText;
            }
        }

        void UpdatePlayIcon()
        {
            SetButtonIcon(playBtn, playing ? "PauseButton" : "PlayButton", playing ? "❚❚" : "▶");
            if (playBtn != null) playBtn.tooltip = playing ? "일시정지" : "재생";
        }

        void UpdateCameraLockUI()
        {
            SetButtonIcon(lockCameraBtn, lockCamera ? "IN LockButton on" : "IN LockButton", lockCamera ? "🔒" : "🔓");
            if (lockCameraBtn != null)
            {
                lockCameraBtn.EnableInClassList("btn-icon-active", lockCamera);
                lockCameraBtn.tooltip = lockCamera ? "구도 변환 잠금됨 (클릭하여 해제)" : "구도 변환 잠금 (줌/회전 고정)";
            }
            if (frameCharacterBtn != null) frameCharacterBtn.SetEnabled(!lockCamera);
        }

        void UpdatePreviewResolutionLabel(Rect outerRect)
        {
            if (previewResLabel == null) return;
            Rect rect = GetAspectRect(outerRect);
            if (rect.width <= 0 || rect.height <= 0)
            {
                previewResLabel.text = "1920×1080 · 0%";
                return;
            }
            float ratio = Mathf.Min(rect.width / 1920f, rect.height / 1080f) * 100f;
            previewResLabel.text = $"1920×1080 · {ratio:F0}% ({Mathf.RoundToInt(rect.width)}×{Mathf.RoundToInt(rect.height)})";
        }

        void RefreshUI()
        {
            if (!uiReady) return;
            syncingUI = true;
            try
            {
                bool inPlayMode = EditorApplication.isPlayingOrWillChangePlaymode;
                SetVisible(playModeBanner, inPlayMode);
                SetVisible(mainContent, !inPlayMode);
                if (inPlayMode) return;

                RefreshCharacterUI();
                RefreshEnvironmentUI();
                RefreshClipUI();
                UpdatePlaybackUI();
                RefreshSettingsUI();
                RefreshStatusUI();
                previewViewport.MarkDirtyRepaint();
            }
            finally { syncingUI = false; }
        }

        void RefreshCharacterUI()
        {
            var options = new List<string> { "캐릭터 선택…" };
            options.AddRange(characters.Select(c => c != null ? c.name : "(삭제됨)"));
            int current = pendingCharacter != null ? characters.IndexOf(pendingCharacter) + 1
                : profile != null ? characters.IndexOf(profile.character) + 1 : 0;
            characterDropdown.choices = options;
            characterDropdown.SetValueWithoutNotify(current >= 0 && current < options.Count ? options[current] : options[0]);

            bool hasPending = pendingProfiles != null && pendingProfiles.Count > 0;
            SetVisible(pendingProfilesContainer, hasPending);
            if (hasPending)
            {
                var pendingOptions = new List<string> { "저장 파일 선택…" };
                pendingOptions.AddRange(pendingProfiles.Select(p => AssetDatabase.GetAssetPath(p)));
                pendingProfileDropdown.choices = pendingOptions;
                pendingProfileDropdown.SetValueWithoutNotify(pendingOptions[0]);
            }

            bool hasProfile = profile != null;
            SetVisible(profileStatusContainer, hasProfile);
            if (hasProfile)
            {
                string path = AssetDatabase.GetAssetPath(profile);
                string state = string.IsNullOrEmpty(path) ? "새 프로필 · 아직 파일로 저장하지 않음"
                    : EditorUtility.IsDirty(profile) ? "미저장 변경 있음" : "저장됨";
                int motionCount = profile.AllMotions().Count();
                int cueCount = profile.AllMotions().Sum(m => m?.cues?.Count ?? 0);
                profileStateLabel.text = $"{state} · 전체 {motionCount}개 동작 / 이벤트 {cueCount}개 · 저장은 모든 동작에 적용됩니다.";

                bool hasPath = !string.IsNullOrEmpty(path);
                SetVisible(profilePathField, hasPath);
                if (hasPath) profilePathField.SetValueWithoutNotify(path);

                bool hasFeedback = !string.IsNullOrEmpty(saveFeedback);
                SetVisible(saveFeedbackLabel, hasFeedback);
                if (hasFeedback) saveFeedbackLabel.text = saveFeedback;
            }
        }

        void RefreshEnvironmentUI()
        {
            showHitToggle.SetValueWithoutNotify(showHit);
            showHurtToggle.SetValueWithoutNotify(showHurt);
            bgVisibleToggle.SetValueWithoutNotify(background.visible);
            bgSpriteField.SetValueWithoutNotify(background.sprite);
            groundVisibleToggle.SetValueWithoutNotify(ground.visible);
            groundSpriteField.SetValueWithoutNotify(ground.sprite);

            SyncEnvironmentDetails(bgDetails, background);
            SyncEnvironmentDetails(groundDetails, ground);
        }

        void SyncEnvironmentDetails(EnvironmentDetailRefs refs, DirectionEnvironmentLayer layer)
        {
            refs.position.SetValueWithoutNotify(layer.position);
            refs.rotation.SetValueWithoutNotify(layer.rotation);
            refs.scale.SetValueWithoutNotify(layer.scale);
            var layerNames = SortingLayer.layers.Select(l => l.name).ToList();
            refs.sortingLayer.choices = layerNames;
            refs.sortingLayer.SetValueWithoutNotify(layerNames.Contains(layer.sortingLayer) ? layer.sortingLayer : (layerNames.Count > 0 ? layerNames[0] : ""));
            refs.order.SetValueWithoutNotify(layer.order);
            bool tiled = layer.drawMode != SpriteDrawMode.Simple;
            SetVisible(refs.size, tiled);
            if (tiled) refs.size.SetValueWithoutNotify(layer.size);
        }

        void RefreshClipUI()
        {
            clipDropdown.SetEnabled(profile != null && clips.Count > 0 && !rebuild);
            int current = profile != null ? clips.FindIndex(c => c.clip == profile.clip && c.animatorPath == profile.animatorPath) : -1;
            var labels = new List<string>(clips.Count);
            for (int i = 0; i < clips.Count; i++)
            {
                var entry = clips[i];
                string baseName = clips.Count(other => other.clip.name == entry.clip.name) > 1
                    ? entry.clip.name + " (" + (string.IsNullOrEmpty(entry.animatorPath) ? "본체" : entry.animatorPath.Replace('/', '›')) + ")"
                    : entry.clip.name;
                var motion = profile != null ? profile.AllMotions().FirstOrDefault(m => m != null && m.clip == entry.clip
                    && (m.animatorPath ?? "") == (entry.animatorPath ?? "")) : null;
                labels.Add($"{baseName} — 이벤트 {motion?.cues?.Count ?? 0}개");
            }
            clipDropdown.choices = labels;
            clipDropdown.SetValueWithoutNotify(current >= 0 && current < labels.Count ? labels[current] : "");
            SetVisible(noClipsHelp, profile != null && clips.Count == 0);
        }

        void UpdatePlaybackUI()
        {
            if (!uiReady) return;
            bool wasSyncing = syncingUI;
            syncingUI = true;
            try
            {
                playbackControls.SetEnabled(preview != null && !rebuild);
                UpdatePlayIcon();
                UpdateCameraLockUI();
                UpdatePreviewResolutionLabel(previewViewport.contentRect);
                loopToggle.SetValueWithoutNotify(loop);
                speedSlider.SetValueWithoutNotify(speed);
                soundToggle.SetValueWithoutNotify(soundEnabled);

                bool hasPreview = preview != null && profile != null;
                SetVisible(frameControls, hasPreview);
                if (hasPreview)
                {
                    int maxFrame = Mathf.Max(0, Mathf.FloorToInt(profile.Duration * profile.FrameRate));
                    int frame = Mathf.Clamp(Mathf.RoundToInt(preview.Time * profile.FrameRate), 0, maxFrame);
                    frameSlider.lowValue = 0;
                    frameSlider.highValue = maxFrame;
                    frameSlider.SetValueWithoutNotify(frame);
                    timeInfoLabel.text = $"{preview.Time:F3} / {profile.Duration:F3} s   •   {profile.FrameRate:g} FPS   •   {preview.EffectCount} effects";
                }
                previewViewport.MarkDirtyRepaint();
            }
            finally { syncingUI = wasSyncing; }
        }

        void RefreshSettingsUI()
        {
            bool canEditCues = profile != null && profile.clip != null && !rebuild;
            addCueBtn.SetEnabled(canEditCues);
            saveProfileBtn.SetEnabled(canEditCues);

            bool hasProfile = profile != null;
            SetVisible(currentMotionContainer, hasProfile);
            if (hasProfile)
            {
                currentMotionLabel.text = "현재 동작: " + (profile.clip != null ? profile.clip.name : "선택 안 됨");
                motionSummaryList.Clear();
                foreach (var motion in profile.AllMotions())
                {
                    if (motion == null || motion.clip == null) continue;
                    var row = new VisualElement();
                    row.AddToClassList("motion-summary-row");
                    string name = motion.clip.name + (string.IsNullOrEmpty(motion.animatorPath) ? "" : " · " + motion.animatorPath);
                    row.Add(new Label(name));
                    row.Add(new Label($"이벤트 {motion.cues?.Count ?? 0}개"));
                    motionSummaryList.Add(row);
                }
            }

            RebuildCueList();

            advancedProfileField.SetValueWithoutNotify(profile);
            bool hasCharacter = profile != null && profile.character != null;
            SetVisible(advancedCharacterActions, hasCharacter);
            if (hasCharacter)
                saveTargetLabel.text = $"이 캐릭터의 저장 대상: {profile.AllMotions().Count()}개 동작";
            exportJsonBtn.SetEnabled(profile != null);
        }

        void RebuildCueList()
        {
            cueListContainer.Clear();
            if (serialized == null || profile == null)
            {
                SetVisible(emptyCuesHelp, false);
                return;
            }

            serialized.Update();
            var events = serialized.FindProperty("cues");
            SetVisible(emptyCuesHelp, events.arraySize == 0);

            var trackerRoot = new VisualElement();
            trackerRoot.TrackSerializedObjectValue(serialized, _ =>
            {
                if (profile == null) return;
                EditorUtility.SetDirty(profile);
                rebuild = true;
            });
            cueListContainer.Add(trackerRoot);

            for (int i = 0; i < events.arraySize; i++)
            {
                int index = i;
                var item = events.GetArrayElementAtIndex(i);
                var card = new VisualElement();
                card.AddToClassList("cue-card");

                var propField = new PropertyField(item, "이벤트 " + (i + 1));
                propField.Bind(serialized);
                card.Add(propField);

                var actions = new VisualElement();
                actions.AddToClassList("cue-card-actions");

                var applyFrameBtn = new Button(() => Defer(() =>
                {
                    if (serialized == null || profile == null || index >= profile.cues.Count) return;
                    serialized.Update();
                    serialized.FindProperty("cues").GetArrayElementAtIndex(index).FindPropertyRelative("frame").intValue = CurrentFrame;
                    if (serialized.ApplyModifiedProperties())
                    {
                        EditorUtility.SetDirty(profile);
                        rebuild = true;
                    }
                })) { text = "현재 프레임", tooltip = "현재 프리뷰 프레임을 이 이벤트에 적용" };
                applyFrameBtn.AddToClassList("btn-md");

                var deleteBtn = new Button(() => Defer(() =>
                {
                    if (profile == null || index >= profile.cues.Count) return;
                    Undo.RecordObject(profile, "Delete direction event");
                    profile.cues.RemoveAt(index);
                    EditorUtility.SetDirty(profile);
                    rebuild = true;
                })) { text = "삭제", tooltip = "이 이벤트 삭제" };
                deleteBtn.AddToClassList("btn-sm");

                actions.Add(applyFrameBtn);
                actions.Add(deleteBtn);
                card.Add(actions);
                trackerRoot.Add(card);
            }
        }

        void RefreshStatusUI()
        {
            if (statusHelpBox != null) statusHelpBox.text = message;
        }

        static void SetVisible(VisualElement element, bool visible)
        {
            if (element == null) return;
            element.EnableInClassList("hidden", !visible);
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void BuildPreview()
        {
            bool sameClip = preview != null && profile != null && previewCharacter == profile.character && previewClip == profile.clip;
            float previousTime = sameClip ? preview.Time : 0;
            Release();
            regions.Clear();
            clips = DirectionCharacterCatalog.Clips(profile != null ? profile.character : null);
            if (profile != null)
                foreach (var motion in profile.AllMotions())
                    if (motion != null && motion.clip != null && !clips.Any(c => c.clip == motion.clip && c.animatorPath == (motion.animatorPath ?? "")))
                        clips.Add(new DirectionCharacterCatalog.ClipEntry { clip = motion.clip, animatorPath = motion.animatorPath ?? "" });
            serialized?.Dispose();
            serialized = profile != null ? new SerializedObject(profile) : null;
            if (profile == null || profile.character == null || profile.clip == null)
            {
                message = "Assign a character prefab and animation clip, or click '데모 샘플 열기'.";
                RefreshUI();
                return;
            }
            profile.Validate();
            regions = DirectionGeometry.Discover(profile.character);
            preview = new DirectionPreview(profile);
            preview.SetEnvironment(background, ground);
            previewCharacter = profile.character;
            previewClip = profile.clip;
            if (sameClip) preview.Seek(Mathf.Min(previousTime, profile.Duration));
            else FrameCharacter();
            message = "연출 미리보기 · 저장은 연출 프로필에 적용됩니다. 원본 씬과 프리팹은 수정하지 않습니다.";
            RefreshUI();
        }

        void FrameCharacter()
        {
            if (preview?.Character == null) return;
            var renderers = preview.Character.GetComponentsInChildren<Renderer>();
            var bounds = new Bounds(preview.Character.transform.position, Vector3.one);
            foreach (var renderer in renderers)
                if (!(renderer is ParticleSystemRenderer)) bounds.Encapsulate(renderer.bounds);
            focus = bounds.center;
            zoom = Mathf.Max(1, bounds.extents.magnitude * 1.2f);
            orbit = Vector2.zero;
        }

        void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            float delta = Mathf.Min(.1f, (float)(now - lastTick));
            lastTick = now;
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (refreshCharacters)
            {
                refreshCharacters = false;
                characters = DirectionCharacterCatalog.Characters();
                foreach (var character in registeredCharacters)
                    if (character != null && !characters.Contains(character)) characters.Add(character);
                if (profile != null && profile.character != null && !characters.Contains(profile.character)) characters.Add(profile.character);
                RefreshUI();
            }
            if (rebuild)
            {
                rebuild = false;
                Run(BuildPreview);
            }
            if (!playing || preview == null) return;
            Run(() =>
            {
                float before = preview.Time;
                float target = Mathf.Min(profile.Duration, before + delta * speed);
                preview.Seek(target);
                PlayCues(before, target);
                if (target >= profile.Duration)
                {
                    audio.Stop();
                    if (loop) { preview.Reset(); PlayCues(-1, 0); }
                    else playing = false;
                }
            });
            UpdatePlaybackUI();
        }

        void PlayCues(float previous, float current)
        {
            if (!soundEnabled || speed != 1) return;
            foreach (var cue in profile.cues.OrderBy(c => c.frame))
            {
                float start = cue.frame / profile.FrameRate;
                if (start > previous && start <= current) audio.Play(cue.sound, current - start);
            }
        }

        int CurrentFrame => preview != null && profile != null ? Mathf.RoundToInt(preview.Time * profile.FrameRate) : 0;
        void Defer(Action action) => EditorApplication.delayCall += () => { if (this != null) { Run(action); RefreshUI(); } };

        void SelectCharacter(GameObject character)
        {
            if (profile != null && profile.character == character) return;
            if (character != null && !registeredCharacters.Contains(character)) registeredCharacters.Add(character);
            var preferred = AssetDatabase.LoadAssetAtPath<DirectionProfile>(AssetDatabase.GUIDToAssetPath(EditorPrefs.GetString(ProfilePreferenceKey(character), "")));
            var draft = preferred != null && preferred.character == character ? preferred
                : drafts.Where(p => p != null && p.character == character)
                    .OrderByDescending(p => Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(p)) == character.name + "_Direction").FirstOrDefault();
            if (profile != null && !drafts.Contains(profile)) drafts.Add(profile);
            if (draft == null)
            {
                var saved = FindCharacterProfiles(character);
                var unified = saved.Where(p => p.prefabProfile).ToList();
                var remembered = AssetDatabase.LoadAssetAtPath<DirectionProfile>(AssetDatabase.GUIDToAssetPath(EditorPrefs.GetString(ProfilePreferenceKey(character), "")));
                var named = unified.Where(p => Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(p)) == character.name + "_Direction").ToList();
                if (remembered != null && saved.Contains(remembered)) draft = remembered;
                else if (named.Count == 1) draft = named[0];
                else if (unified.Count == 1) draft = unified[0];
                else if (unified.Count > 1)
                {
                    pendingCharacter = character;
                    pendingProfiles = unified;
                    Release();
                    serialized?.Dispose();
                    serialized = null;
                    profile = null;
                    clips.Clear();
                    regions.Clear();
                    rebuild = false;
                    message = "사용할 연출 프로필을 선택하세요. 저장 데이터는 변경하지 않았습니다.";
                    return;
                }
                else
                {
                    draft = CreateInstance<DirectionProfile>();
                    try
                    {
                        draft.name = character != null ? character.name + "_Direction" : "DirectionProfile";
                        DirectionCharacterCatalog.AssignCharacter(draft, character);
                        draft.Merge(saved);
                        draft.prefabProfile = true;
                    }
                    catch { DestroyImmediate(draft); throw; }
                }
                drafts.Add(draft);
            }
            ActivateProfile(draft);
        }

        static string ProfilePreferenceKey(GameObject character) => "TA.DirectionTool.Profile." + Application.dataPath + "."
            + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(character));

        void RememberProfile()
        {
            if (profile == null || profile.character == null || !EditorUtility.IsPersistent(profile)) return;
            EditorPrefs.SetString(ProfilePreferenceKey(profile.character), AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(profile)));
        }

        void ActivateProfile(DirectionProfile selected)
        {
            FlushEventEdits();
            if (profile != null && !drafts.Contains(profile)) drafts.Add(profile);
            profile = selected;
            if (selected != null) { drafts.Remove(selected); drafts.Insert(0, selected); }
            pendingCharacter = null;
            pendingProfiles = null;
            RememberProfile();
            rebuild = true;
            refreshCharacters = true;
            saveFeedback = null;
        }

        void SelectClip(DirectionCharacterCatalog.ClipEntry entry)
        {
            if (profile == null) return;
            FlushEventEdits();
            Undo.RecordObject(profile, "Select character motion");
            profile.SelectMotion(entry.clip, entry.animatorPath);
            EditorUtility.SetDirty(profile);
            rebuild = true;
        }

        static List<DirectionProfile> FindCharacterProfiles(GameObject character) =>
            AssetDatabase.FindAssets("t:DirectionProfile").Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<DirectionProfile>).Where(p => p != null && p.character == character).ToList();

        void MergeCharacterProfiles()
        {
            if (profile == null || profile.character == null) return;
            var merged = CreateInstance<DirectionProfile>();
            try
            {
                merged.character = profile.character;
                merged.name = profile.character.name + "_Direction";
                merged.Merge(new[] { profile }.Concat(drafts.Where(p => p != null && p.character == profile.character))
                    .Concat(FindCharacterProfiles(profile.character)).Distinct());
                merged.ValidateAll();
                profile = merged;
                RetainCharacterDraft();
                rebuild = true;
                message = "모든 동작을 합쳤습니다. 전체 저장으로 새 통합 프로필을 저장하세요. 기존 파일은 유지됩니다.";
            }
            catch { DestroyImmediate(merged); throw; }
        }

        void RetainCharacterDraft()
        {
            foreach (var old in drafts.Where(p => p != null && p != profile && p.character == profile.character).ToArray())
            {
                drafts.Remove(old);
                if (!EditorUtility.IsPersistent(old)) DestroyImmediate(old);
            }
            if (!drafts.Contains(profile)) drafts.Add(profile);
        }

        void SaveProfile()
        {
            FlushEventEdits();
            profile.ValidateAll();
            if (!EditorUtility.IsPersistent(profile))
            {
                string path = ChooseProfilePath("캐릭터 전체 연출 저장", profile.character);
                if (string.IsNullOrEmpty(path)) { saveFeedback = "저장 취소 · 편집 내용은 아직 창에만 있습니다."; return; }
                if (AssetDatabase.LoadMainAssetAtPath(path) != null) throw new InvalidOperationException("기존 파일을 덮어쓰지 않습니다. 새 파일명을 선택하세요.");
                AssetDatabase.CreateAsset(profile, path);
            }
            profile.prefabProfile = true;
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
            RememberProfile();
            saveFeedback = $"마지막 전체 저장: {DateTime.Now:HH:mm:ss} · {profile.AllMotions().Count()}개 동작 / 이벤트 {profile.AllMotions().Sum(m => m.cues.Count)}개";
            message = saveFeedback;
        }

        void FlushEventEdits()
        {
            if (serialized != null && serialized.targetObject == profile && serialized.ApplyModifiedProperties())
                EditorUtility.SetDirty(profile);
        }

        string ChooseProfilePath(string title, GameObject character)
        {
            string existingPath = profile != null && profile.character == character ? AssetDatabase.GetAssetPath(profile) : "";
            if (string.IsNullOrEmpty(existingPath) && character != null)
            {
                var existing = FindCharacterProfiles(character).OrderByDescending(p => p.prefabProfile).FirstOrDefault();
                if (existing != null) existingPath = AssetDatabase.GetAssetPath(existing);
            }
            string folder = string.IsNullOrEmpty(existingPath) ? DirectionSampleGenerator.DefaultProfileFolder : Path.GetDirectoryName(existingPath).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder))
            {
                DirectionSampleGenerator.EnsureFolder(DirectionSampleGenerator.DefaultProfileFolder);
                folder = DirectionSampleGenerator.DefaultProfileFolder;
            }
            string filename = character != null ? character.name + "_Direction" : "DirectionProfile";
            string proposed = AssetDatabase.GenerateUniqueAssetPath(folder + "/" + filename + ".asset");
            return EditorUtility.SaveFilePanelInProject(title, Path.GetFileNameWithoutExtension(proposed), "asset",
                "이 프리팹의 모든 동작 이벤트를 저장합니다.", folder);
        }

        void UpdateEnvironment()
        {
            if (preview != null) preview.SetEnvironment(background, ground);
            RefreshEnvironmentUI();
            previewViewport?.MarkDirtyRepaint();
        }

        void AssignEnvironmentSprite(DirectionEnvironmentLayer layer, Sprite sprite)
        {
            layer.sprite = sprite;
            layer.material = null;
            layer.color = Color.white;
            layer.drawMode = SpriteDrawMode.Simple;
            layer.flipX = layer.flipY = false;
            layer.visible = sprite != null;
        }

        void ShowEnvironmentImages(DirectionEnvironmentLayer layer)
        {
            var menu = new GenericMenu();
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                if (!scene.isLoaded || UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(scene)) continue;
                var roots = scene.GetRootGameObjects();
                foreach (var source in roots.SelectMany(r => r.GetComponentsInChildren<SpriteRenderer>(true)))
                {
                    if (source.sprite == null) continue;
                    var selected = source;
                    menu.AddItem(new GUIContent("열린 씬/" + scene.name + "/" + source.name + " [" + source.GetInstanceID() + "]"), false,
                        () => Defer(() => { if (selected != null) { layer.ReadSceneRenderer(selected, Vector3.zero); UpdateEnvironment(); } }));
                }
            }
            foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { "Assets" }).Take(60))
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid));
                if (sprite == null) continue;
                var selected = sprite;
                menu.AddItem(new GUIContent("프로젝트 스프라이트/" + sprite.name), layer.sprite == sprite,
                    () => Defer(() => { AssignEnvironmentSprite(layer, selected); UpdateEnvironment(); }));
            }
            if (menu.GetItemCount() == 0) menu.AddDisabledItem(new GUIContent("선택 가능한 스프라이트가 없습니다. 직접 지정하세요."));
            menu.ShowAsContext();
        }

        void TogglePlay()
        {
            playing = !playing;
            if (!playing) { audio.Stop(); return; }
            if (preview.Time >= profile.Duration) preview.Reset();
            if (preview.Time == 0) PlayCues(-1, 0);
            else if (soundEnabled && speed == 1)
            {
                var cue = profile.cues.Where(c => c.sound != null && c.frame / profile.FrameRate <= preview.Time)
                    .OrderByDescending(c => c.frame).FirstOrDefault();
                if (cue != null) audio.Play(cue.sound, preview.Time - cue.frame / profile.FrameRate);
            }
            lastTick = EditorApplication.timeSinceStartup;
        }

        void DrawImage(Rect rect)
        {
            var camera = preview.renderer.camera;
            camera.orthographicSize = zoom;
            var rotation = Quaternion.Euler(-orbit.y, orbit.x, 0);
            camera.transform.SetPositionAndRotation(focus + rotation * new Vector3(0, 0, -100), rotation);
            preview.renderer.BeginPreview(rect, GUIStyle.none);
            Texture image;
            try { preview.renderer.Render(); }
            finally { image = preview.renderer.EndPreview(); }
            GUI.DrawTexture(rect, image, ScaleMode.StretchToFill, false);
            Handles.BeginGUI();
            try
            {
                foreach (var region in regions)
                {
                    if (region.attack ? !showHit : !showHurt) continue;
                    if (!DirectionGeometry.TryRead(preview.Character, region, out var bounds, out bool active)) continue;
                    Handles.color = !active ? Color.gray : region.attack ? new Color(1, .5f, .15f) : Color.cyan;
                    Vector3 min = bounds.min, max = bounds.max;
                    var corners = new[] { new Vector3(min.x, min.y, bounds.center.z), new Vector3(max.x, min.y, bounds.center.z), new Vector3(max.x, max.y, bounds.center.z), new Vector3(min.x, max.y, bounds.center.z) };
                    var points = corners.Select(p => { var v = camera.WorldToViewportPoint(p); return new Vector3(rect.x + v.x * rect.width, rect.yMax - v.y * rect.height); }).ToArray();
                    Handles.DrawAAPolyLine(2, points[0], points[1], points[2], points[3], points[0]);
                }
            }
            finally { Handles.color = Color.white; Handles.EndGUI(); }
        }

        void NewProfile()
        {
            string path = ChooseProfilePath("새 연출 프로필", profile != null ? profile.character : null);
            if (string.IsNullOrEmpty(path)) return;
            if (AssetDatabase.LoadMainAssetAtPath(path) != null) throw new InvalidOperationException("새 파일명을 선택하세요. 기존 프로필은 덮어쓰지 않습니다.");
            var created = CreateInstance<DirectionProfile>();
            created.prefabProfile = true;
            if (profile != null)
            {
                created.character = profile.character;
                created.clip = profile.clip;
                created.animatorPath = profile.animatorPath;
            }
            AssetDatabase.CreateAsset(created, path);
            profile = created;
            rebuild = true;
        }

        void ExportJson()
        {
            string json = DirectionJson.Export(profile);
            string path = EditorUtility.SaveFilePanel("Export Direction JSON", "", profile.name, "json");
            if (string.IsNullOrEmpty(path)) return;
            File.WriteAllText(path, json);
            message = "Exported: " + path;
        }

        void ImportJson()
        {
            string path = EditorUtility.OpenFilePanel("Import Direction JSON", "", "json");
            if (string.IsNullOrEmpty(path)) return;
            var imported = DirectionJson.Import(File.ReadAllText(path));
            try
            {
                string target = ChooseProfilePath("가져온 연출 프로필 저장", imported.character);
                if (string.IsNullOrEmpty(target)) return;
                if (AssetDatabase.LoadMainAssetAtPath(target) != null) throw new InvalidOperationException("새 파일명을 선택하세요. 기존 프로필은 덮어쓰지 않습니다.");
                AssetDatabase.CreateAsset(imported, target);
                profile = imported;
                imported = null;
                rebuild = true;
            }
            finally { if (imported != null) DestroyImmediate(imported); }
        }
    }
}

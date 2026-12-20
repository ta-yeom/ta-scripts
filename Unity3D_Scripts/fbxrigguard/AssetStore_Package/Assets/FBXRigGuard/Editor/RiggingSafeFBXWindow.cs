// ============================================================================
// Script Name : RiggingSafeFBXWindow.cs
// Version     : v2.0.0 (Asset Store Release)
// Created     : 2026-12-20
// Updated     : 2026-12-21
// Author      : Manho Yeom (염만호) | https://ta-yeom.github.io
// Description : Unified FBX RigGuard GUI Toolbox with EN/KO toggle (defaults
//               to English), traffic-light lamp, iOS-style Always-On switch,
//               1-Shot Auto-OFF, Manual Sync, 1-Click Backup Rollback, and
//               automatic Unity Dark/Light skin adaptation.
// ============================================================================

using System.IO;
using UnityEditor;
using UnityEngine;

namespace TaYeom.FBXRigGuard
{
    /// <summary>
    /// Compact EditorWindow opened via Tools > FBX RigGuard.
    /// Provides zero-clutter control over rigging-safe FBX reimports and 1-click backup restore.
    /// </summary>
    public class RiggingSafeFBXWindow : EditorWindow
    {
        private const string WindowMenuPath = "Tools/FBX RigGuard";
        private const string PackageVersion = "v2.0";

        private float _switchT;
        private double _lastFrameTime;
        private Vector2 _scrollPos;

        private static Texture2D _circleTex;
        private static Texture2D _lampGlowTex;

        [MenuItem(WindowMenuPath, false, 10)]
        public static void OpenWindow()
        {
            RiggingSafeFBXWindow win = GetWindow<RiggingSafeFBXWindow>(false, "FBX RigGuard", true);
            win.minSize = new Vector2(320f, 470f);
            win.maxSize = new Vector2(520f, 720f);
            win.Show();
        }

        private void OnEnable()
        {
            _switchT = RiggingSafeFBXPostprocessor.IsAlwaysOn ? 1f : 0f;
            _lastFrameTime = EditorApplication.timeSinceStartup;
            RiggingSafeFBXPostprocessor.OnStateChanged += HandleExternalStateChanged;
        }

        private void OnDisable()
        {
            RiggingSafeFBXPostprocessor.OnStateChanged -= HandleExternalStateChanged;
        }

        private void OnSelectionChange()
        {
            Repaint();
        }

        private void HandleExternalStateChanged()
        {
            Repaint();
        }

        private void OnGUI()
        {
            bool isDark = EditorGUIUtility.isProSkin;
            bool ko = RiggingSafeFBXPostprocessor.IsKorean;
            RigGuardSyncMode mode = RiggingSafeFBXPostprocessor.CurrentMode;
            bool isOn = mode != RigGuardSyncMode.Off;
            bool isAlwaysOn = mode == RigGuardSyncMode.AlwaysOn;
            bool isOneShot = mode == RigGuardSyncMode.OneShot;

            // Smooth iOS-style slide animation
            double now = EditorApplication.timeSinceStartup;
            float dt = Mathf.Clamp((float)(now - _lastFrameTime), 0.001f, 0.05f);
            _lastFrameTime = now;
            float targetT = isAlwaysOn ? 1f : 0f;
            if (!Mathf.Approximately(_switchT, targetT))
            {
                _switchT = Mathf.MoveTowards(_switchT, targetT, dt * 8.5f);
                Repaint();
            }

            // Colors adapted to Unity's active Dark or Light skin
            Color cardBg = isDark ? new Color(0.18f, 0.19f, 0.21f, 1f) : new Color(0.84f, 0.85f, 0.87f, 1f);
            Color cardBorder = isDark ? new Color(0.11f, 0.11f, 0.12f, 1f) : new Color(0.62f, 0.63f, 0.65f, 1f);
            Color descColor = isDark ? new Color(0.68f, 0.71f, 0.76f, 1f) : new Color(0.28f, 0.30f, 0.34f, 1f);
            Color titleColor = isDark ? new Color(0.93f, 0.94f, 0.96f, 1f) : new Color(0.10f, 0.11f, 0.13f, 1f);

            GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 12,
                normal = { textColor = titleColor }
            };
            GUIStyle descStyle = new GUIStyle(EditorStyles.wordWrappedMiniLabel)
            {
                fontSize = 11,
                normal = { textColor = descColor },
                padding = new RectOffset(2, 2, 2, 0)
            };
            GUIStyle miniMutedStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                fontSize = 10,
                normal = { textColor = descColor }
            };

            EditorGUILayout.BeginVertical(new GUIStyle { padding = new RectOffset(10, 10, 6, 8) });

            // ================================================================
            // Top Utility Row: Version Tag + [EN | 한] Language Switcher
            // ================================================================
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"FBX RigGuard {PackageVersion}", miniMutedStyle, GUILayout.Height(18f));
            GUILayout.FlexibleSpace();
            DrawLanguageToggle(ko);
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(4f);

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

            // ================================================================
            // 1. Traffic-Light Status Card (Red OFF / Green ON)
            // ================================================================
            DrawStatusLampCard(mode, isOn, isDark, ko, cardBg, cardBorder, titleColor, descColor);

            GUILayout.Space(7f);

            // ================================================================
            // 2. Always On (iOS-Style Slide Switch)
            // ================================================================
            BeginCard(cardBg, cardBorder);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(ko ? "계속 켜기" : "Always On", titleStyle, GUILayout.Height(24f));
            GUILayout.FlexibleSpace();
            Rect switchRect = GUILayoutUtility.GetRect(48f, 24f, GUILayout.Width(48f), GUILayout.Height(24f));
            if (DrawIOSToggleSwitch(switchRect, _switchT, isDark))
            {
                RiggingSafeFBXPostprocessor.SetAlwaysOn(!isAlwaysOn);
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField(
                ko
                    ? "켜 두면 탐색기에서 FBX를 덮어쓸 때마다 매번 자동으로 본을 복구합니다."
                    : "Automatically repairs linked prefabs on every FBX overwrite or reimport.",
                descStyle);
            EndCard();

            GUILayout.Space(6f);

            // ================================================================
            // 3. 1-Shot Auto-OFF Button
            // ================================================================
            BeginCard(cardBg, cardBorder);
            Color prevBg = GUI.backgroundColor;
            if (isOneShot)
            {
                GUI.backgroundColor = new Color(0.28f, 0.78f, 0.42f, 1f);
            }
            string oneShotBtnLabel = isOneShot
                ? (ko ? "1회 대기 중 (클릭 시 취소)" : "1-Shot Armed (Click to Cancel)")
                : (ko ? "1회만 복구 후 OFF" : "1-Shot Auto-OFF");
            if (GUILayout.Button(oneShotBtnLabel, GUILayout.Height(28f)))
            {
                RiggingSafeFBXPostprocessor.ToggleOneShot();
            }
            GUI.backgroundColor = prevBg;
            EditorGUILayout.LabelField(
                ko
                    ? "다음 FBX 덮어쓰기 1회만 자동 복구한 뒤 자동으로 꺼지고 콘솔에 알립니다."
                    : "Repairs the next FBX overwrite once, then switches back OFF automatically.",
                descStyle);
            EndCard();

            GUILayout.Space(6f);

            // ================================================================
            // 4. Sync Selected FBX Now (Manual Rescue)
            // ================================================================
            string selectedFbx = RiggingSafeFBXPostprocessor.GetSelectedFbxPath();
            bool hasFbxSelected = !string.IsNullOrEmpty(selectedFbx);

            BeginCard(cardBg, cardBorder);
            using (new EditorGUI.DisabledScope(!hasFbxSelected))
            {
                string syncBtnLabel = hasFbxSelected
                    ? (ko
                        ? $"선택 FBX 복구  ({Path.GetFileName(selectedFbx)})"
                        : $"Sync Selected FBX  ({Path.GetFileName(selectedFbx)})")
                    : (ko ? "선택 FBX 복구" : "Sync Selected FBX");
                if (GUILayout.Button(syncBtnLabel, GUILayout.Height(28f)))
                {
                    RiggingSafeFBXPostprocessor.SyncSelectedFbxNow();
                }
            }
            EditorGUILayout.LabelField(
                hasFbxSelected
                    ? (ko
                        ? "선택한 FBX에 연결된 프리팹과 베리언트의 본 배열을 지금 바로 복구합니다."
                        : "Immediately remaps bones and Avatar on all prefabs linked to this FBX.")
                    : (ko
                        ? "OFF 상태에서 이미 덮어써 깨진 FBX를 Project 창에서 선택 후 눌러 복구합니다."
                        : "Select an .fbx in the Project window to rescue prefabs overwritten while OFF."),
                descStyle);
            EndCard();

            GUILayout.Space(6f);

            // ================================================================
            // 5. Restore Last Backup (1-Click Lossless Rollback)
            // ================================================================
            bool hasBackup = RiggingSafeBackupManager.HasAvailableBackup();
            string backupInfo = RiggingSafeBackupManager.GetLatestBackupSummary(ko);

            BeginCard(cardBg, cardBorder);
            using (new EditorGUI.DisabledScope(!hasBackup))
            {
                string restoreBtnLabel = ko ? "이전 백업 복원" : "Restore Last Backup";
                if (GUILayout.Button(restoreBtnLabel, GUILayout.Height(26f)))
                {
                    bool confirm = EditorUtility.DisplayDialog(
                        ko ? "FBX RigGuard 백업 복원" : "Restore FBX RigGuard Backup",
                        ko
                            ? $"가장 최근 백업으로 프리팹을 원복할까요?\n\n{backupInfo}\n\n현재 프리팹 변경 사항이 덮어써집니다."
                            : $"Restore prefabs from the most recent pre-sync backup?\n\n{backupInfo}\n\nCurrent prefab changes will be overwritten.",
                        ko ? "복원" : "Restore",
                        ko ? "취소" : "Cancel");

                    if (confirm)
                    {
                        RiggingSafeFBXPostprocessor.RestoreLastBackup();
                    }
                }
            }
            EditorGUILayout.LabelField(
                hasBackup
                    ? (ko ? $"최근 백업: {backupInfo}" : $"Latest backup: {backupInfo}")
                    : (ko
                        ? "프리팹 갱신 직전 Library/ 폴더에 자동 백업되어 원클릭 복구가 가능합니다."
                        : "Modified prefabs are auto-backed up under Library/ for safe 1-click rollback."),
                descStyle);
            EndCard();

            GUILayout.Space(6f);

            // ================================================================
            // 6. Optional Import Profile
            // ================================================================
            FBXImportProfile activeProfile = FBXImportProfile.FindActiveProfile();
            BeginCard(cardBg, cardBorder);
            string profileBtnLabel = activeProfile != null
                ? (ko ? "프로파일 열기" : "Open Profile")
                : (ko ? "프로파일 생성 (선택)" : "Create Profile (Optional)");
            if (GUILayout.Button(profileBtnLabel, GUILayout.Height(26f)))
            {
                FBXImportProfile.SelectOrCreateProfile(ko);
            }
            EditorGUILayout.LabelField(
                activeProfile != null
                    ? (ko
                        ? $"프로파일 적용 중 ({activeProfile.name}) · 폴더 필터 및 임포트 규칙 설정"
                        : $"Active profile ({activeProfile.name}) · Folder filters & optional import rules")
                    : (ko
                        ? "특정 폴더 제한이나 임포트 규칙이 필요할 때만 선택적으로 생성합니다."
                        : "Optional. Create only if you need folder filters or custom ModelImporter rules."),
                descStyle);
            EndCard();

            EditorGUILayout.EndScrollView();

            GUILayout.Space(4f);

            // Bottom Recent Status Footer
            GUIStyle footerStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                fontSize = 10,
                normal = { textColor = descColor },
                alignment = TextAnchor.MiddleLeft
            };
            string prefix = ko ? "최근: " : "Last: ";
            EditorGUILayout.LabelField(prefix + RiggingSafeFBXPostprocessor.LastStatusSummary, footerStyle);

            EditorGUILayout.EndVertical();
        }

        private static void DrawLanguageToggle(bool isKorean)
        {
            Color prevBg = GUI.backgroundColor;

            GUI.backgroundColor = !isKorean ? new Color(0.28f, 0.56f, 0.90f, 1f) : prevBg;
            if (GUILayout.Button("EN", EditorStyles.miniButtonLeft, GUILayout.Width(30f), GUILayout.Height(18f)))
            {
                RiggingSafeFBXPostprocessor.IsKorean = false;
            }

            GUI.backgroundColor = isKorean ? new Color(0.28f, 0.56f, 0.90f, 1f) : prevBg;
            if (GUILayout.Button("한", EditorStyles.miniButtonRight, GUILayout.Width(30f), GUILayout.Height(18f)))
            {
                RiggingSafeFBXPostprocessor.IsKorean = true;
            }

            GUI.backgroundColor = prevBg;
        }

        private static void DrawStatusLampCard(
            RigGuardSyncMode mode,
            bool isOn,
            bool isDark,
            bool ko,
            Color cardBg,
            Color cardBorder,
            Color titleColor,
            Color descColor)
        {
            Rect boxRect = GUILayoutUtility.GetRect(10f, 54f, GUILayout.ExpandWidth(true));
            DrawRoundedBox(boxRect, cardBg, cardBorder);

            float lampSize = 26f;
            Rect socketRect = new Rect(boxRect.x + 12f, boxRect.y + (boxRect.height - lampSize) * 0.5f, lampSize, lampSize);
            Color lampColor = isOn
                ? new Color(0.20f, 0.82f, 0.36f, 1f)   // Green (ON)
                : new Color(0.88f, 0.25f, 0.25f, 1f);  // Red (OFF)

            Rect glowRect = new Rect(socketRect.x - 5f, socketRect.y - 5f, lampSize + 10f, lampSize + 10f);
            Color prevCol = GUI.color;
            GUI.color = new Color(lampColor.r, lampColor.g, lampColor.b, isDark ? 0.36f : 0.26f);
            GUI.DrawTexture(glowRect, GetLampGlowTexture());

            GUI.color = isDark ? new Color(0.08f, 0.09f, 0.10f, 1f) : new Color(0.35f, 0.36f, 0.38f, 1f);
            GUI.DrawTexture(new Rect(socketRect.x - 1.5f, socketRect.y - 1.5f, lampSize + 3f, lampSize + 3f), GetCircleTexture());

            GUI.color = lampColor;
            GUI.DrawTexture(socketRect, GetCircleTexture());

            GUI.color = new Color(1f, 1f, 1f, 0.38f);
            GUI.DrawTexture(new Rect(socketRect.x + 5f, socketRect.y + 4f, 10f, 6f), GetCircleTexture());
            GUI.color = prevCol;

            string stateTitle;
            string stateSub;
            if (mode == RigGuardSyncMode.AlwaysOn)
            {
                stateTitle = ko ? "켜짐 · 계속 켜기 (ON)" : "ACTIVE · Always On";
                stateSub = ko ? "FBX 덮어쓰기 시 매번 자동 복구 실행" : "Auto-repairing prefabs on every FBX import";
            }
            else if (mode == RigGuardSyncMode.OneShot)
            {
                stateTitle = ko ? "켜짐 · 1회 대기 중 (ON)" : "ARMED · 1-Shot Auto-OFF";
                stateSub = ko ? "다음 FBX 1회 복구 완료 후 자동 OFF" : "Will repair next FBX once, then turn OFF";
            }
            else
            {
                stateTitle = ko ? "꺼짐 (OFF)" : "STANDBY (OFF)";
                stateSub = ko ? "일반 Unity 모드 · FBX 자동 개입 안 함" : "Standard Unity mode · Zero import overhead";
            }

            GUIStyle stTitle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 12,
                normal = { textColor = titleColor }
            };
            GUIStyle stSub = new GUIStyle(EditorStyles.miniLabel)
            {
                fontSize = 10,
                normal = { textColor = descColor }
            };

            float textX = socketRect.xMax + 11f;
            float textW = boxRect.xMax - textX - 10f;
            GUI.Label(new Rect(textX, boxRect.y + 9f, textW, 18f), stateTitle, stTitle);
            GUI.Label(new Rect(textX, boxRect.y + 28f, textW, 16f), stateSub, stSub);
        }

        private static bool DrawIOSToggleSwitch(Rect rect, float t, bool isDark)
        {
            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);

            Color offTrack = isDark ? new Color(0.30f, 0.32f, 0.35f, 1f) : new Color(0.66f, 0.68f, 0.71f, 1f);
            Color onTrack = new Color(0.20f, 0.78f, 0.35f, 1f);
            Color trackColor = Color.Lerp(offTrack, onTrack, t);

            float h = rect.height;
            float r = h * 0.5f;
            Color prev = GUI.color;

            GUI.color = trackColor;
            GUI.DrawTexture(new Rect(rect.x, rect.y, h, h), GetCircleTexture());
            GUI.DrawTexture(new Rect(rect.xMax - h, rect.y, h, h), GetCircleTexture());
            GUI.DrawTexture(new Rect(rect.x + r, rect.y, Mathf.Max(0f, rect.width - h), h), EditorGUIUtility.whiteTexture);

            float pad = 2.5f;
            float knobSize = h - pad * 2f;
            float knobX = Mathf.Lerp(rect.x + pad, rect.xMax - pad - knobSize, t);
            Rect knobRect = new Rect(knobX, rect.y + pad, knobSize, knobSize);

            GUI.color = new Color(0f, 0f, 0f, 0.22f);
            GUI.DrawTexture(new Rect(knobRect.x, knobRect.y + 1f, knobSize, knobSize), GetCircleTexture());

            GUI.color = Color.white;
            GUI.DrawTexture(knobRect, GetCircleTexture());
            GUI.color = prev;

            return clicked;
        }

        private static void BeginCard(Color bg, Color border)
        {
            Rect r = EditorGUILayout.BeginVertical(new GUIStyle { padding = new RectOffset(10, 10, 7, 7) });
            if (Event.current.type == EventType.Repaint)
            {
                DrawRoundedBox(r, bg, border);
            }
        }

        private static void EndCard()
        {
            EditorGUILayout.EndVertical();
        }

        private static void DrawRoundedBox(Rect rect, Color fill, Color border)
        {
            EditorGUI.DrawRect(rect, border);
            EditorGUI.DrawRect(new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, rect.height - 2f), fill);
        }

        private static Texture2D GetCircleTexture()
        {
            if (_circleTex != null)
            {
                return _circleTex;
            }

            const int size = 64;
            _circleTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            float half = (size - 1) * 0.5f;
            float radius = half - 1.2f;
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - dist + 0.8f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            _circleTex.SetPixels(pixels);
            _circleTex.Apply();
            return _circleTex;
        }

        private static Texture2D GetLampGlowTexture()
        {
            if (_lampGlowTex != null)
            {
                return _lampGlowTex;
            }

            const int size = 64;
            _lampGlowTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            float half = (size - 1) * 0.5f;
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - dist);
                    alpha = alpha * alpha;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            _lampGlowTex.SetPixels(pixels);
            _lampGlowTex.Apply();
            return _lampGlowTex;
        }
    }
}

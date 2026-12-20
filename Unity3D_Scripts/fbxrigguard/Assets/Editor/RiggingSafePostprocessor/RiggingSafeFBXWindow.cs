// ============================================================================
// Script Name : RiggingSafeFBXWindow.cs
// Version     : v1.3.0
// Created     : 2026-12-20
// Author      : Manho Yeom (염만호) | https://ta-yeom.github.io
// Description : FBX RigGuard 통합 GUI 툴박스 창 (Unity 다크/라이트 테마 연동)
// ============================================================================

using System.IO;
using UnityEditor;
using UnityEngine;

namespace RiggingSafePostprocessor
{
    /// <summary>
    /// Tools > FBX RigGuard 단일 메뉴로 열리는 컴팩트 GUI 툴박스입니다.
    /// 신호등 상태 표시등(빨강 OFF / 초록 ON), iPhone 스타일 슬라이드 스위치,
    /// 1회 복구 후 OFF, 선택 FBX 복구, 프로파일 설정을 한눈에 제어합니다.
    /// </summary>
    public class RiggingSafeFBXWindow : EditorWindow
    {
        private const string WindowMenuPath = "Tools/FBX RigGuard";

        // iOS 슬라이드 스위치 애니메이션 보간 상태
        private float _switchT;
        private double _lastFrameTime;

        // 프로시저럴 안티앨리어싱 원형 텍스처 캐시 (신호등 램프 & 스위치 노브)
        private static Texture2D _circleTex;
        private static Texture2D _lampGlowTex;

        [MenuItem(WindowMenuPath, false, 10)]
        public static void OpenWindow()
        {
            RiggingSafeFBXWindow win = GetWindow<RiggingSafeFBXWindow>(false, "FBX RigGuard", true);
            win.minSize = new Vector2(310f, 415f);
            win.maxSize = new Vector2(460f, 560f);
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
            RigGuardSyncMode mode = RiggingSafeFBXPostprocessor.CurrentMode;
            bool isOn = mode != RigGuardSyncMode.Off;
            bool isAlwaysOn = mode == RigGuardSyncMode.AlwaysOn;
            bool isOneShot = mode == RigGuardSyncMode.OneShot;

            // iOS 슬라이드 스위치 부드러운 애니메이션 갱신
            double now = EditorApplication.timeSinceStartup;
            float dt = Mathf.Clamp((float)(now - _lastFrameTime), 0.001f, 0.05f);
            _lastFrameTime = now;
            float targetT = isAlwaysOn ? 1f : 0f;
            if (!Mathf.Approximately(_switchT, targetT))
            {
                _switchT = Mathf.MoveTowards(_switchT, targetT, dt * 8.5f);
                Repaint();
            }

            // Unity 현재 테마(Dark / Light)에 자동 연동되는 색상 팔레트
            Color cardBg = isDark ? new Color(0.18f, 0.19f, 0.21f, 1f) : new Color(0.84f, 0.85f, 0.87f, 1f);
            Color cardBorder = isDark ? new Color(0.11f, 0.11f, 0.12f, 1f) : new Color(0.62f, 0.63f, 0.65f, 1f);
            Color descColor = isDark ? new Color(0.68f, 0.71f, 0.76f, 1f) : new Color(0.30f, 0.32f, 0.36f, 1f);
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

            GUILayout.Space(8f);
            EditorGUILayout.BeginVertical(new GUIStyle { padding = new RectOffset(10, 10, 0, 8) });

            // ================================================================
            // 1. 상태 표시등 카드 (신호등: 빨간불 OFF / 초록불 ON)
            // ================================================================
            DrawStatusLampCard(mode, isOn, isDark, cardBg, cardBorder, titleColor, descColor);

            GUILayout.Space(8f);

            // ================================================================
            // 2. 계속 켜기 (iPhone 스타일 ON/OFF 슬라이드 스위치)
            // ================================================================
            BeginCard(cardBg, cardBorder);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("계속 켜기", titleStyle, GUILayout.Height(24f));
            GUILayout.FlexibleSpace();
            Rect switchRect = GUILayoutUtility.GetRect(48f, 24f, GUILayout.Width(48f), GUILayout.Height(24f));
            if (DrawIOSToggleSwitch(switchRect, _switchT, isDark))
            {
                RiggingSafeFBXPostprocessor.SetAlwaysOn(!isAlwaysOn);
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField(
                "켜 두면 탐색기에서 FBX를 덮어쓸 때마다 매번 자동으로 본을 복구합니다.",
                descStyle);
            EndCard();

            GUILayout.Space(7f);

            // ================================================================
            // 3. 1회만 복구 후 OFF 버튼
            // ================================================================
            BeginCard(cardBg, cardBorder);
            Color prevBg = GUI.backgroundColor;
            if (isOneShot)
            {
                GUI.backgroundColor = new Color(0.28f, 0.78f, 0.42f, 1f);
            }
            string oneShotBtnLabel = isOneShot ? "1회 대기 중 (클릭 시 취소)" : "1회만 복구 후 OFF";
            if (GUILayout.Button(oneShotBtnLabel, GUILayout.Height(28f)))
            {
                RiggingSafeFBXPostprocessor.ToggleOneShot();
            }
            GUI.backgroundColor = prevBg;
            EditorGUILayout.LabelField(
                "다음 FBX 덮어쓰기 1회만 자동 복구한 뒤 자동으로 꺼지고 콘솔에 알립니다.",
                descStyle);
            EndCard();

            GUILayout.Space(7f);

            // ================================================================
            // 4. 선택 FBX 복구 버튼
            // ================================================================
            string selectedFbx = RiggingSafeFBXPostprocessor.GetSelectedFbxPath();
            bool hasFbxSelected = !string.IsNullOrEmpty(selectedFbx);

            BeginCard(cardBg, cardBorder);
            using (new EditorGUI.DisabledScope(!hasFbxSelected))
            {
                string syncBtnLabel = hasFbxSelected
                    ? $"선택 FBX 복구  ({Path.GetFileName(selectedFbx)})"
                    : "선택 FBX 복구";
                if (GUILayout.Button(syncBtnLabel, GUILayout.Height(28f)))
                {
                    RiggingSafeFBXPostprocessor.SyncSelectedFbxNow();
                }
            }
            EditorGUILayout.LabelField(
                hasFbxSelected
                    ? "선택한 FBX에 연결된 프리팹과 베리언트의 본 배열을 지금 바로 복구합니다."
                    : "OFF 상태에서 이미 덮어써 깨진 FBX를 Project 창에서 선택 후 눌러 복구합니다.",
                descStyle);
            EndCard();

            GUILayout.Space(7f);

            // ================================================================
            // 5. 프로파일 설정 버튼 (선택 기능)
            // ================================================================
            FBXImportProfile activeProfile = FBXImportProfile.FindActiveProfile();
            BeginCard(cardBg, cardBorder);
            string profileBtnLabel = activeProfile != null ? "프로파일 열기" : "프로파일 생성";
            if (GUILayout.Button(profileBtnLabel, GUILayout.Height(26f)))
            {
                FBXImportProfile.SelectOrCreateProfile();
            }
            EditorGUILayout.LabelField(
                activeProfile != null
                    ? $"현재 프로파일 적용 중 ({activeProfile.name}) · 폴더 필터 및 임포트 규칙 설정"
                    : "특정 폴더 제한이나 임포트 규칙(Weld 등)이 필요할 때만 선택적으로 생성합니다.",
                descStyle);
            EndCard();

            GUILayout.FlexibleSpace();

            // 하단 최근 결과 상태줄
            GUIStyle footerStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                fontSize = 10,
                normal = { textColor = descColor },
                alignment = TextAnchor.MiddleLeft
            };
            EditorGUILayout.LabelField("최근: " + RiggingSafeFBXPostprocessor.LastStatusSummary, footerStyle);

            EditorGUILayout.EndVertical();
        }

        private static void DrawStatusLampCard(
            RigGuardSyncMode mode,
            bool isOn,
            bool isDark,
            Color cardBg,
            Color cardBorder,
            Color titleColor,
            Color descColor)
        {
            Rect boxRect = GUILayoutUtility.GetRect(10f, 54f, GUILayout.ExpandWidth(true));
            DrawRoundedBox(boxRect, cardBg, cardBorder);

            // 신호등 하우징 (어두운 미니 원형 소켓 + 빨강/초록 발광 램프)
            float lampSize = 26f;
            Rect socketRect = new Rect(boxRect.x + 12f, boxRect.y + (boxRect.height - lampSize) * 0.5f, lampSize, lampSize);
            Color lampColor = isOn
                ? new Color(0.20f, 0.82f, 0.36f, 1f)   // 초록불 (ON)
                : new Color(0.88f, 0.25f, 0.25f, 1f);  // 빨간불 (OFF)

            // 외곽 은은한 글로우
            Rect glowRect = new Rect(socketRect.x - 5f, socketRect.y - 5f, lampSize + 10f, lampSize + 10f);
            Color prevCol = GUI.color;
            GUI.color = new Color(lampColor.r, lampColor.g, lampColor.b, isDark ? 0.36f : 0.26f);
            GUI.DrawTexture(glowRect, GetLampGlowTexture());

            // 소켓 테두리
            GUI.color = isDark ? new Color(0.08f, 0.09f, 0.10f, 1f) : new Color(0.35f, 0.36f, 0.38f, 1f);
            GUI.DrawTexture(new Rect(socketRect.x - 1.5f, socketRect.y - 1.5f, lampSize + 3f, lampSize + 3f), GetCircleTexture());

            // 램프 본체
            GUI.color = lampColor;
            GUI.DrawTexture(socketRect, GetCircleTexture());

            // 상단 유리 하이라이트
            GUI.color = new Color(1f, 1f, 1f, 0.38f);
            GUI.DrawTexture(new Rect(socketRect.x + 5f, socketRect.y + 4f, 10f, 6f), GetCircleTexture());
            GUI.color = prevCol;

            // 상태 텍스트
            string stateTitle;
            string stateSub;
            if (mode == RigGuardSyncMode.AlwaysOn)
            {
                stateTitle = "켜짐 · 계속 켜기 (ON)";
                stateSub = "FBX 덮어쓰기 시 매번 자동 복구 실행";
            }
            else if (mode == RigGuardSyncMode.OneShot)
            {
                stateTitle = "켜짐 · 1회 대기 중 (ON)";
                stateSub = "다음 FBX 1회 복구 완료 후 자동 OFF";
            }
            else
            {
                stateTitle = "꺼짐 (OFF)";
                stateSub = "일반 Unity 모드 · FBX 자동 개입 안 함";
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
            Color onTrack = new Color(0.20f, 0.78f, 0.35f, 1f); // iOS Green (#34C759)
            Color trackColor = Color.Lerp(offTrack, onTrack, t);

            float h = rect.height;
            float r = h * 0.5f;
            Color prev = GUI.color;

            // 둥근 알약 트랙 (좌원 + 중앙 사각형 + 우원)
            GUI.color = trackColor;
            GUI.DrawTexture(new Rect(rect.x, rect.y, h, h), GetCircleTexture());
            GUI.DrawTexture(new Rect(rect.xMax - h, rect.y, h, h), GetCircleTexture());
            GUI.DrawTexture(new Rect(rect.x + r, rect.y, Mathf.Max(0f, rect.width - h), h), EditorGUIUtility.whiteTexture);

            // 슬라이딩 화이트 원형 노브
            float pad = 2.5f;
            float knobSize = h - pad * 2f;
            float knobX = Mathf.Lerp(rect.x + pad, rect.xMax - pad - knobSize, t);
            Rect knobRect = new Rect(knobX, rect.y + pad, knobSize, knobSize);

            // 미세 노브 그림자
            GUI.color = new Color(0f, 0f, 0f, 0.22f);
            GUI.DrawTexture(new Rect(knobRect.x, knobRect.y + 1f, knobSize, knobSize), GetCircleTexture());

            // 노브 본체
            GUI.color = Color.white;
            GUI.DrawTexture(knobRect, GetCircleTexture());
            GUI.color = prev;

            return clicked;
        }

        private static void BeginCard(Color bg, Color border)
        {
            Rect r = EditorGUILayout.BeginVertical(new GUIStyle { padding = new RectOffset(10, 10, 8, 8) });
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

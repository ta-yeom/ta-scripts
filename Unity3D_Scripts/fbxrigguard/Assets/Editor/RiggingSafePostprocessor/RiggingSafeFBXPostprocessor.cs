// ============================================================================
// Script Name : RiggingSafeFBXPostprocessor.cs
// Version     : v1.3.0
// Created     : 2026-12-19
// Updated     : 2026-12-20
// Author      : Manho Yeom (염만호) | https://ta-yeom.github.io
// Description : FBX 리임포트 시 SkinnedMeshRenderer 본 인덱스 어긋남 및
//               프리팹 리깅 파손을 방지하는 Unity AssetPostprocessor 파이프라인
// ============================================================================

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace RiggingSafePostprocessor
{
    /// <summary>
    /// FBX RigGuard 자동 동기화 동작 모드입니다.
    /// </summary>
    public enum RigGuardSyncMode
    {
        Off = 0,
        OneShot = 1,
        AlwaysOn = 2
    }

    /// <summary>
    /// 기본 상시 OFF 상태로 대기하다가, GUI 툴박스(Tools > FBX RigGuard)에서
    /// '계속 켜기' 또는 '1회만 복구 후 OFF'를 켠 상태에서 탐색기 FBX 덮어쓰기가 감지되면
    /// 2단계 GUID 고속 탐색으로 연결 프리팹·베리언트의 본 배열과 Avatar를 자동 복구합니다.
    /// </summary>
    public class RiggingSafeFBXPostprocessor : AssetPostprocessor
    {
        private const string LogPrefix = "[RiggingSafeFBX]";
        private const float BoundsEpsilonSqr = 1e-6f;

        /// <summary>
        /// 모드 변경 또는 자동 OFF 전환 시 열려 있는 GUI 창을 즉시 갱신하기 위한 이벤트입니다.
        /// </summary>
        public static event Action OnStateChanged;

        /// <summary>
        /// GUI 하단 상태바에 표시되는 최근 실행 요약 문구입니다.
        /// </summary>
        public static string LastStatusSummary { get; private set; } = "최근 실행 기록 없음";

        private static string ModePrefKey =>
            "RiggingSafeFBX_Mode_" + Application.dataPath.GetHashCode().ToString("X8");

        /// <summary>
        /// 현재 동기화 모드 (기본값 Off = 상시 꺼짐). 프로젝트별 EditorPrefs에 저장됩니다.
        /// </summary>
        public static RigGuardSyncMode CurrentMode
        {
            get => (RigGuardSyncMode)EditorPrefs.GetInt(ModePrefKey, (int)RigGuardSyncMode.Off);
            set
            {
                if (CurrentMode == value)
                {
                    return;
                }
                EditorPrefs.SetInt(ModePrefKey, (int)value);
                OnStateChanged?.Invoke();
            }
        }

        public static bool IsActive => CurrentMode != RigGuardSyncMode.Off;
        public static bool IsAlwaysOn => CurrentMode == RigGuardSyncMode.AlwaysOn;
        public static bool IsOneShotArmed => CurrentMode == RigGuardSyncMode.OneShot;

        public static void SetAlwaysOn(bool enabled)
        {
            CurrentMode = enabled ? RigGuardSyncMode.AlwaysOn : RigGuardSyncMode.Off;
            if (enabled)
            {
                Debug.Log($"{LogPrefix} 상시 자동 복구 ON — 탐색기에서 FBX를 덮어쓸 때마다 자동으로 복구합니다.");
            }
            else
            {
                Debug.Log($"{LogPrefix} 자동 복구 OFF — 일반 Unity 모드로 동작합니다.");
            }
        }

        public static void ToggleOneShot()
        {
            if (IsOneShotArmed)
            {
                CurrentMode = RigGuardSyncMode.Off;
                Debug.Log($"{LogPrefix} 1회 자동 복구 예약을 취소했습니다 (OFF).");
            }
            else
            {
                CurrentMode = RigGuardSyncMode.OneShot;
                Debug.Log($"{LogPrefix} 1회 자동 복구 예약 ON — 다음 FBX 덮어쓰기 1회 처리 후 자동으로 OFF 됩니다.");
            }
        }

        public static void SyncSelectedFbxNow()
        {
            string selectedPath = GetSelectedFbxPath();
            if (string.IsNullOrEmpty(selectedPath))
            {
                Debug.LogWarning($"{LogPrefix} Project 창에서 복구할 .fbx 파일을 먼저 선택해 주세요.");
                return;
            }

            if (_isProcessing)
            {
                return;
            }

            FBXImportProfile profile = FBXImportProfile.FindActiveProfile();
            _isProcessing = true;
            try
            {
                SyncReport report = ProcessReimportedFbx(selectedPath, profile);
                EmitConsoleReport(report, autoDisarmedAfterOneShot: false);
            }
            finally
            {
                _isProcessing = false;
                OnStateChanged?.Invoke();
            }
        }

        public static string GetSelectedFbxPath()
        {
            if (Selection.activeObject == null)
            {
                return null;
            }

            string path = AssetDatabase.GetAssetPath(Selection.activeObject);
            return IsFbxAsset(path) ? path : null;
        }

        /// <summary>
        /// 리임포트 직전 기존 FBX의 메시 버텍스 수 및 본 목록을 임시 보관하는 스냅샷입니다.
        /// </summary>
        private sealed class PreImportSnapshot
        {
            public readonly Dictionary<string, int> MeshVertexCounts =
                new Dictionary<string, int>(StringComparer.Ordinal);

            public readonly HashSet<string> AllBoneNames =
                new HashSet<string>(StringComparer.Ordinal);
        }

        /// <summary>
        /// 새로 임포트된 FBX 내부 SkinnedMeshRenderer의 본 배열·계층·바운즈 정보입니다.
        /// </summary>
        private sealed class FbxSmrSnapshot
        {
            public string SmrName;
            public Mesh SharedMesh;
            public string[] BoneNames;
            public string[] BoneRelativePaths;
            public Vector3[] BoneLocalPositions;
            public Quaternion[] BoneLocalRotations;
            public Vector3[] BoneLocalScales;
            public string RootBoneName;
            public string RootBoneRelativePath;
            public Bounds LocalBounds;
        }

        /// <summary>
        /// 리임포트 전후 비교 및 프리팹 동기화 결과를 모으는 리포트 컨테이너입니다.
        /// </summary>
        private sealed class SyncReport
        {
            public string FbxPath;
            public long ElapsedMs;
            public int ScannedPrefabCount;
            public int UpdatedPrefabCount;
            public int UpdatedSmrCount;
            public int SyncedAvatarCount;
            public readonly List<string> AutoCreatedBones = new List<string>();
            public readonly List<string> MissingOrRenamedBones = new List<string>();
            public readonly List<string> MappingFailures = new List<string>();
            public readonly List<string> TopologyWarnings = new List<string>();

            public bool HasWarnings =>
                MissingOrRenamedBones.Count > 0 ||
                MappingFailures.Count > 0 ||
                TopologyWarnings.Count > 0;
        }

        private static readonly Dictionary<string, PreImportSnapshot> PreImportSnapshots =
            new Dictionary<string, PreImportSnapshot>(StringComparer.OrdinalIgnoreCase);

        private static bool _isProcessing;

        // ====================================================================
        // Stage 1. 임포트 규칙 정규화 및 사전 스냅샷 (ON 상태에서만 작동)
        // ====================================================================
        private void OnPreprocessModel()
        {
            // 기본 OFF 상태에서는 일반 Unity 동작과 100% 동일하게 즉시 종료 (0ms 오버헤드)
            if (!IsActive || !IsFbxAsset(assetPath))
            {
                return;
            }

            FBXImportProfile profile = FBXImportProfile.FindActiveProfile();
            if (profile != null)
            {
                if (!profile.enableAutoSync || !profile.MatchesAssetPath(assetPath))
                {
                    return;
                }

                ModelImporter importer = assetImporter as ModelImporter;
                if (importer != null)
                {
                    importer.meshCompression = profile.meshCompression;
                    importer.weldVertices = profile.weldVertices;
                    importer.isReadable = profile.isReadable;
                    importer.importCameras = profile.importCameras;
                    importer.importLights = profile.importLights;
                }
            }

            CachePreImportSnapshot(assetPath);
        }

        // ====================================================================
        // Stage 2 & 3. 1회 자동 복구 실행 후 즉시 OFF 전환 + 콘솔 알림
        // ====================================================================
        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            // 기본 OFF 상태에서는 즉시 반환 (대형 프로젝트 일반 작업 시 부하 0)
            if (!IsActive || _isProcessing || importedAssets == null || importedAssets.Length == 0)
            {
                return;
            }

            FBXImportProfile profile = FBXImportProfile.FindActiveProfile();
            if (profile != null && !profile.enableAutoSync)
            {
                return;
            }

            List<string> targetFbxPaths = null;
            for (int i = 0; i < importedAssets.Length; i++)
            {
                string path = importedAssets[i];
                if (IsFbxAsset(path) && (profile == null || profile.MatchesAssetPath(path)))
                {
                    if (targetFbxPaths == null)
                    {
                        targetFbxPaths = new List<string>();
                    }
                    targetFbxPaths.Add(path);
                }
            }

            if (targetFbxPaths == null || targetFbxPaths.Count == 0)
            {
                return;
            }

            bool wasOneShot = IsOneShotArmed;
            _isProcessing = true;
            try
            {
                for (int i = 0; i < targetFbxPaths.Count; i++)
                {
                    SyncReport report = ProcessReimportedFbx(targetFbxPaths[i], profile);
                    bool isLast = (i == targetFbxPaths.Count - 1);
                    bool autoDisarmed = wasOneShot && isLast;
                    if (autoDisarmed)
                    {
                        // 1회 자동 복구 완료 즉시 안전을 위해 자동 OFF 전환
                        CurrentMode = RigGuardSyncMode.Off;
                    }
                    EmitConsoleReport(report, autoDisarmedAfterOneShot: autoDisarmed);
                }
            }
            finally
            {
                // 1회 예약 모드에서 예외가 발생해도 ON 상태로 방치되지 않도록 OFF 복귀
                if (wasOneShot && IsOneShotArmed)
                {
                    CurrentMode = RigGuardSyncMode.Off;
                    Debug.LogWarning($"{LogPrefix} 처리 종료 후 안전을 위해 Auto Sync를 자동으로 OFF로 전환했습니다.");
                }
                _isProcessing = false;
                OnStateChanged?.Invoke();
            }
        }

        private static SyncReport ProcessReimportedFbx(string fbxPath, FBXImportProfile profile)
        {
            Stopwatch sw = Stopwatch.StartNew();
            string normalizedFbxPath = NormalizePath(fbxPath);
            PreImportSnapshots.TryGetValue(normalizedFbxPath, out PreImportSnapshot preSnapshot);
            PreImportSnapshots.Remove(normalizedFbxPath);

            SyncReport report = new SyncReport { FbxPath = fbxPath };

            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            GameObject fbxRoot = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbxRoot == null || subAssets == null || subAssets.Length == 0)
            {
                sw.Stop();
                report.ElapsedMs = sw.ElapsedMilliseconds;
                return report;
            }

            Dictionary<string, int> newMeshVertexCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            HashSet<Mesh> fbxMeshes = new HashSet<Mesh>();
            Avatar fbxAvatar = null;

            for (int i = 0; i < subAssets.Length; i++)
            {
                UnityEngine.Object sub = subAssets[i];
                if (sub is Mesh mesh)
                {
                    fbxMeshes.Add(mesh);
                    newMeshVertexCounts[mesh.name] = mesh.vertexCount;
                }
                else if (sub is Avatar avatar && fbxAvatar == null)
                {
                    fbxAvatar = avatar;
                }
            }

            if (fbxMeshes.Count == 0)
            {
                sw.Stop();
                report.ElapsedMs = sw.ElapsedMilliseconds;
                return report;
            }

            Dictionary<Mesh, FbxSmrSnapshot> smrSnapshotByMesh = new Dictionary<Mesh, FbxSmrSnapshot>();
            Dictionary<string, Transform> fbxTransformByPath = new Dictionary<string, Transform>(StringComparer.Ordinal);
            HashSet<string> newBoneNames = new HashSet<string>(StringComparer.Ordinal);

            BuildTransformPathMap(fbxRoot.transform, fbxTransformByPath);

            SkinnedMeshRenderer[] fbxSmrs = fbxRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < fbxSmrs.Length; i++)
            {
                SkinnedMeshRenderer smr = fbxSmrs[i];
                if (smr == null || smr.sharedMesh == null || !fbxMeshes.Contains(smr.sharedMesh))
                {
                    continue;
                }

                FbxSmrSnapshot snap = CaptureSmrSnapshot(fbxRoot.transform, smr, newBoneNames);
                if (!smrSnapshotByMesh.ContainsKey(smr.sharedMesh))
                {
                    smrSnapshotByMesh.Add(smr.sharedMesh, snap);
                }
            }

            bool syncAvatarOnReimport = profile == null || profile.syncAvatarOnReimport;
            bool warnOnTopologyChange = profile == null || profile.warnOnTopologyChange;

            if (preSnapshot != null)
            {
                if (warnOnTopologyChange)
                {
                    DetectTopologyChanges(preSnapshot, newMeshVertexCounts, report);
                }
                DetectMissingBones(preSnapshot, newBoneNames, report);
            }

            // 2단계 GUID 고속 탐색으로 대상 FBX를 참조하는 캐릭터 프리팹 & 베리언트만 선별
            List<string> dependentPrefabs = FindDependentPrefabsFast(normalizedFbxPath);
            report.ScannedPrefabCount = dependentPrefabs.Count;

            for (int i = 0; i < dependentPrefabs.Count; i++)
            {
                SyncPrefab(
                    dependentPrefabs[i],
                    normalizedFbxPath,
                    fbxMeshes,
                    smrSnapshotByMesh,
                    fbxTransformByPath,
                    fbxAvatar,
                    syncAvatarOnReimport,
                    report);
            }

            sw.Stop();
            report.ElapsedMs = sw.ElapsedMilliseconds;
            return report;
        }

        private static void SyncPrefab(
            string prefabPath,
            string normalizedFbxPath,
            HashSet<Mesh> fbxMeshes,
            Dictionary<Mesh, FbxSmrSnapshot> smrSnapshotByMesh,
            Dictionary<string, Transform> fbxTransformByPath,
            Avatar fbxAvatar,
            bool syncAvatarOnReimport,
            SyncReport report)
        {
            GameObject prefabRoot = null;
            try
            {
                prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
                if (prefabRoot == null)
                {
                    return;
                }

                bool prefabModified = false;
                bool referencesTargetMesh = false;

                Dictionary<string, Transform> prefabPathMap = new Dictionary<string, Transform>(StringComparer.Ordinal);
                Dictionary<string, List<Transform>> prefabNameMap = new Dictionary<string, List<Transform>>(StringComparer.Ordinal);
                BuildPrefabTransformMaps(prefabRoot.transform, prefabPathMap, prefabNameMap);

                SkinnedMeshRenderer[] prefabSmrs = prefabRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                for (int i = 0; i < prefabSmrs.Length; i++)
                {
                    SkinnedMeshRenderer prefabSmr = prefabSmrs[i];
                    if (prefabSmr == null || prefabSmr.sharedMesh == null)
                    {
                        continue;
                    }

                    if (!fbxMeshes.Contains(prefabSmr.sharedMesh))
                    {
                        continue;
                    }

                    referencesTargetMesh = true;

                    if (!smrSnapshotByMesh.TryGetValue(prefabSmr.sharedMesh, out FbxSmrSnapshot fbxSnap))
                    {
                        continue;
                    }

                    bool smrChanged = RemapSkinnedMeshRenderer(
                        prefabPath,
                        prefabRoot.transform,
                        prefabSmr,
                        fbxSnap,
                        fbxTransformByPath,
                        prefabPathMap,
                        prefabNameMap,
                        report);

                    if (smrChanged)
                    {
                        prefabModified = true;
                        report.UpdatedSmrCount++;
                    }
                }

                if (syncAvatarOnReimport && fbxAvatar != null)
                {
                    Animator[] animators = prefabRoot.GetComponentsInChildren<Animator>(true);
                    for (int i = 0; i < animators.Length; i++)
                    {
                        Animator animator = animators[i];
                        if (animator == null)
                        {
                            continue;
                        }

                        bool shouldSyncAvatar = false;
                        if (animator.avatar != null)
                        {
                            string avatarPath = NormalizePath(AssetDatabase.GetAssetPath(animator.avatar));
                            if (avatarPath.Equals(normalizedFbxPath, StringComparison.OrdinalIgnoreCase) &&
                                animator.avatar != fbxAvatar)
                            {
                                shouldSyncAvatar = true;
                            }
                        }
                        else if (referencesTargetMesh && HasBrokenAvatarReference(animator))
                        {
                            shouldSyncAvatar = true;
                        }

                        if (shouldSyncAvatar)
                        {
                            animator.avatar = fbxAvatar;
                            prefabModified = true;
                            report.SyncedAvatarCount++;
                        }
                    }
                }

                if (prefabModified)
                {
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
                    report.UpdatedPrefabCount++;
                }
            }
            catch (Exception ex)
            {
                report.MappingFailures.Add($"{prefabPath} — 프리팹 처리 중 예외 발생: {ex.Message}");
            }
            finally
            {
                if (prefabRoot != null)
                {
                    PrefabUtility.UnloadPrefabContents(prefabRoot);
                }
            }
        }

        private static bool RemapSkinnedMeshRenderer(
            string prefabPath,
            Transform prefabRootTransform,
            SkinnedMeshRenderer prefabSmr,
            FbxSmrSnapshot fbxSnap,
            Dictionary<string, Transform> fbxTransformByPath,
            Dictionary<string, Transform> prefabPathMap,
            Dictionary<string, List<Transform>> prefabNameMap,
            SyncReport report)
        {
            bool changed = false;

            int boneCount = fbxSnap.BoneNames.Length;
            Transform[] remappedBones = new Transform[boneCount];
            Transform[] currentBones = prefabSmr.bones;

            for (int b = 0; b < boneCount; b++)
            {
                string boneName = fbxSnap.BoneNames[b];
                string boneRelPath = fbxSnap.BoneRelativePaths[b];

                if (string.IsNullOrEmpty(boneName))
                {
                    continue;
                }

                Transform matched = FindMatchingBone(boneName, boneRelPath, prefabPathMap, prefabNameMap);
                if (matched == null)
                {
                    matched = TryCreateMissingBoneHierarchy(
                        prefabPath,
                        prefabRootTransform,
                        boneRelPath,
                        fbxTransformByPath,
                        prefabPathMap,
                        prefabNameMap,
                        report);
                }

                if (matched == null)
                {
                    report.MappingFailures.Add(
                        $"{prefabPath} [{prefabSmr.name}] — 본 '{boneName}' (경로: {boneRelPath}) 매핑 실패");
                }

                remappedBones[b] = matched;
            }

            if (!AreBoneArraysEqual(currentBones, remappedBones))
            {
                prefabSmr.bones = remappedBones;
                changed = true;
            }

            if (!string.IsNullOrEmpty(fbxSnap.RootBoneName))
            {
                Transform matchedRoot = FindMatchingBone(
                    fbxSnap.RootBoneName,
                    fbxSnap.RootBoneRelativePath,
                    prefabPathMap,
                    prefabNameMap);

                if (matchedRoot == null)
                {
                    matchedRoot = TryCreateMissingBoneHierarchy(
                        prefabPath,
                        prefabRootTransform,
                        fbxSnap.RootBoneRelativePath,
                        fbxTransformByPath,
                        prefabPathMap,
                        prefabNameMap,
                        report);
                }

                if (matchedRoot != null)
                {
                    if (prefabSmr.rootBone != matchedRoot)
                    {
                        prefabSmr.rootBone = matchedRoot;
                        changed = true;
                    }
                }
                else
                {
                    report.MappingFailures.Add(
                        $"{prefabPath} [{prefabSmr.name}] — RootBone '{fbxSnap.RootBoneName}' 매핑 실패");
                }
            }

            if (!AreBoundsApproximatelyEqual(prefabSmr.localBounds, fbxSnap.LocalBounds))
            {
                prefabSmr.localBounds = fbxSnap.LocalBounds;
                changed = true;
            }

            return changed;
        }

        // ====================================================================
        // 신규 본 계층 자동 생성 유틸리티
        // ====================================================================
        private static Transform TryCreateMissingBoneHierarchy(
            string prefabPath,
            Transform prefabRootTransform,
            string fbxRelativePath,
            Dictionary<string, Transform> fbxTransformByPath,
            Dictionary<string, Transform> prefabPathMap,
            Dictionary<string, List<Transform>> prefabNameMap,
            SyncReport report)
        {
            if (string.IsNullOrEmpty(fbxRelativePath) ||
                !fbxTransformByPath.ContainsKey(fbxRelativePath))
            {
                return null;
            }

            string[] segments = fbxRelativePath.Split('/');
            if (segments.Length < 2)
            {
                return null;
            }

            int anchorIndex = -1;
            Transform anchorPrefabTransform = null;

            for (int depth = segments.Length - 2; depth >= 0; depth--)
            {
                string ancestorPath = JoinSegments(segments, depth + 1);
                string ancestorName = segments[depth];

                Transform foundAncestor = FindMatchingBone(ancestorName, ancestorPath, prefabPathMap, prefabNameMap);
                if (foundAncestor != null)
                {
                    anchorIndex = depth;
                    anchorPrefabTransform = foundAncestor;
                    break;
                }
            }

            if (anchorPrefabTransform == null)
            {
                return null;
            }

            Transform currentParent = anchorPrefabTransform;
            for (int depth = anchorIndex + 1; depth < segments.Length; depth++)
            {
                string stepFbxPath = JoinSegments(segments, depth + 1);
                string boneName = segments[depth];

                Transform existingChild = currentParent.Find(boneName);
                if (existingChild != null)
                {
                    currentParent = existingChild;
                    continue;
                }

                GameObject newBoneGo = new GameObject(boneName);
                Transform newBoneTr = newBoneGo.transform;
                newBoneTr.SetParent(currentParent, false);

                if (fbxTransformByPath.TryGetValue(stepFbxPath, out Transform sourceFbxTr) && sourceFbxTr != null)
                {
                    newBoneTr.localPosition = sourceFbxTr.localPosition;
                    newBoneTr.localRotation = sourceFbxTr.localRotation;
                    newBoneTr.localScale = sourceFbxTr.localScale;
                }

                RegisterTransformInMaps(prefabRootTransform, newBoneTr, prefabPathMap, prefabNameMap);
                report.AutoCreatedBones.Add($"{prefabPath} — 신규 본 자동 생성: {currentParent.name}/{boneName}");
                currentParent = newBoneTr;
            }

            return currentParent;
        }

        // ====================================================================
        // 2단계 GUID 고속 프리팹 탐색 (대형 프로젝트 성능 최적화)
        // ====================================================================
        private static List<string> FindDependentPrefabsFast(string normalizedFbxPath)
        {
            List<string> results = new List<string>();
            string fbxGuid = AssetDatabase.AssetPathToGUID(normalizedFbxPath);
            if (string.IsNullOrEmpty(fbxGuid))
            {
                return results;
            }

            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
            if (prefabGuids == null || prefabGuids.Length == 0)
            {
                return results;
            }

            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            HashSet<string> matchedGuids = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { fbxGuid };
            HashSet<string> matchedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // 텍스트 YAML 프리팹 캐시 (2차 Variant 확장용) 및 바이너리 폴백 목록
            List<(string guid, string assetPath, string text)> yamlCandidates =
                new List<(string, string, string)>();
            List<string> binaryFallbacks = null;

            // Pass 1: FBX GUID를 직접 참조하는 베이스 프리팹 탐색
            for (int i = 0; i < prefabGuids.Length; i++)
            {
                string pGuid = prefabGuids[i];
                string assetPath = AssetDatabase.GUIDToAssetPath(pGuid);
                if (string.IsNullOrEmpty(assetPath) ||
                    !assetPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string fullPath = Path.Combine(projectRoot, assetPath);
                if (!File.Exists(fullPath))
                {
                    continue;
                }

                string content;
                try
                {
                    // 첫 헤더 확인 후 텍스트 YAML 프리팹만 고속 문자열 검색
                    using (StreamReader sr = new StreamReader(fullPath, Encoding.UTF8, true))
                    {
                        char[] header = new char[5];
                        int read = sr.Read(header, 0, 5);
                        if (read < 5 || new string(header) != "%YAML")
                        {
                            if (binaryFallbacks == null) binaryFallbacks = new List<string>();
                            binaryFallbacks.Add(assetPath);
                            continue;
                        }
                    }
                    content = File.ReadAllText(fullPath, Encoding.UTF8);
                }
                catch
                {
                    if (binaryFallbacks == null) binaryFallbacks = new List<string>();
                    binaryFallbacks.Add(assetPath);
                    continue;
                }

                if (content.IndexOf(fbxGuid, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    matchedGuids.Add(pGuid);
                    matchedPaths.Add(assetPath);
                }
                else if (content.IndexOf("m_SourcePrefab:", StringComparison.Ordinal) >= 0)
                {
                    // Prefab Variant / Nested Prefab만 2차 후보로 보관 (메모리 절약)
                    yamlCandidates.Add((pGuid, assetPath, content));
                }
            }

            // Pass 2: 찾은 베이스 프리팹 GUID를 참조하는 Prefab Variant / Nested Prefab 연쇄 탐색
            bool expanded = true;
            while (expanded && yamlCandidates.Count > 0)
            {
                expanded = false;
                for (int i = yamlCandidates.Count - 1; i >= 0; i--)
                {
                    var cand = yamlCandidates[i];
                    foreach (string knownGuid in matchedGuids)
                    {
                        if (knownGuid.Equals(fbxGuid, StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        if (cand.text.IndexOf(knownGuid, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            matchedGuids.Add(cand.guid);
                            matchedPaths.Add(cand.assetPath);
                            yamlCandidates.RemoveAt(i);
                            expanded = true;
                            break;
                        }
                    }
                }
            }

            // 바이너리 직렬화 프리팹이 존재하는 프로젝트에 한해 안전 폴백
            if (binaryFallbacks != null)
            {
                for (int i = 0; i < binaryFallbacks.Count; i++)
                {
                    string bPath = binaryFallbacks[i];
                    string[] deps = AssetDatabase.GetDependencies(bPath, true);
                    for (int d = 0; d < deps.Length; d++)
                    {
                        if (NormalizePath(deps[d]).Equals(normalizedFbxPath, StringComparison.OrdinalIgnoreCase))
                        {
                            matchedPaths.Add(bPath);
                            break;
                        }
                    }
                }
            }

            results.AddRange(matchedPaths);
            // 베이스 프리팹이 베리언트 프리팹보다 먼저 갱신되도록 상속 깊이 오름차순 정렬
            results.Sort((a, b) => GetPrefabVariantDepth(a).CompareTo(GetPrefabVariantDepth(b)));
            return results;
        }

        private static int GetPrefabVariantDepth(string prefabPath)
        {
            int depth = 0;
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            while (asset != null && PrefabUtility.IsPartOfVariantPrefab(asset))
            {
                GameObject parent = PrefabUtility.GetCorrespondingObjectFromSource(asset);
                if (parent == null || parent == asset)
                {
                    break;
                }

                asset = parent;
                depth++;
                if (depth > 16)
                {
                    break;
                }
            }

            return depth;
        }

        // ====================================================================
        // 스냅샷 수집, Diff 감지 및 비교 헬퍼
        // ====================================================================
        private static void CachePreImportSnapshot(string fbxPath)
        {
            string normalizedPath = NormalizePath(fbxPath);
            UnityEngine.Object[] existingAssets;
            try
            {
                existingAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            }
            catch
            {
                return;
            }

            if (existingAssets == null || existingAssets.Length == 0)
            {
                return;
            }

            PreImportSnapshot snapshot = new PreImportSnapshot();
            bool hasData = false;

            for (int i = 0; i < existingAssets.Length; i++)
            {
                UnityEngine.Object obj = existingAssets[i];
                if (obj is Mesh mesh)
                {
                    snapshot.MeshVertexCounts[mesh.name] = mesh.vertexCount;
                    hasData = true;
                }
                else if (obj is SkinnedMeshRenderer smr)
                {
                    Transform[] bones = smr.bones;
                    if (bones != null)
                    {
                        for (int b = 0; b < bones.Length; b++)
                        {
                            if (bones[b] != null)
                            {
                                snapshot.AllBoneNames.Add(bones[b].name);
                                hasData = true;
                            }
                        }
                    }
                }
            }

            if (hasData)
            {
                PreImportSnapshots[normalizedPath] = snapshot;
            }
        }

        private static FbxSmrSnapshot CaptureSmrSnapshot(
            Transform fbxRoot,
            SkinnedMeshRenderer smr,
            HashSet<string> collectedBoneNames)
        {
            Transform[] bones = smr.bones ?? Array.Empty<Transform>();
            int count = bones.Length;

            FbxSmrSnapshot snap = new FbxSmrSnapshot
            {
                SmrName = smr.name,
                SharedMesh = smr.sharedMesh,
                BoneNames = new string[count],
                BoneRelativePaths = new string[count],
                BoneLocalPositions = new Vector3[count],
                BoneLocalRotations = new Quaternion[count],
                BoneLocalScales = new Vector3[count],
                RootBoneName = smr.rootBone != null ? smr.rootBone.name : string.Empty,
                RootBoneRelativePath = smr.rootBone != null ? GetRelativePath(fbxRoot, smr.rootBone) : string.Empty,
                LocalBounds = smr.localBounds
            };

            for (int i = 0; i < count; i++)
            {
                Transform bone = bones[i];
                if (bone == null)
                {
                    continue;
                }

                snap.BoneNames[i] = bone.name;
                snap.BoneRelativePaths[i] = GetRelativePath(fbxRoot, bone);
                snap.BoneLocalPositions[i] = bone.localPosition;
                snap.BoneLocalRotations[i] = bone.localRotation;
                snap.BoneLocalScales[i] = bone.localScale;
                collectedBoneNames.Add(bone.name);
            }

            return snap;
        }

        private static void DetectTopologyChanges(
            PreImportSnapshot preSnapshot,
            Dictionary<string, int> newMeshVertexCounts,
            SyncReport report)
        {
            foreach (KeyValuePair<string, int> kv in preSnapshot.MeshVertexCounts)
            {
                if (newMeshVertexCounts.TryGetValue(kv.Key, out int newCount) && kv.Value != newCount)
                {
                    report.TopologyWarnings.Add(
                        $"메시 '{kv.Key}' 버텍스 수 변경 ({kv.Value} -> {newCount}) — Magica Cloth 2 Mesh Cloth 등 버텍스 기반 물리 재빌드가 필요합니다.");
                }
            }
        }

        private static void DetectMissingBones(
            PreImportSnapshot preSnapshot,
            HashSet<string> newBoneNames,
            SyncReport report)
        {
            foreach (string oldBoneName in preSnapshot.AllBoneNames)
            {
                if (!newBoneNames.Contains(oldBoneName))
                {
                    report.MissingOrRenamedBones.Add(
                        $"기존 본 '{oldBoneName}'이(가) 새 FBX에서 사라졌습니다 (이름 변경 또는 삭제됨 — 수동 확인 필요).");
                }
            }
        }

        private static void BuildTransformPathMap(Transform root, Dictionary<string, Transform> pathMap)
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                string relPath = GetRelativePath(root, all[i]);
                if (!string.IsNullOrEmpty(relPath) && !pathMap.ContainsKey(relPath))
                {
                    pathMap.Add(relPath, all[i]);
                }
            }
        }

        private static void BuildPrefabTransformMaps(
            Transform root,
            Dictionary<string, Transform> pathMap,
            Dictionary<string, List<Transform>> nameMap)
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Transform tr = all[i];
                string relPath = GetRelativePath(root, tr);
                if (!string.IsNullOrEmpty(relPath) && !pathMap.ContainsKey(relPath))
                {
                    pathMap.Add(relPath, tr);
                }

                if (!nameMap.TryGetValue(tr.name, out List<Transform> list))
                {
                    list = new List<Transform>();
                    nameMap.Add(tr.name, list);
                }
                list.Add(tr);
            }
        }

        private static void RegisterTransformInMaps(
            Transform root,
            Transform tr,
            Dictionary<string, Transform> pathMap,
            Dictionary<string, List<Transform>> nameMap)
        {
            string relPath = GetRelativePath(root, tr);
            if (!string.IsNullOrEmpty(relPath))
            {
                pathMap[relPath] = tr;
            }

            if (!nameMap.TryGetValue(tr.name, out List<Transform> list))
            {
                list = new List<Transform>();
                nameMap.Add(tr.name, list);
            }
            if (!list.Contains(tr))
            {
                list.Add(tr);
            }
        }

        private static Transform FindMatchingBone(
            string boneName,
            string fbxRelativePath,
            Dictionary<string, Transform> prefabPathMap,
            Dictionary<string, List<Transform>> prefabNameMap)
        {
            if (!string.IsNullOrEmpty(fbxRelativePath) &&
                prefabPathMap.TryGetValue(fbxRelativePath, out Transform exactMatch))
            {
                return exactMatch;
            }

            if (!prefabNameMap.TryGetValue(boneName, out List<Transform> candidates) || candidates.Count == 0)
            {
                return null;
            }

            if (candidates.Count == 1)
            {
                return candidates[0];
            }

            string[] targetSegments = string.IsNullOrEmpty(fbxRelativePath)
                ? Array.Empty<string>()
                : fbxRelativePath.Split('/');

            Transform best = candidates[0];
            int bestScore = -1;

            for (int i = 0; i < candidates.Count; i++)
            {
                Transform candidate = candidates[i];
                int score = ComputeSuffixMatchScore(candidate, targetSegments);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best;
        }

        private static int ComputeSuffixMatchScore(Transform candidate, string[] targetSegments)
        {
            int score = 0;
            Transform current = candidate;
            int idx = targetSegments.Length - 1;

            while (current != null && idx >= 0)
            {
                if (current.name.Equals(targetSegments[idx], StringComparison.Ordinal))
                {
                    score++;
                }
                else
                {
                    break;
                }

                current = current.parent;
                idx--;
            }

            return score;
        }

        private static bool HasBrokenAvatarReference(Animator animator)
        {
            using (SerializedObject so = new SerializedObject(animator))
            {
                SerializedProperty avatarProp = so.FindProperty("m_Avatar");
                if (avatarProp == null)
                {
                    return false;
                }

                return avatarProp.objectReferenceValue == null && avatarProp.objectReferenceInstanceIDValue != 0;
            }
        }

        private static bool AreBoneArraysEqual(Transform[] a, Transform[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
            {
                return false;
            }

            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }

            return true;
        }

        private static bool AreBoundsApproximatelyEqual(Bounds a, Bounds b)
        {
            return (a.center - b.center).sqrMagnitude <= BoundsEpsilonSqr &&
                   (a.size - b.size).sqrMagnitude <= BoundsEpsilonSqr;
        }

        private static string GetRelativePath(Transform root, Transform target)
        {
            if (target == null || target == root)
            {
                return string.Empty;
            }

            Stack<string> stack = new Stack<string>();
            Transform current = target;
            while (current != null && current != root)
            {
                stack.Push(current.name);
                current = current.parent;
            }

            return string.Join("/", stack);
        }

        private static string JoinSegments(string[] segments, int count)
        {
            if (count <= 0)
            {
                return string.Empty;
            }

            return string.Join("/", segments, 0, count);
        }

        private static bool IsFbxAsset(string path)
        {
            return !string.IsNullOrEmpty(path) &&
                   path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizePath(string path)
        {
            return string.IsNullOrEmpty(path) ? string.Empty : path.Replace('\\', '/').Trim();
        }

        // ====================================================================
        // Stage 3. Unity 콘솔 요약 · 경고 및 자동 OFF 전환 알림 출력
        // ====================================================================
        private static void EmitConsoleReport(SyncReport report, bool autoDisarmedAfterOneShot)
        {
            string fileName = Path.GetFileName(report.FbxPath);
            LastStatusSummary =
                $"{fileName} · 프리팹 {report.UpdatedPrefabCount}/{report.ScannedPrefabCount} 갱신 ({report.ElapsedMs}ms)";

            string disarmNote = autoDisarmedAfterOneShot
                ? "  상태: 1회 자동 복구 완료 — 안전을 위해 Auto Sync를 자동으로 OFF로 전환했습니다."
                : (IsAlwaysOn
                    ? "  상태: 상시 자동 복구(ON) 유지 중."
                    : "  상태: 선택한 FBX 수동 복구 완료.");

            if (report.HasWarnings)
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine($"{LogPrefix} 리임포트 검증 경고 리포트 — {report.FbxPath} ({report.ElapsedMs}ms)");
                sb.AppendLine(
                    $"  요약: 연결 프리팹 {report.ScannedPrefabCount}개 / 갱신 프리팹 {report.UpdatedPrefabCount}개 / " +
                    $"재매핑 SMR {report.UpdatedSmrCount}개 / 동기화 Avatar {report.SyncedAvatarCount}개");
                sb.AppendLine(disarmNote);

                AppendSection(sb, "[토폴로지 / 버텍스 수 변경 경고]", report.TopologyWarnings);
                AppendSection(sb, "[누락 / 이름 변경 / 삭제된 본]", report.MissingOrRenamedBones);
                AppendSection(sb, "[프리팹 본 매핑 실패]", report.MappingFailures);
                AppendSection(sb, "[자동 생성된 신규 본]", report.AutoCreatedBones);

                Debug.LogWarning(sb.ToString());
                return;
            }

            StringBuilder okSb = new StringBuilder();
            okSb.AppendLine($"{LogPrefix} 리임포트 자동 동기화 완료 — {report.FbxPath} ({report.ElapsedMs}ms)");
            okSb.AppendLine(
                $"  요약: 연결 프리팹 {report.ScannedPrefabCount}개 / 갱신 프리팹 {report.UpdatedPrefabCount}개 / " +
                $"재매핑 SMR {report.UpdatedSmrCount}개 / 동기화 Avatar {report.SyncedAvatarCount}개");
            okSb.AppendLine(disarmNote);
            AppendSection(okSb, "[자동 생성된 신규 본]", report.AutoCreatedBones);

            Debug.Log(okSb.ToString());
        }

        private static void AppendSection(StringBuilder sb, string title, List<string> items)
        {
            if (items == null || items.Count == 0)
            {
                return;
            }

            sb.AppendLine($"  {title} ({items.Count}건)");
            for (int i = 0; i < items.Count; i++)
            {
                sb.AppendLine($"    - {items[i]}");
            }
        }
    }
}

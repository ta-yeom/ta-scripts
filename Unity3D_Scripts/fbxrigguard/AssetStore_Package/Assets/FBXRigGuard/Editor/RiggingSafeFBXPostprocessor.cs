// ============================================================================
// Script Name : RiggingSafeFBXPostprocessor.cs
// Version     : v2.0.0 (Asset Store Release)
// Created     : 2026-12-19
// Updated     : 2026-12-21
// Author      : Manho Yeom (염만호) | https://ta-yeom.github.io
// Description : Commercial-ready Unity AssetPostprocessor pipeline that
//               prevents SkinnedMeshRenderer bone-index corruption and prefab
//               rig breakage on FBX overwrite/reimport, with lossless backup,
//               persistent Library/ JSON diff caching, and EN/KO UI support.
// ============================================================================

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace TaYeom.FBXRigGuard
{
    /// <summary>
    /// Operating mode for automatic FBX RigGuard synchronization.
    /// </summary>
    public enum RigGuardSyncMode
    {
        Off = 0,
        OneShot = 1,
        AlwaysOn = 2
    }

    /// <summary>
    /// Stays completely OFF by default (0ms overhead on regular imports).
    /// When armed via Tools > FBX RigGuard (1-Shot Auto-OFF or Always On), detects FBX
    /// overwrites/reimports, safely backs up affected .prefab files to Library/FBXRigGuard/Backups/,
    /// scans only referencing prefabs & Prefab Variants via 2-pass GUID lookup, and remaps
    /// SkinnedMeshRenderer.bones, rootBone, localBounds, newly added bones, and Animator.avatar.
    /// </summary>
    public class RiggingSafeFBXPostprocessor : AssetPostprocessor
    {
        private const string LogPrefix = "[FBXRigGuard]";
        private const float BoundsEpsilonSqr = 1e-6f;

        /// <summary>
        /// Raised whenever sync mode, language, backup state, or recent run status changes.
        /// </summary>
        public static event Action OnStateChanged;

        private static string _lastStatusEn = "No recent runs";
        private static string _lastStatusKo = "최근 실행 기록 없음";

        /// <summary>
        /// Localized one-line summary shown in the GUI toolbox footer.
        /// </summary>
        public static string LastStatusSummary => IsKorean ? _lastStatusKo : _lastStatusEn;

        private static string ModePrefKey =>
            "TaYeom_FBXRigGuard_Mode_" + Application.dataPath.GetHashCode().ToString("X8");

        private const string LangPrefKey = "TaYeom_FBXRigGuard_IsKorean";

        /// <summary>
        /// UI and Console language preference. Defaults to English (false) for Asset Store compliance.
        /// </summary>
        public static bool IsKorean
        {
            get => EditorPrefs.GetBool(LangPrefKey, false);
            set
            {
                if (IsKorean == value)
                {
                    return;
                }
                EditorPrefs.SetBool(LangPrefKey, value);
                OnStateChanged?.Invoke();
            }
        }

        /// <summary>
        /// Current automatic sync mode (defaults to Off per project).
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
                Debug.Log(IsKorean
                    ? $"{LogPrefix} 상시 자동 복구 ON — FBX를 덮어쓸 때마다 자동으로 본을 복구합니다."
                    : $"{LogPrefix} Always-On Auto Sync ENABLED — prefabs will auto-repair on every FBX overwrite/reimport.");
            }
            else
            {
                Debug.Log(IsKorean
                    ? $"{LogPrefix} 자동 복구 OFF — 일반 Unity 모드로 동작합니다."
                    : $"{LogPrefix} Auto Sync OFF — standard Unity import behavior restored.");
            }
        }

        public static void ToggleOneShot()
        {
            if (IsOneShotArmed)
            {
                CurrentMode = RigGuardSyncMode.Off;
                Debug.Log(IsKorean
                    ? $"{LogPrefix} 1회 자동 복구 예약을 취소했습니다 (OFF)."
                    : $"{LogPrefix} 1-Shot Auto-OFF canceled (OFF).");
            }
            else
            {
                CurrentMode = RigGuardSyncMode.OneShot;
                Debug.Log(IsKorean
                    ? $"{LogPrefix} 1회 자동 복구 예약 ON — 다음 FBX 덮어쓰기 1회 처리 후 자동으로 OFF 됩니다."
                    : $"{LogPrefix} 1-Shot Auto-OFF ARMED — will auto-repair the next FBX import once and switch back OFF.");
            }
        }

        public static void SyncSelectedFbxNow()
        {
            string selectedPath = GetSelectedFbxPath();
            if (string.IsNullOrEmpty(selectedPath))
            {
                Debug.LogWarning(IsKorean
                    ? $"{LogPrefix} Project 창에서 복구할 .fbx 파일을 먼저 선택해 주세요."
                    : $"{LogPrefix} Please select an .fbx asset in the Project window first.");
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

        public static int RestoreLastBackup()
        {
            if (_isProcessing)
            {
                return 0;
            }

            _isProcessing = true;
            try
            {
                int restored = RiggingSafeBackupManager.RestoreLatestBackup(IsKorean);
                if (restored > 0)
                {
                    _lastStatusEn = $"Restored {restored} prefab(s) from backup";
                    _lastStatusKo = $"백업에서 프리팹 {restored}개 복원 완료";
                }
                return restored;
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

        private sealed class PreImportSnapshot
        {
            public readonly Dictionary<string, int> MeshVertexCounts =
                new Dictionary<string, int>(StringComparer.Ordinal);

            public readonly HashSet<string> AllBoneNames =
                new HashSet<string>(StringComparer.Ordinal);
        }

        private sealed class FbxSmrSnapshot
        {
            public string SmrName;
            public Mesh SharedMesh;
            public string[] BoneNames;
            public string[] BoneRelativePaths;
            public string RootBoneName;
            public string RootBoneRelativePath;
            public Bounds LocalBounds;
        }

        private sealed class SyncReport
        {
            public string FbxPath;
            public long ElapsedMs;
            public int ScannedPrefabCount;
            public int UpdatedPrefabCount;
            public int UpdatedSmrCount;
            public int SyncedAvatarCount;
            public int BackedUpPrefabCount;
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
        // Stage 1. Optional ModelImporter Rules & Pre-Import Snapshot
        // ====================================================================
        private void OnPreprocessModel()
        {
            // Strict 0ms overhead when OFF
            if (!IsActive || !IsFbxAsset(assetPath))
            {
                return;
            }

            FBXImportProfile profile = FBXImportProfile.FindActiveProfile();
            if (profile != null)
            {
                if (!profile.enableProfileRules || !profile.MatchesAssetPath(assetPath))
                {
                    return;
                }

                // Only override ModelImporter properties when explicitly opted-in
                if (profile.overrideModelImporterSettings)
                {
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
            }

            CachePreImportSnapshot(assetPath);
        }

        // ====================================================================
        // Stage 2. Post-Import Fast GUID Scan, Safe Backup & Bone Remapping
        // ====================================================================
        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            if (!IsActive || _isProcessing || importedAssets == null || importedAssets.Length == 0)
            {
                return;
            }

            FBXImportProfile profile = FBXImportProfile.FindActiveProfile();
            if (profile != null && !profile.enableProfileRules)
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
                        CurrentMode = RigGuardSyncMode.Off;
                    }
                    EmitConsoleReport(report, autoDisarmedAfterOneShot: autoDisarmed);
                }
            }
            finally
            {
                if (wasOneShot && IsOneShotArmed)
                {
                    CurrentMode = RigGuardSyncMode.Off;
                    Debug.LogWarning(IsKorean
                        ? $"{LogPrefix} 처리 종료 후 안전을 위해 자동 복구를 OFF로 전환했습니다."
                        : $"{LogPrefix} Auto Sync automatically switched OFF for safety after processing.");
                }
                _isProcessing = false;
                OnStateChanged?.Invoke();
            }
        }

        private static SyncReport ProcessReimportedFbx(string fbxPath, FBXImportProfile profile)
        {
            Stopwatch sw = Stopwatch.StartNew();
            string normalizedFbxPath = NormalizePath(fbxPath);
            string fbxGuid = AssetDatabase.AssetPathToGUID(normalizedFbxPath);

            // Prefer in-memory pre-import snapshot; fall back to persistent Library/ JSON cache
            PreImportSnapshots.TryGetValue(normalizedFbxPath, out PreImportSnapshot preSnapshot);
            PreImportSnapshots.Remove(normalizedFbxPath);

            if (preSnapshot == null && !string.IsNullOrEmpty(fbxGuid))
            {
                preSnapshot = LoadSnapshotFromPersistentCache(fbxGuid);
            }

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
            bool autoBackupPrefabs = profile == null || profile.autoBackupPrefabs;

            if (preSnapshot != null)
            {
                if (warnOnTopologyChange)
                {
                    DetectTopologyChanges(preSnapshot, newMeshVertexCounts, report);
                }
                DetectMissingBones(preSnapshot, newBoneNames, report);
            }

            // Persist current baseline so future reimports always have a reliable diff reference
            if (!string.IsNullOrEmpty(fbxGuid))
            {
                RiggingSafeSnapshotCache.Save(fbxGuid, normalizedFbxPath, newMeshVertexCounts, newBoneNames);
            }

            // 2-pass GUID fast prefab lookup (base prefabs sorted before Prefab Variants)
            List<string> dependentPrefabs = FindDependentPrefabsFast(normalizedFbxPath);
            report.ScannedPrefabCount = dependentPrefabs.Count;

            string backupSessionDir = (autoBackupPrefabs && dependentPrefabs.Count > 0)
                ? RiggingSafeBackupManager.BeginSession(normalizedFbxPath)
                : null;

            try
            {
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
                        backupSessionDir,
                        report);
                }
            }
            finally
            {
                RiggingSafeBackupManager.FinalizeSession(backupSessionDir);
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
            string backupSessionDir,
            SyncReport report)
        {
            // Never touch read-only UPM package prefabs or immutable assets
            if (!prefabPath.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefabAsset == null || PrefabUtility.IsPartOfImmutablePrefab(prefabAsset))
            {
                return;
            }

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
                    // Guard against read-only (e.g. Perforce-locked) files before writing
                    string projectRoot = Path.GetDirectoryName(Application.dataPath);
                    string fullDiskPath = Path.Combine(projectRoot ?? string.Empty, prefabPath);
                    if (File.Exists(fullDiskPath) && (File.GetAttributes(fullDiskPath) & FileAttributes.ReadOnly) != 0)
                    {
                        report.MappingFailures.Add(IsKorean
                            ? $"{prefabPath} — 파일이 읽기 전용(Read-Only)이라 저장할 수 없습니다 (버전 관리 체크아웃 필요)."
                            : $"{prefabPath} — File is Read-Only and could not be saved (check out in VCS first).");
                        return;
                    }

                    if (!string.IsNullOrEmpty(backupSessionDir))
                    {
                        RiggingSafeBackupManager.BackupPrefabFile(backupSessionDir, prefabPath);
                        report.BackedUpPrefabCount++;
                    }

                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
                    report.UpdatedPrefabCount++;
                }
            }
            catch (Exception ex)
            {
                report.MappingFailures.Add(IsKorean
                    ? $"{prefabPath} — 프리팹 처리 중 예외 발생: {ex.Message}"
                    : $"{prefabPath} — Exception while syncing prefab: {ex.Message}");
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
                    report.MappingFailures.Add(IsKorean
                        ? $"{prefabPath} [{prefabSmr.name}] — 본 '{boneName}' (경로: {boneRelPath}) 매핑 실패"
                        : $"{prefabPath} [{prefabSmr.name}] — Failed to map bone '{boneName}' (path: {boneRelPath})");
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
                    report.MappingFailures.Add(IsKorean
                        ? $"{prefabPath} [{prefabSmr.name}] — RootBone '{fbxSnap.RootBoneName}' 매핑 실패"
                        : $"{prefabPath} [{prefabSmr.name}] — Failed to map RootBone '{fbxSnap.RootBoneName}'");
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
        // Auto-Creation of Newly Added Auxiliary / Twist Bones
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
                report.AutoCreatedBones.Add(IsKorean
                    ? $"{prefabPath} — 신규 본 자동 생성: {currentParent.name}/{boneName}"
                    : $"{prefabPath} — Auto-created new bone: {currentParent.name}/{boneName}");
                currentParent = newBoneTr;
            }

            return currentParent;
        }

        // ====================================================================
        // 2-Pass GUID Fast Prefab Scanner (Large-Project Performance)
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

            List<(string guid, string assetPath, string text)> yamlCandidates =
                new List<(string, string, string)>();
            List<string> binaryFallbacks = null;

            // Pass 1: Direct FBX GUID lookup across YAML text prefabs
            for (int i = 0; i < prefabGuids.Length; i++)
            {
                string pGuid = prefabGuids[i];
                string assetPath = AssetDatabase.GUIDToAssetPath(pGuid);
                if (string.IsNullOrEmpty(assetPath) ||
                    !assetPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string fullPath = Path.Combine(projectRoot ?? string.Empty, assetPath);
                if (!File.Exists(fullPath))
                {
                    continue;
                }

                string content;
                try
                {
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
                    yamlCandidates.Add((pGuid, assetPath, content));
                }
            }

            // Pass 2: Transitive Prefab Variant & Nested Prefab chain lookup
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

            // Safe fallback for projects using Force Binary serialization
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
            // Sort ascending by inheritance depth so base prefabs update before Prefab Variants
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
        // Snapshots, Persistent Cache Fallback & Diff Detection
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

        private static PreImportSnapshot LoadSnapshotFromPersistentCache(string fbxGuid)
        {
            RiggingSafeSnapshotCache.FbxSnapshotData cached = RiggingSafeSnapshotCache.Load(fbxGuid);
            if (cached == null)
            {
                return null;
            }

            PreImportSnapshot snap = new PreImportSnapshot();
            if (cached.meshes != null)
            {
                for (int i = 0; i < cached.meshes.Count; i++)
                {
                    RiggingSafeSnapshotCache.MeshVertexEntry entry = cached.meshes[i];
                    if (entry != null && !string.IsNullOrEmpty(entry.meshName))
                    {
                        snap.MeshVertexCounts[entry.meshName] = entry.vertexCount;
                    }
                }
            }

            if (cached.boneNames != null)
            {
                for (int i = 0; i < cached.boneNames.Count; i++)
                {
                    if (!string.IsNullOrEmpty(cached.boneNames[i]))
                    {
                        snap.AllBoneNames.Add(cached.boneNames[i]);
                    }
                }
            }

            return (snap.MeshVertexCounts.Count > 0 || snap.AllBoneNames.Count > 0) ? snap : null;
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
                    report.TopologyWarnings.Add(IsKorean
                        ? $"메시 '{kv.Key}' 버텍스 수 변경 ({kv.Value} -> {newCount}) — Mesh Cloth 등 버텍스 기반 물리 재빌드가 필요합니다."
                        : $"Mesh '{kv.Key}' vertex count changed ({kv.Value} -> {newCount}) — vertex-based physics (e.g. Mesh Cloth) may require rebuild.");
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
                    report.MissingOrRenamedBones.Add(IsKorean
                        ? $"기존 본 '{oldBoneName}'이(가) 새 FBX에서 사라졌습니다 (이름 변경 또는 삭제됨 — 수동 확인 필요)."
                        : $"Previous bone '{oldBoneName}' is missing in the new FBX (renamed or deleted — manual check recommended).");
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
        // Stage 3. Localized Console Report
        // ====================================================================
        private static void EmitConsoleReport(SyncReport report, bool autoDisarmedAfterOneShot)
        {
            string fileName = Path.GetFileName(report.FbxPath);
            _lastStatusEn = $"{fileName} · {report.UpdatedPrefabCount}/{report.ScannedPrefabCount} prefab(s) synced ({report.ElapsedMs}ms)";
            _lastStatusKo = $"{fileName} · 프리팹 {report.UpdatedPrefabCount}/{report.ScannedPrefabCount} 갱신 ({report.ElapsedMs}ms)";

            bool ko = IsKorean;
            string statusLine;
            if (autoDisarmedAfterOneShot)
            {
                statusLine = ko
                    ? "  상태: 1회 자동 복구 완료 — 안전을 위해 자동 복구를 OFF로 전환했습니다."
                    : "  Status: 1-Shot Auto Sync completed — automatically switched back to OFF for safety.";
            }
            else if (IsAlwaysOn)
            {
                statusLine = ko
                    ? "  상태: 계속 켜기(ON) 모드 유지 중."
                    : "  Status: Always-On mode remains active.";
            }
            else
            {
                statusLine = ko
                    ? "  상태: 선택한 FBX 수동 복구 완료."
                    : "  Status: Manual sync for selected FBX completed.";
            }

            string summaryLine = ko
                ? $"  요약: 연결 프리팹 {report.ScannedPrefabCount}개 / 갱신 {report.UpdatedPrefabCount}개 / 백업 {report.BackedUpPrefabCount}개 / SMR {report.UpdatedSmrCount}개 / Avatar {report.SyncedAvatarCount}개"
                : $"  Summary: {report.ScannedPrefabCount} linked prefab(s) / {report.UpdatedPrefabCount} updated / {report.BackedUpPrefabCount} backed up / {report.UpdatedSmrCount} SMR remapped / {report.SyncedAvatarCount} Avatar synced";

            StringBuilder sb = new StringBuilder();
            if (report.HasWarnings)
            {
                sb.AppendLine(ko
                    ? $"{LogPrefix} 리임포트 검증 경고 리포트 — {report.FbxPath} ({report.ElapsedMs}ms)"
                    : $"{LogPrefix} Reimport Verification Report (Warnings) — {report.FbxPath} ({report.ElapsedMs}ms)");
                sb.AppendLine(summaryLine);
                sb.AppendLine(statusLine);

                AppendSection(sb, ko ? "[토폴로지 / 버텍스 수 변경 경고]" : "[Topology / Vertex Count Warnings]", report.TopologyWarnings, ko);
                AppendSection(sb, ko ? "[누락 / 이름 변경 / 삭제된 본]" : "[Missing / Renamed / Deleted Bones]", report.MissingOrRenamedBones, ko);
                AppendSection(sb, ko ? "[프리팹 본 매핑 실패]" : "[Prefab Bone Mapping Failures]", report.MappingFailures, ko);
                AppendSection(sb, ko ? "[자동 생성된 신규 본]" : "[Auto-Created New Bones]", report.AutoCreatedBones, ko);

                Debug.LogWarning(sb.ToString());
                return;
            }

            sb.AppendLine(ko
                ? $"{LogPrefix} 리임포트 자동 동기화 완료 — {report.FbxPath} ({report.ElapsedMs}ms)"
                : $"{LogPrefix} Reimport Sync Complete — {report.FbxPath} ({report.ElapsedMs}ms)");
            sb.AppendLine(summaryLine);
            sb.AppendLine(statusLine);
            AppendSection(sb, ko ? "[자동 생성된 신규 본]" : "[Auto-Created New Bones]", report.AutoCreatedBones, ko);

            Debug.Log(sb.ToString());
        }

        private static void AppendSection(StringBuilder sb, string title, List<string> items, bool ko)
        {
            if (items == null || items.Count == 0)
            {
                return;
            }

            sb.AppendLine(ko ? $"  {title} ({items.Count}건)" : $"  {title} ({items.Count})");
            for (int i = 0; i < items.Count; i++)
            {
                sb.AppendLine($"    - {items[i]}");
            }
        }
    }
}

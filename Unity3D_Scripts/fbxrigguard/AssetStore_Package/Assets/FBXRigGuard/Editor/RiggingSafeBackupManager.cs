// ============================================================================
// Script Name : RiggingSafeBackupManager.cs
// Version     : v2.0.0 (Asset Store Release)
// Created     : 2026-12-21
// Author      : Manho Yeom (염만호) | https://ta-yeom.github.io
// Description : Lossless pre-sync prefab backup & 1-click rollback manager
//               stored safely inside Library/FBXRigGuard/Backups/.
// ============================================================================

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TaYeom.FBXRigGuard
{
    /// <summary>
    /// Creates exact byte-for-byte backups of target .prefab files inside Library/FBXRigGuard/Backups/
    /// right before FBX RigGuard writes any changes, enabling safe 1-click rollback without polluting Assets/ or Git.
    /// </summary>
    internal static class RiggingSafeBackupManager
    {
        private const int MaxStoredSessions = 10;

        [Serializable]
        private sealed class BackupManifest
        {
            public string sessionId;
            public string createdLocal;
            public string sourceFbxPath;
            public List<string> prefabAssetPaths = new List<string>();
        }

        private static string BackupRootDir
        {
            get
            {
                string projectRoot = Path.GetDirectoryName(Application.dataPath);
                return Path.Combine(projectRoot ?? string.Empty, "Library", "FBXRigGuard", "Backups");
            }
        }

        public static bool HasAvailableBackup()
        {
            return GetLatestSessionDir() != null;
        }

        public static string GetLatestBackupSummary(bool isKorean)
        {
            string latestDir = GetLatestSessionDir();
            if (string.IsNullOrEmpty(latestDir))
            {
                return isKorean ? "저장된 백업 없음" : "No backup yet";
            }

            BackupManifest manifest = ReadManifest(latestDir);
            if (manifest == null)
            {
                return isKorean ? "백업 정보 없음" : "Backup available";
            }

            string fbxName = Path.GetFileName(manifest.sourceFbxPath ?? string.Empty);
            int count = manifest.prefabAssetPaths != null ? manifest.prefabAssetPaths.Count : 0;
            return isKorean
                ? $"{manifest.createdLocal} · {fbxName} ({count}개 프리팹)"
                : $"{manifest.createdLocal} · {fbxName} ({count} prefab(s))";
        }

        public static string BeginSession(string sourceFbxPath)
        {
            try
            {
                Directory.CreateDirectory(BackupRootDir);
                string sessionId = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
                string sessionDir = Path.Combine(BackupRootDir, sessionId);
                Directory.CreateDirectory(sessionDir);

                BackupManifest manifest = new BackupManifest
                {
                    sessionId = sessionId,
                    createdLocal = DateTime.Now.ToString("MM-dd HH:mm:ss"),
                    sourceFbxPath = sourceFbxPath
                };
                WriteManifest(sessionDir, manifest);
                PruneOldSessions();
                return sessionDir;
            }
            catch
            {
                return null;
            }
        }

        public static void BackupPrefabFile(string sessionDir, string prefabAssetPath)
        {
            if (string.IsNullOrEmpty(sessionDir) || string.IsNullOrEmpty(prefabAssetPath))
            {
                return;
            }

            try
            {
                string projectRoot = Path.GetDirectoryName(Application.dataPath);
                string srcFull = Path.Combine(projectRoot ?? string.Empty, prefabAssetPath);
                if (!File.Exists(srcFull))
                {
                    return;
                }

                string relSafe = prefabAssetPath.Replace('/', Path.DirectorySeparatorChar);
                string dstFull = Path.Combine(sessionDir, "files", relSafe);
                string dstParent = Path.GetDirectoryName(dstFull);
                if (!string.IsNullOrEmpty(dstParent))
                {
                    Directory.CreateDirectory(dstParent);
                }

                File.Copy(srcFull, dstFull, true);

                BackupManifest manifest = ReadManifest(sessionDir);
                if (manifest != null && !manifest.prefabAssetPaths.Contains(prefabAssetPath))
                {
                    manifest.prefabAssetPaths.Add(prefabAssetPath);
                    WriteManifest(sessionDir, manifest);
                }
            }
            catch
            {
                // Backup errors should never crash Unity's AssetPostprocessor.
            }
        }

        public static void FinalizeSession(string sessionDir)
        {
            if (string.IsNullOrEmpty(sessionDir) || !Directory.Exists(sessionDir))
            {
                return;
            }

            // Delete empty session folder if no prefabs were actually modified
            BackupManifest manifest = ReadManifest(sessionDir);
            if (manifest == null || manifest.prefabAssetPaths == null || manifest.prefabAssetPaths.Count == 0)
            {
                try { Directory.Delete(sessionDir, true); } catch { }
            }
        }

        public static int RestoreLatestBackup(bool isKorean)
        {
            string latestDir = GetLatestSessionDir();
            if (string.IsNullOrEmpty(latestDir))
            {
                Debug.LogWarning(isKorean
                    ? "[FBXRigGuard] 복원할 백업이 없습니다."
                    : "[FBXRigGuard] No backup session found to restore.");
                return 0;
            }

            BackupManifest manifest = ReadManifest(latestDir);
            if (manifest == null || manifest.prefabAssetPaths == null || manifest.prefabAssetPaths.Count == 0)
            {
                return 0;
            }

            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            int restored = 0;

            for (int i = 0; i < manifest.prefabAssetPaths.Count; i++)
            {
                string assetPath = manifest.prefabAssetPaths[i];
                string relSafe = assetPath.Replace('/', Path.DirectorySeparatorChar);
                string backupFull = Path.Combine(latestDir, "files", relSafe);
                string targetFull = Path.Combine(projectRoot ?? string.Empty, assetPath);

                if (File.Exists(backupFull))
                {
                    File.Copy(backupFull, targetFull, true);
                    restored++;
                }
            }

            if (restored > 0)
            {
                AssetDatabase.Refresh();
                Debug.Log(isKorean
                    ? $"[FBXRigGuard] 최근 백업({manifest.createdLocal})에서 프리팹 {restored}개를 원복했습니다."
                    : $"[FBXRigGuard] Restored {restored} prefab(s) from backup ({manifest.createdLocal}).");
            }

            return restored;
        }

        private static string GetLatestSessionDir()
        {
            if (!Directory.Exists(BackupRootDir))
            {
                return null;
            }

            string[] dirs = Directory.GetDirectories(BackupRootDir);
            if (dirs == null || dirs.Length == 0)
            {
                return null;
            }

            Array.Sort(dirs, StringComparer.Ordinal);
            for (int i = dirs.Length - 1; i >= 0; i--)
            {
                BackupManifest m = ReadManifest(dirs[i]);
                if (m != null && m.prefabAssetPaths != null && m.prefabAssetPaths.Count > 0)
                {
                    return dirs[i];
                }
            }

            return null;
        }

        private static void PruneOldSessions()
        {
            try
            {
                string[] dirs = Directory.GetDirectories(BackupRootDir);
                if (dirs == null || dirs.Length <= MaxStoredSessions)
                {
                    return;
                }

                Array.Sort(dirs, StringComparer.Ordinal);
                int removeCount = dirs.Length - MaxStoredSessions;
                for (int i = 0; i < removeCount; i++)
                {
                    try { Directory.Delete(dirs[i], true); } catch { }
                }
            }
            catch { }
        }

        private static BackupManifest ReadManifest(string sessionDir)
        {
            string p = Path.Combine(sessionDir, "manifest.json");
            if (!File.Exists(p))
            {
                return null;
            }

            try
            {
                return JsonUtility.FromJson<BackupManifest>(File.ReadAllText(p, Encoding.UTF8));
            }
            catch
            {
                return null;
            }
        }

        private static void WriteManifest(string sessionDir, BackupManifest manifest)
        {
            string p = Path.Combine(sessionDir, "manifest.json");
            File.WriteAllText(p, JsonUtility.ToJson(manifest, true), Encoding.UTF8);
        }
    }
}

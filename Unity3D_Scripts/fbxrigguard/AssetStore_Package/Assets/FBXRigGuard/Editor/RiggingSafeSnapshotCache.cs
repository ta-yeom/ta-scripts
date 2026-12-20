// ============================================================================
// Script Name : RiggingSafeSnapshotCache.cs
// Version     : v2.0.0 (Asset Store Release)
// Created     : 2026-12-21
// Author      : Manho Yeom (염만호) | https://ta-yeom.github.io
// Description : Persistent Library/ JSON cache storing per-FBX mesh vertex
//               counts and bone lists so topology/bone diff warnings work
//               reliably across Unity 2021.3 / 2022.3 / Unity 6 & restarts.
// ============================================================================

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace TaYeom.FBXRigGuard
{
    /// <summary>
    /// Stores lightweight JSON snapshots under Library/FBXRigGuard/Cache/ (outside Assets/ and Git)
    /// to reliably detect vertex-count topology changes and deleted/renamed bones even when
    /// AssetDatabase v2 locks sub-asset loading during OnPreprocessModel.
    /// </summary>
    internal static class RiggingSafeSnapshotCache
    {
        [Serializable]
        internal sealed class MeshVertexEntry
        {
            public string meshName;
            public int vertexCount;
        }

        [Serializable]
        internal sealed class FbxSnapshotData
        {
            public string fbxGuid;
            public string fbxPath;
            public string updatedUtc;
            public List<MeshVertexEntry> meshes = new List<MeshVertexEntry>();
            public List<string> boneNames = new List<string>();
        }

        private static string CacheRootDir
        {
            get
            {
                string projectRoot = Path.GetDirectoryName(Application.dataPath);
                return Path.Combine(projectRoot ?? string.Empty, "Library", "FBXRigGuard", "Cache");
            }
        }

        public static FbxSnapshotData Load(string fbxGuid)
        {
            if (string.IsNullOrEmpty(fbxGuid))
            {
                return null;
            }

            string filePath = GetSnapshotFilePath(fbxGuid);
            if (!File.Exists(filePath))
            {
                return null;
            }

            try
            {
                string json = File.ReadAllText(filePath, Encoding.UTF8);
                return JsonUtility.FromJson<FbxSnapshotData>(json);
            }
            catch
            {
                return null;
            }
        }

        public static void Save(
            string fbxGuid,
            string fbxPath,
            Dictionary<string, int> meshVertexCounts,
            HashSet<string> boneNames)
        {
            if (string.IsNullOrEmpty(fbxGuid))
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(CacheRootDir);
                FbxSnapshotData data = new FbxSnapshotData
                {
                    fbxGuid = fbxGuid,
                    fbxPath = fbxPath,
                    updatedUtc = DateTime.UtcNow.ToString("o")
                };

                if (meshVertexCounts != null)
                {
                    foreach (KeyValuePair<string, int> kv in meshVertexCounts)
                    {
                        data.meshes.Add(new MeshVertexEntry
                        {
                            meshName = kv.Key,
                            vertexCount = kv.Value
                        });
                    }
                }

                if (boneNames != null)
                {
                    foreach (string b in boneNames)
                    {
                        data.boneNames.Add(b);
                    }
                    data.boneNames.Sort(StringComparer.Ordinal);
                }

                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(GetSnapshotFilePath(fbxGuid), json, Encoding.UTF8);
            }
            catch
            {
                // Cache write failure must never interrupt an asset import.
            }
        }

        private static string GetSnapshotFilePath(string fbxGuid)
        {
            return Path.Combine(CacheRootDir, fbxGuid + ".json");
        }
    }
}

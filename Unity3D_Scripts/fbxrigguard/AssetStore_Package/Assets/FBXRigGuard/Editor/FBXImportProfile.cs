// ============================================================================
// Script Name : FBXImportProfile.cs
// Version     : v2.0.0 (Asset Store Release)
// Created     : 2026-12-19
// Updated     : 2026-12-21
// Author      : Manho Yeom (염만호) | https://ta-yeom.github.io
// Description : Optional ScriptableObject profile controlling per-folder FBX
//               import normalization and rigging safety rules.
// ============================================================================

using System;
using UnityEditor;
using UnityEngine;

namespace TaYeom.FBXRigGuard
{
    /// <summary>
    /// Optional project-level profile for restricting FBX RigGuard to specific folders
    /// and enforcing consistent ModelImporter settings without modifying code.
    /// </summary>
    [CreateAssetMenu(
        fileName = "FBXImportProfile",
        menuName = "FBX RigGuard/Import Profile (Optional)",
        order = 100)]
    public class FBXImportProfile : ScriptableObject
    {
        [Header("Scope & Activation (Optional)")]
        [Tooltip("Enable or disable this profile's folder filters and ModelImporter overrides.")]
        public bool enableProfileRules = true;

        [Tooltip("Folder paths to process (e.g. Assets/Characters). Leave empty to match all FBX files under Assets/.")]
        public string[] targetFolderPaths = Array.Empty<string>();

        [Header("ModelImporter Normalization (Applied Only When Profile Exists)")]
        [Tooltip("Apply the ModelImporter settings below whenever a matched FBX is reimported while RigGuard is active.")]
        public bool overrideModelImporterSettings = false;

        [Tooltip("Mesh compression level. Off is recommended to preserve exact skinning precision.")]
        public ModelImporterMeshCompression meshCompression = ModelImporterMeshCompression.Off;

        [Tooltip("Keep false to prevent vertex-index shifts on reimport. Match your existing FBX setting if Mesh Cloth is already baked.")]
        public bool weldVertices = false;

        [Tooltip("Enable Read/Write on imported meshes (required by some runtime mesh cloth solvers).")]
        public bool isReadable = true;

        [Tooltip("Import cameras embedded in FBX files.")]
        public bool importCameras = false;

        [Tooltip("Import lights embedded in FBX files.")]
        public bool importLights = false;

        [Header("Prefab Rigging Sync & Safety")]
        [Tooltip("Automatically refresh Animator.avatar references pointing to the reimported FBX.")]
        public bool syncAvatarOnReimport = true;

        [Tooltip("Warn in the Console when mesh vertex counts change (e.g. Cloth / Mesh Cloth rebuild needed).")]
        public bool warnOnTopologyChange = true;

        [Tooltip("Automatically create a lossless pre-sync backup of modified .prefab files under Library/FBXRigGuard/Backups/.")]
        public bool autoBackupPrefabs = true;

        /// <summary>
        /// Returns true if the given asset path matches targetFolderPaths (or if no folders are specified).
        /// </summary>
        public bool MatchesAssetPath(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                return false;
            }

            if (targetFolderPaths == null || targetFolderPaths.Length == 0)
            {
                return true;
            }

            string normalizedAssetPath = NormalizePath(assetPath);
            bool hasValidFilter = false;

            for (int i = 0; i < targetFolderPaths.Length; i++)
            {
                string rawFolder = targetFolderPaths[i];
                if (string.IsNullOrWhiteSpace(rawFolder))
                {
                    continue;
                }

                hasValidFilter = true;
                string normalizedFolder = NormalizePath(rawFolder).TrimEnd('/');

                if (normalizedAssetPath.Equals(normalizedFolder, StringComparison.OrdinalIgnoreCase) ||
                    normalizedAssetPath.StartsWith(normalizedFolder + "/", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return !hasValidFilter;
        }

        /// <summary>
        /// Finds and loads the first valid FBXImportProfile asset in the project.
        /// </summary>
        public static FBXImportProfile FindActiveProfile()
        {
            string[] guids = AssetDatabase.FindAssets("t:FBXImportProfile");
            if (guids == null || guids.Length == 0)
            {
                return null;
            }

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                FBXImportProfile profile = AssetDatabase.LoadAssetAtPath<FBXImportProfile>(path);
                if (profile != null)
                {
                    return profile;
                }
            }

            return null;
        }

        /// <summary>
        /// Selects the existing profile or creates a new one under Assets/FBXRigGuard/.
        /// </summary>
        public static FBXImportProfile SelectOrCreateProfile(bool isKorean)
        {
            FBXImportProfile existing = FindActiveProfile();
            if (existing != null)
            {
                Selection.activeObject = existing;
                EditorGUIUtility.PingObject(existing);
                return existing;
            }

            const string defaultFolder = "Assets/FBXRigGuard";
            string targetPath = AssetDatabase.IsValidFolder(defaultFolder)
                ? defaultFolder + "/FBXImportProfile.asset"
                : "Assets/FBXImportProfile.asset";

            string uniquePath = AssetDatabase.GenerateUniqueAssetPath(targetPath);

            FBXImportProfile created = CreateInstance<FBXImportProfile>();
            AssetDatabase.CreateAsset(created, uniquePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = created;
            EditorGUIUtility.PingObject(created);
            Debug.Log(isKorean
                ? $"[FBXRigGuard] 선택적 FBXImportProfile을 생성했습니다: {uniquePath}"
                : $"[FBXRigGuard] Created optional FBXImportProfile at: {uniquePath}");
            return created;
        }

        private static string NormalizePath(string path)
        {
            return path.Replace('\\', '/').Trim();
        }
    }
}

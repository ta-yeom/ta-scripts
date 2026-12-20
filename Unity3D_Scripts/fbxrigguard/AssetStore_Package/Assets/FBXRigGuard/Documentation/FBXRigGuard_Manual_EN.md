# FBX RigGuard — User Manual (v2.0.0)

**Prevent SkinnedMeshRenderer Bone Corruption & Prefab Rig Breakage on FBX Overwrite/Reimport**

- **Version:** 2.0.0 (Asset Store Release)
- **Author:** Manho Yeom (Technical Artist)
- **Website:** https://ta-yeom.github.io
- **Support Email:** yoummanho@hanmail.net
- **Compatibility:** Unity 2021.3 LTS, Unity 2022.3 LTS, Unity 6 (6000.x)
- **Render Pipelines:** Built-in RP, URP, HDRP (Editor-only tool, zero runtime footprint)

---

## 1. Overview

When updating a rigged character `.fbx` in Unity (adding twist/auxiliary bones, adjusting skin weights, or re-exporting from 3ds Max / Maya / Blender), Unity can shift the internal bone array order of `SkinnedMeshRenderer`. Existing character prefabs and Prefab Variants continue referencing the old `m_Bones` array, causing severe mesh distortion, exploding limbs, or broken `Animator.avatar` references.

**FBX RigGuard** solves this safely without forcing you to rebuild character prefabs from scratch:

- **Default OFF (Zero Overhead):** Stays completely inactive during normal project work.
- **Unified GUI Toolbox (`Tools > FBX RigGuard`):** Traffic-light status lamp (Red OFF / Green ON), iOS-style Always-On switch, 1-Shot Auto-OFF, Manual Rescue (`Sync Selected FBX`), 1-Click Backup Restore, and built-in **EN / KO** UI switcher.
- **2-Pass Fast GUID Prefab Scanner:** Scans only character prefabs and Prefab Variants that reference the updated FBX, sorting Base Prefabs before Prefab Variants so unwanted overrides do not accumulate.
- **Automatic Auxiliary Bone Creation:** Newly added twist or helper bones in the FBX are automatically created under the matching parent bone in the prefab with accurate local transforms.
- **Preserves Your Existing Prefab Setup:** Materials, colliders, cloth components (e.g., Magica Cloth 2), Animation Rigging / Constraints, scripts, and Prefab Variant overrides remain intact.
- **Lossless Auto-Backup & 1-Click Rollback:** Before modifying any `.prefab`, FBX RigGuard saves an exact byte-for-byte backup inside `Library/FBXRigGuard/Backups/` (outside `Assets/` and Git) and lets you revert with one click.
- **Persistent Diff Warnings:** Tracks mesh vertex counts and bone names in `Library/FBXRigGuard/Cache/` to warn you in the Console if mesh topology changed or if a bone was deleted/renamed.

---

## 2. Installation

1. Import the **FBX RigGuard** package into your Unity project.
2. Verify the folder exists at `Assets/FBXRigGuard/`.
3. Open the toolbox from the top menu bar: **`Tools > FBX RigGuard`**.

> **Editor-Only Assembly:** All scripts are compiled inside `FBXRigGuard.Editor.asmdef` (`includePlatforms: ["Editor"]`). Nothing is compiled into your runtime player builds.

---

## 3. Quick Start (Recommended Workflows)

### Workflow A — Safe 1-Shot Auto-OFF (Recommended for Daily Production)

1. Open **`Tools > FBX RigGuard`**.
2. Click **`1-Shot Auto-OFF`** (the status lamp turns **Green**).
3. Overwrite your character `.fbx` file from your DCC tool (3ds Max, Maya, Blender) or File Explorer, then focus Unity.
4. FBX RigGuard automatically:
   - Backs up affected `.prefab` files to `Library/FBXRigGuard/Backups/`.
   - Remaps `SkinnedMeshRenderer.bones`, `rootBone`, `localBounds`, creates new bones, and refreshes `Animator.avatar`.
   - Switches itself back to **OFF** (Red lamp) and prints a concise summary in the Console.

### Workflow B — Always On (Batch Rigging Iteration)

1. Toggle the **`Always On`** slide switch to **ON**.
2. Every subsequent FBX overwrite or reimport automatically repairs linked prefabs.
3. Toggle **`Always On`** back to **OFF** when you finish rigging iterations.

### Workflow C — Manual Rescue (Already Overwritten While OFF)

If you already overwrote an `.fbx` while FBX RigGuard was OFF and noticed a broken character prefab:

1. Select the `.fbx` asset in Unity's **Project** window.
2. Open **`Tools > FBX RigGuard`** and click **`Sync Selected FBX`**.
3. All prefabs and Prefab Variants referencing that FBX are repaired immediately.

---

## 4. Lossless Backup & 1-Click Rollback

Whenever FBX RigGuard modifies one or more prefabs, it first creates a timestamped backup inside:

```text
<ProjectRoot>/Library/FBXRigGuard/Backups/<YYYYMMDD_HHMMSS_fff>/
```

- Up to **10 recent backup sessions** are kept automatically; older sessions are pruned.
- Because backups live under `Library/`, they never pollute `Assets/` or Git/Perforce commits.
- To undo the latest sync, click **`Restore Last Backup`** in the `FBX RigGuard` window and confirm the dialog.

---

## 5. Optional Import Profile (`FBXImportProfile`)

You do **not** need a profile to use FBX RigGuard. Create one only if you want:

- **Folder Filtering (`targetFolderPaths`):** Restrict automatic syncing to specific folders (e.g., `Assets/Characters`).
- **Optional ModelImporter Normalization (`overrideModelImporterSettings`):** Disabled (`false`) by default so creating a profile never alters your existing FBX importer settings unexpectedly. Enable it only if you want consistent `meshCompression`, `weldVertices`, `isReadable`, `importCameras`, and `importLights` rules across a folder.
- **Toggleable Safety Flags:** `syncAvatarOnReimport`, `warnOnTopologyChange`, and `autoBackupPrefabs`.

Click **`Create Profile (Optional)`** in the toolbox (or right-click in Project: `Create > FBX RigGuard > Import Profile (Optional)`).

---

## 6. Support Matrix & Known Limitations

| Scenario | Behavior |
|---|---|
| Skin weight updates (same mesh topology) | Fully automatic |
| New auxiliary / twist / spring bones added | Auto-created in prefab under matching parent + SMR remapped |
| Bone order changed in FBX export | SMR `bones[]`, `rootBone`, `localBounds` remapped automatically |
| Prefab Variants & Nested Prefabs | Base Prefabs updated first, then Variants in inheritance depth order |
| Unity Built-in / URP / HDRP | Fully supported (render-pipeline agnostic) |
| Bone renamed or deleted | Logged as a Console warning for manual verification |
| Mesh vertex count changed (topology edit) | SMR remapped + Console warning printed (vertex-based cloth caches such as Magica Cloth 2 Mesh Cloth must be rebuilt) |
| Read-only / VCS-locked `.prefab` files | Safely skipped with a clear Console warning (no crash) |
| Immutable / `Packages/` prefabs | Automatically skipped |

---

## 7. Troubleshooting & FAQ

**Q: Does FBX RigGuard slow down normal imports on large projects?**
A: No. When the status lamp is **Red (OFF)**, `OnPreprocessModel` and `OnPostprocessAllAssets` return immediately with 0ms overhead. Even when active, the 2-pass GUID scanner reads only prefabs referencing the target FBX rather than loading every prefab in the project.

**Q: Why did a bone warning appear in the Console?**
A: FBX RigGuard compares the new FBX against its cached pre-import snapshot in `Library/FBXRigGuard/Cache/`. If a previously used bone was renamed or deleted, Unity cannot guess which new bone replaced it—check the Console message to verify references manually.

**Q: Does it work with Humanoid and Generic rigs?**
A: Yes. Both Generic and Humanoid rigs are supported, including refreshing `Animator.avatar` references tied to the updated FBX.

**Q: How do I switch the UI between English and Korean?**
A: Click the **`EN | 한`** toggle in the top-right corner of the `FBX RigGuard` window. English is enabled by default.

---

## 8. Support & Contact

If you encounter any issue or have a feature request, please include your Unity version, rig type (Generic/Humanoid), and the Console log prefixed with `[FBXRigGuard]`:

- **Email:** yoummanho@hanmail.net
- **Portfolio & Tool Docs:** https://ta-yeom.github.io

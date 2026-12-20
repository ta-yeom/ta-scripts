# Changelog — FBX RigGuard

## [2.0.0] - 2026-12-21 (Unity Asset Store Release)
### Added
- **Editor-Only Assembly Definition (`FBXRigGuard.Editor.asmdef`):** Isolates all scripts cleanly under `TaYeom.FBXRigGuard` with zero runtime build footprint.
- **Bilingual UI & Console (`EN | 한`):** English enabled by default with instant 1-click toggle to Korean in the `Tools > FBX RigGuard` header.
- **Lossless Auto-Backup & 1-Click Rollback (`RiggingSafeBackupManager.cs`):** Automatically saves exact pre-sync `.prefab` backups under `Library/FBXRigGuard/Backups/` (retaining the latest 10 sessions) and adds a confirmation-guarded **`Restore Last Backup`** button to the toolbox.
- **Persistent Snapshot Cache (`RiggingSafeSnapshotCache.cs`):** Stores per-FBX mesh vertex counts and bone names in `Library/FBXRigGuard/Cache/` so topology and missing-bone diff warnings work reliably across Unity 2021.3, 2022.3, Unity 6, and Editor restarts.
- **Read-Only & Immutable Prefab Guards:** Safely skips `Packages/` prefabs, immutable prefabs, and read-only (VCS-locked) files with clear Console messages.
- **Offline English Documentation:** Included both `FBXRigGuard_Manual_EN.pdf` and `FBXRigGuard_Manual_EN.md`.

### Changed
- **`FBXImportProfile.overrideModelImporterSettings` defaults to `false`:** Creating a profile solely for folder filtering no longer modifies existing `ModelImporter` settings (`weldVertices`, `meshCompression`, etc.) unless explicitly enabled.
- Compiled and verified with `-warn:4 -warnaserror` (0 errors, 0 warnings) on Unity 2021.3 LTS, 2022.3 LTS, and Unity 6.

## [1.3.0] - 2026-12-20
- Introduced unified GUI toolbox (`Tools > FBX RigGuard`) with traffic-light ON/OFF lamp, animated iOS-style Always-On switch, 1-Shot Auto-OFF, and automatic Unity Dark/Light skin adaptation.

## [1.2.0] - 2026-12-20
- Switched to Default OFF safety architecture, 1-Shot Auto-OFF mode, manual `Sync Selected FBX` rescue, and 2-pass GUID fast prefab scanning.

## [1.1.0] - 2026-12-19
- Removed mandatory profile setup for zero-config operation and refined base-before-variant sorting.

## [1.0.0] - 2026-12-19
- Initial release of `RiggingSafeFBXPostprocessor` and `FBXImportProfile`.

# Unity Asset Store Listing Copy — FBX RigGuard (v2.0.0)

Ready-to-paste copy for the **Unity Asset Store Publisher Portal** (`publisher.unity.com`).

---

## 1. Basic Metadata

- **Package Name:** `FBX RigGuard — Rigging-Safe FBX Reimport & Prefab Sync`
- **Category:** `Tools > Animation` (Alternative: `Tools > Utilities`)
- **Minimum Unity Version (Upload From):** `2021.3 LTS` (tested with 0 warnings on 2021.3 LTS, 2022.3 LTS, and Unity 6)
- **Render Pipeline Compatibility:** Built-in RP, URP, HDRP (Editor-only tool)
- **Suggested Paid Price:** **\$15 USD** (Launch discount: **\$9.99–\$11.99** for the first 2 weeks, or steady **\$14.99**).
  - *Rationale:* Solves an expensive real-world production pain point for character artists, riggers, and TAs without bloat; \$12–\$19 is the sweet spot where studios buy immediately without approval friction.
- **Keywords / Tags (up to 15):**
  `fbx`, `rigging`, `skinnedmeshrenderer`, `prefab`, `prefab variant`, `reimport`, `animation`, `bones`, `avatar`, `humanoid`, `pipeline`, `editor tool`, `character`, `technical art`, `postprocessor`

---

## 2. Short Summary (Search Results / Social Preview)

> Stop exploding SkinnedMeshRenderers when updating rigged FBX files! Auto-remaps bones, creates new twist/helper bones, preserves Prefab Variants & cloth setups, with 0ms OFF overhead and 1-click lossless rollback.

---

## 3. Full English Description (Paste into Publisher Portal)

### Stop Rebuilding Character Prefabs Every Time You Update a Rigged FBX.

Have you ever added a twist bone, adjusted skin weights, or re-exported a character `.fbx` from **3ds Max, Maya, or Blender**—only to watch your carefully configured Unity character prefabs explode into twisted polygons?

Unity's `SkinnedMeshRenderer` binds to bone transforms by array order (`m_Bones`). When an updated FBX shifts bone indices or adds new auxiliary bones, existing **Prefabs** and **Prefab Variants** break—forcing you to manually rebuild materials, colliders, cloth components, Animation Rigging constraints, and scripts from scratch.

**FBX RigGuard** eliminates that pain permanently with a clean, zero-overhead Editor toolbox built from 20+ years of real game production experience.

---

### Key Features

- **Zero Overhead by Default (Standby OFF):**
  Stays completely inactive during regular work (`0ms` overhead). Arm it only when you are updating rigged FBX files.
- **Unified GUI Toolbox (`Tools > FBX RigGuard`):**
  Clean, compact Editor window with traffic-light status lamp (**Red OFF / Green ON**), animated **Always-On** switch, **1-Shot Auto-OFF**, **Sync Selected FBX** manual rescue, **1-Click Backup Restore**, and instant **EN / KR** UI toggle. Automatically matches Unity Dark & Light skins.
- **Safe 1-Shot Auto-OFF Mode:**
  Click once before overwriting an FBX from your DCC tool or File Explorer. RigGuard repairs all linked prefabs and Prefab Variants automatically, prints a concise Console summary, and switches itself back OFF.
- **2-Pass Fast GUID Prefab Scanner:**
  Built for large production projects. Scans only prefabs and Prefab Variants referencing the updated FBX (sorting **Base Prefabs before Prefab Variants** so unwanted overrides never accumulate).
- **Automatic Auxiliary / Twist Bone Creation:**
  Newly added bones in the FBX are created automatically under the matching parent bone in each prefab with exact local transforms.
- **Preserves All Custom Prefab Work:**
  Materials, colliders, cloth components (such as Magica Cloth 2), Animation Rigging / Constraints, scripts, and Prefab Variant overrides stay 100% untouched.
- **Lossless Auto-Backup & 1-Click Rollback:**
  Before modifying any `.prefab`, FBX RigGuard saves an exact byte-for-byte backup inside `Library/FBXRigGuard/Backups/` (outside `Assets/` and Git) and lets you undo with one click.
- **Persistent Topology & Missing-Bone Diff Warnings:**
  Tracks mesh vertex counts and bone lists in `Library/FBXRigGuard/Cache/` across Editor restarts to alert you in the Console if mesh topology changed or a bone was renamed/deleted.
- **Optional Folder & Import Profile (`FBXImportProfile`):**
  Zero configuration required. Optionally create a profile to restrict syncing to specific folders or opt-in to consistent `ModelImporter` rules.

---

### Technical Details

- **Unity Compatibility:** Unity 2021.3 LTS, Unity 2022.3 LTS, Unity 6 (6000.x)
- **Render Pipelines:** Built-in RP, URP, HDRP (Editor-only tool)
- **Assembly Isolation:** Compiled inside `FBXRigGuard.Editor.asmdef` (`Editor` platform only — zero runtime build footprint)
- **Source Code:** Full clean C# source included (`TaYeom.FBXRigGuard` namespace, 0 errors / 0 warnings on `-warn:4 -warnaserror`)
- **Documentation:** Offline English User Manual included in both PDF and Markdown formats (`Assets/FBXRigGuard/Documentation/`)
- **Third-Party Dependencies:** None (100% original C# code)

---

### Support & Contact

Questions, feature requests, or production edge cases?
- **Email:** yoummanho@hanmail.net
- **Website & Docs:** https://ta-yeom.github.io

---

## 4. 국문 요약 (국내 커뮤니티·포트폴리오 홍보용)

**FBX RigGuard v2.0**은 3ds Max·Maya·Blender에서 리깅된 캐릭터 `.fbx`의 스킨 웨이트를 수정하거나 트위스트·보조본을 추가해 덮어쓸 때 발생하는 **Unity SkinnedMeshRenderer 본 인덱스 파손 및 프리팹 깨짐**을 자동 복구하는 상용 Unity Editor 툴입니다.

- 기본 상시 OFF(일반 임포트 0ms 부하) + `1회만 복구 후 OFF` / `계속 켜기` / `선택 FBX 복구`
- 프리팹 수정 직전 `Library/FBXRigGuard/Backups/` 무손실 자동 백업 및 **원클릭 복원**
- `Tools > FBX RigGuard` 통합 GUI 툴박스 (영문/국문 원클릭 전환, Unity Dark/Light 자동 연동)
- Unity 2021.3 LTS, 2022.3 LTS, Unity 6 경고 0건 컴파일 검증 완료 (Editor 전용 `.asmdef`, 런타임 빌드 0바이트)

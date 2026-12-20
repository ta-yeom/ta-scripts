================================================================================
FBX RigGuard v2.0.0 — Unity Editor Pipeline Tool
================================================================================
Author  : Manho Yeom (Technical Artist)
Website : https://ta-yeom.github.io
Support : yoummanho@hanmail.net
Unity   : 2021.3 LTS / 2022.3 LTS / Unity 6 (6000.x)
Pipeline: Built-in / URP / HDRP (Editor-only, zero runtime footprint)

QUICK START
--------------------------------------------------------------------------------
1. Open the toolbox from Unity's menu bar:
   Tools > FBX RigGuard

2. Choose your workflow:
   - [1-Shot Auto-OFF] (Recommended): Arms auto-repair for the next FBX
     overwrite/reimport, repairs all linked prefabs & Prefab Variants, then
     switches back OFF automatically.
   - [Always On]: Keeps auto-repair active during rapid rigging iterations.
   - [Sync Selected FBX]: Select an already-overwritten .fbx in the Project
     window and repair linked prefabs manually.
   - [Restore Last Backup]: 1-click lossless rollback using automatic backups
     saved under Library/FBXRigGuard/Backups/.

3. Documentation:
   See Assets/FBXRigGuard/Documentation/FBXRigGuard_Manual_EN.pdf (or .md)
   for the complete guide, optional FBXImportProfile setup, and FAQ.
================================================================================

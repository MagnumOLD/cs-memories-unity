# Unity Stage 1 — Preliminary Technical Audit

**Audit date:** 2026-12-21  
**Repository:** `MagnumOLD/cs-memories-unity`  
**Branch:** `main`  
**Unity version pinned in repository:** `6000.6.12f1`  
**Status:** preliminary audit; Unity Editor validation and Windows build remain incomplete

This document records observed repository facts and the first validation results for the approved [Stage 1 plan](UNITY_STAGE_1_PREPARATION_PLAN.md). It is not a completion report.

## 1. Repository and project configuration

Observed in the tracked repository at the audit baseline:

- `ProjectSettings/ProjectVersion.txt` pins Unity `6000.6.12f1`.
- `Packages/manifest.json` declares built-in Animation, Audio, IMGUI, and Physics modules.
- `ProjectSettings/` currently contains only `ProjectVersion.txt` and `InputManager.asset`.
- `ProjectSettings/ProjectSettings.asset` and `ProjectSettings/EditorBuildSettings.asset` are absent.
- No saved `.unity` scene is tracked.
- `Assets/_Project/Scenes/` contains only `.gitkeep`.
- No Unity `.meta` files are tracked.
- No `.asmdef` or `.asmref` files are tracked.

The repository therefore contains code and content inputs, but not yet a complete, explicitly serialized Unity project configuration or committed scene set.

## 2. Existing code and automated checks

Tracked source inventory:

- 34 runtime C# scripts under `Assets/_Project/Scripts/`.
- 16 Editor C# scripts under `Assets/_Project/Editor/`.
- 32 Python test files under `tools/`.
- Two project-owned shader files.

The existing architecture audit (`ARCHITECTURE_AUDIT.md`) records the main known design concerns. It identifies the combat/match concrete-type dependency cycle, distributed input polling, and some broad coordinator components as deferred incremental work rather than reasons for a wholesale rewrite.

## 3. Tracked content inventory

Observed tracked content includes:

- Four ZIP archives: the HUD source archive, original weapon source archive, converted classic GIGN content, and converted weapon content.
- 41 PNG files in the tracked project tree, currently belonging to the HUD source assets.
- HUD audit/configuration data and four de_dust2 reference JSON files.
- No tracked Unity scenes, prefabs, material assets, animation controllers, or native FBX/OBJ model files.

The archives and import tools are present, but their contents must be checked through Unity import and the existing asset-specific validators. Presence in Git does not by itself prove successful Unity import or runtime usability.

## 4. Validation results to date

### Repository-level validation

- GitHub Actions `Project Validation` run `50841244495` completed successfully on the audit baseline.
- All workflow test steps completed successfully, including movement, combat, match, HUD, model-importer, and de_dust2 reference-pipeline checks.

This is static/source-level validation. It does not prove that Unity can import, compile, render, or run the project.

### Unity Editor validation

- The cloud workflow reaches the GameCI activation stage.
- The latest run `50841244268` failed before project import and C# compilation.
- The Unity Licensing Client reported no matching entitlement groups for `com.unity.editor.headless`, followed by `No valid Unity Editor license found` and exit code 198.
- This failure is an activation/entitlement failure, not evidence of a project C# compilation failure.
- Earlier cloud runs did reach Unity compilation and exposed source errors; those findings were corrected in subsequent commits. The latest run has not yet re-confirmed a clean compile because activation failed first.

No Editor import report or Windows build artifact was produced by the failed run.

## 5. Cloud workflow documentation

The cloud workflow supports both manual dispatch and automatic execution on pushes to `main`. `CLOUD_UNITY_EDITOR.md` was corrected to describe the actual trigger configuration.

## 6. Confirmed gaps before Stage 1 can be completed

1. Stabilize the Unity Personal entitlement activation path for the cloud Editor.
2. Run the current repository through Unity import and compilation again.
3. Inspect the Unity-generated project settings and decide which settings must be committed.
4. Establish and verify the Unity metadata/serialization policy; stable asset GUIDs must be preserved in Git as Unity assets and scenes become persistent.
5. Generate/open and structurally validate the existing movement prototype scene builder output.
6. Determine the minimum valid Windows build scene/configuration and produce a real StandaloneWindows64 build.
7. Publish a final report distinguishing Editor validation, static checks, build verification, and unperformed Play Mode/gameplay tests.

## 7. Scope guard

This preliminary audit does not authorize new gameplay features, production de_dust2 work, or changes to original BSP/source archives. Any generated scene used for technical validation must remain a test/validation asset and must not be presented as a production game scene.

**Conclusion:** the source repository and its static validation suite are in a reasonably organized state, but the project is not yet a complete, Editor-verified Unity project. Stage 1 remains in progress.

# Technical Baseline — Stage 1

## Unity Editor

- **Pinned version:** Unity 6000.6.12f1, Unity 6.7 LTS.
- This is an official Unity 6.7 LTS release available in the Unity download archive.
- Do not silently upgrade the editor version. Evaluate upgrades as an explicit project change.

## Initial platform

- Windows 64-bit.
- Additional platforms are out of scope for the initial foundation.

## Render pipeline

**Not selected yet.**

The project currently uses Unity's default Built-in Render Pipeline baseline and does not add URP packages or pipeline assets prematurely.

URP vs Built-in must be compared in the Unity Editor using the same representative test scene, geometry, materials, lights, shadows, and camera. Record:
- visual differences and material/shader compatibility;
- CPU and GPU frame time;
- memory use and build size;
- quality/scalability controls and maintenance implications.

No performance or visual conclusion can be claimed until the comparison is run on an actual Unity installation and target hardware. The selected pipeline must preserve the project's visual identity and leave room for the planned rendering improvements.

## Architecture constraints

- Clean Unity project; no unrelated FPS starter template.
- C# for gameplay code.
- Offline First; no networking SDK, RPC, replication, or networking abstraction in this stage.
- Keep original game files and extracted reference assets out of this public repository.
- Establish and verify the Unity world-unit scale during the map/player-reference stage, using documented CS 1.6 measurements rather than guesswork.

## Validation boundary

GitHub Actions validates repository structure and configuration only. It does not prove that Unity can import, compile, enter Play Mode, or build the Windows player. Those checks require the Unity Editor and will be reported separately when performed.

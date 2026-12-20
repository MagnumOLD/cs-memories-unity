# Counter-Strike: Memories

A modern technical foundation for a faithful, independently built interpretation of the Counter-Strike 1.6 experience.

The project is **offline first**. Multiplayer is postponed until the offline game is complete and validated.

## Project status

**First playable prototype — initial implementation in progress.** The repository includes a first-person movement controller and an Editor utility that generates a graybox movement test scene. Both still require validation in the pinned Unity Editor.

## Requirements

- Unity Editor 6000.6.12f1 (Unity 6.7 LTS).
- Windows 64-bit initial target.
- Git.

## Open the project

1. Install Unity Hub and Unity Editor 6000.6.12f1.
2. Add this repository folder in Unity Hub and open it.
3. Allow Unity to import and compile.
4. The Editor utility creates MovementPrototype.unity on first open if it does not exist.
5. Open the generated scene and press Play.

## Prototype controls

WASD move; Left Shift run; Space jump; Left Ctrl crouch; mouse look; left mouse button locks cursor; Escape releases cursor.

Movement values are provisional, not verified CS 1.6 values. See docs/PLAYER_CONTROLLER_BASELINE.md.

## Repository layout

- Assets/_Project/ — project-owned assets and code.
- Packages/manifest.json — Unity package manifest.
- ProjectSettings/ProjectVersion.txt — pinned editor version.
- docs/ — decisions, roadmap and technical notes.
- .github/workflows/ — automated checks.

## Important rules

- Do not commit Unity-generated folders such as Library/, Temp/ or local build output.
- Do not commit proprietary Counter-Strike 1.6 files or extracted reference assets.
- Keep local reference material outside the public GitHub repository.
- Read DEVELOPMENT_RULES.md, docs/APPROVED_PROJECT_DECISIONS.md and docs/PROJECT_ROADMAP.md before substantial changes.

Repository-level checks do not replace opening Unity Editor, compiling scripts, testing Play Mode or running a player build. Reports must distinguish static checks from actual Unity verification.
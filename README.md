# Counter-Strike: Memories

A modern technical foundation for a faithful, independently built interpretation of the Counter-Strike 1.6 experience.

The project is **offline first**. Multiplayer is postponed until the offline game is complete and validated.

## Project status

**First playable prototype — movement model implemented; engine validation pending.** The controller now uses GoldSrc reference movement values and the test-scene builder creates a measured graybox movement course. Unity Editor compilation and Play Mode testing have not yet been performed.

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

WASD move; Left Shift walk (0.52 speed); Space jump; Left Ctrl crouch; mouse look; left mouse button locks cursor; Escape releases cursor. Normal movement is running.

Movement constants and scale are documented in docs/PLAYER_CONTROLLER_BASELINE.md. The implementation is source-informed but not yet verified in Unity or directly compared with a running CS 1.6 instance.

## Repository layout

- Assets/_Project/ — project-owned assets and code.
- Packages/manifest.json — Unity package manifest.
- ProjectSettings/ — pinned editor version and explicit Legacy Input Manager axes.
- docs/ — decisions, roadmap and technical notes.
- .github/workflows/ — automated checks.

## Important rules

- Do not commit Unity-generated folders such as Library/, Temp/ or local build output.
- Do not commit proprietary Counter-Strike 1.6 files or extracted reference assets.
- Keep local reference material outside the public GitHub repository.
- Read DEVELOPMENT_RULES.md, docs/APPROVED_PROJECT_DECISIONS.md and docs/PROJECT_ROADMAP.md before substantial changes.

Repository-level checks do not replace opening Unity Editor, compiling scripts, testing Play Mode or running a player build. Reports must distinguish static checks from actual Unity verification.
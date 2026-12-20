# Counter-Strike: Memories

A modern technical foundation for a faithful, independently built interpretation of the Counter-Strike 1.6 experience.

The project is being developed **offline first**. Multiplayer is deliberately postponed until the offline game is complete and validated.

## Project status

**Stage 1 — Project foundation.** This repository contains the initial Unity project structure and automated repository validation. Gameplay systems have not been implemented yet.

## Requirements

- Unity Editor **6000.6.12f1 (Unity 6.7 LTS)**.
- Windows 64-bit is the initial target platform.
- Git for version control.

## Open the project

1. Install Unity Hub.
2. Install Unity Editor 6000.6.12f1.
3. Add this repository folder in Unity Hub.
4. Open the project and allow Unity to import assets and resolve packages.
5. The initial project is intentionally minimal; no playable scene exists yet.

## Repository layout

- `Assets/_Project/` — project-owned assets and code.
- `Packages/manifest.json` — Unity package manifest.
- `ProjectSettings/ProjectVersion.txt` — pinned editor version.
- `docs/` — approved decisions, roadmap, and technical notes.
- `tools/` — repository validation scripts.
- `.github/workflows/` — automated checks.

## Important rules

- Do not commit Unity-generated folders such as `Library/`, `Temp/`, or local build output.
- Do not commit proprietary Counter-Strike 1.6 files or extracted reference assets.
- Keep local reference material outside the public repository.
- Read [Development Rules](DEVELOPMENT_RULES.md), [Approved Decisions](docs/APPROVED_PROJECT_DECISIONS.md), and the [Roadmap](docs/PROJECT_ROADMAP.md) before making substantial changes.

## Validation

GitHub Actions checks the Unity project skeleton, required files, package manifest JSON, and repository hygiene. This check does **not** replace opening the project in Unity Editor, compiling scripts, or testing a player build.

# Unity 2022.3 Personal CI experiment

This is an isolated licensing/build compatibility probe. Its minimal Unity project lives under `UnityProject/`; it does not change or reuse the production project's Assets, Packages, or ProjectSettings.

## Target
- Unity Editor: **2022.3.76f1** (latest 2022.3 LTS patch listed by Unity)
- Runner: GitHub-hosted Ubuntu
- CI: GameCI Unity Builder v4
- License attempt: Unity account credentials only; deliberately no `UNITY_LICENSE` secret because no valid Personal ULF is available.

## What this experiment checks
1. Whether GameCI can authenticate and activate Unity Personal on a clean hosted runner using the existing `UNITY_EMAIL` and `UNITY_PASSWORD` secrets.
2. Whether the actual Unity 2022.3 Editor starts in batch mode.
3. Whether a Windows standalone player can be built.
4. Whether a second run can repeat the result.

## Important
- A failed license activation is a valid experiment result; it is not evidence of a project problem.
- Do not add a `.ulf` file or ask the user to repeat the previously failed manual-license procedure.
- The production project remains pinned to Unity 6000.6.12f1.
- Workflow is manual-only and runs only from this experiment branch.

# Development Rules — Counter-Strike: Memories

These rules define how the project is planned, implemented, tested, and maintained. The goal is to avoid wasted work, unnecessary rewrites, and scope drift.

## 1. Plan before implementation
- Before each substantial task, inspect the current project state and relevant existing solutions.
- Present a concrete plan, expected result, affected areas, and meaningful risks.
- Wait for the user's explicit approval ("Одобряю, приступай") before a new substantial stage, a material scope expansion, or a change of approved direction.
- Once a stage is approved, independently execute its routine subtasks, implementation, integration, in-scope fixes, and verification without asking for repeated approval.
- Do not silently change the agreed direction or expand the scope.

## 2. Work in complete stages
- Execute an approved stage as a coherent unit; avoid unnecessary fragmentation, micro-updates, and repeated confirmations.
- Do not send user-facing progress reports for individual edits, files, commits, or routine checks. Keep working until the approved stage is complete.
- After implementation, run the relevant checks, fix issues within the approved scope, and provide one consolidated stage report.
- Interrupt the stage only for a genuine blocker, a material change of direction/scope, or a decision that only the project owner can make.
- If a blocker requires a material change of direction or scope, stop and explain it before proceeding.

## 3. Protect working project state
- Do not rewrite working systems without a clear technical reason.
- Do not delete useful code, assets, history, branches, or project data without explicit approval.
- Keep changes limited to the agreed scope; unrelated cleanup is not part of a task.
- Do not hide defects with temporary workarounds or claim a fix without verification.

## 4. Architecture: Offline First, Network Later
- Build a complete offline single-player foundation first.
- Design gameplay boundaries with future multiplayer in mind, but do not add networking SDKs, RPCs, replication, or speculative abstractions prematurely.
- Keep input, gameplay simulation/rules, and visual presentation appropriately separated.
- Give important gameplay actions and state explicit interfaces so they can later support host authority, prediction/reconciliation, hit validation, and lag compensation.
- The intended future model is a Listen Server / player-hosted match for up to 10 players (host + 9), without requiring our own dedicated-server infrastructure.
- Do not promise free relay, automatic NAT traversal, or universal connectivity until tested. Select the networking stack only after the offline foundation and a practical proof of concept.

## 5. Reuse proven solutions responsibly
- Prefer suitable, maintained, compatible existing components over rebuilding commodity systems.
- Verify technical compatibility, maintenance status, licensing, redistribution rights, and platform constraints before adoption.
- Do not add dependencies merely because they appear to save time.

## 6. Prefer Unity and proven tools before custom implementation
- Before building a system or tool ourselves, inspect the relevant built-in Unity features, official Unity packages, and compatible maintained solutions already in the project.
- Prefer and reuse an existing solution when it satisfies the actual requirements for behavior, quality, performance, platform compatibility, maintainability, and licensing. Configure and integrate it instead of creating a duplicate.
- Write new custom code only when the available tools are missing, unsuitable, or cannot preserve the required Counter-Strike 1.6 behavior and fidelity. Keep custom code limited to the specific gap; do not replace a suitable Unity system wholesale.
- Check the repository for existing implementations before adding another package, subsystem, script, analyzer, generator, or validator. Extend the existing solution when it already owns that responsibility.

## 7. Preserve the identity and feel of Counter-Strike 1.6
The objective is to modernize the technical foundation without turning the game into a different shooter. Preserve and validate, as closely as practical:
- movement, input response, mouse feel, and overall control;
- weapon behavior, firing, recoil, spread, reload, and hit registration;
- recognizable player and weapon models, animations, sounds, maps, geometry, textures, lighting, and atmosphere.

Any intentional departure from the original feel must be discussed and approved.

## 7. Verify results, not just builds
- Run compilation/build checks and relevant automated tests.
- Test gameplay behavior in-engine whenever feasible; a successful build alone does not prove a feature works.
- Check regressions in adjacent systems affected by the change.
- Clearly distinguish verified results, partial checks, assumptions, and untested areas.

## 8. GitHub and change management
- Work directly in `main`; do not create or use additional branches for routine development.
- Commit approved work directly to `main` in coherent, focused commits. Pull requests are not the normal workflow for this project.
- Keep `main` usable by validating each complete stage before proceeding. If direct work on `main` is unsafe or blocked, stop and explain the issue instead of creating a branch without approval.
- GitHub is the primary project workspace; use automation where practical to minimize unnecessary local setup.
- Use clear, focused commit messages.
- Keep `main` in a usable, reviewable state.
- Do not merge into `main`, delete branches, or remove project history without explicit approval.
- Do not publish assets, code, or archives unless their licenses permit the intended use and redistribution.
- Keep secrets, credentials, and private data out of the public repository.

## 9. Accelerated and parallel development
- Follow `docs/ACCELERATED_DEVELOPMENT.md` as a mandatory workflow for planning and executing stages.
- Identify independent tasks within each approved stage and execute them concurrently whenever safe and practical.
- Map dependencies, assign clear file/component ownership, and avoid conflicting edits.
- Prepare independent work in parallel, but integrate changes into `main` sequentially and verify the combined result.
- Do not wait for an entire stage or unrelated task to finish before starting work that has no dependency on it.

## 10. Avoid wasted effort
- Before creating a script, analyzer, generator, validator, or other development tool, search the existing repository for tools and functions that already cover the same input, responsibility, or output.
- Inspect the existing implementation, tests, documentation, and workflow references before deciding that a new tool is needed.
- If the responsibility already exists, extend and test the existing tool instead of creating a parallel or renamed duplicate. Reuse shared helpers rather than copying the same logic into another script.
- Create a separate tool only when it has a genuinely distinct responsibility or the existing tool cannot reasonably support the requirement; document that reason and keep the boundary clear.
- Do not repeat completed analysis or regenerate equivalent artifacts without new evidence, changed source data, or a concrete technical reason.
- Do not reopen settled decisions without new evidence or a concrete technical reason.
- Do not create mockups, demos, or prototypes that do not advance an agreed goal.
- Avoid needless complexity, duplicated systems, and premature optimization.
- When a faster, simpler, and reliable approach exists, explain it and recommend it directly.

## 11. Be accurate and transparent
- Never present assumptions as facts.
- Do not claim that something was implemented, tested, fixed, or is compatible unless there is evidence.
- Be explicit about limitations, costs, licensing uncertainty, and unresolved risks.
- Do not promise performance, multiplayer reliability, or third-party service availability before measurement.

## Standard work cycle
1. Analyze the task and current repository state.
2. For a new substantial stage, present its scope, expected outcome, and material risks; obtain approval once.
3. Break the approved stage into internal work packages, identify dependencies, and parallelize independent tasks where practical.
4. Implement, integrate, and fix the entire approved scope without routine check-ins or repeated confirmations.
5. Run relevant automated checks and gameplay/build verification where available; never represent unavailable tests as passed.
6. Commit coherent completed work directly to main.
7. Send one consolidated report when the stage is complete: outcome, affected areas, checks and their actual results, unresolved limitations, and the next meaningful stage.

Do not turn internal task breakdown into a sequence of user-facing approval requests or progress messages. If the work is still in progress and no owner decision is needed, continue working.

These rules apply throughout the project unless the user explicitly approves a change.


## 12. Owner-controlled gameplay testing and simple implementation

- Run Unity Play Mode tests and live runtime gameplay comparisons against a running Counter-Strike 1.6 client only when the project owner explicitly requests them.
- Source research and implementation-time comparison against GoldSrc/ReGameDLL code, technical documentation, reference formulas, and known CS 1.6 behavior are part of normal development. Do this continuously; it is not gated by the owner's gameplay-test request.
- Until that request, do not treat the absence of gameplay testing as a blocker to continued implementation. Continue coding, source-informed corrections, static validation, and automated tests that can be performed independently.
- Record honestly which checks have and have not been run. Never describe unrequested or unavailable gameplay tests as passed.
- Prefer the simplest reliable solution that satisfies the approved requirements. Do not add complexity for hypothetical future needs.
- Avoid premature abstractions, duplicated systems, unnecessary dependencies, excessive tooling, redundant checks, and documentation that does not directly help implementation or handoff.
- Do not expand a task beyond its approved purpose. If a materially more complex approach appears necessary, first establish why a simpler approach is insufficient; ask the owner only if the decision changes scope or direction.

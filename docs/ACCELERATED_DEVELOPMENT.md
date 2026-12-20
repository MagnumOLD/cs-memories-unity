# Accelerated Development and Parallel Task Execution

## 1. Core principle

The goal is to reduce Counter-Strike: Memories' development time without sacrificing quality, stability, or fidelity to Counter-Strike 1.6.

Development must prioritize working gameplay results over unnecessary preparation, documentation, and infrastructure.

Independent tasks within the same stage should be executed in parallel whenever doing so is safe and practical.

## 2. Parallel execution within a stage

For every stage:

- Break the stage into independent tasks and functional work packages.
- Identify dependencies before implementation begins.
- Start all independent tasks in parallel rather than waiting for one task to finish before starting the next.
- Continue research, asset preparation, implementation, and testing in parallel when their inputs are available.
- Integrate the results into one coherent implementation.
- Start dependent tasks as soon as their required inputs are ready.

Parallelism must not create conflicting edits or reduce verification quality.

## 3. Organizing parallel work

Before starting a stage, prepare a plan that identifies:

1. All tasks in the stage.
2. Tasks that can run concurrently.
3. Dependencies and required handoffs.
4. Files, systems, and interfaces affected by each task.
5. Integration order and verification criteria.

Use multiple independent work processes or contributors when available and beneficial.

Avoid having multiple workers modify the same files or shared components simultaneously. Assign clear ownership of shared interfaces and integration.

## 4. GitHub workflow — main only

- Work exclusively in the `main` branch.
- Do not create additional branches.
- Do not use pull requests as the normal development workflow.
- Independent tasks may be prepared in parallel, but their changes must be integrated into `main` sequentially.
- Before writing, inspect the latest repository state and relevant files.
- Never overwrite concurrent changes or discard completed work.
- Group related changes into coherent commits.
- Validate the integrated repository state after changes are committed.

Parallel development must never violate the main-only workflow or leave `main` knowingly broken.

## 5. Eliminate unnecessary work

Avoid:

- Excessive documentation that does not materially help implementation.
- Infrastructure that is not yet needed.
- Excessive fragmentation into tiny tasks and commits.
- Repeating completed work without new evidence or a technical reason.
- Waiting for an entire stage to finish before starting independent tasks.
- Reopening decisions that have already been approved.

Previously approved decisions remain in force unless the project owner changes them.

## 6. Batch execution and user communication

- Task breakdown is an internal execution tool, not a reason to fragment delivery into many user-facing updates.
- After a stage is approved, carry out all included subtasks, integration, in-scope corrections, and checks without asking for approval at each step.
- Do not report each small change, file, commit, or routine check to the user.
- Deliver one concise, consolidated report after the meaningful stage is complete.
- Contact the user before completion only if blocked by a genuine issue, a material scope/direction change, or a decision that requires their authority.
- Do not claim completion merely because code has been written; report the actual verification level.

## 7. Stage results and verification

Each stage must produce a working, verifiable result rather than only preparatory files.

Where practical:

- Run automated checks.
- Verify compatibility between newly implemented components.
- Build the project.
- Test gameplay behavior in the Unity Editor.
- Fix defects found within the approved scope before declaring the stage complete.

Preparation for the next independent work package may begin before every check in the current package is complete, provided this does not create dependencies or integration risks.

## 8. Development priorities

Prioritize work in this order:

1. A working playable prototype.
2. Core gameplay mechanics.
3. Fidelity to Counter-Strike 1.6 identity and feel.
4. Stability and implementation quality.
5. Maps, models, animation, sound, UI, and visual refinement.
6. Additional infrastructure and documentation.

Multiplayer remains the final major development stage.

## 9. Assistant responsibilities

The assistant is responsible for identifying parallelizable work, mapping dependencies, organizing independent tasks, integrating results, and verifying the outcome.

Do not delegate technical work to the user when it can be safely automated.

The project owner approves direction and significant decisions. Routine implementation, checks, and integration should be performed independently within the approved scope.

## 10. Efficiency criterion

Development success is measured by the speed at which verified gameplay capabilities are delivered, not by the number of commits, files, or lines of code.

**If multiple tasks can be performed safely at the same time, perform them concurrently instead of sequentially.**


## 11. Keep implementation simple and gameplay-test timing owner-controlled

- Prefer the simplest reliable implementation that satisfies the current approved requirements.
- Do not introduce speculative architecture, abstractions, dependencies, tooling, or validation layers without a concrete present need.
- Avoid unnecessary refactors and infrastructure; spend effort on working project capabilities.
- Unity Play Mode and live runtime gameplay comparisons against a running original-game client are performed when the project owner explicitly requests them.
- Researching original-game source code, technical documentation, movement/combat formulas, and reference behavior to implement the same mechanics is ordinary development work and continues at all times.
- Before that request, continue all useful implementation and automated/static verification. Deferred gameplay tests are not a reason to stop otherwise actionable development.
- Report test coverage accurately and never imply that deferred tests have been completed.

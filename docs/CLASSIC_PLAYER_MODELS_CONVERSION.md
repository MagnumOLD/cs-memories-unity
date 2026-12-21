# Classic CS 1.6 Player Model Conversion

**Status:** all nine source models have been decompiled to SMD/QC/BMP. A structural validator is now part of the conversion workflow. Unity import and visual/animation validation are not yet complete.

## Source set

The conversion is based on the nine classic player models from the supplied `modcs.zip` archive:

- Arctic
- GIGN
- GSG-9
- Guerilla
- Leet
- SAS
- Terror
- Urban
- VIP

The original MDL archive remains unchanged. Converted files are derived working assets and are kept in the workflow artifact rather than committed as generated binaries.

## Conversion output

The latest successful conversion artifact contains:

- 9 model folders.
- 5,687 SMD files in total.
- 111 QC animation sequences per model (999 sequence declarations across all nine).
- 66 directional blend sequences per model, each referencing nine SMD variants.
- 45 single-source sequences per model.
- One QC script per model and exported BMP textures.
- 53 or 55 bones per model, depending on the source model.
- Separate accessory meshes for the bomb backpack or defuse kit where the QC defines them.

The QC files also retain source attachment declarations, hitbox declarations, and the mouth bone controller. Those must be represented or deliberately mapped in the Unity import pipeline; they must not be silently discarded.

## Structural validation

`tools/validate_classic_player_models.py` checks:

- The exact expected set of nine player models.
- QC presence and resolvability of body/bodygroup SMD references.
- Every animation SMD referenced by every QC sequence.
- SMD node IDs, parent references, skeleton frame records, and bone-pose coverage.
- Vertex records and their bone references.
- Consistent bone hierarchy across the reference mesh, accessory meshes, and animation SMDs.
- Material names against exported texture files.

The workflow runs this validator after decompilation and stores `structural_validation.json` in the artifact.

This is a structural check only. It does not prove that the models look identical to the source MDLs, that animation direction is mapped correctly, or that Unity reproduces GoldSrc blending and event behavior.

## Unity importer requirements

The player importer must:

1. Import the primary reference mesh and optional QC bodygroup meshes (bomb backpack / defuse kit).
2. Preserve each model's own skeleton hierarchy; do not assume all nine have identical bone counts.
3. Import the full QC sequence catalogue, not only a hand-picked locomotion subset.
4. Represent each `blend XR -90 90` sequence as a directional blend using its nine source clips, preserving the QC axis and range as metadata.
5. Preserve sequence FPS, loop flags, activity declarations, and event declarations.
6. Create the two QC attachment transforms on their named bones.
7. Preserve QC hitbox groups and the mouth controller as metadata for a later explicit gameplay mapping.
8. Keep the VIP model free of an accessory bodygroup because its QC does not declare one.
9. Generate separate local Unity assets and prefabs without modifying or replacing the source files.

The importer should expose the sequence catalogue to the character animation controller. It must not invent gameplay transitions or silently map GoldSrc activity names to different animations.

The player SMDs use their own observed root-pose convention: the reference root and ordinary animation roots are both near the same -90-degree Z orientation in the exported SMD data. Do not copy the AK-47 importer’s animation-only +90-degree root correction into this importer; that workaround is specific to the weapon export and would rotate player animation roots inconsistently.

## Validation boundary

The conversion workflow and Python validator run outside Unity. They do not compile C# scripts, create Unity prefabs, execute Animator Controllers, or perform Play Mode checks. Those checks require the Unity Editor and remain a separate milestone.

## Approved reference model: GIGN

GIGN is the first reference model for the Unity player-import pipeline; Urban is the second, independent compatibility check. The GIGN baseline is now guarded by `tools/audit_gign_reference_model.py` in the conversion workflow.

Verified from the successful conversion artifact:

- 632 SMD files, including the reference mesh, optional `defuse.smd` bodygroup mesh, and all animation variants.
- 53 bones in the reference skeleton.
- 111 QC sequences: 66 nine-source directional blends on axis `XR` over -90..90, plus 45 single-source sequences.
- 24 animation event declarations.
- Two attachments, 21 hitboxes, and the `Mouth` bone controller.
- The `backpack` bodygroup has a blank option and the `defuse.smd` option.
- Two texture files: `GIGN_DMBASE2.bmp` and `Backpack2.BMP`.
- The exported reference and idle animation root rotations retain the same near -90-degree Z convention. No AK-47-specific animation root correction is to be applied.

The audit checks the GIGN source files and every animation SMD reference against the generated manifest. It is a regression/data-integrity check only. It does not create a Unity prefab, prove visual fidelity, validate runtime animation blending, or replace Unity Editor inspection.

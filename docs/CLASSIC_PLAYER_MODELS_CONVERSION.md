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

The original MDL archive remains unchanged. The full nine-model conversion stays in the workflow artifact; a compact GIGN-only subset is also committed at Assets/SourceAssets/Converted/classic-gign-conversion.zip because GIGN is the first runtime reference model.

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

## Reference mesh proportion measurements

The following bounds were measured directly from each primary reference SMD in the exported T-pose. Dimensions are converted with 1 GU = 0.0254 m and shown as width × depth × height. These are mesh bounds, not collision-hull or hitbox dimensions.

| Model | Width (m) | Depth (m) | Height (m) | Triangles |
|---|---:|---:|---:|---:|
| Arctic | 1.847 | 0.512 | 1.744 | 721 |
| GIGN | 1.847 | 0.379 | 1.760 | 740 |
| GSG-9 | 1.845 | 0.378 | 1.798 | 766 |
| Guerilla | 1.859 | 0.347 | 1.742 | 784 |
| Leet | 1.844 | 0.319 | 1.713 | 752 |
| SAS | 1.864 | 0.348 | 1.756 | 752 |
| Terror | 1.843 | 0.371 | 1.764 | 740 |
| Urban | 1.850 | 0.372 | 1.750 | 790 |
| VIP | 1.864 | 0.348 | 1.716 | 704 |

The widths include outstretched arms in the reference pose. Preserve these source proportions; do not scale individual models to make their T-pose bounds identical.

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
- The GIGN reference mesh source bounds are approximately 72.72 GU wide, 14.92 GU deep, and 69.28 GU high (about 1.847 × 0.379 × 1.760 metres at the project's 0.0254 m/GU scale). These are T-pose mesh bounds, not the player collision hull or a claim about exact in-game hitbox dimensions.

The audit checks the GIGN source files and every animation SMD reference against the generated manifest. It is a regression/data-integrity check only. It does not create a Unity prefab, prove visual fidelity, validate runtime animation blending, or replace Unity Editor inspection.

## Unity Editor importer implementation

The QC-driven importer is implemented in `Assets/_Project/Editor/CSMClassicPlayerModelImporter.cs`.

Menu entries in Unity 6000.6.12f1:

- `Counter-Strike Memories > Import Classic Player Model (GIGN)...`
- `Counter-Strike Memories > Import Classic Player Model (Urban)...`
- `Counter-Strike Memories > Import All Classic Player Models...`

The first two entries support the approved GIGN → Urban reference sequence. The all-model entry imports the remaining seven after the two reference models have been reviewed. The de_dust2 local-player builder can import the bundled GIGN-only package automatically into Assets/_Project/Art/PlayerModels/GIGN, so initial production-scene setup does not require the user to locate or extract the conversion artifact.

The importer currently generates, per model:

- A skinned reference mesh with the model's own hierarchy, UVs, normals, bone weights, bind poses, and material-separated submeshes. Each generated prefab receives a Unity Generic Avatar, and each SkinnedMeshRenderer is bound to the actual skeleton root bone.
- Optional QC bodygroup meshes, with blank/body options exposed through `CSMGoldSrcPlayerModelInstance.SetBodygroup`.
- One AnimationClip for each unique SMD animation source, with clip duration extended to the full declared frame count rather than ending one frame early.
- One Animator state for each of the 111 QC sequences.
- A 1D Animator BlendTree for each nine-source `blend XR` sequence, using the exact QC thresholds and a `CSM_BlendXR` float parameter.
- The two QC attachment transforms, 21 hitbox colliders and their CS hit-region mapping, and the declared bone controller.
- A state-machine event dispatcher that fires the original QC event IDs/options at their declared frame positions, including events on directional blend states.
- A `CSMGoldSrcPlayerModelData` asset preserving sequence FPS/loop/activity, blend axis/range, source SMD names, event declarations, movement flags, attachments, hitboxes, bodygroups, bone controllers, and QC texture render-mode declarations.
- A prefab with an Animator and a runtime sequence driver. When parented below a `CSMPlayerController`, the driver can select the basic idle/walk/run/crouch/jump sequences. Manual sequence playback is available through `PlaySequence`; call `ResumeLocomotion` when the action should return to movement-driven animation.
- A `CSMPlayerModelPresenter` adapter that lets the player/match layer choose a model without hardcoding team-to-model policy, toggles bodygroups, plays sequences, and mounts a third-person weapon prefab through a QC hand attachment. `CSMGoldSrcPlayerModelInstance.GetAttachment` exposes the imported attachment transforms.
- A `CSMPlayerModelLifecycle` adapter that plays one of the source `death1`–`death3` sequences when `CSMHealthArmor` reports death, then resumes movement-driven animation on respawn/round reset.

The QC `XR` blend parameter is exposed as `CSM_BlendXR` and can be set through `CSMGoldSrcPlayerAnimationDriver.SetBlendXR`. It is deliberately not auto-mapped to horizontal movement direction: the source blend-axis semantics must be confirmed in Unity/reference playback before choosing its gameplay input.

The importer intentionally does not apply the AK-47 animation-only root correction. The GoldSrc-to-Unity basis conversion is applied consistently to reference poses, animation poses, vertices, normals, attachments, and hitbox bounds. Root motion remains disabled because player translation is owned by the GoldSrc movement controller.

The workflow now runs `tools/test_classic_player_importer.py` against all nine actual converted model folders. It checks every reference/bodygroup/animation SMD path, texture/material resolution, bone references, sequence counts, directional blend shape, and required importer features. The GIGN-specific regression audit remains in place.

## Validation still required in Unity

The source importer and offline contract checks do not prove Unity C# compilation, texture importer behavior, skinning, material appearance, animation playback, blend interpolation, hitbox placement, or runtime movement integration. These require executing the importer in Unity 6000.6.12f1 and inspecting the generated GIGN prefab first, then Urban, then the remaining models. Do not mark the player-model pipeline as visually or runtime validated until that work has actually been performed.


GoldSrc `$texrendermode` declarations (including `chrome` and `flatshade`) are retained in the generated model data. The first-pass material setup does not yet reproduce the legacy chrome environment mapping or flat-shading behavior; those modes require a dedicated Unity material/shader treatment and visual reference validation before the non-GIGN/Urban models can be considered visually complete.

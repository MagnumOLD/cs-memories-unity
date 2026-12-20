# Weapon Asset Import and Integration

**Project:** Counter-Strike: Memories  
**Status:** AK-47 source geometry, textures, skeleton and animations extracted to SMD/BMP interchange; Unity Editor import and runtime validation pending  
**Unity:** 6000.6.12f1

## 1. Approved asset baseline

The user-provided friends' GoldSrc first-person weapon models are the primary starting point for the weapon view-model set.

- Keep the supplied source files unchanged and local-only.
- Use the original Counter-Strike 1.6 models as fidelity references, not as the default replacement for the friends' models.
- Preserve the friends' higher geometric detail while retaining the familiar CS 1.6 silhouette, proportions, screen placement, and animation character.
- The supplied models are an initial baseline, not a final art lock. Further improvements are allowed later, but do not modify the source originals.
- Do not publish the supplied models, extracted textures, or other proprietary/reference assets in this public repository.
- Keep an asset provenance manifest with source filename, source hash, internal model name, model version, and conversion outputs.

## 1.1. Freshly verified supplied pack inventory

The uploaded `smoothed-default-weapons.zip` was recovered from the project owner's Library and freshly audited without modifying the archive or any source file.

- Archive SHA-256: `2092d10cd13b5ccb85e17401f349c8df35c29bedbf117a4e4dc7e2e1f7c47960`.
- 15 first-person GoldSrc Studio Model files (`v_*.mdl`), all MDL version 10; every declared file length matches its actual size.
- 126 animation sequences, 5,295 total sequence frames, 726 bones, 133 textures, 21 bodypart submodels, 133 meshes, 26,961 declared triangles, and 32 attachments.
- All 15 models passed local structural checks for header/table ranges, bone parent references and acyclic hierarchies, model vertex/normal/bone-index ranges, texture pixel-plus-palette ranges, skin-family texture references, mesh skin references, triangle-command termination/counts, and triangle vertex/normal indices.
- 12 WAV files; all are readable uncompressed mono PCM, 22,050 Hz, 16-bit.
- Identity warning: `v_ak47.mdl` has the header name `v_galil.mdl`, but its `studio` bodypart contains the model name `v_ak47_ref`. It is therefore a credible AK-47 candidate, not a model that should be reassigned to Galil based only on the header. Final identity still requires visual comparison with the original CS 1.6 AK-47 reference.
- Secondary naming anomaly: `v_p228.mdl` has the expected header name, while its body model is named `f_glock18_template`; verify the actual geometry before treating that internal submodel label as weapon identity.

A detailed hash-based technical passport was generated locally at `weapon_asset_audit_manifest.json`. It contains source-derived model and audio metadata and must remain local-only; it is not committed to this public repository. The archive and extracted originals remain unchanged. AK-47 conversion to SMD/BMP interchange is documented below; Unity import is still pending.

## 1.2. AK-47 control-model extraction

The supplied `v_ak47.mdl` was extracted locally as a GoldSrc-aware SMD/BMP interchange package. The source MDL and original ZIP were not modified and neither was committed to this public repository.

- Identity: filename `v_ak47.mdl`; MDL header name `v_galil.mdl`; weapon body model `v_ak47_ref`; hands body model `v_galil_hands_ref`. Both body parts are retained as separate SMD files.
- Skeleton: 54 bones with parent hierarchy and bind transforms.
- Geometry: 1,074 weapon triangles + 600 hands triangles = 1,674 triangles. The exported SMD contains 5,022 vertex records across both body parts.
- Textures: all 12 indexed 8-bit BMP textures extracted with their 256-entry palettes and original material names; every SMD material reference resolves to an exported BMP.
- Animation: all six embedded sequences exported, 299 frames total. Original sequence names and FPS values are retained verbatim. The three reload events and three firing events are preserved in the QC and conversion manifest.
- Attachments: both source attachment records are retained in the local manifest.
- Source SHA-256: `84c2c06306c582ad166120167ffe377731095b84c1ff3c45c81835cb60bcf0a9`.

The local conversion package is `AK47_GoldSrc_Conversion_Package.zip`; its `conversion_manifest.json` and `validation_report.json` record provenance and checks. Structural validation passed for both SMD body parts, all six animation tracks, all 12 indexed textures, material references, bone indices, and source hash.

**Not yet verified:** StudioMDL compilation, Unity Editor import, Unity prefab/Animator integration, camera-relative placement, and in-game appearance. The archive does not contain the three AK-47 reload WAVs referenced by the model events (`ak47_clipout.wav`, `ak47_clipin.wav`, `ak47_boltpull.wav)); do not silently substitute unrelated sounds. The first sequence name `ak_de_cu_e_rola` is preserved without guessing its semantic role.

## 2. Import workflow

A local-only structural inventory tool is available at `tools/inspect_goldsrc_mdl.py`. It validates MDL v10 headers and offsets, lists internal model names, bones, sequences, textures, bodyparts, model/mesh/vertex/normal/triangle counts, checks triangle-command indices and skin-family references, and records SHA-256 hashes. It can inspect a ZIP archive in place without extracting or modifying its contents; WAV metadata includes channel count, sample width, sample rate, frame count, and duration.

Example commands (run from the repository root):

```bash
python tools/inspect_goldsrc_mdl.py path/to/friends_weapon_pack.zip --output local_weapon_inventory.json
python tools/inspect_goldsrc_mdl.py path/to/extracted/models/ --output local_weapon_inventory.json
```

The JSON output is a local audit artifact and must not be committed if it contains proprietary source-derived details. This tool is an inspector, not a model converter: it does not create Unity meshes, rigs, or animation clips.

For each model:

1. Inventory the GoldSrc MDL header and internal name; verify the external filename matches the internal identity.
2. Inspect bodyparts, submodels, meshes, vertices, triangles, UV coordinates, skins, texture dimensions, sequence groups, bones, attachments, hitboxes, and animation sequences.
3. Record source hashes before conversion.
4. Convert a working copy through a GoldSrc-aware extraction path to an interchange format that preserves geometry, UVs, skeleton, and animation data.
5. Import into Unity and validate coordinate conversion, scale, pivot, handedness, normals, material assignments, skin textures, rig hierarchy, and animation clips.
6. Keep the Unity presentation model separate from authoritative weapon simulation. Model or animation changes must not change damage, fire cadence, spread, recoil, ammunition, or reload rules.
7. Record conversion tool/version and any unsupported or altered source feature.

Do not assume a generic model converter preserves GoldSrc animation semantics. Verify the exported skeleton and clips against the source before building runtime integration around them.

## 3. First control asset: AK-47

Use the AK-47 as the first end-to-end import validation.

- Confirm the file's internal identity before assigning it to AK-47. A filename/internal-name mismatch must be resolved from the model contents, not guessed.
- Validate the complete model and all available sequences.
- Check the first-person pivot, camera-relative placement, scale, orientation, normals, UVs, textures, and materials.
- Compare silhouette and proportions against the CS 1.6 reference.
- Preserve source animation timing and sequence availability during the initial import.
- Do not remodel, retime, or cosmetically revise the baseline during the first import pass.

Only after the AK-47 pipeline is verified should it be applied to the remaining models.

## 4. Unity integration boundary

The current combat foundation owns weapon simulation through `CSMWeaponController` and `CSMWeaponDefinition`. `CSMWeaponController` now exposes presentation notifications for weapon changes, successful shots, and reload lifecycle transitions. `CSMWeaponViewModel` consumes weapon changes, shots, and reload starts; it instantiates only the active definition's optional camera-relative prefab, plays optional audio clips, and triggers Draw/Fire/Reload on its Animator. It does not own or duplicate gameplay state.

The view-model presentation layer will need to support:

- A camera-relative first-person model root.
- Weapon-specific model/rig references.
- Animation playback for draw, idle, fire, reload, and other sequences that actually exist in each source model. The current minimal runtime adapter exposes Draw, Fire, and Reload Animator triggers; idle is the Animator's default state.
- State-driven animation triggers from weapon actions.
- Weapon switching and interruption/cancellation rules.
- Optional weapon-specific audio presentation.

Do not invent missing animation sequences. If a source model lacks a sequence, record that fact and keep the first implementation functional without fabricating a replacement.

The initial integration should be minimal and reuse the existing weapon controller. Avoid a second weapon-state system or a broad combat rewrite.

## 5. Audio

Inventory the supplied audio independently from the models.

- Identify file format, sample rate, channel count, duration, and peak level.
- Listen to each sound and identify its intended weapon/action before assigning it.
- Compare against the CS 1.6 sound reference for timing and character.
- Do not substitute manipulation/reload sounds for firing sounds.
- Preserve originals and convert only working copies to Unity-supported formats.

## 6. Performance and validation

- Prefer a single active first-person weapon model; do not keep all weapon rigs animating.
- Avoid runtime parsing of GoldSrc MDL files. Convert assets during preparation/import.
- Check mesh/texture memory and animation complexity before optimizing.
- Preserve visible detail unless profiling demonstrates a real performance problem.
- Static asset checks and Unity Editor import checks are distinct from Play Mode validation. Do not claim runtime success until explicitly tested.

## 7. Work order

1. Preserve the verified source archive and its hash-based local manifest.
2. Complete AK-47 identity confirmation against the original CS 1.6 reference; retain the header/body-model naming discrepancy in provenance.
3. Establish a GoldSrc-aware conversion path that preserves mesh geometry, UVs, textures, skeleton, and animation data.
4. Complete AK-47 conversion and Unity import, including all available sequences.
5. Configure and validate the AK-47 view-model prefab and minimal first-person presentation integration.
6. Apply the verified conversion process to the remaining models.
7. Validate all available animation sequences and audio assignments.
8. Defer visual refinements until the baseline models work in-game.

## 8. Current implementation boundary

Implemented in the public Unity project:

- Optional per-weapon view-model prefab and camera-relative local transform settings on `CSMWeaponDefinition`.
- Optional fire, reload, and draw audio clips per weapon definition.
- Presentation notifications from `CSMWeaponController`, while it remains authoritative for firing, reload timing, ammunition, switching, pickup/drop, spread, and recoil.
- `CSMWeaponViewModel` to instantiate only the active weapon prefab, locate its Animator, play optional audio, and trigger Draw/Fire/Reload plus reload completion/cancellation transitions.
- `tools/inspect_goldsrc_mdl.py` to perform local-only MDL v10 structural inventory and ZIP/WAV metadata checks, with synthetic regression tests in CI.
- Setup and ownership documentation in `docs/COMBAT_FOUNDATION.md`.

Still pending:

- Unity-side import of the validated AK-47 SMD/BMP package, including coordinate conversion, skinned mesh, animation clips and camera-relative prefab; the exported interchange package is structurally validated, but StudioMDL compilation and Unity import are not yet verified.
- Import of the verified AK-47 model, rig, and animation clips.
- Creation/configuration of its Animator Controller and weapon prefab.
- Unity Editor compilation/import validation and owner-requested Play Mode checks.
- Expansion to the remaining 14 models.

No supplied model or sound has been added to the public repository, and no Unity runtime success is claimed.

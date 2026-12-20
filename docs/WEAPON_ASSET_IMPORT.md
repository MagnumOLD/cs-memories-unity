# Weapon Asset Import and Integration

**Project:** Counter-Strike: Memories  
**Status:** Approved workflow; asset inspection and conversion pending  
**Unity:** 6000.6.12f1

## 1. Approved asset baseline

The user-provided friends' GoldSrc first-person weapon models are the primary starting point for the weapon view-model set.

- Keep the supplied source files unchanged and local-only.
- Use the original Counter-Strike 1.6 models as fidelity references, not as the default replacement for the friends' models.
- Preserve the friends' higher geometric detail while retaining the familiar CS 1.6 silhouette, proportions, screen placement, and animation character.
- The supplied models are an initial baseline, not a final art lock. Further improvements are allowed later, but do not modify the source originals.
- Do not publish the supplied models, extracted textures, or other proprietary/reference assets in this public repository.
- Keep an asset provenance manifest with source filename, source hash, internal model name, model version, and conversion outputs.

## 1.1. Previously verified supplied pack inventory

The pack was inspected in the preceding working session. The recorded inventory is:

- 15 first-person GoldSrc Studio Model files (`v_*.mdl`), MDL version 10.
- 126 animation sequences across the supplied models.
- 12 audio files; the previous inspection recorded them as readable mono PCM, 22,050 Hz, 16-bit.
- Known identity warning: the file named `v_ak47.mdl` reported the internal model name `v_galil.mdl`. Do not assign it to AK-47 or Galil until the model's actual contents and geometry are inspected and the mismatch is resolved.

These are results from the earlier archive inspection, not a fresh binary re-validation in the current session. The archive bytes are not currently surfaced in the active conversation or working filesystem, so no conversion or geometry edits are claimed from this session.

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

1. Recover and verify the actual supplied archive in the working environment.
2. Inventory every model and sound; generate a hash-based local manifest.
3. Resolve filename/internal-name mismatches.
4. Complete AK-47 conversion and Unity import.
5. Establish the minimal first-person presentation integration.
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

- Fresh re-inspection of the supplied MDL archive (the structural inspector is ready, but the original archive bytes are not currently available in the active working environment).
- A verified geometry/UV/skeleton/animation conversion path; the new inspector deliberately does not pretend to convert models.
- Import of the verified AK-47 model, rig, and animation clips.
- Creation/configuration of its Animator Controller and weapon prefab.
- Unity Editor compilation/import validation and owner-requested Play Mode checks.
- Expansion to the remaining 14 models.

No supplied model or sound has been added to the public repository, and no Unity runtime success is claimed.

# Weapon Asset Import and Integration

**Project:** Counter-Strike: Memories  
**Approved source baseline:** `Assets/SourceAssets/Archives/modcs.zip`  
**Converted package:** `Assets/SourceAssets/Converted/modcs-weapon-conversion.zip`  
**Unity:** 6000.6.12f1

## 1. Approved asset decision

The complete weapon baseline for the current development phase is the weapon and sound content inside `modcs.zip`.

- Use the archive's original GoldSrc `v_*.mdl`, `p_*.mdl`, and `w_*.mdl` models and matching sound resources.
- Preserve the source archive unchanged. All conversion output is derived data in a separate package.
- Preserve classic CS 1.6 silhouettes, proportions, texture character, animation timing, and weapon behavior.
- Do not replace these resources with Steam models or unrelated community models.
- The separately supplied `smoothed-default-weapons.zip` is reserved for possible future use. It is not part of the current integration baseline and must not be imported or substituted unless the project owner explicitly changes this decision.

## 2. Source inventory and completed conversion audit

The nested archive has SHA-256 `36d5464164f16103747026eb2472a8a97066228cd802e7fd7b1705356a74b0a7`, passes ZIP CRC validation, and contains 270 files: 105 GoldSrc MDL v10 files and 165 WAV files.

| Model group | Count | Intended role |
|---|---:|---|
| `v_*.mdl` | 31 | First-person view models |
| `p_*.mdl` | 31 | Player-held weapon models |
| `w_*.mdl` | 34 | World/dropped weapon models |
| Classic player models | 9 | Character models |

The weapon conversion pipeline is now implemented and its generated package is committed at `Assets/SourceAssets/Converted/modcs-weapon-conversion.zip`. Every one of the 96 weapon MDLs has a recorded source SHA-256 and QC-derived metadata. The package contains the converted SMD/QC/BMP files, manifests, structural audit, and all 165 original WAV files.

**Source conversion audit passed.**

| Audit item | Result |
|---|---:|
| Weapon models converted | 96 (31 v_, 31 p_, 34 w_) |
| Original MDL hashes recorded | 96 |
| SMD files | 452 |
| BMP textures | 311, all 8-bit indexed |
| Animation sequences | 302 |
| Animation events | 231 |
| Skeleton frames | 8,935 |
| Triangles / vertices | 43,164 / 129,492 |
| Attachments / hitboxes | 77 / 258 |
| Invalid attachment references | 0 |
| Original WAV files preserved | 165 |
| Explicit QC WAV event references | 136 occurrences, 87 unique paths |
| Structural audit errors | 0 |

No QC `$texturegroup` or bone-controller directives were found in this weapon set. The QC metadata includes the model names, scale, body meshes, skeletons, sequences, events, attachments, and hitboxes. The exported 8-bit BMP textures retain indexed palette data.

### Known source inconsistencies

- `w_assault.mdl` and `w_kevlar.mdl` are byte-identical; they are retained as separate source names rather than silently deduplicated.
- Several MDL internal names differ from their archive filenames. These are recorded as warnings, not rewritten.
- Three QC events refer to `items/cliprelease1.wav`, which is absent from the source archive: `v_mac10`, `v_tmp`, and `v_xm1014`. No substitute sound is assigned.
- The 165 WAV files are preserved. Only sound paths explicitly named by QC events are treated as verified animation-event mappings; other gameplay sounds must be mapped from authoritative weapon behavior, not guessed.

## 3. AK-47 source identity and reference data

The AK-47 was identified across all three model roles by both archive filenames and internal MDL names:

| Role | Model | Bones | Reference meshes | Sequences | Attachments | Hitboxes |
|---|---|---:|---:|---:|---:|---:|
| First person | `v_ak47.mdl` | 42 | 3 | 6 | 2 | 4 |
| Player-held | `p_ak47.mdl` | 13 | 1 | 1 | 1 | 2 |
| World/dropped | `w_ak47.mdl` | 1 | 1 | 1 | 0 | 1 |

The first-person model's six source sequences are `idle1`, `reload`, `draw`, and `shoot1`–`shoot3`. All 31 first-person models have single-source, non-blended sequences supported by the current importer.

AK-47 QC sound events explicitly identify:
- `weapons/ak47_clipout.wav`
- `weapons/ak47_clipin.wav`
- `weapons/ak47_boltpull.wav`

The numeric firing event option is not a WAV filename. Fire audio remains on the existing `CSMWeaponDefinition.FireAudio` path and is not inferred from that numeric event. The approved original archive also contains `weapons/ak47-1.wav` and `weapons/ak47-2.wav`; the importer assigns both exact files and runtime playback randomly selects between them, matching the classic firing event behavior.

## 4. Existing project integration

The project retains one authoritative combat system:

- `CSMWeaponController` remains authoritative for firing, reload timing, ammunition, switching, pickup/drop, spread, and recoil.
- `CSMWeaponDefinition` stores weapon identity, gameplay parameters, optional view-model prefab, camera-relative transform, and optional presentation audio.
- `CSMWeaponViewModel` instantiates the active weapon's optional first-person prefab and reacts to weapon-change, fire, and reload notifications.
- `CSMGoldSrcViewModelAnimator` provides GoldSrc sequence playback and reload-cycle helpers.

The presentation adapter now plays exact WAV paths supplied by GoldSrc QC animation events from `Resources/Sounds`. It caches loaded clips and avoids duplicating static draw/reload/fire audio when the corresponding animation sequence has a loadable source WAV event. Existing static audio remains the fallback when the source animation does not provide a usable WAV path.

The production-scene/local-player builder automatically imports the committed package from:

Assets/SourceAssets/Converted/modcs-weapon-conversion.zip

It generates the original AK-47 first-person prefab under Assets/_Project/Art/Weapons/AK47, the player-held p_ak47 prefab under the Held folder, and the world/drop w_ak47 prefab under the World folder. It stages the archive WAVs under Resources/Sounds and binds the first-person prefab, both original firing variants, and a generated physics-enabled world pickup prefab to Weapon_AK47.asset. The pickup prefab uses a trigger for raycast interaction and a separate solid collider plus Rigidbody so dropped weapons settle on the map. The two fire samples ak47-1.wav and ak47-2.wav are selected randomly, matching the classic client event behavior. The QC frame dispatcher plays the original reload sounds at their declared animation frames.

The manual Unity menu remains available as a fallback:

Counter-Strike Memories > Import modcs AK-47 ViewModel from Package...

The binding deliberately does not guess camera-relative position, rotation, or scale. Those still require visual inspection in Unity. The automatic import is source-driven; it does not claim that Unity Editor compilation, model alignment, animation playback, or Play Mode have already been verified.

The existing `CSMAk47SmdImporter` targets a different local SMD/BMP package and is not the direct importer for this archive.

## 5. Work order and current status

### Phase A — archive-wide weapon audit

**Completed.** All 96 weapon models were decompiled. The manifests record per-model source hashes and QC metadata. SMD skeletons, frames, triangles, texture references, attachments, hitboxes, sequence sources, event frame ranges, and explicit WAV references passed structural checks. Source anomalies and missing sound references are documented above.

### Phase B — AK-47 reference implementation

**Source-side preparation completed.** The `v_`, `p_`, and `w_` AK-47 identities are confirmed and the first-person model is ready for the Unity importer. The Editor menu and archive sound staging are in place.

**Unity Editor import is not yet verified.** The current environment does not provide a runnable Unity Editor, so a generated prefab, material appearance, and camera-relative placement have not been visually inspected.

### Phase C — AK-47 verification

**Pending Unity validation.** Still required: orientation, normals, scale, pivot, materials, texture appearance, hand/weapon alignment, animation playback and transitions, event audio timing, and prefab bindings. Static source validation is not a substitute for Unity Editor or Play Mode validation.

### Phase D — remaining arsenal

**Source conversion completed; Unity integration pending.** All 31 first-person, 31 player-held, and 34 world models are converted and audited. Do not bulk-import or wire the remaining arsenal until the AK-47 reference prefab has passed Unity visual verification. The current Unity menu imports the AK-47 first-person, player-held, and world model roles only. The p_ak47 prefab is prepared for third-person presentation, but it is not mounted to the GIGN hand until its exact attachment alignment is visually verified in Unity.

### Phase E — audio and final validation

**Partially completed.** Explicit QC WAV events are routed through the existing presentation adapter. Missing source files are left unresolved rather than substituted. Remaining gameplay audio assignments, weapon definitions, audio import settings, and in-game verification are pending.

## 6. Technical constraints

- GoldSrc MDL parsing and conversion happen during asset preparation/import, never in the gameplay hot path.
- Preserve the source archive and original model/audio bytes.
- Keep generated Unity assets separate from source files.
- Do not invent missing animations, attachments, or sounds.
- Use Unity's existing asset and animation systems where they fit.
- Keep only the active first-person weapon rig instantiated/animating where practical.
- Record tool versions, source hashes, conversion warnings, and validation results.
- Never describe structural validation as Unity or runtime validation.
- Do not run Play Mode tests without the project owner's explicit instruction.

The separate friend-made weapon archive remains reserved and is not used by this workstream.

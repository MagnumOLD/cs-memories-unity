# Weapon Asset Import and Integration

**Project:** Counter-Strike: Memories  
**Approved source baseline:** `Assets/SourceAssets/Archives/modcs.zip`  
**Unity:** 6000.6.12f1

## 1. Approved asset decision

The complete weapon baseline for the current development phase is the weapon and sound content inside `modcs.zip`.

- Use the archive's original GoldSrc `v_*.mdl`, `p_*.mdl`, and `w_*.mdl` models and matching `sound/weapons/*.wav` resources.
- Preserve the source archive unchanged. All conversion output is derived data in separate folders.
- Preserve classic CS 1.6 silhouettes, proportions, texture character, animation timing, and weapon behavior.
- Do not replace these resources with Steam models or unrelated community models.
- The separately supplied `smoothed-default-weapons.zip` is reserved for possible future use. It is not part of the current integration baseline and must not be imported or substituted into the active arsenal unless the project owner explicitly changes this decision.

## 2. Verified archive inventory

The nested archive has SHA-256 `36d5464164f16103747026eb2472a8a97066228cd802e7fd7b1705356a74b0a7`, passes ZIP CRC validation, and contains 270 files: 105 GoldSrc MDL v10 files and 165 WAV files.

| Model group | Count | Intended role |
|---|---:|---|
| `v_*.mdl` | 31 | First-person view models |
| `p_*.mdl` | 31 | Player-held weapon models |
| `w_*.mdl` | 34 | World/dropped weapon models |
| Classic player models | 9 | Character models |

The archive also contains 165 weapon/gameplay WAV files. They are mono, 22,050 Hz; 158 are 8-bit PCM and 7 are 16-bit PCM. The combined duration is approximately 120.9 seconds.

These are structural inventory results. They do not establish that every model has been fully decoded, imported into Unity, or visually validated.

## 3. Existing project integration

The project already has a weapon simulation and presentation boundary:

- `CSMWeaponController` remains authoritative for firing, reload timing, ammunition, switching, pickup/drop, spread, and recoil.
- `CSMWeaponDefinition` stores weapon identity, gameplay parameters, optional view-model prefab, camera-relative transform, and optional presentation audio.
- `CSMWeaponViewModel` instantiates the active weapon's optional first-person prefab and reacts to weapon-change, fire, and reload notifications.
- `CSMGoldSrcViewModelAnimator` provides GoldSrc sequence playback and reload-cycle helpers.

These systems must be extended only where required. Do not introduce a second weapon-state system or duplicate gameplay authority.

The existing `CSMAk47SmdImporter` imports a separate local SMD/BMP package and is not a direct importer for the `modcs.zip` GoldSrc MDL archive. The existing friend-viewmodel importer is also not the approved source path for this phase.

## 4. Work order

### Phase A — archive-wide weapon audit

1. Extract the nested archive in a temporary CI workspace without modifying the committed ZIP.
2. Inventory all 31 view models, 31 player-held models, and 34 world models.
3. Record per-model hashes, internal names, bones, bodyparts, meshes, vertices, triangles, textures, skin families, attachments, hitboxes, sequences, sequence events, and controller metadata where present.
4. Map all 165 WAV files to weapon and gameplay actions using model/QC event evidence and source naming. Do not assign sounds based on guesswork.
5. Flag filename/internal-name mismatches, missing sequence groups, unsupported structures, and absent sound references.

### Phase B — AK-47 reference implementation

1. Confirm which archive models represent the AK-47 in first-person, player-held, and world roles using model contents, not filenames alone.
2. Decompile the archive's AK-47 MDL files with a GoldSrc-aware tool.
3. Preserve geometry, UVs, texture palettes, skin families, skeleton, bodyparts, animation sequences, events, attachments, and source timing.
4. Validate the interchange output against the source inventory.
5. Import the first-person model into Unity and create a camera-relative prefab.
6. Connect only verified animation sequences and matching archive sounds to the existing presentation adapter.
7. Keep weapon simulation values in `CSMWeaponDefinition` and `CSMWeaponController`; visual import must not silently alter gameplay behavior.

### Phase C — AK-47 verification

Check mesh orientation, normals, scale, pivot, materials, texture appearance, hand/weapon alignment, all available animation sequences, draw/fire/reload transitions, sound timing, and prefab bindings. Static checks, Unity Editor import, visual inspection, and Play Mode are separate validation levels and must be reported separately.

### Phase D — remaining arsenal

After the AK-47 pipeline is verified, apply it to the remaining archive weapons. Reuse shared conversion and importer code, but preserve per-model differences and unsupported features explicitly. Integrate first-person, player-held, and world models according to their actual roles.

### Phase E — audio and final validation

Map the archive's WAV files to verified events, configure Unity audio import settings, avoid duplicate playback, and verify all weapons. Profile only after functional correctness; do not reduce visible fidelity without measured need.

## 5. Technical constraints

- GoldSrc MDL parsing and conversion happen during asset preparation/import, never in the gameplay hot path.
- Preserve the source archive and original model/audio bytes.
- Keep generated Unity assets separate from source files.
- Do not invent missing animations, attachments, or sounds.
- Use Unity's existing asset and animation systems where they fit.
- Keep only the active first-person weapon rig instantiated/animating where practical.
- Record tool versions, source hashes, conversion warnings, and validation results.
- Never describe structural validation as Unity or runtime validation.

## 6. Current status

Implemented:
- The source archive is committed unchanged in the Unity repository.
- Archive inventory identifies all 105 MDL files and 165 WAV files.
- The existing combat controller and first-person presentation adapter are available.
- A separate SMD/BMP AK-47 importer exists, but it targets a different local package and is not the `modcs.zip` importer.

Pending:
- Archive-specific AK-47 identity confirmation and extraction.
- General weapon conversion/validation pipeline for the archive's v/p/w models.
- Unity import and AK-47 prefab setup using archive assets.
- Sound-to-event mapping and presentation integration.
- Remaining arsenal integration.
- Unity Editor visual validation and owner-authorized Play Mode testing.

The separate friend-made weapon archive remains reserved and is not used by this workstream.

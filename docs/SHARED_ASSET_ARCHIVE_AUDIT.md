# Shared GoldSrc Asset Archive Audit

## Source

- Repository archive: `Assets/SourceAssets/Archives/modcs.zip`
- Nested archive: `modcs.zip`
- Nested archive SHA-256: `36d5464164f16103747026db2472a8a97066228cd802e7fd7b1705356a74b0a7`
- Nested ZIP integrity: all entries pass CRC validation.
- Files: 270 total — 105 GoldSrc Studio Model files and 165 WAV files.

## Model inventory

| Group | Count | Intended role |
|---|---:|---|
| `v_*.mdl` | 31 | First-person view models |
| `p_*.mdl` | 31 | Player-held weapon models |
| `w_*.mdl` | 34 | World/dropped weapon models |
| `models/player/*/*.mdl` | 9 | Classic player character models |

All 105 MDL files have the `IDST` signature, version 10, and a declared file length matching the actual file size. This is a structural header check, not a full geometry/animation decode or visual-fidelity validation.

### Classic player models present

- Arctic — 2,395,944 bytes
- GIGN — 2,329,328 bytes
- GSG-9 — 2,333,832 bytes
- Guerilla — 2,341,764 bytes
- Leet — 2,401,992 bytes
- SAS — 2,388,900 bytes
- Terror — 2,340,680 bytes
- Urban — 2,329,144 bytes
- VIP — 2,175,676 bytes

These are the nine expected classic CS 1.6 player model filenames. They are the intended character-model source for this project; do not substitute Steam player models. Their visual appearance, animation compatibility, hitbox correspondence, and Unity import quality still require validation.

## Audio inventory

- 165 WAV files under `sound/weapons/`.
- All are mono, 22,050 Hz.
- 158 are 8-bit PCM and 7 are 16-bit PCM.
- Combined duration is approximately 120.9 seconds.
- The archive includes AK-47 fire and reload action sounds (`ak47-1.wav`, `ak47-2.wav`, `ak47_clipout.wav`, `ak47_clipin.wav`, `ak47_boltpull.wav`), plus sounds for the other listed weapons, grenades, C4, knife, impacts, and ricochets.

## Import status and next work

- The source archive is retained unchanged in the repository.
- This audit does not claim that MDL files have been imported into Unity.
- The existing AK-47 importer consumes an SMD/BMP conversion package; it is not a general GoldSrc MDL importer.
- Next: build and validate a proper GoldSrc MDL v10 conversion path for character models, preserving skeleton hierarchy, mesh/bodygroup structure, indexed textures, animation sequences/events, and model scale. Validate one classic player model end-to-end before batch-importing the remaining eight.
- In parallel, map the 165 WAV files to weapon/gameplay events and connect the appropriate AK-47 reload sounds to the existing AK viewmodel animation events.
- Keep original archive files immutable; generated Unity assets should be separate derived outputs.

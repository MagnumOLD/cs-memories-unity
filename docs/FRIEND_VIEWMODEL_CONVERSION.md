# Friend-made GoldSrc first-person weapon model conversion

## Source and preservation rules

The 15 supplied friend-made first-person weapon models are the preferred viewmodel source. Their original MDL archive remains unchanged. The importer does not replace them with Steam models or rewrite the original files.

The conversion package was produced from `smoothed-default-weapons.zip` using FWGS `mdldec`. It contains the original QC/SMD/BMP-derived data and `viewmodel_import_manifest.json`.

Source archive SHA-256: `2092d10cd13b5ccb85e17401f349c8df35c29bedbf117a4e4dc7e2e1f7c47960`.

Converted package SHA-256: `ad5beff1894e916b049d3ae956886c27aeea2952f955579dd86c5fde9d9be51e`.

## Included models

- `v_ak47`
- `v_aug`
- `v_awp`
- `v_deagle`
- `v_elite`
- `v_fiveseven`
- `v_g3sg1`
- `v_glock18`
- `v_m4a1`
- `v_mp5`
- `v_p228`
- `v_scout`
- `v_sg552`
- `v_usp`
- `v_xm1014`

The verified source conversion contains 147 SMD files, 133 BMP textures, 126 QC sequences, and 160 QC animation event declarations. The reference meshes within each model use a consistent skeleton hierarchy, and all sequence SMD references resolve.

## Unity import

In Unity 6000.6.12f1:

1. Extract the converted package so that each `v_*` folder and `viewmodel_import_manifest.json` are siblings.
2. Open `Counter-Strike Memories > Import Friend First-Person Weapon Models...`.
3. Select the folder containing the 15 model folders and manifest.
4. Choose an output folder below `Assets`.

The importer creates skinned reference-body meshes, materials, animation clips, one Animator state per QC sequence, event dispatch behaviours, QC attachment transforms, a model-data asset, a Generic Avatar, an Animator Controller, and a prefab for each model. Skinned meshes are bound to the actual skeleton root bone.

The generated prefabs include `CSMGoldSrcViewModelAnimator`. `CSMWeaponViewModel` uses it for Draw/Fire/Reload/ReloadFinished/ReloadCancelled playback and forwards QC event IDs/options through `GoldSrcAnimationEvent`. The driver exposes `PlaySequence`, `SetModeSuffix`, and `GetAttachment` for weapon-specific behavior and muzzle/ejection effects.

### Model-specific handling

- `v_ak47` has no confidently identified idle sequence. Its extra `ak_de_cu_e_rola` sequence is preserved but is not guessed to be idle; a static reference-pose clip is used as the default idle.
- `v_ak47` declares internal model name `v_galil.mdl`; the source QC/body names are retained as metadata rather than treating this as proof that the model is a Galil.
- `v_p228` declares an internal template name `f_glock18_template`; this is retained as source metadata and is not treated as proof that the geometry is incorrect.
- `v_m4a1` has one attachment with an extreme invalid coordinate. It is preserved in metadata/warnings but omitted from the runtime prefab. Other valid attachments are imported.
- `v_xm1014` uses `start_reload`, `insert`, and `after_reload`; the runtime driver repeats the insert animation while reload remains active and plays the after-reload sequence when the weapon controller completes/cancels reload.
- Silenced/unsilenced sequence variants are retained. Each `CSMWeaponDefinition` has a `ViewModelModeSuffix` field (empty by default; `_unsil` selects unsilenced variants) so the weapon/gameplay layer chooses the actual mode rather than the importer guessing it. Runtime code can also call `CSMWeaponViewModel.SetViewModelModeSuffix`.

## Audio and event policy

QC animation event IDs and option strings are preserved and dispatched to listeners. The 12 WAV files supplied in the friend-made archive are copied into the generated `Sounds/weapons` folder. The importer does not invent automatic sound mappings: some QC references are not present in those 12 files, and `CSMWeaponDefinition` audio fields remain available. The QC event relay only forwards event data, so it does not double-play the definition's Fire/Reload/Draw clips.

## Validation boundary

Offline validation checks all 15 model folders, SMD hierarchy/frame coverage, mesh bone references, textures/material names, animation source references, event frame ranges, attachment/hitbox bone names, and known source anomalies.

This is not Unity Editor compilation, visual validation, camera alignment, or Play Mode validation. The generated prefabs must still be imported and inspected in Unity 6000.6.12f1 before they are considered runtime-ready. The third-person weapon models are a separate input and are not replaced with the original `p_*.mdl` models from the other archive.

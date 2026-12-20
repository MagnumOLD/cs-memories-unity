# AK-47 Unity Editor Importer

**Status:** importer source implemented; local SMD package compatibility checks passed; Unity Editor execution and visual/runtime validation remain pending.

## Entry point

In Unity 6000.6.12f1, use:

`Counter-Strike Memories > Import Local AK-47 SMD Package...`

Select the locally extracted `AK47_GoldSrc_Conversion_Package` folder, then select an output folder below the project's `Assets` directory. The importer refuses output outside `Assets`.

The source MDL, original archive, SMD/BMP package, and generated proprietary-derived assets are not included in this public repository. Keep the source package and generated imported assets local-only.

## Imported content

- Parses `weapon.smd` and `hands.smd` and checks that both use the same 54-bone hierarchy.
- Creates one shared transform rig and two skinned mesh renderers.
- Preserves material-separated submeshes, UVs, source normals, and single-bone vertex weights.
- Builds bind poses from the imported bone hierarchy.
- Copies the 12 BMP textures into the chosen local Assets folder and creates initial Built-in Standard materials.
- Imports all six animation SMDs as AnimationClips, using the original sequence FPS from `conversion_manifest.json`.
- Creates an Animator Controller and a camera-independent prefab named `AK47_ViewModel.prefab`.

## Coordinate and animation handling

- Uses the project's established scale: 1 GoldSrc unit = 0.0254 Unity metres.
- Converts GoldSrc axes (X,Y,Z) to Unity (X,Z,Y).
- Reverses triangle winding after the handedness-changing axis swap.
- Converts normals and local bone rotations through the same axis basis.
- Reverses the exporter's StudioMDL +90-degree root-animation convention before converting animation poses.
- Calculates animation binding paths relative to the prefab Animator root.

## Deliberate limitations

- The importer does not guess the camera-relative position, rotation, or scale. Those remain review/tuning work and are configured through the existing `CSMWeaponDefinition`.
- It does not assign the prefab to a weapon definition automatically.
- The source sequence `ak_de_cu_e_rola` is imported as a clip but is not assigned an assumed semantic role.
- All six clips are retained. The initial Animator only connects Draw, Fire (using `shoot1`), and Reload to the existing presentation triggers. Reload completion/cancellation can interrupt the reload state. The other firing variants remain available as clips for later selection.
- Source attachment records and animation event records remain in the conversion manifest; this first importer pass does not create Unity attachment transforms or fabricate audio events.
- The archive has no AK-47 reload WAVs. No unrelated sounds are substituted.
- Materials are a first-pass Built-in Standard setup. Visual texture filtering, transparency, shader/pipeline compatibility, and fidelity still require Editor inspection.
- No runtime weapon state is added. `CSMWeaponController` remains authoritative for firing, reload timing, ammunition, recoil, spread, and switching.

## Checks and validation boundary

`tools/test_ak47_unity_importer.py` runs source-level regression checks in CI. When supplied with `--source <local-package-folder>`, it additionally parses the actual local SMD files and checks bone hierarchy indices, reference-pose rows, triangle counts, texture references, all six sequence frame counts, and all 54 bone poses per frame.

Example local check:

```bash
python tools/test_ak47_unity_importer.py --source /path/to/converted-ak47
```

The local package compatibility check passed against the supplied AK-47 extraction. CI source checks do not compile C# or execute Unity. Unity Editor import, prefab inspection, camera placement, and Play Mode validation are still unverified; Play Mode remains owner-controlled.

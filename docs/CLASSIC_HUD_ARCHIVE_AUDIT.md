# Classic CS 1.6 HUD archive — audit

**Source:** `Assets/SourceAssets/Archives/cs16-hud-scale_14.zip`  
**Password:** `123`  
**Audit run:** [GitHub Actions #3](https://github.com/MagnumOLD/cs-memories-unity/actions/runs/50738394501)  
**Audit artifact:** `classic-hud-audit` (84 files; includes decoded PNG atlases, extracted TXT files, JSON inventory and HTML gallery).

## Verified archive structure

- The nested archive contains 82 files.
- 41 text files were extracted and decoded.
- 41 GoldSrc SPR files were decoded successfully; zero decoder failures.
- Every SPR in this archive contains one frame. These are static atlas images, not animated HUD sprites.
- The principal `640hud*.spr` atlases are generally 512×512; `640hud8.spr` and `640hud9.spr` are 512×128; `crosshairs.spr`, `radar640.spr` and `radaropaque640.spr` are 256×256.
- The SPR palette and transparent index are preserved in the generated PNG previews.
- The archive's `hud.txt` describes both 320- and 640-scale sprite definitions. The archive itself supplies the 640-scale atlas overrides; its 320-scale definitions refer to the normal game resource set.

## What the archive actually contains

The root `Main Files/sprites` directory is the baseline classic HUD resource set. Its atlases include weapon selection/inventory icons, equipment and status icons, damage indicators, crosshair resources, and related HUD graphics.

The included README describes this package as a high-resolution scaling HUD mod intended for 1080p and 2560p/4K-class displays. It also documents two limitations of the source mod: the radar does not truly scale, and some ammo-pickup icons can be clipped at the screen edge. We must not reproduce those limitations in the Unity implementation.

The optional folders are compatibility patches, not alternative visual themes:

- `ultimate_hud_fix_v3`: replacement atlases with selected classic icon fixes (knife, M4A1/TMP/G3SG1, M249 and SIG552-related entries).
- `g3sg1_fix_icon`: a standalone G3SG1 icon replacement.
- `famaswithgrip11`: FAMAS icon resources for the FAMAS-with-grip model variant.
- `singleelite`: sprite/config adjustments for the single-Elite setup.

The supplied `hud.txt` variants are nearly identical. The inspected differences include the FAMAS atlas reference and, in the Single Elite configuration, the P228/single-Elite icon reference. These are model/configuration compatibility choices, not separate HUD art styles.

## Implementation decisions

1. Preserve the classic CS 1.6 art and atlas content; do not redraw it as a new UI theme.
2. Use the root Main Files set as the baseline source, while keeping optional patches isolated until their matching weapon/model configuration is confirmed.
3. Parse the source HUD definitions rather than guessing atlas rectangles. Preserve the 320/640 source coordinates and map them to Unity UI scale deliberately.
4. Implement resolution-independent Canvas layout in Unity. Do not copy the GoldSrc limitation that leaves the radar unscaled or clips ammo pickups.
5. Keep authoritative health, armor, ammo, money, team and round state in gameplay/match systems. HUD components only read state and present it.
6. Validate at 640×480, 1024×768, 1920×1080 and 2560×1440, with special attention to original proportions, edge margins, crispness and readability.

## Validation boundary

The automated audit verifies ZIP integrity, extracts the text files, decodes all SPR frames, and generates PNG previews. It does **not** yet prove that the HUD has been imported into Unity, rendered in a scene, or visually compared in Play Mode. Those remain explicit integration/runtime validation tasks.

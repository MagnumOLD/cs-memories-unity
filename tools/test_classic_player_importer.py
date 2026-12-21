#!/usr/bin/env python3
"""Validate the classic player import manifest against the converted source package and Unity importer."""
from __future__ import annotations

import argparse
import json
from pathlib import Path


def fail(message: str, failures: list[str]) -> None:
    failures.append(message)


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--input", required=True, type=Path)
    parser.add_argument("--manifest", required=True, type=Path)
    parser.add_argument("--importer", type=Path, default=Path("Assets/_Project/Editor/CSMClassicPlayerModelImporter.cs"))
    parser.add_argument("--runtime-player-dir", type=Path, default=Path("Assets/_Project/Scripts/Player"))
    parser.add_argument("--viewmodel-importer", type=Path, default=Path("Assets/_Project/Editor/CSMGoldSrcViewModelImporter.cs"))
    parser.add_argument("--runtime-combat-dir", type=Path, default=Path("Assets/_Project/Scripts/Combat"))
    parser.add_argument("--output", required=True, type=Path)
    args = parser.parse_args()

    manifest = json.loads(args.manifest.read_text(encoding="utf-8"))
    models = manifest.get("models", [])
    expected = {"arctic", "gign", "gsg9", "guerilla", "leet", "sas", "terror", "urban", "vip"}
    failures: list[str] = []
    actual = {m.get("model", "").lower() for m in models}
    if actual != expected:
        fail(f"Expected nine classic models, got {sorted(actual)}", failures)

    results = []
    for model in models:
        name = model["model"]
        folder = args.input / name
        qc = folder / f"{name}.qc"
        if not qc.is_file():
            fail(f"{name}: QC file missing", failures)

        def require_file(relative: str, purpose: str) -> None:
            if not (folder / relative.replace("/", "/")).is_file():
                fail(f"{name}: missing {purpose}: {relative}", failures)

        for body in model.get("reference_bodies", []):
            require_file(body["smd"], "reference body")
        for group in model.get("bodygroups", []):
            for option in group.get("options", []):
                if option.get("type") == "studio":
                    require_file(option["smd"], f"bodygroup {group['name']} mesh")

        textures = {
            p.name.lower() for p in (folder / "textures").rglob("*")
            if p.is_file() and p.suffix.lower() == ".bmp"
        }
        for texture in model.get("textures", []):
            if Path(texture).name.lower() not in textures:
                fail(f"{name}: missing texture {texture}", failures)
        for mode in model.get("texture_render_modes", []):
            if Path(mode["texture"]).name.lower() not in textures:
                fail(f"{name}: texture render mode references missing texture {mode['texture']}", failures)

        reference = model.get("reference_bodies", [{}])[0].get("smd", "")
        reference_path = folder / reference
        materials: set[str] = set()
        in_triangles = False
        for line in reference_path.read_text(encoding="utf-8", errors="replace").splitlines():
            value = line.strip()
            if value == "triangles":
                in_triangles = True
                continue
            if not in_triangles:
                continue
            if value == "end":
                break
            if value and len(value.split()) == 1:
                materials.add(Path(value).name.lower())
        for material in materials:
            if material not in textures:
                fail(f"{name}: SMD material has no matching BMP: {material}", failures)

        sequences = model.get("sequences", [])
        if len(sequences) != 111:
            fail(f"{name}: expected 111 QC sequences, got {len(sequences)}", failures)
        blends = 0
        source_count = 0
        for sequence in sequences:
            sources = sequence.get("source_smd", [])
            source_count += len(sources)
            for relative in sources:
                require_file(relative + ".smd", f"sequence {sequence['name']} source")
            blend = sequence.get("blend")
            if blend is not None:
                blends += 1
                thresholds = blend.get("thresholds", [])
                if blend.get("axis") != "XR" or len(sources) != 9 or len(thresholds) != 9:
                    fail(f"{name}/{sequence['name']}: invalid directional blend structure", failures)
                if thresholds != sorted(thresholds):
                    fail(f"{name}/{sequence['name']}: blend thresholds are not ascending", failures)
        if blends != 66:
            fail(f"{name}: expected 66 directional blends, got {blends}", failures)

        bone_names = set()
        with reference_path.open(encoding="utf-8", errors="replace") as stream:
            in_nodes = False
            for line in stream:
                value = line.strip()
                if value == "nodes":
                    in_nodes = True
                    continue
                if in_nodes and value == "end":
                    break
                if in_nodes and '"' in value:
                    bone_names.add(value.split('"')[1])
        for item in model.get("attachments", []):
            if item["bone"] not in bone_names:
                fail(f"{name}: attachment references unknown bone {item['bone']}", failures)
        for item in model.get("hitboxes", []):
            if item["bone"] not in bone_names:
                fail(f"{name}: hitbox references unknown bone {item['bone']}", failures)
        for item in model.get("bone_controllers", []):
            if item["bone"] not in bone_names:
                fail(f"{name}: controller references unknown bone {item['bone']}", failures)

        results.append({
            "model": name,
            "bones": len(bone_names),
            "sequences": len(sequences),
            "directional_blends": blends,
            "sequence_source_references": source_count,
            "attachments": len(model.get("attachments", [])),
            "hitboxes": len(model.get("hitboxes", [])),
            "bodygroups": len(model.get("bodygroups", [])),
            "textures": len(textures),
        })

    importer = args.importer.read_text(encoding="utf-8")
    required_features = [
        "BlendTreeType.Simple1D",
        "AnimatorController",
        "CSMGoldSrcPlayerModelData",
        "CreateAttachments(",
        "CreateHitboxes(",
        "CSMHitbox",
        "SetAnimationClipSettings",
        "RegisterBodygroupOption",
        "CSMGoldSrcSequenceEventBehaviour",
        "eventBehaviour.Initialize",
        "terminalTime",
        "CreateOrReplaceAsset",
        "AvatarBuilder.BuildGenericAvatar",
        "ValidateGeneratedPrefab",
        "animator.avatar = avatar",
        "renderer.rootBone = bones.FirstOrDefault(x => x.parent == rig)",
        "File.Copy(file, destination, true)",
        "texture_render_modes",
        "ToRuntimeTextureModes",
    ]
    for feature in required_features:
        if feature not in importer:
            fail(f"Unity importer is missing required feature: {feature}", failures)

    runtime_contracts = {
        "CSMGoldSrcPlayerModelData.cs": ["TextureRenderModes", "textureRenderModes", "Hitboxes", "Bodygroups"],
        "CSMGoldSrcPlayerModelInstance.cs": ["GetAttachment", "RegisterAttachment", "SetBodygroup"],
        "CSMGoldSrcPlayerAnimationDriver.cs": ["PlaySequence", "ResumeLocomotion", "DispatchGoldSrcAnimationEvent", "BindMovementController", "SetBlendXR", "CSM_BlendXR"],
        "CSMGoldSrcSequenceEventBehaviour.cs": ["OnStateEnter", "OnStateUpdate", "DispatchGoldSrcAnimationEvent", "CSMGoldSrcViewModelAnimator"],
        "CSMGoldSrcBoneController.cs": ["SetController", "Register"],
        "CSMPlayerModelPresenter.cs": ["SetModel", "MountThirdPersonWeapon", "SetBodygroup"],
        "CSMPlayerModelLifecycle.cs": ["OnDied", "OnRespawned", "death1", "SetAutomaticLocomotion"],
    }
    for file_name, features in runtime_contracts.items():
        path = args.runtime_player_dir / file_name
        if not path.is_file():
            fail(f"Missing player runtime integration file: {path}", failures)
            continue
        source = path.read_text(encoding="utf-8")
        for feature in features:
            if feature not in source:
                fail(f"{file_name} is missing runtime feature: {feature}", failures)

    viewmodel_importer = args.viewmodel_importer.read_text(encoding="utf-8") if args.viewmodel_importer.is_file() else ""
    if not viewmodel_importer:
        fail(f"Missing friend weapon viewmodel importer: {args.viewmodel_importer}", failures)
    for feature in ["CSMGoldSrcWeaponViewModelData", "CSMGoldSrcSequenceEventBehaviour", "CreateAttachments(", "CreateSkinnedPart(", "__reference_idle", "model.warnings", "AvatarBuilder.BuildGenericAvatar", "ValidateGeneratedPrefab", "animator.avatar = avatar", "renderer.rootBone = bones.FirstOrDefault(x => x.parent == rig)"]:
        if feature not in viewmodel_importer:
            fail(f"Weapon viewmodel importer is missing feature: {feature}", failures)

    combat_contracts = {
        "CSMGoldSrcWeaponViewModelData.cs": ["TextureRenderModes", "BoneControllers", "Hitboxes", "Attachments"],
        "CSMGoldSrcViewModelAnimator.cs": ["PlayDraw", "PlayFire", "PlayReload", "PlayReloadFinished", "PlayReloadCancelled", "SetModeSuffix", "GetAttachment", "DispatchGoldSrcAnimationEvent"],
        "CSMWeaponViewModel.cs": ["PlayViewModelSequence", "SetViewModelModeSuffix", "GetViewModelAttachment", "GoldSrcAnimationEvent", "definition.ViewModelModeSuffix"],
        "CSMWeaponDefinition.cs": ["ViewModelModeSuffix", "viewModelModeSuffix"],
    }
    for file_name, features in combat_contracts.items():
        path = args.runtime_combat_dir / file_name
        if not path.is_file():
            fail(f"Missing weapon viewmodel runtime file: {path}", failures)
            continue
        source = path.read_text(encoding="utf-8")
        for feature in features:
            if feature not in source:
                fail(f"{file_name} is missing runtime feature: {feature}", failures)

    hitbox_path = Path("Assets/_Project/Scripts/Combat/CSMHitbox.cs")
    if not hitbox_path.is_file() or "Initialize(" not in hitbox_path.read_text(encoding="utf-8"):
        fail("CSMHitbox does not expose importer initialization.", failures)
    health_path = Path("Assets/_Project/Scripts/Combat/CSMHealthArmor.cs")
    if not health_path.is_file() or "Respawned?.Invoke(this)" not in health_path.read_text(encoding="utf-8"):
        fail("CSMHealthArmor does not publish respawn state for model animation.", failures)

    report = {
        "passed": not failures,
        "models": results,
        "unity_importer_source": str(args.importer),
        "scope": "manifest/source/importer contract validation; not Unity Editor compilation or visual/runtime validation",
        "failures": failures,
    }
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(report, indent=2))
    return 0 if not failures else 1


if __name__ == "__main__":
    raise SystemExit(main())

#!/usr/bin/env python3
"""Validate a local-only de_dust2 OBJ/MTL/TGA and GoldSrc collision package."""
from __future__ import annotations
import argparse, hashlib, json, struct
from pathlib import Path

def read_json(path):
    try:
        return json.loads(path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as exc:
        raise ValueError(f"Could not read JSON {path}: {exc}") from exc

def sha256(path):
    digest=hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda:stream.read(1024*1024),b""):
            digest.update(chunk)
    return digest.hexdigest()

def validate_package(analysis_path, texture_manifest_path, entity_manifest_path,
                     models_dir, textures_dir, collision_data_path, collision_manifest_path,
                     collision_validation_path, expected_sha256=None, output_path=None):
    analysis=read_json(analysis_path)
    texture_manifest=read_json(texture_manifest_path)
    entity_manifest=read_json(entity_manifest_path)
    source_hash=analysis.get("source",{}).get("sha256")
    texture_source_hash=texture_manifest.get("source_bsp",{}).get("sha256")
    if not source_hash or source_hash!=texture_source_hash:
        raise ValueError("BSP source SHA-256 differs between analysis and texture manifests")
    if expected_sha256 and source_hash.lower()!=expected_sha256.lower():
        raise ValueError(f"Unexpected BSP SHA-256: {source_hash}")
    model_records=entity_manifest.get("models") or []
    source_models=analysis.get("models") or []
    if len(model_records)!=len(source_models) or not model_records:
        raise ValueError("Exported model count does not match the BSP analysis")
    source_brush_entities=analysis.get("brush_model_entities") or []
    manifest_brush_entities=entity_manifest.get("brush_model_entities") or []
    if len(manifest_brush_entities)!=len(source_brush_entities):
        raise ValueError("Inline brush entity count differs from the BSP analysis")
    for source_entity, manifest_entity in zip(source_brush_entities,manifest_brush_entities):
        for field in ("entity_index","classname","model_index","targetname","target","origin","angles","angle","properties"):
            if manifest_entity.get(field)!=source_entity.get(field):
                raise ValueError(f"Inline brush entity {source_entity.get('entity_index')} field {field} differs from the source BSP analysis")
    source_bomb_targets=analysis.get("bomb_target_entities") or []
    manifest_bomb_targets=entity_manifest.get("bomb_target_entities") or []
    if len(manifest_bomb_targets)!=len(source_bomb_targets):
        raise ValueError("Bomb-target entity count differs from the BSP analysis")
    for source_entity, manifest_entity in zip(source_bomb_targets,manifest_bomb_targets):
        for field in ("entity_index","classname","model_index","targetname","target","properties"):
            if manifest_entity.get(field)!=source_entity.get(field):
                raise ValueError(f"Bomb-target entity {source_entity.get('entity_index')} field {field} differs from the source BSP analysis")
    total_vertices=0; total_faces=0; files=[]
    for record in model_records:
        index=record.get("model_index")
        if not isinstance(index,int) or index<0 or index>=len(source_models):
            raise ValueError(f"Invalid exported model index: {index}")
        source_model=source_models[index]
        if record.get("face_count")!=source_model.get("face_count"):
            raise ValueError(f"Model {index} face count differs from the BSP analysis")
        origin=record.get("goldsrc_origin")
        if not isinstance(origin,list) or len(origin)!=3 or any(abs(float(v))>1e-4 for v in origin):
            raise ValueError(f"Model {index} has a non-zero or invalid pivot; identity placement is not verified")
        obj=models_dir/f"model_{index:02d}.obj"
        mtl=models_dir/f"model_{index:02d}.mtl"
        if not obj.is_file() or not mtl.is_file():
            raise ValueError(f"Model {index} is missing its OBJ or MTL file")
        vertex_count=face_count=0
        for line in obj.read_text(encoding="utf-8",errors="strict").splitlines():
            if line.startswith("v "): vertex_count+=1
            elif line.startswith("f "): face_count+=1
        if vertex_count!=record.get("vertex_count") or face_count!=record.get("face_count"):
            raise ValueError(f"Model {index} OBJ counts do not match entity_manifest.json")
        total_vertices+=vertex_count; total_faces+=face_count
        files.extend((obj,mtl))
        for line in mtl.read_text(encoding="utf-8",errors="strict").splitlines():
            if line.startswith(("map_Kd ","map_d ")):
                reference=line.split(maxsplit=1)[1].strip().strip('"')
                texture_path=(mtl.parent/reference).resolve()
                if not texture_path.is_file():
                    raise ValueError(f"Missing MTL texture reference in {mtl.name}: {reference}")
    for entity in entity_manifest.get("brush_model_entities") or []:
        origin=entity.get("origin")
        if origin is not None and (not isinstance(origin,list) or len(origin)!=3 or any(abs(float(v))>1e-4 for v in origin)):
            raise ValueError(f"Brush entity {entity.get('entity_index')} has a non-zero/invalid origin")
        if entity.get("angles") not in (None,"") or entity.get("angle") not in (None,""):
            raise ValueError(f"Brush entity {entity.get('entity_index')} has an unresolved angle transform")
    source_summary=analysis.get("summary",{})
    if total_vertices!=source_summary.get("vertex_count") or total_faces!=source_summary.get("face_count"):
        raise ValueError("Total exported OBJ vertex/face counts differ from the source BSP")
    texture_records=texture_manifest.get("textures") or []
    if len(texture_records)!=texture_manifest.get("texture_count"):
        raise ValueError("Texture manifest count does not match its texture records")
    if texture_manifest.get("missing_external_texture_names"):
        raise ValueError("Some external BSP texture slots are missing from the supplied WAD files")
    if texture_manifest.get("external_texture_slot_count")!=texture_manifest.get("matched_external_texture_count"):
        raise ValueError("Not all external BSP texture slots were resolved")
    for record in texture_records:
        texture_path=textures_dir/record["file"]
        if not texture_path.is_file():
            raise ValueError(f"Missing extracted texture: {texture_path.name}")
        raw=texture_path.read_bytes()
        if len(raw)<18 or raw[2]!=2:
            raise ValueError(f"Invalid TGA texture header: {texture_path.name}")
        width,height=struct.unpack_from("<HH",raw,12)
        if (width,height)!=(record["width"],record["height"]):
            raise ValueError(f"TGA dimensions differ from texture manifest: {texture_path.name}")
        if record.get("masked") and raw[16]!=32:
            raise ValueError(f"Masked texture does not have an alpha channel: {texture_path.name}")
        files.append(texture_path)
    collision_data_path=Path(collision_data_path)
    collision_manifest_path=Path(collision_manifest_path)
    collision_manifest=read_json(collision_manifest_path)
    raw_collision=collision_data_path.read_bytes()
    if len(raw_collision)<56:
        raise ValueError("Collision binary is shorter than its header")
    magic,version,binary_hash,plane_count,clipnode_count,collision_model_count=struct.unpack_from("<8sI32sIII",raw_collision,0)
    if magic!=b"CSMDHUL1" or version!=1 or binary_hash.hex()!=source_hash:
        raise ValueError("Collision binary magic/version/source hash is invalid")
    expected_binary_size=56+plane_count*16+clipnode_count*12+collision_model_count*20
    if len(raw_collision)!=expected_binary_size:
        raise ValueError("Collision binary length does not match its declared record counts")
    manifest_models=collision_manifest.get("collision_models") or []
    if (collision_manifest.get("source_bsp",{}).get("sha256")!=source_hash or
        collision_manifest.get("plane_count")!=plane_count or
        collision_manifest.get("clipnode_count")!=clipnode_count or
        len(manifest_models)!=collision_model_count):
        raise ValueError("Collision manifest metadata differs from the binary")
    model_records_offset=56+plane_count*16+clipnode_count*12
    for i,record in enumerate(manifest_models):
        values=struct.unpack_from("<5i",raw_collision,model_records_offset+i*20)
        expected_values=(record.get("model_index"),record.get("standing_root"),record.get("crouched_root"),
                         record.get("entity_index"),record.get("flags"))
        if values!=expected_values:
            raise ValueError("Collision binary model roots differ from collision_hulls_manifest.json")
        source_model=analysis["models"][record["model_index"]]
        if values[1]!=source_model["headnodes"][1] or values[2]!=source_model["headnodes"][3]:
            raise ValueError("Collision binary player hull roots differ from the source BSP analysis")
    collision_validation_path=Path(collision_validation_path)
    collision_validation=read_json(collision_validation_path)
    if collision_validation.get("source_bsp_sha256")!=source_hash or collision_validation.get("spawn_count")!=40:
        raise ValueError("Collision spawn-validation report does not match the approved BSP or 40-spawn source")
    for hull_name in ("standing","crouched"):
        hull_report=collision_validation.get(hull_name,{})
        if hull_report.get("clear_spawns")!=40 or hull_report.get("floor_supported_spawns")!=40:
            raise ValueError("Collision spawn-validation report failed for the " + hull_name + " hull")
    files.extend((texture_manifest_path,entity_manifest_path,collision_data_path,collision_manifest_path,collision_validation_path))
    file_records=[]
    for path in sorted(set(p.resolve() for p in files),key=lambda p:p.as_posix().lower()):
        file_records.append({"path":path.name,"bytes":path.stat().st_size,"sha256":sha256(path)})
    report={
        "schema_version":1,"map":"de_dust2",
        "source_bsp":{"sha256":source_hash,"bsp_version":analysis.get("source",{}).get("bsp_version"),"bytes":analysis.get("source",{}).get("size_bytes")},
        "source_analysis":{"file":analysis_path.name,"sha256":sha256(analysis_path)},
        "verified_counts":{
            "bsp_models":len(model_records),"inline_brush_entities":len(entity_manifest.get("brush_model_entities") or []),
            "faces":total_faces,"vertices":total_vertices,"textures":len(texture_records),
            "embedded_textures":texture_manifest.get("embedded_texture_count"),
            "external_texture_slots":texture_manifest.get("external_texture_slot_count"),
            "matched_external_texture_slots":texture_manifest.get("matched_external_texture_count"),
            "missing_external_texture_names":texture_manifest.get("missing_external_texture_names",[]),
            "spawn_entities":len(entity_manifest.get("spawn_entities") or []),
            "bomb_target_entities":len(manifest_bomb_targets),
            "inline_entity_keyvalue_pairs":sum(len(entity.get("properties") or []) for entity in manifest_brush_entities),
            "trigger_only_breakables":sum(1 for entity in manifest_brush_entities
                if entity.get("classname")=="func_breakable" and any(
                    prop.get("key")=="spawnflags" and (int(prop.get("value","0")) & 1)!=0
                    for prop in entity.get("properties") or [])),
            "bomb_target_links":sum(1 for entity in manifest_bomb_targets if entity.get("target"))
        },
        "collision_hulls":{"plane_count":plane_count,"clipnode_count":clipnode_count,
                           "collision_model_count":collision_model_count,
                           "standing_hull":1,"crouched_hull":3},
        "spawn_validation":{"spawn_count":40,"standing_clear_and_supported":40,
                            "crouched_clear_and_supported":40},
        "coordinate_conversion":"Unity(x,y,z) = GoldSrc(x,z,y) * 0.0254",
        "brush_transform_policy":"Identity placement is accepted only after zero model pivots and absent entity origin/angle keys are verified.",
        "files":file_records,
        "limitations":["CSMPlayerController has source-level clipnode integration, but Unity Editor compilation and Play Mode movement validation have not been performed.","Imported inline entity keyvalues are preserved as metadata; target dispatch and entity-specific behavior are not yet implemented.","Local-only proprietary reference assets; do not redistribute without rights."]
    }
    if output_path:
        output_path.parent.mkdir(parents=True,exist_ok=True)
        output_path.write_text(json.dumps(report,indent=2),encoding="utf-8")
    return report

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--analysis",type=Path,required=True)
    parser.add_argument("--texture-manifest",type=Path,required=True)
    parser.add_argument("--entity-manifest",type=Path,required=True)
    parser.add_argument("--models-dir",type=Path,required=True)
    parser.add_argument("--textures-dir",type=Path,required=True)
    parser.add_argument("--collision-data",type=Path,required=True)
    parser.add_argument("--collision-manifest",type=Path,required=True)
    parser.add_argument("--collision-validation",type=Path,required=True)
    parser.add_argument("--expected-sha256")
    parser.add_argument("--output",type=Path,required=True)
    args=parser.parse_args()
    report=validate_package(args.analysis,args.texture_manifest,args.entity_manifest,
        args.models_dir,args.textures_dir,args.collision_data,args.collision_manifest,
        args.collision_validation,args.expected_sha256,args.output)
    print(json.dumps(report["verified_counts"],indent=2))

if __name__=="__main__": main()

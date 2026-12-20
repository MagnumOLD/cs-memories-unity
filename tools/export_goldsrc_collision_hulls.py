#!/usr/bin/env python3
"""Export source-hash-bound GoldSrc player collision clipnodes to a local binary asset."""
from __future__ import annotations
import argparse, hashlib, json, struct
from pathlib import Path

MAGIC=b"CSMDHUL1"
VERSION=1
SOLID_CLASSNAMES={"func_breakable"}

def export_collision_data(analysis_path, output_path, manifest_path, expected_sha256=None):
    analysis=json.loads(Path(analysis_path).read_text(encoding="utf-8"))
    source=analysis.get("source",{})
    digest=source.get("sha256","")
    if len(digest)!=64 or (expected_sha256 and digest.lower()!=expected_sha256.lower()):
        raise ValueError(f"Unexpected or missing BSP SHA-256: {digest}")
    planes=analysis.get("planes") or []
    clipnodes=analysis.get("clipnodes") or []
    models=analysis.get("models") or []
    if not planes or not clipnodes or not models:
        raise ValueError("BSP analysis is missing planes, clipnodes, or models")
    for i,node in enumerate(clipnodes):
        if len(node)<3 or node[0]<0 or node[0]>=len(planes):
            raise ValueError(f"Clipnode {i} has an invalid plane reference")
        for child in node[1:3]:
            if child>=len(clipnodes):
                raise ValueError(f"Clipnode {i} has an invalid child reference")
    for i,model in enumerate(models):
        if len(model.get("headnodes",[]))<4:
            raise ValueError(f"Model {i} has incomplete hull roots")
        origin=model.get("origin")
        if not isinstance(origin,list) or len(origin)!=3 or any(abs(float(v))>1e-4 for v in origin):
            raise ValueError(f"Model {i} has a non-zero or invalid pivot")
        for hull in (1,3):
            root=int(model["headnodes"][hull])
            if root<0 or root>=len(clipnodes):
                raise ValueError(f"Model {i} has an invalid player hull {hull} root: {root}")
    collision_models=[{"model_index":0,"entity_index":-1,"classname":"worldspawn","flags":1,
                       "standing_root":int(models[0]["headnodes"][1]),
                       "crouched_root":int(models[0]["headnodes"][3])}]
    for entity in analysis.get("brush_model_entities") or []:
        if entity.get("classname") not in SOLID_CLASSNAMES:
            continue
        origin=entity.get("origin")
        if origin is not None and (not isinstance(origin,list) or len(origin)!=3 or any(abs(float(v))>1e-4 for v in origin)):
            raise ValueError(f"Solid entity {entity.get('entity_index')} has a non-zero origin")
        if entity.get("angles") not in (None,"") or entity.get("angle") not in (None,""):
            raise ValueError(f"Solid entity {entity.get('entity_index')} has an unresolved angle")
        model_index=entity.get("model_index")
        if not isinstance(model_index,int) or model_index<=0 or model_index>=len(models):
            raise ValueError(f"Solid entity has invalid BSP model index: {model_index}")
        collision_models.append({"model_index":model_index,"entity_index":entity.get("entity_index"),
                                 "classname":entity["classname"],"flags":2,
                                 "standing_root":int(models[model_index]["headnodes"][1]),
                                 "crouched_root":int(models[model_index]["headnodes"][3])})
    output_path=Path(output_path); output_path.parent.mkdir(parents=True,exist_ok=True)
    with output_path.open("wb") as stream:
        stream.write(struct.pack("<8sI32sIII",MAGIC,VERSION,bytes.fromhex(digest),
                                 len(planes),len(clipnodes),len(collision_models)))
        for plane in planes:
            if len(plane)<4:
                raise ValueError("A BSP plane record is incomplete")
            stream.write(struct.pack("<4f",*(float(v) for v in plane[:4])))
        for node in clipnodes:
            stream.write(struct.pack("<3i",*(int(v) for v in node[:3])))
        for model in collision_models:
            index=model["model_index"]
            stream.write(struct.pack("<5i",index,int(models[index]["headnodes"][1]),
                                     int(models[index]["headnodes"][3]),
                                     int(model["entity_index"]),int(model["flags"])))
    manifest={
        "format":"CSMDHUL1 GoldSrc clipnode collision data","version":VERSION,
        "source_bsp":{"sha256":digest,"bsp_version":source.get("bsp_version"),"bytes":source.get("size_bytes")},
        "binary_file":output_path.name,"binary_bytes":output_path.stat().st_size,
        "plane_count":len(planes),"clipnode_count":len(clipnodes),
        "collision_models":collision_models,
        "player_hulls":{"standing":1,"crouched":3,"trace_epsilon_goldsrc_units":0.03125},
        "coordinate_conversion":"Unity(x,y,z) = GoldSrc(x,z,y) * 0.0254",
        "note":"World plus func_breakable BSP submodels only. Trigger and func_illusionary models are non-solid. Entity transforms must be resolved before use."
    }
    manifest_path=Path(manifest_path); manifest_path.parent.mkdir(parents=True,exist_ok=True)
    manifest_path.write_text(json.dumps(manifest,indent=2),encoding="utf-8")
    return manifest

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("analysis",type=Path); p.add_argument("--output",type=Path,required=True)
    p.add_argument("--manifest",type=Path,required=True); p.add_argument("--expected-sha256")
    a=p.parse_args()
    result=export_collision_data(a.analysis,a.output,a.manifest,a.expected_sha256)
    print(json.dumps({k:v for k,v in result.items() if k!="collision_models"}|{"collision_model_count":len(result["collision_models"])},indent=2))

if __name__=="__main__": main()

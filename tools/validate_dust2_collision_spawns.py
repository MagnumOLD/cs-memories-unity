#!/usr/bin/env python3
"""Validate standing/crouched GoldSrc hull traces at every de_dust2 player spawn."""
from __future__ import annotations
import argparse, json
from pathlib import Path
from goldsrc_hull_trace import SOLID, point_contents, trace_models

EXPECTED_SHA256="15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286"
CROUCH_CENTER_DROP=18.0
FLOOR_TRACE_DISTANCE=128.0

def validate_spawns(analysis_path, expected_sha256=EXPECTED_SHA256, output_path=None):
    analysis=json.loads(Path(analysis_path).read_text(encoding="utf-8"))
    digest=analysis.get("source",{}).get("sha256")
    if digest!=expected_sha256:
        raise ValueError(f"Unexpected de_dust2 BSP SHA-256: {digest}")
    planes=analysis["planes"]; clipnodes=analysis["clipnodes"]; models=analysis["models"]
    solid_models=[(0,int(models[0]["headnodes"][1]),int(models[0]["headnodes"][3]))]
    for entity in analysis.get("brush_model_entities",[]):
        if entity.get("classname")!="func_breakable":
            continue
        if entity.get("origin") is not None or entity.get("angles") not in (None,"") or entity.get("angle") not in (None,""):
            raise ValueError(f"func_breakable entity {entity.get('entity_index')} has an unresolved transform")
        model_index=int(entity["model_index"]); model=models[model_index]
        if any(abs(float(v))>1e-4 for v in model["origin"]):
            raise ValueError(f"func_breakable BSP model {model_index} has a non-zero pivot")
        solid_models.append((model_index,int(model["headnodes"][1]),int(model["headnodes"][3])))
    spawns=analysis.get("spawn_entities",[])
    if len(spawns)!=40 or any(s.get("origin") is None for s in spawns):
        raise ValueError(f"Expected 40 complete player spawns, got {len(spawns)}")
    records=[]
    for hull_name,hull_index,center_drop in (("standing",1,0.0),("crouched",3,CROUCH_CENTER_DROP)):
        clear_count=0; floor_count=0; max_gap=0.0
        for spawn in spawns:
            original=[float(v) for v in spawn["origin"]]
            center=[original[0],original[1],original[2]-center_drop]
            roots=[(model_index,standing if hull_index==1 else crouched)
                   for model_index,standing,crouched in solid_models]
            clear=all(point_contents(planes,clipnodes,root,center)!=SOLID for _,root in roots)
            if clear: clear_count+=1
            end=[center[0],center[1],center[2]-FLOOR_TRACE_DISTANCE]
            trace=trace_models(planes,clipnodes,roots,center,end)
            floor_hit=trace["fraction"]<1.0 and trace["plane_normal"][2]>0.7
            if floor_hit:
                floor_count+=1
                gap=center[2]-trace["endpos"][2]
                max_gap=max(max_gap,gap)
            records.append({
                "hull":hull_name,"entity_index":spawn["entity_index"],
                "origin_goldsrc":original,"trace_center_goldsrc":center,
                "clear":clear,"floor_hit":floor_hit,
                "floor_contact_gap_goldsrc":center[2]-trace["endpos"][2] if floor_hit else None,
                "hit_model_index":trace["hit_model_index"],
                "floor_normal_goldsrc":trace["plane_normal"] if floor_hit else None
            })
        if clear_count!=40 or floor_count!=40:
            raise ValueError(f"{hull_name} hull spawn validation failed: clear {clear_count}/40, floor hits {floor_count}/40")
    result={
        "source_bsp_sha256":digest,
        "collision_models":[{"model_index":i,"standing_root":s,"crouched_root":c} for i,s,c in solid_models],
        "spawn_count":len(spawns),
        "standing":{"clear_spawns":40,"floor_supported_spawns":40,"center_drop_goldsrc_units":0},
        "crouched":{"clear_spawns":40,"floor_supported_spawns":40,"center_drop_goldsrc_units":CROUCH_CENTER_DROP},
        "maximum_floor_contact_gap_goldsrc_units":max(r["floor_contact_gap_goldsrc"] for r in records if r["floor_contact_gap_goldsrc"] is not None),
        "trace_epsilon_goldsrc_units":0.03125,
        "records":records,
        "note":"Static clipnode reference validation only; not a Unity Play Mode movement test."
    }
    if output_path:
        Path(output_path).parent.mkdir(parents=True,exist_ok=True)
        Path(output_path).write_text(json.dumps(result,indent=2),encoding="utf-8")
    return result

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("analysis",type=Path);p.add_argument("--output",type=Path)
    p.add_argument("--expected-sha256",default=EXPECTED_SHA256)
    a=p.parse_args();r=validate_spawns(a.analysis,a.expected_sha256,a.output)
    print(json.dumps({k:v for k,v in r.items() if k!="records"},indent=2))

if __name__=="__main__":main()

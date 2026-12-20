#!/usr/bin/env python3
"""Analyze standing-player support on Dust2's inline func_breakable tops."""
from __future__ import annotations
import argparse, hashlib, json, re, struct
from pathlib import Path
from analyze_dust2_walkable_surfaces import EXPECTED_SHA256, lump, polygon_metrics, standing_hull_surface_support_gap

OFFSETS=((0,0),(15,0),(-15,0),(0,15),(0,-15),(15,15),(15,-15),(-15,15),(-15,-15))

def nine_position_support(center,normal,planes,clipnodes,root):
    nx,ny,nz=normal
    if nz<0.55:
        return {"supported":False,"supported_position_count":0,"sample_position_count":9,"support_gaps_gu":[None]*9}
    gaps=[]
    for dx,dy in OFFSETS:
        sample_z=center[2]-(nx*dx+ny*dy)/nz
        gaps.append(standing_hull_surface_support_gap(
            (center[0]+dx,center[1]+dy,sample_z),normal,planes,clipnodes,root))
    count=sum(gap is not None for gap in gaps)
    return {"supported":count==9,"supported_position_count":count,"sample_position_count":9,"support_gaps_gu":gaps}

def analyze(path:Path):
    raw=path.read_bytes()
    digest=hashlib.sha256(raw).hexdigest()
    if digest!=EXPECTED_SHA256: raise ValueError(f"BSP SHA-256 mismatch: {digest}")
    if len(raw)<124 or struct.unpack_from("<i",raw)[0]!=30: raise ValueError("Expected GoldSrc BSP v30")
    planes=list(struct.iter_unpack("<3ffi",lump(raw,1)))
    vertices=list(struct.iter_unpack("<3f",lump(raw,3)))
    faces=list(struct.iter_unpack("<Hhihh4Bi",lump(raw,7)))
    texinfo=list(struct.iter_unpack("<8fii",lump(raw,6)))
    edges=list(struct.iter_unpack("<2H",lump(raw,12)))
    surfedges=[x[0] for x in struct.iter_unpack("<i",lump(raw,13))]
    clips=list(struct.iter_unpack("<i2h",lump(raw,9)))
    models=list(struct.iter_unpack("<9f7i",lump(raw,14)))
    td=lump(raw,2); nt=struct.unpack_from("<i",td)[0]
    if nt<0 or 4+4*nt>len(td): raise ValueError("Invalid BSP texture table")
    textures=[]
    for i in range(nt):
        off=struct.unpack_from("<i",td,4+4*i)[0]
        if off<0: textures.append(None)
        elif off+16>len(td): raise ValueError(f"Invalid texture offset {i}")
        else: textures.append(td[off:off+16].split(b"\0",1)[0].decode("latin1"))
    entities=[]
    for block in re.findall(r"\{(.*?)\}",lump(raw,0).decode("latin1"),re.S):
        entities.append(dict(re.findall(r'"([^"]*)"\s*"([^"]*)"',block)))
    brush=[(i,e) for i,e in enumerate(entities) if e.get("model","").startswith("*")]
    breakables=[(i,e) for i,e in brush if e.get("classname")=="func_breakable"]
    if len(breakables)!=10: raise ValueError(f"Expected 10 func_breakable entities, found {len(breakables)}")
    zero_origins=all(tuple(models[int(e["model"][1:])][6:9])==(0.0,0.0,0.0) for _,e in brush)
    no_entity_transforms=all(not any(k in e for k in ("origin","angles","angle")) for _,e in brush)
    if not zero_origins or not no_entity_transforms:
        raise ValueError("Inline brush transforms changed; a transform-aware pass is required")
    records=[]
    for entity_index,e in breakables:
        mi=int(e["model"][1:])
        if mi<=0 or mi>=len(models): raise ValueError(f"Invalid inline model {mi}")
        m=models[mi]; root=m[10]; first,count=m[14],m[15]
        if root<0 or root>=len(clips) or first<0 or count<0 or first+count>len(faces):
            raise ValueError(f"Invalid collision root or face range for model {mi}")
        for fi in range(first,first+count):
            face=faces[fi]; pi,side,firstedge,nedges,ti=face[:5]
            if pi>=len(planes) or ti<0 or ti>=len(texinfo) or firstedge<0 or nedges<0 or firstedge+nedges>len(surfedges):
                raise ValueError(f"Invalid face references in inline model {mi}, face {fi}")
            polygon=[]
            for se in surfedges[firstedge:firstedge+nedges]:
                ei=abs(se)
                if ei>=len(edges): raise ValueError(f"Invalid edge in face {fi}")
                edge=edges[ei]; vi=edge[0] if se>=0 else edge[1]
                if vi>=len(vertices): raise ValueError(f"Invalid vertex in face {fi}")
                polygon.append(tuple(float(v) for v in vertices[vi]))
            metrics=polygon_metrics(polygon,planes[pi][:3],side)
            if metrics is None: continue
            normal,area,center=metrics
            if normal[2]<0.55 or area<16: continue
            gap=standing_hull_surface_support_gap(center,normal,planes,clips,root)
            footprint=nine_position_support(center,normal,planes,clips,root)
            tex=texinfo[ti][8]; texture=textures[tex] if 0<=tex<len(textures) else None
            records.append({
              "entity_index":entity_index,"model_index":mi,"face_index":fi,"texture":texture,
              "normal":[round(v,5) for v in normal],"area_sq_gu":round(area,2),
              "center_goldsrc_gu":[round(v,2) for v in center],
              "standing_hull_center_supported":gap is not None,"standing_hull_center_support_gap_gu":gap,
              "standing_hull_nine_position_supported":footprint["supported"],
              "nine_position_supported_count":footprint["supported_position_count"],
              "nine_position_sample_count":9,"nine_position_support_gaps_gu":footprint["support_gaps_gu"],
              "bounds_goldsrc_gu":{"min":[round(min(p[a] for p in polygon),2) for a in range(3)],
                                   "max":[round(max(p[a] for p in polygon),2) for a in range(3)]},
              "vertices_goldsrc_gu":[[round(v,2) for v in p] for p in polygon]})
    records.sort(key=lambda x:(x["model_index"],x["face_index"]))
    return {"schema_version":4,"map":"de_dust2","source_sha256":digest,
      "scope":"upward-facing surfaces on the ten inline func_breakable models; static source collision only",
      "transform_audit":{"inline_brush_entity_count":len(brush),"func_breakable_entity_count":len(breakables),
        "all_inline_model_origin_vectors_zero":zero_origins,"all_inline_entity_origin_angle_keys_absent":no_entity_transforms,
        "applied_entity_transform":"identity, verified from approved BSP source"},
      "method":{"surface_filter":"upward normal Z >= 0.55; area >= 16 GU^2",
        "center_support":"standing GoldSrc hull 1; center height above the face uses the hull support function for extents [-16,-16,-36] to [16,16,36], then checks for solid within 18 GU downward",
        "nine_position_support":"nine standing-hull center positions at center, axis offsets and diagonal offsets of 15 GU; each follows the face plane and hull-1 support height derived from its normal",
        "standing_hull1_extents_gu":{"mins":[-16,-16,-36],"maxs":[16,16,36]},
        "support_sampling_step_gu":1,"units":"GoldSrc units; 1 GU = 0.0254 metres"},
      "summary":{"upward_surface_faces":len(records),
        "standing_hull_center_supported_faces":sum(x["standing_hull_center_supported"] for x in records),
        "standing_hull_nine_position_supported_faces":sum(x["standing_hull_nine_position_supported"] for x in records)},
      "limitations":["Nine positions are discrete samples, not a continuous sweep over all possible player-center positions.",
        "Only func_breakable brushes are included; dynamic break state and trigger behavior are not simulated.",
        "This source-hull analysis is not a Unity runtime or live CS 1.6 traversal test."],"faces":records}

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("bsp",type=Path); parser.add_argument("-o","--output",type=Path,required=True)
    args=parser.parse_args(); result=analyze(args.bsp)
    args.output.parent.mkdir(parents=True,exist_ok=True)
    args.output.write_text(json.dumps(result,indent=2)+"\n",encoding="utf-8")
    print(json.dumps({"summary":result["summary"],"transform_audit":result["transform_audit"]},indent=2))
if __name__=="__main__": main()

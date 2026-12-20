#!/usr/bin/env python3
"""Run the reproducible local-only de_dust2 reference import pipeline.

The approved original BSP and extracted WAD textures remain local. This command
creates analysis JSON, source-measured lighting/material audit, OBJ/MTL models,
face lightmap atlas, face-aligned Unity mesh/UV2 package, and a deterministic pipeline manifest. It never writes original assets to Git.
"""
from __future__ import annotations
import argparse
import hashlib
import json
import subprocess
import sys
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
EXPECTED="15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286"

def sha(path):
    h=hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda:stream.read(1024*1024),b""): h.update(chunk)
    return h.hexdigest()

def run(args):
    print("+"," ".join(map(str,args)),flush=True)
    subprocess.run([sys.executable,*map(str,args)],check=True,cwd=ROOT)

def main():
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument("bsp",type=Path)
    ap.add_argument("--output",type=Path,required=True,help="Local-only output directory")
    ap.add_argument("--texture-dir",type=Path,help="Local extracted TGA texture directory")
    ap.add_argument("--route-reference",type=Path,default=ROOT/"Assets/_Project/Data/Maps/de_dust2_RouteReference.json",help="Source-hash-bound committed route reference")
    args=ap.parse_args()
    bsp=args.bsp.resolve(); out=args.output.resolve()
    if not bsp.is_file(): raise SystemExit(f"Missing BSP: {bsp}")
    actual=sha(bsp)
    if actual!=EXPECTED: raise SystemExit(f"Refusing unapproved BSP: SHA-256 {actual}")
    route_reference=args.route_reference.resolve()
    if not route_reference.is_file(): raise SystemExit(f"Missing route reference: {route_reference}")
    out.mkdir(parents=True,exist_ok=True)
    analysis=out/"de_dust2.analysis.json"
    lighting=out/"de_dust2_lighting_reference.json"
    models=out/"Models"
    run([ROOT/"tools/analyze_goldsrc_bsp.py",bsp,"--output",analysis,"--expected-sha256",EXPECTED])
    run([ROOT/"tools/analyze_goldsrc_bsp_lighting.py",bsp,"--output",lighting])
    export=[ROOT/"tools/export_goldsrc_bsp_obj.py",analysis,"--output-dir",models]
    if args.texture_dir: export += ["--texture-dir",args.texture_dir.resolve()]
    run(export)
    report=json.loads(lighting.read_text(encoding="utf-8"))
    if report["summary"]["invalid_light_ranges"]:
        raise SystemExit("Lighting audit found out-of-range face light samples; inspect report before import.")
    lightmaps=out/"Lightmaps"
    atlas_prefix=lightmaps/"lightmap_atlas"
    run([ROOT/"tools/build_goldsrc_lightmap_atlas.py",bsp,lighting,"--output-prefix",atlas_prefix])
    mesh_package=lightmaps/"models_mesh.json"
    run([ROOT/"tools/build_dust2_unity_mesh_package.py",analysis,atlas_prefix.with_suffix(".json"),"--output",mesh_package])
    clearance=out/"de_dust2_CorridorClearanceReference.schema2.json"
    run([ROOT/"tools/analyze_dust2_route_clearance.py",bsp,route_reference,"--output",clearance])
    decoded_atlas=lightmaps/"lightmap_atlas_decoded.rgb"
    decoded_metadata=lightmaps/"lightmap_atlas_decoded.json"
    run([ROOT/"tools/decode_goldsrc_lightmap.py",atlas_prefix.with_suffix(".rgb"),atlas_prefix.with_suffix(".json"),lighting,"--output",decoded_atlas,"--metadata",decoded_metadata])
    manifest={
        "schema_version":1,"map":"de_dust2","source_sha256":actual,
        "outputs":{str(p.relative_to(out)):sha(p) for p in (analysis,lighting,models/"entity_manifest.json",atlas_prefix.with_suffix(".rgb"),atlas_prefix.with_suffix(".json"),mesh_package,decoded_atlas,decoded_metadata,clearance)},
        "model_count":len(list(models.glob("model_*.obj"))),
        "route_clearance_schema":2,
        "route_clearance_output":clearance.name,
        "lighting_summary":report["summary"],
        "proprietary_source_policy":"All generated geometry, texture references and original-derived analysis are local-only; do not commit or redistribute.",
        "unity_status":"Source-bound mesh/UV2 package and decoded GoldSrc lightmap are prepared. Unity Editor import/scene build, compilation, visual review and Play Mode remain separate checks."
    }
    (out/"pipeline_manifest.json").write_text(json.dumps(manifest,indent=2),encoding="utf-8")
    print(json.dumps(manifest,indent=2))

if __name__=="__main__": main()

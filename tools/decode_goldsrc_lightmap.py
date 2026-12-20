#!/usr/bin/env python3
"""Decode raw GoldSrc RGB luxels using the pinned Xash3D renderer reference."""
from __future__ import annotations
import argparse, hashlib, json
from pathlib import Path
EXPECTED="15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286"
def decode(raw_path:Path, atlas_json:Path, lighting_json:Path, output:Path, metadata:Path,
           gamma:float=1.0, texture_gamma:float=2.2, style_scale:int=264, expected_sha:str|None=EXPECTED):
    atlas=json.loads(atlas_json.read_text()); lighting=json.loads(lighting_json.read_text()); digest=atlas.get("source_sha256")
    if not digest or digest!=lighting.get("source",{}).get("sha256") or (expected_sha and digest!=expected_sha): raise ValueError("BSP source hashes do not match the approved lightmap reference")
    info=atlas.get("atlas",{}); w=int(info.get("width",0)); h=int(info.get("height",0))
    if w<1 or h<1 or info.get("format")!="RGB24 raw": raise ValueError("Unsupported raw atlas format")
    styles={int(style) for face in lighting.get("faces",[]) if int(face.get("light_offset",-1))>=0 for style in face.get("styles",[])}
    if styles!={0}: raise ValueError(f"Only the verified static style 0 is supported; found {sorted(styles)}")
    if not (0.01<=gamma<=10 and 1.0<=texture_gamma<=15 and 1<=style_scale<=1024): raise ValueError("Gamma/style settings outside supported bounds")
    raw=raw_path.read_bytes()
    if len(raw)!=w*h*3: raise ValueError("Raw atlas byte count does not match dimensions")
    exponent=texture_gamma/gamma; lut=bytes(min(255,(int(255.0*pow(i/255.0,exponent))*style_scale)>>7) for i in range(256))
    decoded=bytes(lut[value] for value in raw)
    output.parent.mkdir(parents=True,exist_ok=True);metadata.parent.mkdir(parents=True,exist_ok=True);output.write_bytes(decoded)
    result={"schema_version":1,"map":"de_dust2","source_sha256":digest,"atlas":{"width":w,"height":h,"format":"RGB24 linear decoded RGB24"},
      "decode":{"gamma":gamma,"texture_gamma":texture_gamma,"gamma_exponent":exponent,"light_style_scale":style_scale,"light_styles":[0],"overbright":0,
        "source_renderer":"Xash3D R_BuildLightMap / BuildGammaTable; style 0 default 'm' = 264",
        "operation":"min((floor(255 * sample^(texture_gamma/gamma)) * style_scale) >> 7, 255)"},
      "raw_sha256":hashlib.sha256(raw).hexdigest(),"decoded_sha256":hashlib.sha256(decoded).hexdigest()}
    metadata.write_text(json.dumps(result,indent=2),encoding="utf-8");return result
def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument("raw",type=Path);p.add_argument("atlas_json",type=Path);p.add_argument("lighting_json",type=Path);p.add_argument("--output",type=Path,required=True);p.add_argument("--metadata",type=Path,required=True);p.add_argument("--gamma",type=float,default=1.0);p.add_argument("--texture-gamma",type=float,default=2.2);p.add_argument("--style-scale",type=int,default=264);p.add_argument("--allow-unpinned-source",action="store_true");a=p.parse_args()
    print(json.dumps(decode(a.raw,a.atlas_json,a.lighting_json,a.output,a.metadata,a.gamma,a.texture_gamma,a.style_scale,None if a.allow_unpinned_source else EXPECTED),indent=2))
if __name__=="__main__":main()

#!/usr/bin/env python3
"""Create local-only per-model Unity geometry with GoldSrc UV0 and source lightmap UV2."""
import argparse,json,re
from pathlib import Path
EXPECTED="15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286"
EXPECTED_MODELS=43
EXPECTED_FACES=5383
EXPECTED_LIT_FACES=4002
def safe(s): return re.sub(r"[^A-Za-z0-9_{}+!-]+","_",s or "missing_texture").strip("_") or "missing_texture"
def build(analysis_path,atlas_path,output_path,expected=EXPECTED):
 a=json.loads(Path(analysis_path).read_text()); l=json.loads(Path(atlas_path).read_text()); h=a.get("source",{}).get("sha256")
 if not h or h!=l.get("source_sha256"): raise ValueError("BSP analysis and lightmap atlas source hashes do not match")
 if expected and h.lower()!=expected.lower(): raise ValueError("BSP source SHA-256 does not match the approved de_dust2 reference")
 if l.get("map")!="de_dust2" or l.get("atlas",{}).get("format")!="RGB24 raw": raise ValueError("Unsupported lightmap atlas metadata")
 if expected and (len(a.get("models",[]))!=EXPECTED_MODELS or len(a.get("faces",[]))!=EXPECTED_FACES): raise ValueError("Pinned Dust2 BSP model or face totals do not match the approved source")
 if expected and l.get("summary",{}).get("source_lit_faces")!=EXPECTED_LIT_FACES: raise ValueError("Pinned Dust2 lightmap face total does not match the approved source")
 af={int(x["face"]):x for x in l["faces"]}; models=[]; total_lit=0; total_faces=0
 for model in a["models"]:
  mi=int(model["index"]); start=int(model["first_face"]); count=int(model["face_count"])
  source_faces=a["faces"][start:start+count]
  if len(source_faces)!=count or any(int(f["index"])!=start+i for i,f in enumerate(source_faces)):
   raise ValueError(f"Model {mi} face range is incomplete or unordered")
  out=[]
  for f in source_faces:
   fi=int(f["index"]); ti=a["texinfo"][int(f["texinfo_index"])]; tex=a["textures"][int(f["texture_index"])]
   w=max(1,int(tex.get("width") or 1)); ht=max(1,int(tex.get("height") or 1)); light=af.get(fi); ids=f["vertex_indices"]
   if light and len(light["uv2"])!=len(ids): raise ValueError(f"Face {fi} lightmap corner count does not match geometry")
   vs=[]; uv=[]; uv2=[]
   for ci in reversed(range(len(ids))):
    x,y,z=a["vertices_goldsrc"][int(ids[ci])]
    vs.append({"x":x*.0254,"y":z*.0254,"z":y*.0254})
    uv.append({"x":(x*ti[0]+y*ti[1]+z*ti[2]+ti[3])/w,"y":(x*ti[4]+y*ti[5]+z*ti[6]+ti[7])/ht})
    u,v=light["uv2"][ci] if light else (-1.,-1.); uv2.append({"x":u,"y":v})
   out.append({"face":fi,"material":safe(tex.get("name")),"vertices":vs,"uv0":uv,"uv2":uv2,"lightmapped":light is not None})
  lit=sum(1 for f in out if f["lightmapped"]); total_lit+=lit; total_faces+=len(out)
  models.append({"model_index":mi,"first_face":start,"face_count":count,"lightmapped_face_count":lit,"faces":out})
 p={"schema_version":2,"map":"de_dust2","source_sha256":h,"atlas_width":int(l["atlas"]["width"]),"atlas_height":int(l["atlas"]["height"]),
    "model_count":len(models),"total_face_count":total_faces,"total_lightmapped_face_count":total_lit,"models":models}
 Path(output_path).parent.mkdir(parents=True,exist_ok=True); Path(output_path).write_text(json.dumps(p,separators=(",",":")))
 return {"output":str(output_path),"model_count":len(models),"face_count":total_faces,"lightmapped_face_count":total_lit,"source_sha256":h}
def main():
 q=argparse.ArgumentParser(description=__doc__); q.add_argument("analysis"); q.add_argument("atlas_metadata"); q.add_argument("--output",required=True); q.add_argument("--allow-unpinned-source",action="store_true"); x=q.parse_args()
 print(json.dumps(build(x.analysis,x.atlas_metadata,x.output,None if x.allow_unpinned_source else EXPECTED),indent=2))
if __name__=="__main__": main()

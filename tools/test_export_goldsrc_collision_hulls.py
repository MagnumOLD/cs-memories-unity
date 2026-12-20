#!/usr/bin/env python3
"""Tests for source-bound GoldSrc clipnode binary export."""
import importlib.util,json,struct,tempfile,unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location("export_goldsrc_collision_hulls",ROOT/"tools"/"export_goldsrc_collision_hulls.py")
MODULE=importlib.util.module_from_spec(spec);spec.loader.exec_module(MODULE)

class CollisionExportTests(unittest.TestCase):
 def make_analysis(self):
  return {"source":{"sha256":"a"*64,"bsp_version":30,"size_bytes":100},
   "planes":[[0,0,1,0,2]],"clipnodes":[[0,-1,-2]],
   "models":[{"index":0,"origin":[0,0,0],"headnodes":[0,0,0,0]},
             {"index":1,"origin":[0,0,0],"headnodes":[0,0,0,0]}],
   "brush_model_entities":[{"entity_index":7,"classname":"func_breakable","model_index":1,"origin":None,"angles":None,"angle":None},
                           {"entity_index":8,"classname":"func_illusionary","model_index":1,"origin":None,"angles":None,"angle":None}]}
 def test_exports_world_and_solid_breakable_roots(self):
  with tempfile.TemporaryDirectory() as td:
   root=Path(td); source=root/"analysis.json";source.write_text(json.dumps(self.make_analysis()))
   out=root/"collision.bytes";manifest=root/"collision.json"
   result=MODULE.export_collision_data(source,out,manifest,"a"*64)
   raw=out.read_bytes(); magic,version,digest,pc,nc,mc=struct.unpack_from("<8sI32sIII",raw,0)
   self.assertEqual(magic,b"CSMDHUL1");self.assertEqual(version,1);self.assertEqual(digest.hex(),"a"*64)
   self.assertEqual((pc,nc,mc),(1,1,2))
   self.assertEqual([x["classname"] for x in result["collision_models"]],["worldspawn","func_breakable"])
   self.assertEqual(out.stat().st_size,56+16+12+2*20)
 def test_rejects_nonzero_pivot_or_entity_transform(self):
  with tempfile.TemporaryDirectory() as td:
   root=Path(td); data=self.make_analysis();data["models"][1]["origin"]=[1,0,0]
   source=root/"analysis.json";source.write_text(json.dumps(data))
   with self.assertRaisesRegex(ValueError,"non-zero or invalid pivot"):
    MODULE.export_collision_data(source,root/"collision.bytes",root/"collision.json")
   data=self.make_analysis();data["brush_model_entities"][0]["angle"]="90";source.write_text(json.dumps(data))
   with self.assertRaisesRegex(ValueError,"unresolved angle"):
    MODULE.export_collision_data(source,root/"collision.bytes",root/"collision.json")

if __name__=="__main__":unittest.main()

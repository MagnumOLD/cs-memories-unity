#!/usr/bin/env python3
"""Verify GoldSrc-to-OBJ material export keeps full diffuse and masked alpha semantics."""
import importlib.util,tempfile,unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location("goldsrc_obj",ROOT/"tools"/"export_goldsrc_bsp_obj.py")
M=importlib.util.module_from_spec(spec);spec.loader.exec_module(M)
class MaterialExportTests(unittest.TestCase):
 def report(self,name):
  return {"vertices_goldsrc":[[0,0,0],[64,0,0],[0,64,0]],
   "faces":[{"index":0,"texture_index":0,"texinfo_index":0,"vertex_indices":[0,1,2]}],
   "models":[{"index":0,"first_face":0,"face_count":1,"mins":[0,0,0],"maxs":[64,64,0],"origin":[0,0,0]}],
   "textures":[{"name":name,"width":64,"height":64}],
   "texinfo":[[1,0,0,0,0,1,0,0,0,0]]}
 def test_masked_texture_keeps_alpha_map_and_white_diffuse(self):
  with tempfile.TemporaryDirectory() as d:
   r=Path(d);tx=r/"Textures";tx.mkdir();(tx/"{FENCE.tga").write_bytes(b"tga")
   M.export_model_obj(self.report("{FENCE"),r/"model_00.obj",0,tx)
   mtl=(r/"model_00.mtl").read_text()
   self.assertIn("Kd 1.0 1.0 1.0",mtl);self.assertIn("Ka 0.0 0.0 0.0",mtl)
   self.assertIn("map_Kd ../Textures/{FENCE.tga",mtl);self.assertIn("map_d ../Textures/{FENCE.tga",mtl)
 def test_opaque_texture_has_no_alpha_map(self):
  with tempfile.TemporaryDirectory() as d:
   r=Path(d);tx=r/"Textures";tx.mkdir();(tx/"STONE.tga").write_bytes(b"tga")
   M.export_model_obj(self.report("STONE"),r/"model_00.obj",0,tx)
   mtl=(r/"model_00.mtl").read_text()
   self.assertIn("Kd 1.0 1.0 1.0",mtl);self.assertIn("map_Kd ../Textures/STONE.tga",mtl)
   self.assertNotIn("map_d",mtl)
if __name__=="__main__":unittest.main()

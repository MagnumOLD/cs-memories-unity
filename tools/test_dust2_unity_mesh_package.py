#!/usr/bin/env python3
import importlib.util,json,tempfile,unittest
from pathlib import Path
R=Path(__file__).resolve().parents[1]; S=importlib.util.spec_from_file_location("mesh_package",R/"tools/build_dust2_unity_mesh_package.py"); M=importlib.util.module_from_spec(S); S.loader.exec_module(M)
class Tests(unittest.TestCase):
 def test_corner_order_and_uv(self):
  with tempfile.TemporaryDirectory() as d:
   r=Path(d); a={"source":{"sha256":"a"*64},"vertices_goldsrc":[[0,0,0],[16,0,0],[16,16,0]],"texinfo":[[1,0,0,0,0,1,0,0,0,0]],"textures":[{"name":"STONE","width":64,"height":64}],"faces":[{"index":0,"texture_index":0,"texinfo_index":0,"vertex_indices":[0,1,2]}]}; l={"source_sha256":"a"*64,"map":"de_dust2","atlas":{"format":"RGB24 raw","width":64,"height":64},"faces":[{"face":0,"uv2":[[.1,.2],[.3,.4],[.5,.6]]}]}
   (r/"a").write_text(json.dumps(a)); (r/"l").write_text(json.dumps(l)); M.build(r/"a",r/"l",r/"o",None); f=json.loads((r/"o").read_text())["faces"][0]
   self.assertEqual([v["x"] for v in f["vertices"]],[.4064,.4064,0]); self.assertEqual([v["x"] for v in f["uv2"]],[.5,.3,.1]); self.assertTrue(f["lightmapped"])
 def test_hash_mismatch(self):
  with tempfile.TemporaryDirectory() as d:
   r=Path(d); (r/"a").write_text(json.dumps({"source":{"sha256":"a"*64}})); (r/"l").write_text(json.dumps({"source_sha256":"b"*64}))
   with self.assertRaisesRegex(ValueError,"hashes do not match"): M.build(r/"a",r/"l",r/"o",None)
if __name__=="__main__": unittest.main()

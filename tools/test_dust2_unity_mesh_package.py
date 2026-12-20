#!/usr/bin/env python3
import importlib.util,json,tempfile,unittest
from pathlib import Path
R=Path(__file__).resolve().parents[1]; S=importlib.util.spec_from_file_location("mesh_package",R/"tools/build_dust2_unity_mesh_package.py"); M=importlib.util.module_from_spec(S); S.loader.exec_module(M)
class Tests(unittest.TestCase):
 def test_per_model_face_corner_mapping(self):
  with tempfile.TemporaryDirectory() as d:
   r=Path(d); a={"source":{"sha256":"a"*64},"vertices_goldsrc":[[0,0,0],[16,0,0],[16,16,0]],"texinfo":[[1,0,0,0,0,1,0,0,0,0]],"textures":[{"name":"STONE","width":64,"height":64}],"faces":[{"index":0,"texture_index":0,"texinfo_index":0,"vertex_indices":[0,1,2]}],"models":[{"index":0,"first_face":0,"face_count":1}]}; l={"source_sha256":"a"*64,"map":"de_dust2","atlas":{"format":"RGB24 raw","width":64,"height":64},"faces":[{"face":0,"uv2":[[.1,.2],[.3,.4],[.5,.6]]}]}
   (r/"a").write_text(json.dumps(a));(r/"l").write_text(json.dumps(l));M.build(r/"a",r/"l",r/"o",None);p=json.loads((r/"o").read_text());f=p["models"][0]["faces"][0]
   self.assertEqual(p["schema_version"],3);self.assertEqual(p["model_count"],1);self.assertEqual(p["total_face_count"],1);self.assertEqual(p["total_special_face_count"],0);self.assertEqual(f["surface_flags"],0);self.assertEqual(f["source_texture_name"],"STONE");self.assertEqual([v["x"] for v in f["vertices"]],[.4064,.4064,0]);self.assertEqual([v["x"] for v in f["uv2"]],[.5,.3,.1])
 def test_excludes_non_world_faces_from_model_range(self):
  with tempfile.TemporaryDirectory() as d:
   r=Path(d);a={"source":{"sha256":"a"*64},"vertices_goldsrc":[[0,0,0],[16,0,0],[16,16,0]],"texinfo":[[1,0,0,0,0,1,0,0,0,0]],"textures":[{"name":"STONE","width":64,"height":64}],"faces":[{"index":0,"texture_index":0,"texinfo_index":0,"vertex_indices":[0,1,2]},{"index":1,"texture_index":0,"texinfo_index":0,"vertex_indices":[0,1,2]}],"models":[{"index":0,"first_face":0,"face_count":1},{"index":1,"first_face":1,"face_count":1}]};l={"source_sha256":"a"*64,"map":"de_dust2","atlas":{"format":"RGB24 raw","width":64,"height":64},"faces":[]}
   (r/"a").write_text(json.dumps(a));(r/"l").write_text(json.dumps(l));M.build(r/"a",r/"l",r/"o",None);p=json.loads((r/"o").read_text())
   self.assertEqual([len(x["faces"]) for x in p["models"]],[1,1]);self.assertEqual(p["models"][1]["faces"][0]["face"],1);self.assertEqual(p["models"][1]["faces"][0]["uv2"],[{"x":-1.,"y":-1.}]*3);self.assertEqual(p["total_special_face_count"],0)
 def test_preserves_goldsrc_tex_special_flag(self):
  with tempfile.TemporaryDirectory() as d:
   r=Path(d);a={"source":{"sha256":"a"*64},"vertices_goldsrc":[[0,0,0],[16,0,0],[16,16,0]],"texinfo":[[1,0,0,0,0,1,0,0,0,1]],"textures":[{"name":"SKY","width":64,"height":64}],"faces":[{"index":0,"texture_index":0,"texinfo_index":0,"vertex_indices":[0,1,2]}],"models":[{"index":0,"first_face":0,"face_count":1}]};l={"source_sha256":"a"*64,"map":"de_dust2","atlas":{"format":"RGB24 raw","width":64,"height":64},"faces":[]}
   (r/"a").write_text(json.dumps(a));(r/"l").write_text(json.dumps(l));M.build(r/"a",r/"l",r/"o",None);p=json.loads((r/"o").read_text())
   self.assertEqual(p["models"][0]["faces"][0]["surface_flags"],1);self.assertEqual(p["models"][0]["faces"][0]["source_texture_name"],"SKY");self.assertEqual(p["models"][0]["special_face_count"],1);self.assertEqual(p["total_special_face_count"],1)
 def test_rejects_duplicate_atlas_face_records(self):
  with tempfile.TemporaryDirectory() as d:
   r=Path(d); a={"source":{"sha256":"a"*64},"vertices_goldsrc":[[0,0,0],[16,0,0],[16,16,0]],"texinfo":[[1,0,0,0,0,1,0,0,0,0]],"textures":[{"name":"STONE","width":64,"height":64}],"faces":[{"index":0,"texture_index":0,"texinfo_index":0,"vertex_indices":[0,1,2]}],"models":[{"index":0,"first_face":0,"face_count":1}]}; f={"face":0,"uv2":[[.1,.2],[.3,.4],[.5,.6]]}; l={"source_sha256":"a"*64,"map":"de_dust2","atlas":{"format":"RGB24 raw","width":64,"height":64},"faces":[f,f]}
   (r/"a").write_text(json.dumps(a));(r/"l").write_text(json.dumps(l))
   with self.assertRaisesRegex(ValueError,"duplicate"):M.build(r/"a",r/"l",r/"o",None)
 def test_rejects_out_of_range_atlas_uv2(self):
  with tempfile.TemporaryDirectory() as d:
   r=Path(d); a={"source":{"sha256":"a"*64},"vertices_goldsrc":[[0,0,0],[16,0,0],[16,16,0]],"texinfo":[[1,0,0,0,0,1,0,0,0,0]],"textures":[{"name":"STONE","width":64,"height":64}],"faces":[{"index":0,"texture_index":0,"texinfo_index":0,"vertex_indices":[0,1,2]}],"models":[{"index":0,"first_face":0,"face_count":1}]}; l={"source_sha256":"a"*64,"map":"de_dust2","atlas":{"format":"RGB24 raw","width":64,"height":64},"faces":[{"face":0,"uv2":[[1.1,.2],[.3,.4],[.5,.6]]}]}
   (r/"a").write_text(json.dumps(a));(r/"l").write_text(json.dumps(l))
   with self.assertRaisesRegex(ValueError,"normalized atlas UV2"):M.build(r/"a",r/"l",r/"o",None)
 def test_rejects_source_mismatch(self):
  with tempfile.TemporaryDirectory() as d:
   r=Path(d);(r/"a").write_text(json.dumps({"source":{"sha256":"a"*64}}));(r/"l").write_text(json.dumps({"source_sha256":"b"*64}))
   with self.assertRaisesRegex(ValueError,"hashes do not match"):M.build(r/"a",r/"l",r/"o",None)
if __name__=="__main__":unittest.main()

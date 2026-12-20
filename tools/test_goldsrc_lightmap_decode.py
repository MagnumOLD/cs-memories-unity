#!/usr/bin/env python3
import importlib.util,json,tempfile,unittest,hashlib
from pathlib import Path
R=Path(__file__).resolve().parents[1];S=importlib.util.spec_from_file_location("decode",R/"tools/decode_goldsrc_lightmap.py");M=importlib.util.module_from_spec(S);S.loader.exec_module(M)
class Tests(unittest.TestCase):
 def test_gamma_style_decode_and_provenance(self):
  with tempfile.TemporaryDirectory() as d:
   r=Path(d);raw=bytes([0,64,128,192,255,32]);(r/"raw").write_bytes(raw);h="a"*64
   (r/"atlas.json").write_text(json.dumps({"source_sha256":h,"atlas":{"width":2,"height":1,"format":"RGB24 raw"}}))
   (r/"lighting.json").write_text(json.dumps({"source":{"sha256":h},"faces":[{"light_offset":0,"styles":[0]}]}))
   result=M.decode(r/"raw",r/"atlas.json",r/"lighting.json",r/"decoded",r/"decoded.json",expected_sha=None)
   lut=bytes(min(255,(int(255*pow(i/255,2.2))*264)>>7) for i in range(256))
   self.assertEqual((r/"decoded").read_bytes(),bytes(lut[x] for x in raw));self.assertEqual(result["decode"]["gamma_exponent"],2.2);self.assertEqual(result["decode"]["light_style_scale"],264)
   self.assertEqual(result["raw_sha256"],hashlib.sha256(raw).hexdigest())
 def test_rejects_nonzero_or_animated_lightstyles(self):
  with tempfile.TemporaryDirectory() as d:
   r=Path(d);(r/"raw").write_bytes(bytes(3));h="b"*64;(r/"atlas.json").write_text(json.dumps({"source_sha256":h,"atlas":{"width":1,"height":1,"format":"RGB24 raw"}}));(r/"lighting.json").write_text(json.dumps({"source":{"sha256":h},"faces":[{"light_offset":0,"styles":[0,1]}]}))
   with self.assertRaisesRegex(ValueError,"Only the verified static style 0"):M.decode(r/"raw",r/"atlas.json",r/"lighting.json",r/"out",r/"meta",expected_sha=None)
if __name__=="__main__":unittest.main()

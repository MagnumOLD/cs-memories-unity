#!/usr/bin/env python3
"""Synthetic tests for deterministic GoldSrc face-lightmap atlas export."""
import importlib.util
import json
import struct
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
spec = importlib.util.spec_from_file_location("atlas", ROOT / "tools/build_goldsrc_lightmap_atlas.py")
atlas = importlib.util.module_from_spec(spec)
spec.loader.exec_module(atlas)

def fixture():
    lumps = [b""] * 15
    lumps[0] = b'{ "classname" "worldspawn" "skyname" "des" }\0'
    lumps[3] = struct.pack("<9f", 0,0,0, 16,0,0, 16,16,0)
    lumps[6] = struct.pack("<8fii", 1,0,0,0, 0,1,0,0, 0,0)
    lumps[8] = bytes([10,20,30, 40,50,60, 70,80,90, 100,110,120])
    lumps[12] = struct.pack("<6H", 0,1,1,2,2,0)
    lumps[13] = struct.pack("<3i", 0,1,2)
    lumps[7] = struct.pack("<Hhihh4Bi", 0,0,0,3,0,0,255,255,255,0)
    offset = 124
    body = bytearray()
    entries = []
    for data in lumps:
        if data:
            entries.append((offset+len(body), len(data)))
            body.extend(data)
        else:
            entries.append((0,0))
    return struct.pack("<i",30) + b"".join(struct.pack("<ii",*x) for x in entries) + body

class AtlasTests(unittest.TestCase):
    def test_chart_samples_and_corner_uv2(self):
        with tempfile.TemporaryDirectory() as td:
            root = Path(td)
            bsp = root / "test.bsp"
            bsp.write_bytes(fixture())
            import hashlib
            digest = hashlib.sha256(bsp.read_bytes()).hexdigest()
            lighting = root / "lighting.json"
            lighting.write_text(json.dumps({
                "source":{"sha256":digest},
                "summary":{"invalid_light_ranges":0},
                "faces":[{
                    "face":0, "light_offset":0, "styles":[0],
                    "lightmap_size_luxels":[2,2],
                    "lightmap_mins_luxels":[0,0]
                }]
            }), encoding="utf-8")
            result = atlas.build(bsp, lighting, root / "atlas", expected_sha256=None)
            data = json.loads((root / "atlas.json").read_text())
            self.assertEqual(data["summary"]["source_lit_faces"],1)
            self.assertEqual(data["summary"]["unlit_faces"],0)
            self.assertEqual(len(data["faces"][0]["uv2"]),3)
            self.assertEqual(Path(result["atlas"]).stat().st_size,
                             result["width"]*result["height"]*3)
            pixels = Path(result["atlas"]).read_bytes()
            x,y,w,h = data["faces"][0]["atlas_rect"]
            start = (y*result["width"]+x)*3
            self.assertEqual(pixels[start:start+3],bytes([10,20,30]))
    def test_rejects_mismatched_audit_hash(self):
        with tempfile.TemporaryDirectory() as td:
            root=Path(td); bsp=root/"x.bsp"; bsp.write_bytes(fixture())
            audit=root/"a.json"
            audit.write_text(json.dumps({"source":{"sha256":"0"*64},"summary":{"invalid_light_ranges":0},"faces":[]}))
            with self.assertRaisesRegex(ValueError,"hashes do not match"):
                atlas.build(bsp,audit,root/"out",expected_sha256=None)

if __name__ == "__main__":
    unittest.main()

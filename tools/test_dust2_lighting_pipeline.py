#!/usr/bin/env python3
"""Synthetic tests for BSP face-lighting extent and sample-range analysis."""
import importlib.util
import struct
import tempfile
import unittest
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location("lighting","tools/analyze_goldsrc_bsp_lighting.py")
lighting=importlib.util.module_from_spec(spec); spec.loader.exec_module(lighting)

def fixture():
    lumps=[b""]*15
    lumps[0]=(b'{ "classname" "worldspawn" "skyname" "des" }\0')
    lumps[2]=struct.pack("<ii",1,8)+b"TEST\0"+b"\0"*11+struct.pack("<ii4i",64,64,0,0,0,0)
    lumps[3]=struct.pack("<9f",0,0,0, 16,0,0, 16,16,0)
    lumps[6]=struct.pack("<8fii",1,0,0,0, 0,1,0,0, 0,0)
    lumps[12]=struct.pack("<6H",0,1,1,2,2,0)
    lumps[13]=struct.pack("<3i",0,1,2)
    lumps[7]=struct.pack("<Hhihh4Bi",0,0,0,3,0,0,255,255,255,0)
    lumps[8]=bytes(12)
    offset=124; body=bytearray(); entries=[]
    for data in lumps:
        if data: entries.append((offset+len(body),len(data))); body.extend(data)
        else: entries.append((0,0))
    return struct.pack("<i",30)+b"".join(struct.pack("<ii",*x) for x in entries)+body

class LightingTests(unittest.TestCase):
    def test_face_extents_styles_and_rgb_sample_range(self):
        with tempfile.TemporaryDirectory() as td:
            p=Path(td)/"test.bsp"; p.write_bytes(fixture())
            result=lighting.analyze(p,expected_sha256=None)
        face=result["faces"][0]
        self.assertEqual(face["lightmap_size_luxels"],[2,2])
        self.assertEqual(face["styles"],[0])
        self.assertEqual(face["light_sample_bytes"],12)
        self.assertTrue(face["light_data_range_valid"])
        self.assertEqual(result["worldspawn_skyname"],"des")
        self.assertEqual(result["summary"]["invalid_light_ranges"],0)

    def test_rejects_bad_expected_hash(self):
        with tempfile.TemporaryDirectory() as td:
            p=Path(td)/"test.bsp"; p.write_bytes(fixture())
            with self.assertRaisesRegex(ValueError,"SHA-256 mismatch"):
                lighting.analyze(p,"0"*64)

if __name__=="__main__": unittest.main()

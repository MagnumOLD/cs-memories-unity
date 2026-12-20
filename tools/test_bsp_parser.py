#!/usr/bin/env python3
"""Synthetic GoldSrc BSP v30 parser tests; no proprietary map asset required."""
import importlib.util
import struct
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SPEC = importlib.util.spec_from_file_location("analyze_goldsrc_bsp", ROOT / "tools/analyze_goldsrc_bsp.py")
MODULE = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(MODULE)

def make_bsp():
    lumps = [b""] * 15
    lumps[0] = b'{ "classname" "worldspawn" }\0{ "classname" "info_player_start" "origin" "1 2 3" }\0'
    lumps[2] = struct.pack("<ii", 1, 8) + b"TEST\0" + b"\0" * 11 + struct.pack("<ii4i", 64, 64, 0, 0, 0, 0)
    lumps[3] = struct.pack("<9f", 0,0,0, 1,0,0, 0,1,0)
    lumps[6] = struct.pack("<8fii", 1,0,0,0, 0,1,0,0, 0,0)
    lumps[7] = struct.pack("<Hhihh4Bi", 0,0,0,3,0, 0,0,0,0, -1)
    lumps[12] = struct.pack("<6H", 0,1, 1,2, 2,0)
    lumps[13] = struct.pack("<3i", 0,1,2)
    lumps[14] = struct.pack("<9f4ii", 0,0,0, 1,1,0, 0,0,0, 0,0,0, 0,1)
    offset = 4 + 15 * 8
    entries = []
    body = bytearray()
    for data in lumps:
        if data:
            entries.append((offset + len(body), len(data)))
            body.extend(data)
        else:
            entries.append((0,0))
    header = struct.pack("<i", 30) + b"".join(struct.pack("<ii", *x) for x in entries)
    return header + body

class BspParserTests(unittest.TestCase):
    def test_extracts_face_geometry_and_spawn(self):
        with tempfile.TemporaryDirectory() as td:
            path = Path(td) / "fixture.bsp"
            path.write_bytes(make_bsp())
            result = MODULE.parse_bsp(path)
        self.assertEqual(result["summary"]["vertex_count"], 3)
        self.assertEqual(result["summary"]["face_count"], 1)
        self.assertEqual(result["summary"]["model_count"], 1)
        self.assertEqual(result["faces"][0]["vertex_indices"], [0,1,2])
        self.assertEqual(result["faces"][0]["texture"], "TEST")
        self.assertEqual(result["spawn_entities"][0]["origin"], [1.0,2.0,3.0])
        self.assertEqual(result["vertex_bounds_goldsrc"]["maxs"], [1.0,1.0,0.0])\n            from_export = __import__("export_goldsrc_bsp_obj")\n            obj = Path(td) / "fixture.obj"\n            exported = from_export.export_world_obj(result, obj)\n            self.assertEqual(exported["world_face_count"], 1)\n            self.assertIn("v 0.0000000 0.0000000 0.0000000", obj.read_text())\n            self.assertTrue(obj.with_suffix(".mtl").exists())

    def test_rejects_non_v30_file(self):
        with tempfile.TemporaryDirectory() as td:
            path = Path(td) / "bad.bsp"
            path.write_bytes(struct.pack("<i", 29) + bytes(120))
            with self.assertRaisesRegex(ValueError, "version"):
                MODULE.parse_bsp(path)

if __name__ == "__main__":
    unittest.main()

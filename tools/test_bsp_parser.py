#!/usr/bin/env python3
"""Synthetic GoldSrc BSP v30 parser and model exporter tests."""
import importlib.util
import json
import struct
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
TOOLS = ROOT / "tools"
def load(name, filename):
    spec = importlib.util.spec_from_file_location(name, TOOLS / filename)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module

MODULE = load("analyze_goldsrc_bsp", "analyze_goldsrc_bsp.py")
EXPORTER = load("export_goldsrc_bsp_obj", "export_goldsrc_bsp_obj.py")

def make_bsp():
    lumps = [b""] * 15
    lumps[0] = (b'{ "classname" "worldspawn" }\n'
                b'{ "classname" "info_player_start" "origin" "1 2 3" "angle" "90" }\n'
                b'{ "classname" "func_bomb_target" "model" "*1" "origin" "4 5 6" "target" "tgt_a" }\n'
                b'{ "classname" "func_breakable" "model" "*1" "health" "1" "material" "2" "spawnflags" "1" "targetname" "tgt_a" }\n'
                b'{ "classname" "func_illusionary" "model" "*1" "skin" "-16" }\0')
    lumps[2] = struct.pack("<ii", 1, 8) + b"TEST\0" + b"\0" * 11 + struct.pack("<ii4i", 64, 64, 0, 0, 0, 0)
    lumps[1] = struct.pack("<3ffi", 1,0,0,0,0)
    lumps[3] = struct.pack("<9f", 0,0,0, 1,0,0, 0,1,0)
    lumps[6] = struct.pack("<8fii", 1,0,0,0, 0,1,0,0, 0,0)
    lumps[7] = struct.pack("<Hhihh4Bi", 0,0,0,3,0, 0,0,0,0, -1)
    lumps[9] = struct.pack("<i2h", 0,-1,-2)
    lumps[10] = struct.pack("<i2h6h2H4B", -16, 0, -1, 0,0,0, 0,0,0, 0,0, 0,0,0,0)
    lumps[12] = struct.pack("<6H", 0,1, 1,2, 2,0)
    lumps[13] = struct.pack("<3i", 0,1,2)
    model = (0,0,0, 1,1,0, 0,0,0, 0,0,0,0, 0,0,1)
    lumps[14] = struct.pack("<9f7i", *model) * 2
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
    def test_extracts_entities_models_and_exports_all_geometry(self):
        with tempfile.TemporaryDirectory() as td:
            path = Path(td) / "fixture.bsp"
            path.write_bytes(make_bsp())
            result = MODULE.parse_bsp(path)
            output_dir = Path(td) / "models"
            texture_dir = Path(td) / "Textures"
            texture_dir.mkdir()
            (texture_dir / "TEST.tga").write_bytes(b"synthetic texture reference")
            exported = EXPORTER.export_all_models(result, output_dir, texture_dir)
            manifest = json.loads((output_dir / "entity_manifest.json").read_text())
            model_obj = (output_dir / "model_01.obj").read_text()
            world_mtl = (output_dir / "model_00.mtl").read_text()
            world_mtl_exists = (output_dir / "model_00.mtl").exists()
        self.assertEqual(result["summary"]["vertex_count"], 3)
        self.assertEqual(len(result["source"]["sha256"]), 64)
        self.assertEqual(EXPORTER.safe_name("{MASK}"), "{MASK}")
        self.assertEqual(EXPORTER.safe_name("+0WATER"), "+0WATER")
        self.assertEqual(result["summary"]["face_count"], 1)
        self.assertEqual(result["summary"]["model_count"], 2)
        self.assertEqual(result["models"][0]["headnodes"], [0,0,0,0])
        self.assertEqual(result["collision_hull_roots"][0]["root_clipnode"], 0)
        self.assertEqual(result["clipnodes"][0], [0,-1,-2])
        self.assertEqual(result["summary"]["leaf_count"], 1)
        self.assertEqual(result["leaf_contents_counts"], {"-16": 1})
        self.assertEqual(result["summary"]["ladder_brush_entity_count"], 1)
        self.assertEqual(result["ladder_brush_entities"][0]["classname"], "func_illusionary")
        self.assertIn({"key": "skin", "value": "-16"}, result["ladder_brush_entities"][0]["properties"])
        self.assertEqual(result["faces"][0]["vertex_indices"], [0,1,2])
        self.assertEqual(result["faces"][0]["texture"], "TEST")
        self.assertEqual(result["spawn_entities"][0]["origin"], [1.0,2.0,3.0])
        self.assertEqual(result["spawn_entities"][0]["angle"], "90")
        self.assertEqual(result["bomb_target_entities"][0]["model_index"], 1)
        self.assertEqual(result["bomb_target_entities"][0]["target"], "tgt_a")
        self.assertIn({"key": "target", "value": "tgt_a"}, result["bomb_target_entities"][0]["properties"])
        self.assertEqual(result["brush_model_entities"][0]["model_index"], 1)
        breakable = next(entity for entity in result["brush_model_entities"] if entity["classname"] == "func_breakable")
        self.assertIn({"key": "health", "value": "1"}, breakable["properties"])
        self.assertIn({"key": "material", "value": "2"}, breakable["properties"])
        self.assertIn({"key": "spawnflags", "value": "1"}, breakable["properties"])
        self.assertEqual(breakable["targetname"], "tgt_a")
        self.assertEqual(result["brush_model_entities"][0]["origin"], [4.0,5.0,6.0])
        self.assertEqual(exported["model_count"], 2)
        self.assertIn("f ", model_obj)
        self.assertEqual(manifest["brush_model_entities"][0]["model_index"], 1)
        self.assertEqual(manifest["spawn_entities"][0]["angle"], "90")
        self.assertEqual(manifest["bomb_target_entities"][0]["model_index"], 1)
        self.assertEqual(manifest["bomb_target_entities"][0]["target"], "tgt_a")
        self.assertEqual(len(manifest["brush_model_entities"][1]["properties"]), 6)
        self.assertTrue(world_mtl_exists)
        self.assertIn("map_Kd ../Textures/TEST.tga", world_mtl)

    def test_rejects_non_v30_file(self):
        with tempfile.TemporaryDirectory() as td:
            path = Path(td) / "bad.bsp"
            path.write_bytes(struct.pack("<i", 29) + bytes(120))
            with self.assertRaisesRegex(ValueError, "version"):
                MODULE.parse_bsp(path)
            path.write_bytes(make_bsp())
            with self.assertRaisesRegex(ValueError, "SHA-256 mismatch"):
                MODULE.parse_bsp(path, "0" * 64)

    def test_rejects_entity_with_invalid_inline_model_reference(self):
        with tempfile.TemporaryDirectory() as td:
            path = Path(td) / "fixture.bsp"
            data = make_bsp().replace(b'"*1"', b'"*9"')
            path.write_bytes(data)
            with self.assertRaisesRegex(ValueError, "missing brush model"):
                MODULE.parse_bsp(path)

if __name__ == "__main__":
    unittest.main()

#!/usr/bin/env python3
"""Synthetic tests for the local de_dust2 OBJ/MTL/TGA package validator."""
import importlib.util, json, struct, tempfile, unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location("validate_dust2_import_package",ROOT/"tools"/"validate_dust2_import_package.py")
MODULE=importlib.util.module_from_spec(spec); spec.loader.exec_module(MODULE)

class ImportPackageTests(unittest.TestCase):
    def make_package(self,root,with_texture=True):
        models=root/"Models"; textures=root/"Textures"; models.mkdir(); textures.mkdir()
        tga=bytearray(21); tga[2]=2; struct.pack_into("<HH",tga,12,1,1); tga[16]=24; tga[17]=0x20
        (textures/"TEST.tga").write_bytes(tga)
        (models/"model_00.obj").write_text("v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1/1 2/2 3/3\n")
        mtl="newmtl TEST\nmap_Kd ../Textures/TEST.tga\n" if with_texture else "newmtl TEST\nmap_Kd ../Textures/MISSING.tga\n"
        (models/"model_00.mtl").write_text(mtl)
        analysis={"source":{"sha256":"a"*64,"bsp_version":30,"size_bytes":100},"summary":{"vertex_count":3,"face_count":1},
                  "models":[{"index":0,"face_count":1,"headnodes":[0,0,0,0]}],"brush_model_entities":[]}
        texture_manifest={"source_bsp":{"sha256":"a"*64},"texture_count":1,"embedded_texture_count":1,
                           "external_texture_slot_count":0,"matched_external_texture_count":0,
                           "missing_external_texture_names":[],"textures":[{"name":"TEST","file":"TEST.tga","width":1,"height":1,"masked":False}]}
        entity_manifest={"models":[{"model_index":0,"face_count":1,"vertex_count":3,"goldsrc_origin":[0,0,0]}],
                         "brush_model_entities":[],"spawn_entities":[],"bomb_target_entities":[]}
        collision_data=root/"collision_hulls.bytes"; collision_manifest=root/"collision_hulls_manifest.json"
        collision_data.write_bytes(struct.pack("<8sI32sIII",b"CSMDHUL1",1,bytes.fromhex("a"*64),1,1,1)+
            struct.pack("<4f",0,0,1,0)+struct.pack("<3i",0,-1,-2)+struct.pack("<5i",0,0,0,-1,1))
        collision_manifest.write_text(json.dumps({"source_bsp":{"sha256":"a"*64},"plane_count":1,"clipnode_count":1,
            "collision_models":[{"model_index":0,"standing_root":0,"crouched_root":0,"entity_index":-1,"flags":1,"classname":"worldspawn"}]}))
        collision_validation=root/"collision_trace_validation.json"
        collision_validation.write_text(json.dumps({"source_bsp_sha256":"a"*64,"spawn_count":40,
            "standing":{"clear_spawns":40,"floor_supported_spawns":40},
            "crouched":{"clear_spawns":40,"floor_supported_spawns":40}}))
        a=root/"analysis.json"; t=root/"texture_manifest.json"; e=root/"entity_manifest.json"
        a.write_text(json.dumps(analysis)); t.write_text(json.dumps(texture_manifest)); e.write_text(json.dumps(entity_manifest))
        return a,t,e,models,textures,collision_data,collision_manifest,collision_validation
    def test_valid_package_and_file_hashes(self):
        with tempfile.TemporaryDirectory() as td:
            root=Path(td); a,t,e,m,tx,cd,cm,cv=self.make_package(root); out=root/"import_manifest.json"
            result=MODULE.validate_package(a,t,e,m,tx,cd,cm,cv,"a"*64,out)
            self.assertEqual(result["verified_counts"]["faces"],1)
            self.assertTrue(out.is_file())
            self.assertEqual(len(result["files"]),8)
    def test_rejects_missing_mtl_texture(self):
        with tempfile.TemporaryDirectory() as td:
            root=Path(td); a,t,e,m,tx,cd,cm,cv=self.make_package(root,False)
            with self.assertRaisesRegex(ValueError,"MTL texture reference"):
                MODULE.validate_package(a,t,e,m,tx,cd,cm,cv)
    def test_rejects_mismatched_inline_entity_keyvalues(self):
        with tempfile.TemporaryDirectory() as td:
            root=Path(td); a,t,e,m,tx,cd,cm,cv=self.make_package(root)
            analysis=json.loads(a.read_text())
            entity={"entity_index":7,"classname":"func_breakable","model_index":0,"origin":None,
                    "angles":None,"angle":None,"targetname":"tgt_a",
                    "properties":[{"key":"health","value":"1"},{"key":"spawnflags","value":"1"}]}
            analysis["brush_model_entities"]=[entity]
            a.write_text(json.dumps(analysis))
            manifest=json.loads(e.read_text()); manifest["brush_model_entities"]=[dict(entity)]
            manifest["brush_model_entities"][0]["properties"][0]["value"]="10"
            e.write_text(json.dumps(manifest))
            with self.assertRaisesRegex(ValueError,"properties differs from the source BSP analysis"):
                MODULE.validate_package(a,t,e,m,tx,cd,cm,cv)

    def test_rejects_nonzero_brush_transform(self):
        with tempfile.TemporaryDirectory() as td:
            root=Path(td); a,t,e,m,tx,cd,cm,cv=self.make_package(root)
            data=json.loads(e.read_text()); data["models"][0]["goldsrc_origin"]=[1,0,0]; e.write_text(json.dumps(data))
            with self.assertRaisesRegex(ValueError,"non-zero or invalid pivot"):
                MODULE.validate_package(a,t,e,m,tx,cd,cm,cv)

if __name__=="__main__": unittest.main()

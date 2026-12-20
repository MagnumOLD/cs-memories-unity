#!/usr/bin/env python3
"""Synthetic tests for local GoldSrc BSP/WAD3 texture extraction."""
import importlib.util, struct, tempfile, unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location("extract_goldsrc_textures",ROOT/"tools"/"extract_goldsrc_textures.py")
MODULE=importlib.util.module_from_spec(spec); spec.loader.exec_module(MODULE)

def make_miptex(name):
    w=h=8; offsets=(40,104,120,124)
    header=name.encode("ascii").ljust(16,b"\0")+struct.pack("<II4I",w,h,*offsets)
    mip0=bytes([0,1,2,255,4,5,6,7]*8); palette=bytearray()
    for i in range(256): palette.extend((i,(i+1)&255,(i+2)&255))
    return header+mip0+bytes(16)+bytes(4)+bytes([0])+struct.pack("<H",256)+palette

def make_external_header(name):
    return name.encode("ascii").ljust(16,b"\0")+struct.pack("<II4I",8,8,0,0,0,0)

def make_wad(name,texture):
    d=12+len(texture)
    return b"WAD3"+struct.pack("<ii",1,d)+texture+struct.pack("<iiiBB2x",12,len(texture),len(texture),0x43,0)+name.encode("ascii").ljust(16,b"\0")

def make_bsp(texture):
    lumps=[b""]*15; lumps[2]=struct.pack("<ii",1,8)+texture if texture else struct.pack("<i",0)
    offset=4+15*8; entries=[]; body=bytearray()
    for lump in lumps:
        if lump: entries.append((offset+len(body),len(lump))); body.extend(lump)
        else: entries.append((0,0))
    return struct.pack("<i",30)+b"".join(struct.pack("<ii",*e) for e in entries)+body

class TextureTests(unittest.TestCase):
    def test_texture_filenames_preserve_goldsrc_markers(self):
        self.assertEqual(MODULE.safe_name("{MASK}"),"{MASK}")
        self.assertEqual(MODULE.safe_name("+0WATER"),"+0WATER")
    def test_embedded_texture_tga(self):
        with tempfile.TemporaryDirectory() as td:
            root=Path(td); bsp=root/"x.bsp"; bsp.write_bytes(make_bsp(make_miptex("STONE")))
            result=MODULE.extract(bsp,[],root/"out",None); tga=(root/"out"/"STONE.tga").read_bytes()
            self.assertEqual(result["texture_count"],1); self.assertEqual(tga[2],2)
            self.assertEqual(struct.unpack_from("<HH",tga,12),(8,8)); self.assertEqual(tga[16],24)
            self.assertEqual(len(tga),18+8*8*3)
    def test_bsp_external_wad_slot_and_unused_wad_filter(self):
        with tempfile.TemporaryDirectory() as td:
            root=Path(td); bsp=root/"x.bsp"; bsp.write_bytes(make_bsp(make_external_header("EXTERNAL")))
            wad=root/"x.wad"; wad.write_bytes(make_wad("EXTERNAL",make_miptex("EXTERNAL")))
            unused=root/"unused.wad"; unused.write_bytes(make_wad("UNUSED",make_miptex("UNUSED")))
            result=MODULE.extract(bsp,[wad,unused],root/"out",None)
            self.assertEqual(result["external_texture_slot_count"],1)
            self.assertEqual(result["matched_external_texture_count"],1)
            self.assertEqual(result["missing_external_texture_names"],[])
            self.assertEqual(result["texture_count"],1)
            self.assertFalse((root/"out"/"UNUSED.tga").exists())
    def test_wad_masked_alpha(self):
        with tempfile.TemporaryDirectory() as td:
            root=Path(td); bsp=root/"x.bsp"; bsp.write_bytes(make_bsp(make_external_header("{MASK}")))
            wad=root/"x.wad"; wad.write_bytes(make_wad("{MASK}",make_miptex("{MASK}")))
            result=MODULE.extract(bsp,[wad],root/"out",None); tga=(root/"out"/"{MASK}.tga").read_bytes()
            self.assertEqual(result["texture_count"],1); self.assertEqual(tga[16],32); self.assertEqual(tga[17],0x28)
            self.assertEqual(tga[18+3*4+3],0); self.assertEqual(tga[18+1*4+3],255)
    def test_rejects_bad_wad_and_bsp_hash(self):
        with tempfile.TemporaryDirectory() as td:
            root=Path(td); bad=root/"bad.wad"; bad.write_bytes(b"NOPE"+bytes(20))
            with self.assertRaisesRegex(ValueError,"WAD3"): MODULE.read_wad3(bad)
            bsp=root/"x.bsp"; bsp.write_bytes(make_bsp(b""))
            with self.assertRaisesRegex(ValueError,"SHA-256 mismatch"): MODULE.read_bsp_textures(bsp,"0"*64)

if __name__=="__main__": unittest.main()

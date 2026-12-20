#!/usr/bin/env python3
"""Extract only BSP-referenced GoldSrc v30/WAD3 textures to local TGA files."""
from __future__ import annotations
import argparse, hashlib, json, re, struct
from pathlib import Path
HEADER = 4 + 15 * 8

def safe_name(name):
    return re.sub(r"[^A-Za-z0-9_{}+!-]+", "_", name).strip("_") or "unnamed"

def decode_miptex(data, offset, limit, source):
    if offset < 0 or offset + 40 > limit:
        raise ValueError(f"{source}: miptex header outside data range")
    name = data[offset:offset+16].split(b"\0",1)[0].decode("latin-1",errors="replace")
    width,height = struct.unpack_from("<II",data,offset+16)
    mip = struct.unpack_from("<4I",data,offset+24)
    if not name or not width or not height or width>8192 or height>8192 or any(v==0 for v in mip):
        raise ValueError(f"{source}: invalid miptex header")
    mip_end = offset + mip[0] + width*height
    palette_pos = offset + mip[3] + max(1,width>>3)*max(1,height>>3)
    if mip_end>limit or palette_pos+2>limit:
        raise ValueError(f"{source}: truncated miptex")
    count, = struct.unpack_from("<H",data,palette_pos)
    palette_pos += 2
    if count<256 or palette_pos+count*3>limit:
        raise ValueError(f"{source}: invalid palette")
    palette=data[palette_pos:palette_pos+768]
    masked=name.startswith("{")
    pixels=bytearray()
    for index in data[offset+mip[0]:mip_end]:
        p=index*3
        pixels.extend(palette[p:p+3])
        if masked: pixels.append(0 if index==255 else 255)
    return {"name":name,"width":width,"height":height,"pixels":bytes(pixels),"masked":masked}

def write_tga(path, texture):
    w,h,alpha=texture["width"],texture["height"],texture["masked"]
    header=bytearray(18); header[2]=2
    struct.pack_into("<HH",header,12,w,h)
    header[16]=32 if alpha else 24; header[17]=0x28 if alpha else 0x20
    raw=texture["pixels"]; stride=4 if alpha else 3; bgr=bytearray()
    for i in range(0,len(raw),stride):
        bgr.extend((raw[i+2],raw[i+1],raw[i]))
        if alpha: bgr.append(raw[i+3])
    path.write_bytes(bytes(header)+bgr)

def read_bsp_textures(path, expected):
    raw=path.read_bytes(); digest=hashlib.sha256(raw).hexdigest()
    if expected and digest.lower()!=expected.lower():
        raise ValueError(f"BSP SHA-256 mismatch: expected {expected}, got {digest}")
    if len(raw)<HEADER: raise ValueError("BSP file is too short")
    version,=struct.unpack_from("<i",raw,0)
    if version!=30: raise ValueError(f"Expected GoldSrc BSP v30, got {version}")
    offset,length=struct.unpack_from("<ii",raw,4+2*8)
    if offset<HEADER or length<4 or offset+length>len(raw): raise ValueError("Invalid BSP texture lump")
    lump=raw[offset:offset+length]; count,=struct.unpack_from("<i",lump,0)
    if count<0 or count>65536 or 4+count*4>len(lump): raise ValueError("Invalid BSP miptexture count")
    embedded=[]; external_names=set()
    for i in range(count):
        rel,=struct.unpack_from("<i",lump,4+i*4)
        if rel==-1: continue
        if rel<0 or rel+40>len(lump): raise ValueError(f"Invalid BSP miptexture offset at {i}")
        mip_offsets=struct.unpack_from("<4I",lump,rel+24)
        if mip_offsets[0]==0:
            name=lump[rel:rel+16].split(b"\0",1)[0].decode("latin-1",errors="replace")
            if name: external_names.add(name.lower())
            continue
        embedded.append(decode_miptex(lump,rel,len(lump),f"BSP texture {i}"))
    return digest,embedded,external_names

def read_wad3(path):
    raw=path.read_bytes()
    if len(raw)<12 or raw[:4]!=b"WAD3": raise ValueError(f"{path}: expected WAD3 header")
    count,dirpos=struct.unpack_from("<ii",raw,4)
    if count<0 or count>100000 or dirpos<12 or dirpos+count*32>len(raw):
        raise ValueError(f"{path}: invalid WAD3 directory")
    textures=[]
    for i in range(count):
        pos=dirpos+i*32
        filepos,disk,logical,kind,compression=struct.unpack_from("<iiiBB",raw,pos)
        name=raw[pos+16:pos+32].split(b"\0",1)[0].decode("latin-1",errors="replace")
        if kind!=0x43 or compression!=0: continue
        if filepos<0 or disk<40 or filepos+disk>len(raw) or logical>disk:
            raise ValueError(f"{path}: invalid WAD entry {i} ({name})")
        texture=decode_miptex(raw,filepos,filepos+disk,f"{path.name}:{name}")
        if texture["name"].lower()!=name.lower(): raise ValueError(f"{path}: miptex name mismatch: {name}")
        textures.append(texture)
    return hashlib.sha256(raw).hexdigest(),textures

def extract(bsp_path,wads,output,expected):
    bsp_hash,embedded,external_names=read_bsp_textures(bsp_path,expected)
    resolved={}; sources={}; wad_info=[]
    for texture in embedded:
        key=texture["name"].lower()
        resolved.setdefault(key,texture); sources.setdefault(key,"BSP")
    for path in wads:
        digest,textures=read_wad3(path)
        matched=0
        for texture in textures:
            key=texture["name"].lower()
            if key not in external_names: continue
            matched+=1; resolved.setdefault(key,texture); sources.setdefault(key,path.name)
        wad_info.append({"file":path.name,"sha256":digest,"texture_count":len(textures),"matched_external_count":matched})
    missing=sorted(k for k in external_names if k not in resolved)
    output.mkdir(parents=True,exist_ok=True); records=[]
    for key in sorted(resolved):
        texture=resolved[key]; filename=safe_name(texture["name"])+".tga"
        write_tga(output/filename,texture)
        records.append({"name":texture["name"],"file":filename,"width":texture["width"],
                        "height":texture["height"],"masked":texture["masked"],"source":sources[key]})
    manifest={"format":"GoldSrc BSP v30 / WAD3 miptex to TGA",
              "source_bsp":{"file":bsp_path.name,"sha256":bsp_hash},"wads":wad_info,
              "embedded_texture_count":len(embedded),"external_texture_slot_count":len(external_names),
              "matched_external_texture_count":len(external_names)-len(missing),
              "missing_external_texture_names":missing,"texture_count":len(records),"textures":records,
              "note":"Only BSP-referenced textures are exported. Local reference extraction only; verify rights before redistribution."}
    (output/"texture_manifest.json").write_text(json.dumps(manifest,indent=2),encoding="utf-8")
    return manifest

def main():
    p=argparse.ArgumentParser(description=__doc__); p.add_argument("bsp",type=Path)
    p.add_argument("--wad",type=Path,action="append",default=[])
    p.add_argument("-o","--output",type=Path,required=True); p.add_argument("--expected-sha256")
    a=p.parse_args(); result=extract(a.bsp,a.wad,a.output,a.expected_sha256)
    print(json.dumps({k:v for k,v in result.items() if k!="textures"},indent=2))

if __name__=="__main__": main()

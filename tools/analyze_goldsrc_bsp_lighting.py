#!/usr/bin/env python3
"""Source-grounded GoldSrc BSP v30 face-lighting and material-use audit.

Reads the original BSP without modifying it. Calculates classic 16-GU lightmap
extents from face vertices and texinfo vectors, checks style/sample ranges, and
records world lighting entities. It does not bake or reproduce Unity lighting.
"""
from __future__ import annotations
import argparse
import hashlib
import json
import math
import struct
from collections import Counter
from pathlib import Path

HEADER_SIZE = 4 + 15 * 8
EXPECTED_SHA256 = "15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286"

def analyze(path: Path, expected_sha256: str | None = EXPECTED_SHA256):
    raw = path.read_bytes()
    digest = hashlib.sha256(raw).hexdigest()
    if expected_sha256 and digest.lower() != expected_sha256.lower():
        raise ValueError(f"BSP SHA-256 mismatch: expected {expected_sha256}, got {digest}")
    if len(raw) < HEADER_SIZE or struct.unpack_from("<i", raw)[0] != 30:
        raise ValueError("Expected a complete GoldSrc BSP v30 file")
    lumps = {}
    for i, name in enumerate(("entities","planes","textures","vertices","visibility","nodes",
                             "texinfo","faces","lighting","clipnodes","leaves","marksurfaces",
                             "edges","surfedges","models")):
        offset, length = struct.unpack_from("<ii", raw, 4 + i * 8)
        if length < 0 or (length and (offset < HEADER_SIZE or offset + length > len(raw))):
            raise ValueError(f"Invalid {name} lump range")
        lumps[name] = raw[offset:offset+length] if length else b""
    vertices = [v for v in struct.iter_unpack("<3f", lumps["vertices"])]
    texinfos = list(struct.iter_unpack("<8fii", lumps["texinfo"]))
    edges = list(struct.iter_unpack("<2H", lumps["edges"]))
    surfedges = [v[0] for v in struct.iter_unpack("<i", lumps["surfedges"])]
    textures_blob = lumps["textures"]
    texture_names = []
    if textures_blob:
        count, = struct.unpack_from("<i", textures_blob)
        if count < 0 or 4 + count*4 > len(textures_blob):
            raise ValueError("Invalid texture directory")
        for i in range(count):
            off, = struct.unpack_from("<i", textures_blob, 4+i*4)
            if off == -1:
                texture_names.append(None)
            elif off < 0 or off+40 > len(textures_blob):
                raise ValueError(f"Invalid miptexture offset for texture {i}")
            else:
                name = textures_blob[off:off+16].split(b"\0",1)[0].decode("latin-1")
                w,h = struct.unpack_from("<ii", textures_blob, off+16)
                texture_names.append({"name":name,"width":w,"height":h})
    if len(lumps["faces"]) % 20:
        raise ValueError("Invalid face lump length")
    faces = list(struct.iter_unpack("<Hhihh4Bi", lumps["faces"]))
    lighting = lumps["lighting"]
    records = []
    texture_usage = Counter()
    styles_usage = Counter()
    invalid_samples = []
    total_samples = 0
    lit_faces = 0
    for face_index, face in enumerate(faces):
        plane, side, firstedge, edge_count, texinfo_index, *tail = face
        styles, lightofs = tail[:4], tail[4]
        if texinfo_index < 0 or texinfo_index >= len(texinfos):
            raise ValueError(f"Face {face_index} references invalid texinfo")
        ti = texinfos[texinfo_index]
        miptex = ti[8]
        if miptex < 0 or miptex >= len(texture_names):
            raise ValueError(f"Face {face_index} references invalid texture")
        if firstedge < 0 or edge_count < 3 or firstedge+edge_count > len(surfedges):
            raise ValueError(f"Face {face_index} has invalid surfedge range")
        polygon = []
        for se in surfedges[firstedge:firstedge+edge_count]:
            ei = abs(se)
            if ei >= len(edges):
                raise ValueError(f"Face {face_index} references invalid edge")
            vi = edges[ei][0 if se >= 0 else 1]
            if vi >= len(vertices):
                raise ValueError(f"Face {face_index} references invalid vertex")
            polygon.append(vertices[vi])
        s_values = [v[0]*ti[0]+v[1]*ti[1]+v[2]*ti[2]+ti[3] for v in polygon]
        t_values = [v[0]*ti[4]+v[1]*ti[5]+v[2]*ti[6]+ti[7] for v in polygon]
        smin, smax = math.floor(min(s_values)/16), math.ceil(max(s_values)/16)
        tmin, tmax = math.floor(min(t_values)/16), math.ceil(max(t_values)/16)
        luxels = max(1,smax-smin+1)*max(1,tmax-tmin+1)
        active_styles = [style for style in styles if style != 255]
        for style in active_styles:
            styles_usage[style] += 1
        sample_count = luxels * len(active_styles)
        byte_count = sample_count * 3
        valid = lightofs == -1
        if lightofs >= 0:
            valid = lightofs + byte_count <= len(lighting)
            total_samples += sample_count
            lit_faces += 1
            if not valid:
                invalid_samples.append({"face":face_index,"offset":lightofs,"required_bytes":byte_count})
        elif lightofs != -1:
            valid = False
        tex = texture_names[miptex]
        tex_name = tex["name"] if isinstance(tex,dict) else None
        texture_usage[tex_name or "<missing>"] += 1
        records.append({
            "face":face_index,"texture_index":miptex,"texture":tex_name,
            "texture_dimensions":[tex["width"],tex["height"]] if isinstance(tex,dict) else None,
            "texinfo_index":texinfo_index,"lightmap_mins_luxels":[smin,tmin],
            "lightmap_size_luxels":[max(1,smax-smin+1),max(1,tmax-tmin+1)],
            "styles":active_styles,"light_offset":lightofs,"light_sample_count":sample_count,
            "light_sample_bytes":byte_count,"light_data_range_valid":valid
        })
    entity_text = lumps["entities"].split(b"\0",1)[0].decode("latin-1",errors="replace")
    import re
    entities=[]
    for block in re.findall(r"\{([^{}]*)\}",entity_text,re.S):
        props=dict(re.findall(r'"([^"\\]+)"\s*"((?:\\.|[^"\\])*)"',block))
        if props.get("classname") in ("worldspawn","light","light_environment"):
            entities.append(props)
    worldspawn=next((e for e in entities if e.get("classname")=="worldspawn"),{})
    return {
        "schema_version":1,"map":"de_dust2","source":{"sha256":digest,"bsp_version":30,"size_bytes":len(raw)},
        "method":{"lightmap_luxel_size_gu":16,"sample_format":"RGB bytes","style_slots_per_face":4,
                  "note":"Extents are source-derived. Dynamic entities, radiosity recreation, Unity light baking and visual matching are not performed."},
        "summary":{"face_count":len(faces),"faces_with_light_data":lit_faces,
                   "faces_without_light_data":len(faces)-lit_faces,"lighting_lump_bytes":len(lighting),
                   "rgb_light_samples":total_samples,"invalid_light_ranges":len(invalid_samples),
                   "unique_textures_used":len(texture_usage),"unique_light_styles":len(styles_usage)},
        "texture_face_usage":[{"texture":k,"face_count":v} for k,v in sorted(texture_usage.items())],
        "light_style_face_usage":[{"style":k,"face_count":v} for k,v in sorted(styles_usage.items())],
        "world_lighting_entities":entities,"worldspawn_skyname":worldspawn.get("skyname"),
        "invalid_light_ranges":invalid_samples,"faces":records
    }

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("bsp",type=Path)
    parser.add_argument("-o","--output",type=Path)
    parser.add_argument("--allow-unpinned-source",action="store_true")
    args=parser.parse_args()
    result=analyze(args.bsp,None if args.allow_unpinned_source else EXPECTED_SHA256)
    output=args.output or args.bsp.with_name("de_dust2_lighting_reference.json")
    output.write_text(json.dumps(result,indent=2),encoding="utf-8")
    print(json.dumps({"output":str(output),**result["summary"],"skyname":result["worldspawn_skyname"]},indent=2))

if __name__=="__main__":
    main()

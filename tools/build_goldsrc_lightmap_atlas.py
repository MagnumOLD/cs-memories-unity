#!/usr/bin/env python3
"""Build a deterministic local-only atlas from GoldSrc BSP face light samples.

The output preserves one source lightmap chart per lit face. It does not modify
or redistribute the BSP and does not claim to be a Unity lightmap importer.
"""
from __future__ import annotations
import argparse
import hashlib
import json
import math
import struct
from pathlib import Path

EXPECTED_SHA256 = "15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286"
LUMP_NAMES = ("entities","planes","textures","vertices","visibility","nodes",
              "texinfo","faces","lighting","clipnodes","leaves","marksurfaces",
              "edges","surfedges","models")
HEADER_SIZE = 124

def read_lumps(raw: bytes):
    if len(raw) < HEADER_SIZE or struct.unpack_from("<i", raw)[0] != 30:
        raise ValueError("Expected GoldSrc BSP v30")
    result = {}
    for i, name in enumerate(LUMP_NAMES):
        offset, size = struct.unpack_from("<ii", raw, 4 + i * 8)
        if size < 0 or (size and (offset < HEADER_SIZE or offset + size > len(raw))):
            raise ValueError(f"Invalid {name} lump range")
        result[name] = raw[offset:offset+size] if size else b""
    return result

def next_power_of_two(value: int) -> int:
    return 1 << max(0, (value - 1).bit_length())

def pack_charts(charts, padding=1, max_width=4096):
    ordered = sorted(charts, key=lambda c: (-c["height"], -c["width"], c["face"]))
    area = sum((c["width"] + padding*2) * (c["height"] + padding*2) for c in ordered)
    width = max(64, next_power_of_two(math.ceil(math.sqrt(area))))
    while width <= max_width:
        x = y = row_height = 0
        placements = {}
        for chart in ordered:
            w, h = chart["width"] + padding*2, chart["height"] + padding*2
            if w > width:
                break
            if x + w > width:
                y += row_height
                x = 0
                row_height = 0
            placements[chart["face"]] = (x + padding, y + padding)
            x += w
            row_height = max(row_height, h)
        else:
            height = next_power_of_two(max(64, y + row_height))
            if height <= max_width:
                return width, height, placements
        width *= 2
    raise ValueError("Lightmap atlas exceeds the supported 4096x4096 size")

def build(bsp_path: Path, lighting_path: Path, output_prefix: Path,
          expected_sha256: str | None = EXPECTED_SHA256):
    raw = bsp_path.read_bytes()
    digest = hashlib.sha256(raw).hexdigest()
    if expected_sha256 and digest.lower() != expected_sha256.lower():
        raise ValueError(f"BSP SHA-256 mismatch: expected {expected_sha256}, got {digest}")
    report = json.loads(lighting_path.read_text(encoding="utf-8"))
    if report.get("source", {}).get("sha256") != digest:
        raise ValueError("Lighting audit and BSP source hashes do not match")
    if report.get("summary", {}).get("invalid_light_ranges") != 0:
        raise ValueError("Lighting audit contains invalid sample ranges")
    lumps = read_lumps(raw)
    lighting = lumps["lighting"]
    vertices = list(struct.iter_unpack("<3f", lumps["vertices"]))
    texinfos = list(struct.iter_unpack("<8fii", lumps["texinfo"]))
    edges = list(struct.iter_unpack("<2H", lumps["edges"]))
    surfedges = [v[0] for v in struct.iter_unpack("<i", lumps["surfedges"])]
    faces = list(struct.iter_unpack("<Hhihh4Bi", lumps["faces"]))
    audit_faces = report.get("faces", [])
    if len(faces) != len(audit_faces):
        raise ValueError("Lighting audit face count does not match BSP")
    charts = []
    corners_by_face = {}
    for index, (face, audit) in enumerate(zip(faces, audit_faces)):
        if audit.get("face") != index:
            raise ValueError(f"Lighting audit face order mismatch at {index}")
        if audit["light_offset"] < 0:
            continue
        if audit["styles"] != [0]:
            raise ValueError(f"Face {index} uses unsupported light styles {audit['styles']}")
        width, height = audit["lightmap_size_luxels"]
        offset = audit["light_offset"]
        byte_count = width * height * 3
        if offset < 0 or offset + byte_count > len(lighting):
            raise ValueError(f"Face {index} light samples exceed the lighting lump")
        _, _, first_edge, edge_count, texinfo_index, *_ = face
        if texinfo_index >= len(texinfos) or first_edge < 0 or first_edge + edge_count > len(surfedges):
            raise ValueError(f"Face {index} has invalid geometry references")
        ti = texinfos[texinfo_index]
        corners = []
        for surfedge in surfedges[first_edge:first_edge+edge_count]:
            edge_index = abs(surfedge)
            if edge_index >= len(edges):
                raise ValueError(f"Face {index} has invalid edge")
            vertex_index = edges[edge_index][0 if surfedge >= 0 else 1]
            if vertex_index >= len(vertices):
                raise ValueError(f"Face {index} has invalid vertex")
            px, py, pz = vertices[vertex_index]
            s = px*ti[0] + py*ti[1] + pz*ti[2] + ti[3]
            t = px*ti[4] + py*ti[5] + pz*ti[6] + ti[7]
            local_s = s / 16.0 - audit["lightmap_mins_luxels"][0]
            local_t = t / 16.0 - audit["lightmap_mins_luxels"][1]
            if local_s < -0.001 or local_t < -0.001 or local_s > width-1+0.001 or local_t > height-1+0.001:
                raise ValueError(f"Face {index} corner falls outside its lightmap chart")
            corners.append({"goldsrc_vertex_index": vertex_index,
                            "lightmap_local_luxel": [local_s, local_t]})
        charts.append({"face": index, "width": width, "height": height,
                       "source_offset": offset, "source_bytes": byte_count})
        corners_by_face[index] = corners

    atlas_width, atlas_height, placements = pack_charts(charts)
    atlas = bytearray(atlas_width * atlas_height * 3)
    face_records = []
    for chart in charts:
        face_index = chart["face"]
        x0, y0 = placements[face_index]
        w, h = chart["width"], chart["height"]
        source = lighting[chart["source_offset"]:chart["source_offset"] + chart["source_bytes"]]
        for y in range(h):
            for x in range(w):
                src = (y*w+x)*3
                dst = ((y0+y)*atlas_width + x0+x)*3
                atlas[dst:dst+3] = source[src:src+3]
        # One-luxel edge dilation prevents bilinear filtering from sampling neighbours.
        for y in range(y0-1, y0+h+1):
            sy = min(max(y, y0), y0+h-1)
            for x in range(x0-1, x0+w+1):
                if x0 <= x < x0+w and y0 <= y < y0+h:
                    continue
                sx = min(max(x, x0), x0+w-1)
                src = (sy*atlas_width + sx)*3
                dst = (y*atlas_width + x)*3
                atlas[dst:dst+3] = atlas[src:src+3]
        uv2 = []
        for corner in corners_by_face[face_index]:
            local_s, local_t = corner["lightmap_local_luxel"]
            uv2.append([
                (x0 + local_s + 0.5) / atlas_width,
                1.0 - (y0 + local_t + 0.5) / atlas_height
            ])
        face_records.append({
            "face": face_index,
            "atlas_rect": [x0, y0, w, h],
            "uv2_origin": "top-left atlas; UV2 V is flipped for Unity convention",
            "corners": corners_by_face[face_index],
            "uv2": uv2
        })

    output_prefix.parent.mkdir(parents=True, exist_ok=True)
    atlas_path = output_prefix.with_suffix(".rgb")
    metadata_path = output_prefix.with_suffix(".json")
    atlas_path.write_bytes(atlas)
    metadata = {
        "schema_version": 1,
        "map": "de_dust2",
        "source_sha256": digest,
        "atlas": {"width": atlas_width, "height": atlas_height,
                  "format": "RGB24 raw", "row_order": "top-to-bottom",
                  "padding_luxels": 1, "lightmap_luxel_size_gu": 16},
        "summary": {"source_lit_faces": len(charts),
                    "unlit_faces": len(faces)-len(charts),
                    "atlas_rgb_bytes": len(atlas),
                    "source_rgb_luxels": sum(c["width"]*c["height"] for c in charts)},
        "unity_integration": "UV2 corner data is exported per BSP face. A custom Unity mesh importer must preserve face-corner identity; this sidecar alone is not an applied Unity lightmap.",
        "faces": face_records
    }
    metadata_path.write_text(json.dumps(metadata, indent=2), encoding="utf-8")
    return {"atlas": str(atlas_path), "metadata": str(metadata_path),
            "width": atlas_width, "height": atlas_height,
            **metadata["summary"]}

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("bsp", type=Path)
    parser.add_argument("lighting_reference", type=Path)
    parser.add_argument("--output-prefix", type=Path, required=True)
    parser.add_argument("--allow-unpinned-source", action="store_true")
    args = parser.parse_args()
    print(json.dumps(build(args.bsp, args.lighting_reference, args.output_prefix,
                           None if args.allow_unpinned_source else EXPECTED_SHA256), indent=2))

if __name__ == "__main__":
    main()

#!/usr/bin/env python3
"""Read-only GoldSrc BSP v30 inspection and geometry extraction.

The tool never modifies the input BSP. It writes a JSON analysis file containing
original GoldSrc coordinates, face topology, texture names, model ranges, and
map entities. It intentionally does not claim that a map is Unity-ready.
"""
from __future__ import annotations
import argparse
import hashlib
import json
import math
import re
import struct
from pathlib import Path

BSP_VERSION = 30
LUMP_COUNT = 15
HEADER_SIZE = 4 + LUMP_COUNT * 8
LUMP_NAMES = (
    "entities", "planes", "textures", "vertices", "visibility", "nodes",
    "texinfo", "faces", "lighting", "clipnodes", "leaves", "marksurfaces",
    "edges", "surfedges", "models",
)

def unpack_records(data: bytes, fmt: str, label: str):
    size = struct.calcsize("<" + fmt)
    if len(data) % size:
        raise ValueError(f"{label} lump length {len(data)} is not divisible by record size {size}")
    return list(struct.iter_unpack("<" + fmt, data))

def parse_entities(data: bytes):
    text = data.split(b"\0", 1)[0].decode("latin-1", errors="replace")
    entities = []
    for block in re.findall(r"\{([^{}]*)\}", text, flags=re.S):
        pairs = re.findall(r'"([^"\\]+)"\s*"((?:\\.|[^"\\])*)"', block)
        entity = {key: value.replace(r'\"', '"').replace(r"\\", "\\") for key, value in pairs}
        if entity:
            entities.append(entity)
    return entities

def parse_textures(data: bytes):
    if not data:
        return []
    if len(data) < 4:
        raise ValueError("Texture lump is shorter than its count header")
    count, = struct.unpack_from("<i", data, 0)
    if count < 0 or count > 65536 or 4 + count * 4 > len(data):
        raise ValueError(f"Invalid miptexture count: {count}")
    result = []
    for index in range(count):
        offset, = struct.unpack_from("<i", data, 4 + index * 4)
        if offset == -1:
            result.append({"index": index, "name": None, "missing": True})
            continue
        if offset < 0 or offset + 40 > len(data):
            raise ValueError(f"Texture {index} has invalid miptex offset {offset}")
        raw_name = data[offset:offset + 16].split(b"\0", 1)[0]
        width, height = struct.unpack_from("<ii", data, offset + 16)
        result.append({
            "index": index,
            "name": raw_name.decode("latin-1", errors="replace"),
            "width": width,
            "height": height,
            "missing": False,
        })
    return result

def parse_bsp(path: Path, expected_sha256: str | None = None):
    raw = path.read_bytes()
    sha256 = hashlib.sha256(raw).hexdigest()
    if expected_sha256 is not None and sha256.lower() != expected_sha256.lower():
        raise ValueError(f"BSP SHA-256 mismatch: expected {expected_sha256}, got {sha256}")
    if len(raw) < HEADER_SIZE:
        raise ValueError("File is too short to contain a GoldSrc BSP header")
    version, = struct.unpack_from("<i", raw, 0)
    if version != BSP_VERSION:
        raise ValueError(f"Expected GoldSrc BSP version {BSP_VERSION}, got {version}")
    lumps = {}
    for i, name in enumerate(LUMP_NAMES):
        offset, length = struct.unpack_from("<ii", raw, 4 + i * 8)
        if offset < HEADER_SIZE or length < 0 or offset + length > len(raw):
            if length == 0 and offset == 0:
                lumps[name] = b""
                continue
            raise ValueError(f"Invalid {name} lump range: offset={offset}, length={length}")
        lumps[name] = raw[offset:offset + length]

    entities = parse_entities(lumps["entities"])
    vertices = [list(v) for v in unpack_records(lumps["vertices"], "3f", "vertices")]
    edges = [list(e) for e in unpack_records(lumps["edges"], "2H", "edges")]
    surfedges = [v[0] for v in unpack_records(lumps["surfedges"], "i", "surfedges")]
    planes = unpack_records(lumps["planes"], "3ffi", "planes")
    texinfo = unpack_records(lumps["texinfo"], "8fii", "texinfo")
    clipnodes = unpack_records(lumps["clipnodes"], "i2h", "clipnodes")
    leaves = unpack_records(lumps["leaves"], "i2h6h2H4B", "leaves")
    faces = unpack_records(lumps["faces"], "Hhihh4Bi", "faces")
    models = unpack_records(lumps["models"], "9f7i", "models")
    textures = parse_textures(lumps["textures"])

    output_faces = []
    for face_index, face in enumerate(faces):
        plane, side, first_edge, edge_count, texinfo_index = face[:5]
        if plane < 0 or plane >= len(planes):
            raise ValueError(f"Face {face_index} has invalid plane index {plane}")
        if edge_count < 3 or first_edge < 0 or first_edge + edge_count > len(surfedges):
            raise ValueError(f"Face {face_index} has invalid surfedge range")
        if texinfo_index < 0 or texinfo_index >= len(texinfo):
            raise ValueError(f"Face {face_index} has invalid texinfo index {texinfo_index}")
        polygon = []
        for surfedge in surfedges[first_edge:first_edge + edge_count]:
            edge_index = abs(surfedge)
            if edge_index >= len(edges):
                raise ValueError(f"Face {face_index} references missing edge {edge_index}")
            edge = edges[edge_index]
            vertex_index = edge[0] if surfedge >= 0 else edge[1]
            if vertex_index >= len(vertices):
                raise ValueError(f"Face {face_index} references missing vertex {vertex_index}")
            polygon.append(vertex_index)
        ti = texinfo[texinfo_index]
        miptex = ti[8]
        if miptex < 0 or miptex >= len(textures):
            raise ValueError(f"Texinfo {texinfo_index} has invalid miptexture index {miptex}")
        texture_name = textures[miptex]["name"]
        output_faces.append({
            "index": face_index,
            "plane_index": plane,
            "side": side,
            "texinfo_index": texinfo_index,
            "texture_index": miptex,
            "texture": texture_name,
            "vertex_indices": polygon,
            "polygon": [vertices[i] for i in polygon],
            "triangle_count": edge_count - 2,
        })

    output_models = []
    for i, model in enumerate(models):
        mins, maxs, origin = model[0:3], model[3:6], model[6:9]
        headnodes = list(model[9:13])
        first_face, face_count = model[14], model[15]
        if first_face < 0 or face_count < 0 or first_face + face_count > len(faces):
            raise ValueError(f"Model {i} has invalid face range")
        output_models.append({
            "index": i, "mins": mins, "maxs": maxs, "origin": origin,
            "headnodes": headnodes,
            "first_face": first_face, "face_count": face_count,
            "face_indices": list(range(first_face, first_face + face_count)),
        })

    for clipnode_index, clipnode in enumerate(clipnodes):
        plane_index, child_a, child_b = clipnode
        if plane_index < 0 or plane_index >= len(planes):
            raise ValueError(f"Clipnode {clipnode_index} has invalid plane index {plane_index}")
        for child in (child_a, child_b):
            if child >= 0 and child >= len(clipnodes):
                raise ValueError(f"Clipnode {clipnode_index} references missing child {child}")

    for model in output_models:
        for hull in (1, 2, 3):
            root = model["headnodes"][hull]
            if root >= 0 and root >= len(clipnodes):
                raise ValueError(f"Model {model['index']} hull {hull} references missing clipnode {root}")

    def vector(value):
        try:
            parts = [float(x) for x in value.split()]
            return parts if len(parts) == 3 and all(math.isfinite(x) for x in parts) else None
        except (ValueError, AttributeError):
            return None

    def keyvalues(entity):
        return [{"key": str(key), "value": str(value)} for key, value in entity.items()]

    spawns = []
    objectives = []
    brush_model_entities = []
    for entity_index, entity in enumerate(entities):
        classname = entity.get("classname", "")
        if classname in ("info_player_start", "info_player_deathmatch"):
            spawns.append({
                "entity_index": entity_index,
                "classname": classname,
                "origin": vector(entity.get("origin")),
                "angles": entity.get("angles"),
                "angle": entity.get("angle"),
                "targetname": entity.get("targetname"),
                "properties": keyvalues(entity),
            })
        model_match = re.fullmatch(r"\*(\d+)", entity.get("model", ""))
        if model_match:
            model_index = int(model_match.group(1))
            if model_index >= len(output_models):
                raise ValueError(f"Entity {entity_index} references missing brush model *{model_index}")
            brush_model_entities.append({
                "entity_index": entity_index,
                "classname": classname,
                "model_index": model_index,
                "origin": vector(entity.get("origin")),
                "angles": entity.get("angles"),
                "angle": entity.get("angle"),
                "targetname": entity.get("targetname"),
                "properties": keyvalues(entity),
            })
        if classname in ("func_bomb_target", "info_bomb_target"):
            objectives.append({
                "entity_index": entity_index,
                "classname": classname,
                "origin": vector(entity.get("origin")),
                "targetname": entity.get("targetname"),
                "model": entity.get("model"),
                "model_index": int(model_match.group(1)) if model_match else None,
                "target": entity.get("target"),
                "properties": keyvalues(entity),
            })

    leaf_contents_counts = {}
    for leaf in leaves:
        key = str(leaf[0])
        leaf_contents_counts[key] = leaf_contents_counts.get(key, 0) + 1

    def has_ladder_skin(entity):
        for prop in entity.get("properties", []):
            if prop.get("key") != "skin":
                continue
            try:
                return int(prop.get("value", "")) == -16
            except (TypeError, ValueError):
                return False
        return False

    ladder_brush_entities = [entity for entity in brush_model_entities if has_ladder_skin(entity)]

    bounds = None
    if vertices:
        bounds = {
            "mins": [min(v[a] for v in vertices) for a in range(3)],
            "maxs": [max(v[a] for v in vertices) for a in range(3)],
        }
    return {
        "source": {"filename": path.name, "size_bytes": len(raw), "bsp_version": version, "sha256": sha256},
        "lump_sizes": {name: len(data) for name, data in lumps.items()},
        "summary": {
            "entity_count": len(entities), "vertex_count": len(vertices),
            "edge_count": len(edges), "surfedge_count": len(surfedges),
            "face_count": len(faces), "model_count": len(models),
            "texture_count": len(textures), "spawn_entity_count": len(spawns),
            "bomb_target_entity_count": len(objectives), "leaf_count": len(leaves),
            "ladder_brush_entity_count": len(ladder_brush_entities),
        },
        "vertex_bounds_goldsrc": bounds,
        "vertices_goldsrc": vertices,
        "faces": output_faces,
        "models": output_models,
        "planes": [list(row) for row in planes],
        "clipnodes": [list(row) for row in clipnodes],
        "collision_hull_roots": [
            {"model_index": model["index"], "hull": hull, "root_clipnode": model["headnodes"][hull]}
            for model in output_models for hull in (1, 2, 3)
        ],
        "textures": textures,
        "leaf_contents_counts": leaf_contents_counts,
        "ladder_brush_entities": ladder_brush_entities,
        "texinfo": [list(row) for row in texinfo],
        "entities": entities,
        "spawn_entities": spawns,
        "bomb_target_entities": objectives,
        "brush_model_entities": brush_model_entities,
        "coordinate_note": "Coordinates are raw GoldSrc BSP coordinates. No axis transform or unit conversion has been applied.",
    }

def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("bsp", type=Path, help="Local original GoldSrc BSP v30 file")
    cli.add_argument("-o", "--output", type=Path, help="Output JSON path (default: <input>.analysis.json)")
    cli.add_argument("--expected-sha256", help="Reject the input unless its SHA-256 matches this value")
    args = cli.parse_args()
    result = parse_bsp(args.bsp, args.expected_sha256)
    output = args.output or args.bsp.with_suffix(".analysis.json")
    output.write_text(json.dumps(result, indent=2), encoding="utf-8")
    print(json.dumps({"output": str(output), **result["summary"], "bounds": result["vertex_bounds_goldsrc"]}, indent=2))

if __name__ == "__main__":
    main()

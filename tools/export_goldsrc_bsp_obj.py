#!/usr/bin/env python3
"""Export the GoldSrc BSP world model as a Unity-scale Wavefront OBJ.

Input is the JSON report produced by analyze_goldsrc_bsp.py. Coordinates are
converted from GoldSrc Z-up units to Unity Y-up metres (1 GU = 0.0254 m).
The handedness change is compensated by reversing polygon winding.
"""
import argparse
import json
import re
from pathlib import Path

SCALE = 0.0254

def safe_name(value):
    name = re.sub(r"[^A-Za-z0-9_]+", "_", value or "missing_texture").strip("_")
    return name or "missing_texture"

def export_world_obj(report, output):
    vertices = report["vertices_goldsrc"]
    faces = report["faces"]
    models = report["models"]
    textures = report["textures"]
    texinfo = report["texinfo"]
    if not models:
        raise ValueError("BSP has no models; cannot export world geometry")
    world = models[0]
    start, count = world["first_face"], world["face_count"]
    world_faces = [f for f in faces if start <= f["index"] < start + count]
    if not world_faces:
        raise ValueError("World model contains no faces")

    mtl_path = output.with_suffix(".mtl")
    material_names = {}
    for face in world_faces:
        texture_index = face["texture_index"]
        texture = textures[texture_index] if 0 <= texture_index < len(textures) else None
        name = texture.get("name") if texture else None
        material_names[face["index"]] = safe_name(name)

    with output.open("w", encoding="utf-8", newline="\n") as obj:
        obj.write("# Generated from GoldSrc BSP v30; original BSP is not modified.\n")
        obj.write(f"mtllib {mtl_path.name}\n")
        obj.write("o de_dust2_world\n")
        for x, y, z in vertices:
            obj.write(f"v {x*SCALE:.7f} {z*SCALE:.7f} {y*SCALE:.7f}\n")
        vt_index = 1
        for face in world_faces:
            ti_index = face["texinfo_index"]
            ti = texinfo[ti_index]
            texture_index = face["texture_index"]
            texture = textures[texture_index] if 0 <= texture_index < len(textures) else None
            width = max(1, texture.get("width", 1) if texture else 1)
            height = max(1, texture.get("height", 1) if texture else 1)
            obj.write(f"usemtl {material_names[face['index']]}\n")
            uv_indices = []
            for vertex_index in face["vertex_indices"]:
                x, y, z = vertices[vertex_index]
                s = (x*ti[0] + y*ti[1] + z*ti[2] + ti[3]) / width
                t = (x*ti[4] + y*ti[5] + z*ti[6] + ti[7]) / height
                obj.write(f"vt {s:.7f} {t:.7f}\n")
                uv_indices.append(vt_index)
                vt_index += 1
            polygon = list(zip(face["vertex_indices"], uv_indices))
            polygon.reverse()
            obj.write("f " + " ".join(f"{v+1}/{uv}" for v, uv in polygon) + "\n")

    with mtl_path.open("w", encoding="utf-8", newline="\n") as mtl:
        mtl.write("# Placeholder materials. Replace with project-owned textures.\n")
        for name in sorted(set(material_names.values())):
            mtl.write(f"newmtl {name}\nKd 0.8 0.8 0.8\nKa 0.2 0.2 0.2\n\n")
    return {"obj": str(output), "mtl": str(mtl_path), "world_face_count": len(world_faces),
            "vertex_count": len(vertices), "material_count": len(set(material_names.values()))}

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("analysis_json", type=Path)
    parser.add_argument("-o", "--output", type=Path)
    args = parser.parse_args()
    report = json.loads(args.analysis_json.read_text(encoding="utf-8"))
    output = args.output or args.analysis_json.with_suffix(".obj")
    print(json.dumps(export_world_obj(report, output), indent=2))

if __name__ == "__main__":
    main()

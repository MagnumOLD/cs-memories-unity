#!/usr/bin/env python3
"""Export every GoldSrc BSP model to Unity-scale OBJ plus an entity manifest.

GoldSrc coordinates are converted from Z-up units to Unity Y-up metres at
1 GU = 0.0254 m. The reflected axis conversion requires reversed face winding.
The original BSP is read-only and no original texture pixels are exported.
"""
import argparse
import json
import re
from pathlib import Path

SCALE = 0.0254

def safe_name(value):
    name = re.sub(r"[^A-Za-z0-9_{}+!-]+", "_", value or "missing_texture").strip("_")
    return name or "missing_texture"

def export_model_obj(report, output, model_index, texture_dir=None):
    vertices = report["vertices_goldsrc"]
    faces = report["faces"]
    models = report["models"]
    textures = report["textures"]
    texinfo = report["texinfo"]
    if model_index < 0 or model_index >= len(models):
        raise ValueError(f"Invalid BSP model index: {model_index}")
    model = models[model_index]
    start, count = model["first_face"], model["face_count"]
    model_faces = [f for f in faces if start <= f["index"] < start + count]
    if not model_faces:
        raise ValueError(f"BSP model {model_index} contains no faces")

    used_vertices = sorted({v for face in model_faces for v in face["vertex_indices"]})
    vertex_map = {old: new for new, old in enumerate(used_vertices, start=1)}
    material_names = {}
    for face in model_faces:
        texture_index = face["texture_index"]
        texture = textures[texture_index] if 0 <= texture_index < len(textures) else None
        material_names[face["index"]] = safe_name(texture.get("name") if texture else None)

    mtl_path = output.with_suffix(".mtl")
    with output.open("w", encoding="utf-8", newline="\n") as obj:
        obj.write("# Generated from GoldSrc BSP v30; original BSP is not modified.\n")
        obj.write(f"mtllib {mtl_path.name}\n")
        obj.write(f"o goldsrc_model_{model_index:02d}\n")
        for vertex_index in used_vertices:
            x, y, z = vertices[vertex_index]
            obj.write(f"v {x*SCALE:.7f} {z*SCALE:.7f} {y*SCALE:.7f}\n")
        vt_index = 1
        for face in model_faces:
            ti = texinfo[face["texinfo_index"]]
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
            polygon = [(vertex_map[v], uv) for v, uv in zip(face["vertex_indices"], uv_indices)]
            polygon.reverse()
            obj.write("f " + " ".join(f"{v}/{uv}" for v, uv in polygon) + "\n")

    material_textures = {}
    for face in model_faces:
        texture_index = face["texture_index"]
        texture = textures[texture_index] if 0 <= texture_index < len(textures) else None
        material_textures[material_names[face["index"]]] = texture

    with mtl_path.open("w", encoding="utf-8", newline="\n") as mtl:
        mtl.write("# Generated material slots; source texture pixels remain local-only.\n")
        for name in sorted(set(material_names.values())):
            texture = material_textures.get(name)
            texture_file = None
            if texture_dir is not None and texture is not None and texture.get("name"):
                candidate = texture_dir / (safe_name(texture["name"]) + ".tga")
                if candidate.is_file():
                    import os
                    texture_file = Path(os.path.relpath(candidate, output.parent)).as_posix()
            mtl.write(f"newmtl {name}\nKd 1.0 1.0 1.0\nKa 0.0 0.0 0.0\n")
            if texture_file:
                mtl.write(f"map_Kd {texture_file}\n")
                if texture.get("name", "").startswith("{"):
                    mtl.write(f"map_d {texture_file}\n")
            mtl.write("\n")
    return {
        "model_index": model_index,
        "obj": output.name,
        "mtl": mtl_path.name,
        "face_count": len(model_faces),
        "vertex_count": len(used_vertices),
        "material_count": len(set(material_names.values())),
        "goldsrc_bounds": {"mins": model["mins"], "maxs": model["maxs"]},
        "goldsrc_origin": model["origin"],
    }

def export_all_models(report, output_dir, texture_dir=None):
    output_dir.mkdir(parents=True, exist_ok=True)
    model_exports = []
    for model in report["models"]:
        index = model["index"]
        output = output_dir / f"model_{index:02d}.obj"
        model_exports.append(export_model_obj(report, output, index, texture_dir))
    manifest = {
        "coordinate_conversion": "Unity(x,y,z) = GoldSrc(x,z,y) * 0.0254",
        "models": model_exports,
        "texture_directory": str(texture_dir) if texture_dir is not None else None,
        "brush_model_entities": report.get("brush_model_entities", []),
        "spawn_entities": report.get("spawn_entities", []),
        "bomb_target_entities": report.get("bomb_target_entities", []),
        "entity_transform_note": (
            "Entity origins/angles and model origins are preserved as metadata. "
            "No pivot or runtime entity transform is applied by this exporter; "
            "moving/rotating brush entities require a verified GoldSrc pivot transform."
        ),
    }
    manifest_path = output_dir / "entity_manifest.json"
    manifest_path.write_text(json.dumps(manifest, indent=2), encoding="utf-8")
    return {"output_dir": str(output_dir), "model_count": len(model_exports),
            "total_faces": sum(x["face_count"] for x in model_exports),
            "manifest": str(manifest_path)}

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("analysis_json", type=Path)
    parser.add_argument("-o", "--output-dir", type=Path)
    parser.add_argument("--texture-dir", type=Path, help="Local directory containing extracted <texture>.tga files")
    args = parser.parse_args()
    report = json.loads(args.analysis_json.read_text(encoding="utf-8"))
    output_dir = args.output_dir or args.analysis_json.parent / (args.analysis_json.stem + "_models")
    print(json.dumps(export_all_models(report, output_dir, args.texture_dir), indent=2))

if __name__ == "__main__":
    main()

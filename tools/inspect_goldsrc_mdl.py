#!/usr/bin/env python3
"""Safely inventory GoldSrc Studio Model v10 files without modifying their source bytes."""
from __future__ import annotations
import argparse
import hashlib
import io
import json
from pathlib import Path
import struct
import wave
import zipfile

MAGIC = b"IDST"
VERSION = 10
HEADER_SIZE = 244
MAX_COUNT = 100_000

def _range(data: bytes, offset: int, size: int, label: str) -> bytes:
    if offset < 0 or size < 0 or offset > len(data) or size > len(data) - offset:
        raise ValueError(f"{label} range is outside the file (offset={offset}, size={size})")
    return data[offset:offset + size]

def _count(value: int, label: str) -> int:
    if value < 0 or value > MAX_COUNT:
        raise ValueError(f"Invalid {label} count: {value}")
    return value

def _cstring(raw: bytes) -> str:
    return raw.split(b"\0", 1)[0].decode("ascii", errors="replace")

def _i32(data: bytes, offset: int) -> int:
    return struct.unpack_from("<i", data, offset)[0]

def inspect_bytes(data: bytes, source_name: str = "model.mdl") -> dict:
    _range(data, 0, HEADER_SIZE, "Studio header")
    if data[:4] != MAGIC:
        raise ValueError("Not a GoldSrc Studio Model (expected IDST)")
    version = _i32(data, 4)
    if version != VERSION:
        raise ValueError(f"Unsupported Studio Model version {version}; expected {VERSION}")
    declared_length = _i32(data, 72)
    if declared_length < HEADER_SIZE or declared_length > len(data):
        raise ValueError(f"Invalid declared model length {declared_length} for {len(data)} bytes")

    # studiohdr_t: 26 consecutive integer count/offset fields begin at byte 140.
    values = struct.unpack_from("<26i", data, 140)
    names = (
        "bone_count", "bone_offset", "bone_controller_count", "bone_controller_offset",
        "hitbox_count", "hitbox_offset", "sequence_count", "sequence_offset",
        "sequence_group_count", "sequence_group_offset", "texture_count", "texture_offset",
        "texture_data_offset", "skin_reference_count", "skin_family_count", "skin_offset",
        "bodypart_count", "bodypart_offset", "attachment_count", "attachment_offset",
        "sound_table", "sound_offset", "sound_group_count", "sound_group_offset",
        "transition_count", "transition_offset",
    )
    header = dict(zip(names, values))
    for key in ("bone_count", "bone_controller_count", "hitbox_count", "sequence_count",
                "sequence_group_count", "texture_count", "skin_reference_count", "skin_family_count",
                "bodypart_count", "attachment_count", "sound_group_count", "transition_count"):
        _count(header[key], key)

    bones = []
    for i in range(header["bone_count"]):
        off = header["bone_offset"] + i * 112
        raw = _range(data, off, 112, f"bone {i}")
        name = _cstring(raw[:32])
        parent = struct.unpack_from("<i", raw, 32)[0]
        if parent < -1 or parent >= header["bone_count"]:
            raise ValueError(f"Bone {name!r} has invalid parent index {parent}")
        bones.append({"name": name, "parent": parent})

    sequences = []
    for i in range(header["sequence_count"]):
        off = header["sequence_offset"] + i * 176
        raw = _range(data, off, 176, f"sequence {i}")
        label = _cstring(raw[:32])
        fps = struct.unpack_from("<f", raw, 32)[0]
        flags, activity, weight, event_count, event_offset, frames = struct.unpack_from("<6i", raw, 36)
        blends = struct.unpack_from("<i", raw, 120)[0]
        sequence_group = struct.unpack_from("<i", raw, 156)[0]
        _count(event_count, f"sequence {i} event")
        _count(frames, f"sequence {i} frame")
        _count(blends, f"sequence {i} blend")
        if sequence_group < 0 or sequence_group >= max(1, header["sequence_group_count"]):
            raise ValueError(f"Sequence {label!r} references invalid sequence group {sequence_group}")
        sequences.append({
            "name": label, "fps": fps, "flags": flags, "activity": activity,
            "activity_weight": weight, "frame_count": frames, "event_count": event_count,
            "sequence_group": sequence_group, "blend_count": blends,
        })
        if event_count:
            _range(data, event_offset, event_count * 76, f"sequence {i} events")

    if header["skin_reference_count"] and header["skin_family_count"]:
        skin_bytes = header["skin_reference_count"] * header["skin_family_count"] * 2
        skin_data = _range(data, header["skin_offset"], skin_bytes, "skin family table")
        skin_indices = struct.unpack("<" + "h" * (skin_bytes // 2), skin_data)
        for skin_index in skin_indices:
            if skin_index < 0 or skin_index >= header["texture_count"]:
                raise ValueError(f"Skin family references invalid texture index {skin_index}")

    textures = []
    for i in range(header["texture_count"]):
        off = header["texture_offset"] + i * 80
        raw = _range(data, off, 80, f"texture {i}")
        name = _cstring(raw[:64])
        flags, width, height, pixel_offset = struct.unpack_from("<4i", raw, 64)
        if width < 0 or height < 0:
            raise ValueError(f"Texture {name!r} has negative dimensions")
        if pixel_offset:
            pixel_bytes = width * height
            _range(data, pixel_offset, pixel_bytes, f"texture {name!r} pixels")
        textures.append({"name": name, "flags": flags, "width": width,
                         "height": height, "pixel_offset": pixel_offset})

    bodyparts = []
    total_models = 0
    total_meshes = 0
    total_vertices = 0
    total_normals = 0
    total_triangles = 0
    for i in range(header["bodypart_count"]):
        off = header["bodypart_offset"] + i * 76
        raw = _range(data, off, 76, f"bodypart {i}")
        name = _cstring(raw[:64])
        model_count, base, model_offset = struct.unpack_from("<3i", raw, 64)
        _count(model_count, f"bodypart {name!r} model")
        models = []
        for j in range(model_count):
            moff = model_offset + j * 112
            model = _range(data, moff, 112, f"model {name!r}/{j}")
            model_name = _cstring(model[:64])
            mesh_count = struct.unpack_from("<i", model, 72)[0]
            mesh_offset = struct.unpack_from("<i", model, 76)[0]
            vertex_count, vertex_bone_offset, vertex_offset, normal_count, normal_bone_offset, normal_offset = struct.unpack_from("<6i", model, 80)
            _count(mesh_count, f"model {model_name!r} mesh")
            _count(vertex_count, f"model {model_name!r} vertex")
            _count(normal_count, f"model {model_name!r} normal")
            _range(data, vertex_bone_offset, vertex_count, f"model {model_name!r} vertex bone indices")
            _range(data, vertex_offset, vertex_count * 12, f"model {model_name!r} vertices")
            _range(data, normal_bone_offset, normal_count, f"model {model_name!r} normal bone indices")
            _range(data, normal_offset, normal_count * 12, f"model {model_name!r} normals")
            meshes = []
            model_triangles = 0
            for k in range(mesh_count):
                mesh_off = mesh_offset + k * 20
                mesh = _range(data, mesh_off, 20, f"mesh {model_name!r}/{k}")
                declared_triangles, command_offset, skin_ref, mesh_normals, mesh_normal_offset = struct.unpack("<5i", mesh)
                _count(declared_triangles, f"mesh {model_name!r}/{k} triangle")
                if skin_ref < 0 or skin_ref >= max(1, header["skin_reference_count"]):
                    raise ValueError(f"Mesh {model_name!r}/{k} has invalid skin reference {skin_ref}")
                cursor = command_offset
                command_triangles = 0
                command_vertices = 0
                for _ in range(100_000):
                    count = struct.unpack("<h", _range(data, cursor, 2, "triangle command count"))[0]
                    cursor += 2
                    if count == 0:
                        break
                    amount = abs(count)
                    if amount < 3:
                        raise ValueError(f"Mesh {model_name!r}/{k} has invalid triangle command size {count}")
                    command = _range(data, cursor, amount * 8, "triangle command vertices")
                    for vertex_i in range(amount):
                        vertex_index, normal_index, s_coord, t_coord = struct.unpack_from("<4h", command, vertex_i * 8)
                        if vertex_index < 0 or vertex_index >= vertex_count:
                            raise ValueError(f"Mesh {model_name!r}/{k} references vertex {vertex_index} outside model")
                        if normal_index < 0 or normal_index >= normal_count:
                            raise ValueError(f"Mesh {model_name!r}/{k} references normal {normal_index} outside model")
                    command_vertices += amount
                    command_triangles += amount - 2
                    cursor += amount * 8
                else:
                    raise ValueError(f"Mesh {model_name!r}/{k} triangle command list did not terminate")
                if command_triangles != declared_triangles:
                    raise ValueError(f"Mesh {model_name!r}/{k} declares {declared_triangles} triangles but commands contain {command_triangles}")
                model_triangles += command_triangles
                meshes.append({"triangle_count": declared_triangles, "skin_reference": skin_ref,
                               "normal_count": mesh_normals, "command_vertex_count": command_vertices})
            models.append({"name": model_name, "mesh_count": mesh_count, "vertex_count": vertex_count,
                           "normal_count": normal_count, "triangle_count": model_triangles, "meshes": meshes})
            total_meshes += mesh_count
            total_vertices += vertex_count
            total_normals += normal_count
            total_triangles += model_triangles
        bodyparts.append({"name": name, "base": base, "models": models})
        total_models += model_count

    return {
        "source_file": source_name,
        "format": "GoldSrc Studio Model",
        "magic": "IDST",
        "version": version,
        "file_size": len(data),
        "declared_length": declared_length,
        "internal_name": _cstring(data[8:72]),
        "flags": _i32(data, 136),
        "header_counts": {k: header[k] for k in ("bone_count", "sequence_count", "sequence_group_count",
                                                   "texture_count", "skin_reference_count", "skin_family_count",
                                                   "bodypart_count", "attachment_count", "hitbox_count")},
        "totals": {"bodyparts": len(bodyparts), "models": total_models, "meshes": total_meshes,
                   "vertices": total_vertices, "normals": total_normals, "triangles": total_triangles},
        "bones": bones,
        "sequences": sequences,
        "textures": textures,
        "bodyparts": bodyparts,
    }

def add_identity_check(result: dict, source_name: str) -> dict:
    filename_stem = Path(source_name.replace("\\", "/")).stem.casefold()
    internal_stem = Path(result["internal_name"].replace("\\", "/")).stem.casefold()
    result["identity_check"] = {
        "filename_stem": filename_stem,
        "internal_name_stem": internal_stem,
        "matches": filename_stem == internal_stem,
        "warning": None if filename_stem == internal_stem else
                   "Filename and internal MDL name differ; do not assign this model by filename alone.",
    }
    return result

def inspect_file(path: Path) -> dict:
    data = path.read_bytes()
    result = add_identity_check(inspect_bytes(data, path.name), path.name)
    result["sha256"] = hashlib.sha256(data).hexdigest()
    return result

def inspect_audio_bytes(data: bytes, source_name: str) -> dict:
    result = {"source_file": source_name, "file_size": len(data),
              "sha256": hashlib.sha256(data).hexdigest(), "kind": "audio"}
    if source_name.lower().endswith(".wav"):
        try:
            with wave.open(io.BytesIO(data), "rb") as wav:
                result["audio"] = {
                    "format": "WAVE/" + wav.getcomptype(),
                    "channels": wav.getnchannels(),
                    "sample_width_bits": wav.getsampwidth() * 8,
                    "sample_rate_hz": wav.getframerate(),
                    "frame_count": wav.getnframes(),
                    "duration_seconds": wav.getnframes() / float(wav.getframerate() or 1),
                }
        except (wave.Error, EOFError) as exc:
            result["audio_error"] = str(exc)
    return result

def inspect_archive(path: Path) -> dict:
    archive_bytes = path.read_bytes()
    archive_hash = hashlib.sha256(archive_bytes).hexdigest()
    assets = []
    inventory = []
    with zipfile.ZipFile(io.BytesIO(archive_bytes), "r") as archive:
        for info in archive.infolist():
            if info.is_dir():
                continue
            if info.file_size > 512 * 1024 * 1024:
                raise ValueError(f"Archive entry is too large to inspect safely: {info.filename}")
            raw = archive.read(info)
            suffix = Path(info.filename).suffix.lower()
            item = {"source_file": info.filename, "file_size": len(raw),
                    "sha256": hashlib.sha256(raw).hexdigest()}
            if suffix == ".mdl":
                parsed = add_identity_check(inspect_bytes(raw, info.filename), info.filename)
                parsed["sha256"] = item["sha256"]
                assets.append(parsed)
                item["kind"] = "GoldSrc MDL"
            elif suffix in (".wav", ".mp3", ".ogg"):
                item.update(inspect_audio_bytes(raw, info.filename))
            else:
                item["kind"] = "other"
            inventory.append(item)
    return {
        "source_archive": path.name,
        "archive_size": len(archive_bytes),
        "archive_sha256": archive_hash,
        "file_count": len(inventory),
        "model_count": len(assets),
        "audio_file_count": sum(1 for item in inventory if item["kind"] == "audio"),
        "assets": assets,
        "files": inventory,
    }

def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("inputs", nargs="+", type=Path, help="MDL files or directories to inspect")
    parser.add_argument("--output", type=Path, help="Write JSON manifest (stdout when omitted)")
    args = parser.parse_args()
    results = []
    archive_reports = []
    for item in args.inputs:
        if item.suffix.lower() == ".zip":
            archive_reports.append(inspect_archive(item))
        elif item.is_dir():
            results.extend(inspect_file(path) for path in sorted(item.rglob("*.mdl")))
        else:
            results.append(inspect_file(item))
    if not results and not archive_reports:
        parser.error("No MDL files or ZIP archives supplied")
    report = {"asset_count": len(results), "assets": results, "archives": archive_reports}
    encoded = json.dumps(report, indent=2, ensure_ascii=False) + "\n"
    if args.output:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(encoded, encoding="utf-8")
    else:
        print(encoded, end="")
    return 0

if __name__ == "__main__":
    raise SystemExit(main())

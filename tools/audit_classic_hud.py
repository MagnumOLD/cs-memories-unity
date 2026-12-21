#!/usr/bin/env python3
"""Audit the classic CS 1.6 HUD archive and render GoldSrc SPR previews."""
from __future__ import annotations
import html
import io
import json
import pathlib
import re
import struct
import zipfile

from PIL import Image

ROOT = pathlib.Path(".")
ARCHIVE = ROOT / "Assets/SourceAssets/Archives/cs16-hud-scale_14.zip"
OUT = ROOT / "artifacts/hud-audit"
PASSWORD = b"123"

def read_sprite(data: bytes):
    if len(data) < 40 or data[:4] != b"IDSP":
        raise ValueError("not a GoldSrc SPR file")
    ident, version, sprite_type, tex_format, radius, width, height, count, beam, sync = struct.unpack_from("<4siiifiiifi", data, 0)
    if version != 2:
        raise ValueError(f"unsupported SPR version {version}")
    pos = 40
    palette_count = struct.unpack_from("<H", data, pos)[0]
    pos += 2
    if palette_count < 1 or palette_count > 256 or pos + palette_count * 3 > len(data):
        raise ValueError("invalid SPR palette")
    palette_bytes = data[pos:pos + palette_count * 3]
    pos += palette_count * 3
    palette = []
    for i in range(256):
        if i < palette_count:
            palette.extend(palette_bytes[i*3:i*3+3])
        else:
            palette.extend((0, 0, 0))
    frames = []
    def frame():
        nonlocal pos
        ox, oy, w, h = struct.unpack_from("<iiii", data, pos)
        pos += 16
        if w <= 0 or h <= 0 or w * h > 16_777_216 or pos + w*h > len(data):
            raise ValueError("invalid SPR frame dimensions/data")
        pixels = data[pos:pos+w*h]
        pos += w*h
        image = Image.frombytes("P", (w, h), pixels)
        image.putpalette(palette)
        image.info["transparency"] = 255
        return {"origin_x": ox, "origin_y": oy, "width": w, "height": h, "image": image}
    for _ in range(count):
        kind = struct.unpack_from("<i", data, pos)[0]
        pos += 4
        if kind == 0:
            frames.append(frame())
        elif kind == 1:
            n = struct.unpack_from("<i", data, pos)[0]
            pos += 4
            if n < 1 or n > 1024 or pos + n*4 > len(data):
                raise ValueError("invalid SPR frame group")
            intervals = struct.unpack_from("<" + "f"*n, data, pos)
            pos += n*4
            group = [frame() for _ in range(n)]
            for f, interval in zip(group, intervals):
                f["interval"] = interval
                frames.append(f)
        else:
            raise ValueError(f"unknown SPR frame type {kind}")
    return {
        "version": version, "type": sprite_type, "texture_format": tex_format,
        "width": width, "height": height, "frame_count_declared": count,
        "frames": frames, "bytes_consumed": pos, "bytes_total": len(data)
    }

def main():
    if not ARCHIVE.is_file():
        raise SystemExit(f"Archive not found: {ARCHIVE}")
    OUT.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(ARCHIVE) as outer:
        outer.setpassword(PASSWORD)
        bad = outer.testzip()
        if bad:
            raise SystemExit(f"Outer ZIP integrity failure: {bad}")
        inner_name = next(n for n in outer.namelist() if n.lower().endswith(".zip"))
        inner_bytes = outer.read(inner_name)
    with zipfile.ZipFile(io.BytesIO(inner_bytes)) as inner:
        inner.setpassword(PASSWORD)
        bad = inner.testzip()
        if bad:
            raise SystemExit(f"Inner ZIP integrity failure: {bad}")
        names = [n for n in inner.namelist() if not n.endswith("/")]
        txt_reports = []
        for name in names:
            if name.lower().endswith(".txt"):
                raw = inner.read(name)
                try:
                    decoded = raw.decode("utf-8-sig")
                except UnicodeDecodeError:
                    decoded = raw.decode("cp1252", "replace")
                safe = pathlib.Path(name).name
                target = OUT / "text" / (str(len(txt_reports)).zfill(2) + "_" + safe)
                target.parent.mkdir(parents=True, exist_ok=True)
                target.write_text(decoded, encoding="utf-8")
                txt_reports.append({"path": name, "bytes": len(raw), "output": str(target.relative_to(OUT))})
        sprites = []
        failures = []
        for name in names:
            if not name.lower().endswith(".spr"):
                continue
            try:
                parsed = read_sprite(inner.read(name))
                stem = pathlib.Path(name).stem
                rel = pathlib.Path(name)
                out_dir = OUT / "sprites" / rel.parent
                out_dir.mkdir(parents=True, exist_ok=True)
                frame_paths = []
                for i, f in enumerate(parsed["frames"]):
                    p = out_dir / f"{stem}_frame_{i:02d}.png"
                    f["image"].save(p, optimize=True)
                    frame_paths.append(str(p.relative_to(OUT)).replace("\\", "/"))
                first = parsed["frames"][0]["image"] if parsed["frames"] else None
                sprites.append({
                    "path": name, "file_bytes": len(inner.read(name)),
                    "header_width": parsed["width"], "header_height": parsed["height"],
                    "type": parsed["type"], "texture_format": parsed["texture_format"],
                    "declared_frames": parsed["frame_count_declared"],
                    "decoded_frames": len(parsed["frames"]),
                    "frame_dimensions": [[f["width"], f["height"]] for f in parsed["frames"]],
                    "frame_origins": [[f["origin_x"], f["origin_y"]] for f in parsed["frames"]],
                    "png_frames": frame_paths,
                    "bytes_consumed": parsed["bytes_consumed"], "bytes_total": parsed["bytes_total"],
                    "trailing_bytes": parsed["bytes_total"] - parsed["bytes_consumed"]
                })
            except Exception as exc:
                failures.append({"path": name, "error": str(exc)})
        # Validate every 640-scale HUD rectangle against the decoded source atlas.
        base_hud_item = next(item for item in txt_reports if item["path"] == "Main Files/sprites/hud.txt")
        base_hud_text = (OUT / base_hud_item["output"]).read_text(encoding="utf-8")
        atlas_sizes = {}
        for sprite in sprites:
            if sprite["path"].startswith("Main Files/sprites/"):
                atlas_sizes[pathlib.Path(sprite["path"]).stem] = (
                    sprite["header_width"], sprite["header_height"])
        atlas_sizes["radar640"] = atlas_sizes["UNUSED-radar640"]
        atlas_sizes["radaropaque640"] = atlas_sizes["UNUSED-radaropaque640"]
        hud_definitions = []
        hud_definition_errors = []
        for line_number, line in enumerate(base_hud_text.splitlines(), start=1):
            parts = re.split(r"\\s+", line.strip())
            if len(parts) < 7 or parts[0] == "400" or parts[1] != "640":
                continue
            try:
                x, y, width, height = map(int, parts[3:7])
            except ValueError:
                hud_definition_errors.append(f"line {line_number}: invalid rectangle: {line}")
                continue
            atlas = parts[2]
            size = atlas_sizes.get(atlas)
            if size is None:
                hud_definition_errors.append(f"line {line_number}: missing atlas {atlas}")
                continue
            if x < 0 or y < 0 or width <= 0 or height <= 0 or x + width > size[0] or y + height > size[1]:
                hud_definition_errors.append(f"line {line_number}: out-of-bounds {parts[0]} in {atlas}")
                continue
            hud_definitions.append({"id": parts[0], "atlas": atlas, "x": x, "y": y,
                                    "width": width, "height": height})
        if hud_definition_errors:
            raise SystemExit("HUD definition validation failed: " + "; ".join(hud_definition_errors))
        report = {
            "archive": str(ARCHIVE), "inner_archive": inner_name,
            "inner_file_count": len(names), "txt_files": txt_reports,
            "sprite_count": len(sprites), "sprites": sprites,
            "sprite_failures": failures,
            "hud_640_definition_count": len(hud_definitions),
            "hud_640_definitions": hud_definitions,
            "hud_definition_errors": hud_definition_errors
        }
        (OUT / "hud-audit.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
        rows = []
        for s in sprites:
            preview = s["png_frames"][0] if s["png_frames"] else ""
            rows.append(
                "<tr><td><img loading='lazy' src='" + html.escape(preview) + "'></td><td><b>" +
                html.escape(s["path"]) + "</b><br>" +
                f"Header: {s['header_width']}×{s['header_height']} · frames: {s['decoded_frames']} · " +
                "frame sizes: " + html.escape(", ".join(f"{w}×{h}" for w,h in s["frame_dimensions"][:8])) +
                "</td></tr>"
            )
        page = """<!doctype html><meta charset="utf-8"><title>CS 1.6 HUD sprite audit</title>
<style>body{font:14px system-ui;background:#171717;color:#eee;margin:24px}table{border-collapse:collapse;width:100%}td{border-bottom:1px solid #444;padding:10px;vertical-align:middle}img{image-rendering:pixelated;background:#555;max-width:320px;max-height:120px;object-fit:contain}code{color:#bbb}</style>
<h1>Classic CS 1.6 HUD — sprite audit</h1>
<p>Generated from the archived SPR resources. Transparent pixels are preserved; previews use nearest-neighbour browser display.</p>
<table>""" + "".join(rows) + "</table>"
        (OUT / "index.html").write_text(page, encoding="utf-8")
        # Export decoded source atlases and extracted configuration into Unity's
        # project-owned source-asset area. Keep the original ZIP untouched.
        unity_root = ROOT / "Assets/_Project/Art/HUD/Source"
        for sprite in sprites:
            if not sprite["png_frames"]:
                continue
            source_preview = OUT / sprite["png_frames"][0]
            relative = pathlib.Path(sprite["path"]).with_suffix(".png")
            destination = unity_root / "Atlases" / relative
            destination.parent.mkdir(parents=True, exist_ok=True)
            destination.write_bytes(source_preview.read_bytes())
        for item in txt_reports:
            source_text = OUT / item["output"]
            destination = unity_root / "Config" / item["output"]
            destination.parent.mkdir(parents=True, exist_ok=True)
            destination.write_bytes(source_text.read_bytes())
        (unity_root / "hud-audit.json").write_text(json.dumps(report, indent=2), encoding="utf-8")

        print(f"Inner files: {len(names)}")
        print(f"TXT files extracted: {len(txt_reports)}")
        print(f"SPR files decoded: {len(sprites)}")
        print(f"SPR failures: {len(failures)}")
        print(f"Validated 640-scale HUD definitions: {len(hud_definitions)}")
        print(f"HUD definition errors: {len(hud_definition_errors)}")
        for s in sprites:
            print(f"SPR {s['path']}: {s['header_width']}x{s['header_height']}, {s['decoded_frames']} frame(s)")
        for f in failures:
            print(f"SPR ERROR {f['path']}: {f['error']}")
        print(f"Report: {OUT / 'index.html'}")

if __name__ == "__main__":
    main()

# Trigger the first repository-side audit run after workflow registration.

# Generated Unity atlas/config export is performed by the audit workflow.

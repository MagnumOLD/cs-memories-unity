#!/usr/bin/env python3
"""Synthetic structural tests for the GoldSrc Studio Model v10 inspector."""
import importlib.util
import io
import struct
import wave
import zipfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
spec = importlib.util.spec_from_file_location("inspect_goldsrc_mdl", ROOT / "tools" / "inspect_goldsrc_mdl.py")
MODULE = importlib.util.module_from_spec(spec)
spec.loader.exec_module(MODULE)

def make_mdl():
    data = bytearray(944)
    data[0:4] = b"IDST"
    struct.pack_into("<i", data, 4, 10)
    data[8:72] = b"v_test.mdl".ljust(64, b"\0")
    struct.pack_into("<i", data, 72, len(data))
    struct.pack_into("<i", data, 136, 0)
    # Header arrays and their byte offsets.
    values = (
        1, 640, 0, 0, 0, 0, 1, 752, 1, 0, 1, 558, 0,
        1, 1, 638, 1, 244, 0, 0, 0, 0, 0, 0, 0, 0,
    )
    struct.pack_into("<26i", data, 140, *values)

    # Bodypart -> model (modelindex is absolute from the MDL header).
    data[244:308] = b"weapon".ljust(64, b"\0")
    struct.pack_into("<3i", data, 308, 1, 1, 320)

    # One model with one mesh, three vertices and three normals.
    data[320:384] = b"weapon_body".ljust(64, b"\0")
    struct.pack_into("<12f", data, 384, 0.0, 1.0, 1.0, 0.0, 3.0, 488.0,
                     452.0, 3.0, 527.0, 491.0, 0.0, 0.0)
    # Correct integer fields overwrite the float-packed convenience block.
    struct.pack_into("<i", data, 392, 1)       # nummesh
    struct.pack_into("<i", data, 396, 432)     # meshindex
    struct.pack_into("<6i", data, 400, 3, 488, 452, 3, 527, 491)
    struct.pack_into("<2i", data, 424, 0, 0)

    # Mesh and triangle command strip.
    struct.pack_into("<5i", data, 432, 1, 530, 0, 3, 491)
    for i in range(3):
        struct.pack_into("<3f", data, 452 + i * 12, float(i), 0.0, 0.0)
        data[488 + i] = 0
        struct.pack_into("<3f", data, 491 + i * 12, 0.0, 0.0, 1.0)
        data[527 + i] = 0
    struct.pack_into("<h", data, 530, 3)
    for i in range(3):
        struct.pack_into("<4h", data, 532 + i * 8, i, i, i * 2, i * 2)
    struct.pack_into("<h", data, 556, 0)

    # One embedded texture and one skin-family mapping.
    data[558:622] = b"weapon_skin".ljust(64, b"\0")
    struct.pack_into("<4i", data, 622, 0, 4, 4, 928)
    struct.pack_into("<h", data, 638, 0)

    # One root bone.
    data[640:672] = b"root".ljust(32, b"\0")
    struct.pack_into("<i", data, 672, -1)

    # One 10-frame idle sequence; sequence descriptors are 176 bytes.
    data[752:784] = b"idle".ljust(32, b"\0")
    struct.pack_into("<f", data, 784, 30.0)
    struct.pack_into("<i", data, 808, 10)      # numframes
    struct.pack_into("<i", data, 872, 1)       # numblends
    struct.pack_into("<i", data, 908, 0)       # seqgroup
    data[928:944] = bytes(range(16))
    return bytes(data)

class StudioModelInspectorTests(unittest.TestCase):
    def test_reads_header_geometry_sequences_and_skin(self):
        result = MODULE.inspect_bytes(make_mdl(), "v_test.mdl")
        self.assertEqual(result["internal_name"], "v_test.mdl")
        self.assertEqual(result["version"], 10)
        self.assertEqual(result["totals"]["models"], 1)
        self.assertEqual(result["totals"]["meshes"], 1)
        self.assertEqual(result["totals"]["vertices"], 3)
        self.assertEqual(result["totals"]["triangles"], 1)
        self.assertEqual(result["sequences"][0]["name"], "idle")
        self.assertEqual(result["sequences"][0]["frame_count"], 10)
        self.assertEqual(result["textures"][0]["name"], "weapon_skin")

    def test_audits_zip_models_and_pcm_wav_without_extracting(self):
        with zipfile.ZipFile(io.BytesIO(), "w") as archive:
            pass
        wav_bytes = io.BytesIO()
        with wave.open(wav_bytes, "wb") as wav:
            wav.setnchannels(1)
            wav.setsampwidth(2)
            wav.setframerate(22050)
            wav.writeframes(bytes(22050 * 2))
        zip_buffer = io.BytesIO()
        with zipfile.ZipFile(zip_buffer, "w", zipfile.ZIP_DEFLATED) as archive:
            archive.writestr("models/v_ak47.mdl", make_mdl())
            archive.writestr("sound/reload.wav", wav_bytes.getvalue())
        with __import__("tempfile").TemporaryDirectory() as td:
            archive_path = Path(td) / "assets.zip"
            archive_path.write_bytes(zip_buffer.getvalue())
            result = MODULE.inspect_archive(archive_path)
        self.assertEqual(result["model_count"], 1)
        self.assertEqual(result["audio_file_count"], 1)
        self.assertFalse(result["assets"][0]["identity_check"]["matches"])
        self.assertIn("do not assign", result["assets"][0]["identity_check"]["warning"])
        audio = next(item for item in result["files"] if item["kind"] == "audio")
        self.assertEqual(audio["audio"]["channels"], 1)
        self.assertEqual(audio["audio"]["sample_rate_hz"], 22050)
        self.assertEqual(audio["audio"]["sample_width_bits"], 16)
        self.assertAlmostEqual(audio["audio"]["duration_seconds"], 1.0)

    def test_rejects_bad_magic_and_version(self):
        data = bytearray(make_mdl())
        data[:4] = b"NOPE"
        with self.assertRaisesRegex(ValueError, "IDST"):
            MODULE.inspect_bytes(bytes(data))
        data = bytearray(make_mdl())
        struct.pack_into("<i", data, 4, 11)
        with self.assertRaisesRegex(ValueError, "version 11"):
            MODULE.inspect_bytes(bytes(data))

    def test_rejects_invalid_internal_offsets(self):
        data = bytearray(make_mdl())
        struct.pack_into("<i", data, 140 + 4, len(data) + 10)
        with self.assertRaisesRegex(ValueError, "bone 0"):
            MODULE.inspect_bytes(bytes(data))

    def test_rejects_triangle_command_count_mismatch(self):
        data = bytearray(make_mdl())
        struct.pack_into("<i", data, 432, 2)
        with self.assertRaisesRegex(ValueError, "declares 2 triangles"):
            MODULE.inspect_bytes(bytes(data))

    def test_rejects_skin_reference_outside_texture_table(self):
        data = bytearray(make_mdl())
        struct.pack_into("<h", data, 638, 1)
        with self.assertRaisesRegex(ValueError, "invalid texture index"):
            MODULE.inspect_bytes(bytes(data))

if __name__ == "__main__":
    unittest.main()

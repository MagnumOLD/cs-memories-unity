#!/usr/bin/env python3
"""Check provisional de_dust2 bounds and GoldSrc-to-Unity unit conversion.

This verifies arithmetic and the recorded reference baseline only. It does not
verify the original BSP geometry or prove that a Unity map has been built.
"""
from pathlib import Path
import math
import re

ROOT = Path(__file__).resolve().parents[1]
doc = (ROOT / "docs/maps/DE_DUST2_REFERENCE.md").read_text(encoding="utf-8")
scale_source = (ROOT / "Assets/_Project/Scripts/Player/GoldSrcMovementConstants.cs").read_text(encoding="utf-8")

def doc_value(label: str) -> float:
    match = re.search(rf"\| {re.escape(label)} \| ([0-9.]+) \| ([0-9.]+) \| Provisional \|", doc)
    if not match:
        raise AssertionError(f"Missing provisional reference row: {label}")
    return float(match.group(1)), float(match.group(2))

units = re.search(r"public const float UnitsPerMeter\s*=\s*([0-9.]+)f;", scale_source)
if not units:
    raise AssertionError("Project GoldSrc world-scale constant is missing")
units_per_meter = float(units.group(1))
meters_per_unit = 1.0 / units_per_meter
assert math.isclose(meters_per_unit, 0.0254, rel_tol=0, abs_tol=1e-8)

expected = {
    "Overall X extent": (4864.0, 123.5456),
    "Overall Y extent": (5600.0, 142.24),
    "Overall Z extent": (960.0, 24.384),
}
for label, (goldsrc_units, metres) in expected.items():
    recorded_units, recorded_metres = doc_value(label)
    assert recorded_units == goldsrc_units, f"{label}: GoldSrc units mismatch"
    assert math.isclose(recorded_metres, metres, rel_tol=0, abs_tol=1e-4), f"{label}: metre conversion mismatch"
    assert math.isclose(recorded_units * meters_per_unit, recorded_metres, rel_tol=0, abs_tol=1e-4)

for marker in ("provisional", "original Counter-Strike 1.6 BSP", "No guessed or generic blockout"):
    assert marker.lower() in doc.lower(), f"Reference confidence warning missing: {marker}"

print("de_dust2 provisional bounds and GoldSrc-to-Unity conversion checks passed.")
print("This test checks recorded metadata and arithmetic only; original BSP geometry remains unverified.")

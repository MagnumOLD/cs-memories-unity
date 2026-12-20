#!/usr/bin/env python3
"""Static integration checks for the local de_dust2 production-scene builder."""
from pathlib import Path
import sys

ROOT=Path(__file__).resolve().parents[1]
errors=[]
def read(path):
    p=ROOT/path
    if not p.is_file():
        errors.append(f"Missing {path}")
        return ""
    return p.read_text(encoding="utf-8")

builder=read("Assets/_Project/Editor/CSMDust2ProductionSceneBuilder.cs")
for token in (
    "Build de_dust2 Production Scene",
    "Validate de_dust2 Production Scene",
    "de_dust2_ReferencePreview.unity",
    "de_dust2.unity",
    "CSMMatchRules.asset",
    "CSMDust2GameplayLayoutBuilder.BuildGameplayEntities()",
    "collision.Initialize()",
    "ValidateMapGeometryRoot(root, errors)",
    "collider.sharedMesh != filter.sharedMesh",
    "breakables != 10",
    "bombTargets != 2",
    "buyZones != 2",
    "breakableTargets.SetEquals(bombTargetsLinked)",
    "GetComponentsInChildren<CSMGoldSrcBrushEntityMetadata>(true).Length != 42",
    "if (spawns.Length != 40)",
    "if (sites.Length != 2 || !HasBombsite(sites, \"A\") || !HasBombsite(sites, \"B\"))",
    "if (zones.Length != 2)",
    "Refusing to overwrite the existing de_dust2 production scene",
    "local-only",
    "ValidateObjectReferenceArray(managerData, \"spawnPoints\", 40, errors)",
    "HasBombsite(sites, \"A\")",
    "20 T and 20 CT spawn points",
    "C4 objective is not wired back to CSMMatchManager",
):
    if token not in builder:
        errors.append(f"Production scene builder is missing: {token}")

ignore=read(".gitignore")
if "/Assets/_Project/Scenes/de_dust2.unity" not in ignore:
    errors.append("Local production scene must be excluded from public Git.")
roadmap=read("docs/PROJECT_ROADMAP.md")
if "CSMDust2ProductionSceneBuilder" not in roadmap:
    errors.append("Roadmap does not document the production scene builder.")

if errors:
    print("Dust2 production scene checks failed:")
    for error in errors: print(" -",error)
    sys.exit(1)
print("Dust2 production scene static checks passed.")

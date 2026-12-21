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
preview=read("Assets/_Project/Editor/CSMDust2SceneBuilder.cs")
importer=read("Assets/_Project/Editor/CSMDust2LightmapMeshImporter.cs")
metadata=read("Assets/_Project/Scripts/Maps/CSMDust2SourceLightmapMetadata.cs")
if "CSMDust2LightmapMeshImporter.BuildModelGeometry(worldAsset, 0, mapRoot)" not in preview or "CSMDust2LightmapMeshImporter.BuildModelGeometry(" not in preview:
    errors.append("Reference preview does not use the per-model face-aligned UV2 mesh importer.")
for token in ("mesh.SetUVs(0,uv)","mesh.SetUVs(1,uv2)","TextureFormat.RGB24","package.source_sha256","model_count!=43","schema_version!=3","surface_flags","total_special_face_count","_GoldSrcTextureType","GoldSrcTextureName","total!=5383","lit!=4002","DecodedFile","gamma_exponent-2.2f","light_style_scale!=264","CreateSourceMaterial"):
    if token not in importer: errors.append(f"Lightmap mesh importer is missing: {token}")
if "CSMDust2SourceSunlightBuilder.Build(mapRoot, lightingReference)" not in preview: errors.append("Reference preview does not create its source-derived fixed sun.")
for token in ("lightmapMetadata.FaceCount <= 0","lightmapMetadata.LightmappedFaceCount <= 0","SourceLightmapAtlas == null"):
    if token not in builder or token not in preview: errors.append(f"Scene validation is missing source lightmap check: {token}")
if "SourceSha256" not in metadata or "LightmappedFaceCount" not in metadata or "TotalSpecialFaceCount" not in metadata:
    errors.append("Source lightmap provenance component is incomplete.")
for token in (
    "Build de_dust2 Production Scene",
    "Validate de_dust2 Production Scene",
    "de_dust2_ReferencePreview.unity",
    "de_dust2.unity",
    "CSMMatchRules.asset",
    "CSMDust2SourceLightmapMetadata",
     "CSMDust2SourceSunlightMetadata",
     "SourceDirectionUnity",
     "sourceSun.type != LightType.Directional",
     "sourceSun.lightmapBakeType != LightmapBakeType.Realtime",
     "sourceSun.shadows == LightShadows.None",
    "CSMDust2GameplayLayoutBuilder.BuildGameplayEntities()",
    "CSMDust2LocalPlayerBuilder.BuildLocalPlayer()",
    "CSMDust2LocalPlayerBuilder.ValidateLocalPlayer()",
    "collision.Initialize()",
    "ValidateMapGeometryRoot(root, errors)",
    "collider.sharedMesh != filter.sharedMesh",
    "breakables != 10",
    "bombTargets != 2",
    "buyZones != 2",
    "breakableTargets.SetEquals(bombTargetsLinked)",
    "metadata.Length != 42 || inline.childCount != 42",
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

from pathlib import Path
import sys
R=Path(__file__).resolve().parents[1]
def read(p):return (R/p).read_text(encoding="utf-8")
imp=read("Assets/_Project/Editor/CSMDust2LightmapMeshImporter.cs");meta=read("Assets/_Project/Scripts/Maps/CSMDust2SourceLightmapMetadata.cs")
scene=read("Assets/_Project/Editor/CSMDust2SceneBuilder.cs");sun=read("Assets/_Project/Editor/CSMDust2SourceSunlightBuilder.cs")
shader=read("Assets/_Project/Shaders/CSMGoldSrcLightmapped.shader");trans=read("Assets/_Project/Shaders/CSMGoldSrcLightmappedTransparent.shader")
pipeline=read("tools/build_dust2_reference_pipeline.py")
checks=[(scene,"BuildModelGeometry(worldAsset, 0, mapRoot)"),(imp,"DecodedFile"),(imp,"decodedMeta.raw_sha256!=Sha256(raw)"),(imp,"decodedMeta.decoded_sha256!=Sha256(decoded)"),(imp,"decodedMeta.decode.light_style_scale!=264"),(imp,"CreateSourceMaterial"),(imp,"surface_flags"),(imp,"source_texture_name"),(imp,"GoldSrcTextureName"),(imp,"GoldSrcTextureType"),(imp,"GoldSrcTextureName"),(imp,"GoldSrcTextureType"),(imp,"total_special_face_count"),(imp,"source.name.StartsWith(\"{\",StringComparison.Ordinal)"),(imp,'SetTexture("_SourceLightmap",atlas)'),(meta,"TotalLightmappedFaceCount"),(meta,"TotalSpecialFaceCount"),(scene,"CSMDust2SourceSunlightBuilder.Build(mapRoot, lightingReference)"),(sun,'e.classname=="light_environment"'),(sun,"Quaternion.LookRotation(direction,up)"),(sun,"LightType.Directional"),(sun,"LightmapBakeType.Realtime"),(shader,'"CounterStrikeMemories/GoldSrc/Source Lightmapped"'),(shader,"tex2D(_SourceLightmap,i.uv2).rgb"),(shader,"_GoldSrcSurfaceSpecial<0.5"),(shader,"_GoldSrcTextureType"),(shader,"ShadowCaster"),(trans,'"CounterStrikeMemories/GoldSrc/Source Lightmapped Transparent"'),(trans,"_GoldSrcSurfaceSpecial<0.5"),(trans,"_GoldSrcTextureType"),(pipeline,"decode_goldsrc_lightmap.py")]
errors=[label for source,label in checks if label not in source]
if errors:print("Dust2 source light rendering checks failed:",*errors,sep="\n - ");sys.exit(1)
print("Dust2 source light rendering integration checks passed.")

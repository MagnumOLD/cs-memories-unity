using UnityEngine;
namespace CounterStrikeMemories.Maps {
 public sealed class CSMDust2SourceLightmapMetadata:MonoBehaviour {
  [SerializeField]string sourceSha256; [SerializeField]int worldFaceCount,worldLightmappedFaceCount,totalFaceCount,totalLightmappedFaceCount,totalSpecialFaceCount;
  [SerializeField]Texture2D sourceLightmapAtlas,rawSourceLightmapAtlas; [SerializeField]float gammaExponent; [SerializeField]int lightStyleScale;
  public string SourceSha256=>sourceSha256; public int FaceCount=>worldFaceCount; public int LightmappedFaceCount=>worldLightmappedFaceCount;
  public int TotalFaceCount=>totalFaceCount; public int TotalLightmappedFaceCount=>totalLightmappedFaceCount; public int TotalSpecialFaceCount=>totalSpecialFaceCount;
  public Texture2D SourceLightmapAtlas=>sourceLightmapAtlas; public Texture2D RawSourceLightmapAtlas=>rawSourceLightmapAtlas;
  public float GammaExponent=>gammaExponent; public int LightStyleScale=>lightStyleScale;
  public void Configure(string hash,int worldFaces,int worldLit,int totalFaces,int totalLit,int totalSpecial,Texture2D atlas,Texture2D raw,float gamma,int styleScale){
   sourceSha256=hash;worldFaceCount=worldFaces;worldLightmappedFaceCount=worldLit;totalFaceCount=totalFaces;totalLightmappedFaceCount=totalLit;totalSpecialFaceCount=totalSpecial;
   sourceLightmapAtlas=atlas;rawSourceLightmapAtlas=raw;gammaExponent=gamma;lightStyleScale=styleScale;
  }
 }
 public sealed class CSMDust2SourceSunlightMetadata:MonoBehaviour {
  [SerializeField]string sourceSha256,sourceAngle,sourcePitch,sourceLight; [SerializeField]Vector3 sourceDirectionUnity;
  public string SourceSha256=>sourceSha256; public Vector3 SourceDirectionUnity=>sourceDirectionUnity;
  public void Configure(string hash,string angle,string pitch,string light,Vector3 direction){sourceSha256=hash;sourceAngle=angle;sourcePitch=pitch;sourceLight=light;sourceDirectionUnity=direction;}
 }
}
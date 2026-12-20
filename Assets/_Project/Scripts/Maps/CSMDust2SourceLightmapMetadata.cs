using UnityEngine;
namespace CounterStrikeMemories.Maps {
 public sealed class CSMDust2SourceLightmapMetadata:MonoBehaviour {
  [SerializeField]string sourceSha256; [SerializeField]int faceCount,lightmappedFaceCount; [SerializeField]Texture2D sourceLightmapAtlas;
  public string SourceSha256=>sourceSha256; public int FaceCount=>faceCount; public int LightmappedFaceCount=>lightmappedFaceCount; public Texture2D SourceLightmapAtlas=>sourceLightmapAtlas;
  public void Configure(string hash,int faces,int lit,Texture2D atlas){sourceSha256=hash;faceCount=faces;lightmappedFaceCount=lit;sourceLightmapAtlas=atlas;}
 }}

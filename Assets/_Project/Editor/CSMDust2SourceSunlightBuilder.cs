#if UNITY_EDITOR
using System;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using CounterStrikeMemories.Maps;
namespace CounterStrikeMemories.Editor {
public static class CSMDust2SourceSunlightBuilder {
 [Serializable] sealed class Root { public Source source; public WorldLightingEntity[] world_lighting_entities; }
 [Serializable] sealed class Source { public string sha256; }
 [Serializable] sealed class WorldLightingEntity { public string classname,angle,angles,pitch,_light; }
 public static bool Build(GameObject mapRoot,TextAsset reference) {
  if(mapRoot==null||reference==null){Debug.LogError("Dust2 source sunlight requires the pinned BSP lighting reference.");return false;}
  Root data=JsonUtility.FromJson<Root>(reference.text);const string hash="15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286";
  if(data==null||data.source==null||data.source.sha256!=hash||data.world_lighting_entities==null){Debug.LogError("Dust2 lighting reference hash or entity data is invalid.");return false;}
  WorldLightingEntity sun=null;int count=0;foreach(var e in data.world_lighting_entities)if(e!=null&&e.classname=="light_environment"){sun=e;count++;}
  if(count!=1){Debug.LogError("Approved Dust2 source must contain exactly one light_environment; found "+count+".");return false;}
  if(!TryDirection(sun,out Vector3 direction)||!TryLight(sun._light,out Color color,out float intensity)){Debug.LogError("Could not parse the original Dust2 light_environment angles or _light value.");return false;}
  GameObject go=new GameObject("Original Static Sun - light_environment");go.transform.SetParent(mapRoot.transform,false);
  Vector3 up=Mathf.Abs(Vector3.Dot(direction,Vector3.up))>0.99f?Vector3.forward:Vector3.up;go.transform.rotation=Quaternion.LookRotation(direction,up);
  Light light=go.AddComponent<Light>();light.type=LightType.Directional;light.lightmapBakeType=LightmapBakeType.Realtime;light.color=color;light.intensity=intensity;light.shadows=LightShadows.Soft;light.shadowStrength=1f;light.bounceIntensity=0f;light.renderMode=LightRenderMode.ForcePixel;
  go.AddComponent<CSMDust2SourceSunlightMetadata>().Configure(hash,sun.angle,sun.pitch,sun._light,direction);EditorUtility.SetDirty(go);return true;
 }
 static bool TryDirection(WorldLightingEntity e,out Vector3 unityDirection){
  unityDirection=Vector3.zero;float[] angles=ParseVector(e.angles);float yaw=Parse(e.angle,0f),pitch=Parse(e.pitch,0f);
  if(Mathf.Approximately(yaw,0f)&&angles!=null)yaw=angles[1];if(Mathf.Approximately(pitch,0f)&&angles!=null)pitch=angles[0];
  if(pitch>=0f)return false;
  float yr=yaw*Mathf.Deg2Rad,pr=pitch*Mathf.Deg2Rad;
  float x=Mathf.Cos(pr)*Mathf.Cos(yr),y=Mathf.Cos(pr)*Mathf.Sin(yr),z=Mathf.Sin(pr);
  unityDirection=new Vector3(x,z,y).normalized;return unityDirection.sqrMagnitude>0.99f;
 }
 static bool TryLight(string value,out Color color,out float intensity){
  color=Color.white;intensity=0f;if(string.IsNullOrWhiteSpace(value))return false;string[] p=value.Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries);float[] n=new float[p.Length];
  if(p.Length!=1&&p.Length!=3&&p.Length!=4)return false;for(int i=0;i<p.Length;i++)if(!float.TryParse(p[i],NumberStyles.Float,CultureInfo.InvariantCulture,out n[i]))return false;
  if(p.Length==1){color=Color.white;intensity=n[0]/255f;}else{color=new Color(n[0]/255f,n[1]/255f,n[2]/255f,1f);intensity=p.Length==4?n[3]/255f:1f;}return intensity>0f;
 }
 static float[] ParseVector(string value){if(string.IsNullOrWhiteSpace(value))return null;string[] p=value.Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries);if(p.Length<2)return null;float[] v=new float[3];for(int i=0;i<Math.Min(3,p.Length);i++)if(!float.TryParse(p[i],NumberStyles.Float,CultureInfo.InvariantCulture,out v[i]))return null;return v;}
 static float Parse(string value,float fallback){return float.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out float v)?v:fallback;}
}}
#endif
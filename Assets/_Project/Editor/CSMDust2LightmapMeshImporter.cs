#if UNITY_EDITOR
using System; using System.Collections.Generic; using System.IO;
using UnityEditor; using UnityEngine; using UnityEngine.Rendering; using CounterStrikeMemories.Maps;
namespace CounterStrikeMemories.Editor {
public static class CSMDust2LightmapMeshImporter {
 const string Ref="Assets/_Project/Art/Maps/de_dust2/ReferenceLocal/Lightmaps/";
 const string MeshJson=Ref+"world_mesh.json", AtlasRaw=Ref+"lightmap_atlas.rgb", AtlasJson=Ref+"lightmap_atlas.json";
 const string Out="Assets/_Project/Art/Maps/de_dust2/MaterialsLocal/", MeshPath=Out+"de_dust2_world_uv2.asset", AtlasPath=Out+"de_dust2_source_lightmap.asset";
 [Serializable] class Package { public int schema_version,atlas_width,atlas_height,face_count,lightmapped_face_count; public string map,source_sha256; public Face[] faces; }
 [Serializable] class AtlasMeta { public string source_sha256; public Atlas atlas; }
 [Serializable] class Atlas { public int width,height; public string format; }
 [Serializable] class Face { public int face; public string material; public V3[] vertices; public V2[] uv0,uv2; public bool lightmapped; }
 [Serializable] class V2 { public float x,y; } [Serializable] class V3 { public float x,y,z; }
 sealed class Bucket { public readonly List<int> indices=new List<int>(); }
 public static GameObject BuildWorldGeometry(GameObject imported) {
  if(imported==null) throw new ArgumentNullException(nameof(imported)); AssetDatabase.Refresh();
  if(!File.Exists(MeshJson)||!File.Exists(AtlasRaw)||!File.Exists(AtlasJson)) throw new FileNotFoundException("Missing local Dust2 lightmap import package; run both source exporters.");
  Package p=JsonUtility.FromJson<Package>(File.ReadAllText(MeshJson)); AtlasMeta a=JsonUtility.FromJson<AtlasMeta>(File.ReadAllText(AtlasJson));
  const string hash="15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286";
  if(p==null||p.schema_version!=1||p.map!="de_dust2"||p.faces==null||p.faces.Length!=p.face_count||p.face_count!=5383||p.lightmapped_face_count!=4002||p.source_sha256!=hash||
     a==null||a.source_sha256!=hash||a.atlas==null||a.atlas.width!=p.atlas_width||a.atlas.height!=p.atlas_height||a.atlas.format!="RGB24 raw")
   throw new InvalidDataException("Dust2 mesh package, atlas metadata, or pinned BSP hash mismatch.");
  byte[] raw=File.ReadAllBytes(AtlasRaw); if(raw.LongLength!=(long)p.atlas_width*p.atlas_height*3) throw new InvalidDataException("Atlas byte count mismatch.");
  FlipRows(raw,p.atlas_width,p.atlas_height);
  Folder("Assets/_Project/Art"); Folder("Assets/_Project/Art/Maps"); Folder("Assets/_Project/Art/Maps/de_dust2"); Folder(Out.TrimEnd('/'));
  Texture2D atlas=AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
  if(atlas!=null&&(atlas.width!=p.atlas_width||atlas.height!=p.atlas_height)) throw new InvalidOperationException("Existing atlas asset dimensions differ.");
  if(atlas==null){atlas=new Texture2D(p.atlas_width,p.atlas_height,TextureFormat.RGB24,false,true){name="de_dust2_source_lightmap",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp}; AssetDatabase.CreateAsset(atlas,AtlasPath);}
  atlas.LoadRawTextureData(raw); atlas.Apply(false,false); EditorUtility.SetDirty(atlas);
  Dictionary<string,Material> mats=new Dictionary<string,Material>(StringComparer.Ordinal);
  foreach(var r in imported.GetComponentsInChildren<MeshRenderer>(true)) foreach(var m in r.sharedMaterials) if(m!=null) {
   if(mats.TryGetValue(m.name,out var prior)&&prior!=m) throw new InvalidOperationException("Duplicate material name: "+m.name); mats[m.name]=m;
  }
  SortedSet<string> names=new SortedSet<string>(StringComparer.Ordinal);
  foreach(Face f in p.faces) {
   if(f==null||string.IsNullOrEmpty(f.material)||f.vertices==null||f.uv0==null||f.uv2==null||f.vertices.Length<3||f.uv0.Length!=f.vertices.Length||f.uv2.Length!=f.vertices.Length) throw new InvalidDataException("Invalid face corner data.");
   if(!mats.ContainsKey(f.material)) throw new InvalidDataException("Imported material missing: "+f.material); names.Add(f.material);
  }
  List<Vector3> vs=new List<Vector3>(); List<Vector2> uv=new List<Vector2>(), uv2=new List<Vector2>();
  Dictionary<string,Bucket> buckets=new Dictionary<string,Bucket>(StringComparer.Ordinal); foreach(string n in names)buckets.Add(n,new Bucket());
  int lit=0,lastFace=-1;
  foreach(Face f in p.faces) {
   if(f.face!=lastFace+1) throw new InvalidDataException("BSP face records are missing, duplicated, or out of order."); lastFace=f.face;
   int first=vs.Count;
   for(int i=0;i<f.vertices.Length;i++){V3 v=f.vertices[i]; V2 t=f.uv0[i], l=f.uv2[i]; if(!Finite(v.x)||!Finite(v.y)||!Finite(v.z)||!Finite(t.x)||!Finite(t.y)||!Finite(l.x)||!Finite(l.y))throw new InvalidDataException("Non-finite BSP face data."); vs.Add(new Vector3(v.x,v.y,v.z)); uv.Add(new Vector2(t.x,t.y)); uv2.Add(new Vector2(l.x,l.y));}
   Bucket b=buckets[f.material]; for(int i=1;i<f.vertices.Length-1;i++){b.indices.Add(first);b.indices.Add(first+i);b.indices.Add(first+i+1);} if(f.lightmapped)lit++;
  }
  if(lit!=p.lightmapped_face_count) throw new InvalidDataException("Lightmapped face count does not match the mesh package header.");
  Mesh mesh=new Mesh{name="de_dust2_world_source_uv2",indexFormat=vs.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16}; mesh.SetVertices(vs);mesh.SetUVs(0,uv);mesh.SetUVs(1,uv2);mesh.subMeshCount=names.Count;
  Material[] materials=new Material[names.Count]; int sub=0; foreach(string n in names){mesh.SetTriangles(buckets[n].indices,sub,false);materials[sub++]=mats[n];} mesh.RecalculateNormals();mesh.RecalculateBounds();
  Mesh existing=AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath); if(existing==null)AssetDatabase.CreateAsset(mesh,MeshPath);else{EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);mesh=existing;}
  GameObject root=new GameObject("World Geometry"), go=new GameObject("de_dust2_world_uv2");go.transform.SetParent(root.transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=materials;
  root.AddComponent<CSMDust2SourceLightmapMetadata>().Configure(hash,p.face_count,lit,atlas);AssetDatabase.SaveAssets();return root;
 }
 static void FlipRows(byte[] b,int w,int h){int n=checked(w*3);byte[] row=new byte[n];for(int y=0;y<h/2;y++){int a=y*n,z=(h-1-y)*n;Buffer.BlockCopy(b,a,row,0,n);Buffer.BlockCopy(b,z,b,a,n);Buffer.BlockCopy(row,0,b,z,n);}}
 static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
 static void Folder(string p){if(AssetDatabase.IsValidFolder(p))return;int i=p.LastIndexOf('/');Folder(p.Substring(0,i));AssetDatabase.CreateFolder(p.Substring(0,i),p.Substring(i+1));}
}}
#endif

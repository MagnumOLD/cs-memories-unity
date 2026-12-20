#if UNITY_EDITOR
using System; using System.Collections.Generic; using System.IO;
using UnityEditor; using UnityEngine; using UnityEngine.Rendering; using CounterStrikeMemories.Maps;
namespace CounterStrikeMemories.Editor {
public static class CSMDust2LightmapMeshImporter {
 const string Ref="Assets/_Project/Art/Maps/de_dust2/ReferenceLocal/Lightmaps/";
 const string MeshJson=Ref+"models_mesh.json", AtlasRaw=Ref+"lightmap_atlas.rgb", AtlasJson=Ref+"lightmap_atlas.json";
 const string Out="Assets/_Project/Art/Maps/de_dust2/MaterialsLocal/", AtlasPath=Out+"de_dust2_source_lightmap.asset";
 [Serializable] class Package { public int schema_version,atlas_width,atlas_height,model_count,total_face_count,total_lightmapped_face_count; public string map,source_sha256; public Model[] models; }
 [Serializable] class AtlasMeta { public string source_sha256; public Atlas atlas; }
 [Serializable] class Atlas { public int width,height; public string format; }
 [Serializable] class Model { public int model_index,first_face,face_count,lightmapped_face_count; public Face[] faces; }
 [Serializable] class Face { public int face; public string material; public V3[] vertices; public V2[] uv0,uv2; public bool lightmapped; }
 [Serializable] class V2 { public float x,y; } [Serializable] class V3 { public float x,y,z; }
 sealed class Bucket { public readonly List<int> indices=new List<int>(); }
 static Package package; static Texture2D atlas;
 public static void Prepare(){package=null;atlas=null;LoadSourcePackage();}
 public static GameObject BuildModelGeometry(GameObject imported,int modelIndex) {
  if(imported==null)throw new ArgumentNullException(nameof(imported)); LoadSourcePackage();
  Model model=null; foreach(Model candidate in package.models)if(candidate.model_index==modelIndex){model=candidate;break;}
  if(model==null||model.faces==null||model.faces.Length!=model.face_count)throw new InvalidDataException("Missing or incomplete source face range for BSP model "+modelIndex+".");
  string meshPath=Out+"de_dust2_model_"+modelIndex.ToString("00")+"_uv2.asset";
  Dictionary<string,Material> mats=new Dictionary<string,Material>(StringComparer.Ordinal);
  foreach(var renderer in imported.GetComponentsInChildren<MeshRenderer>(true))foreach(var m in renderer.sharedMaterials)if(m!=null){
   if(mats.TryGetValue(m.name,out var prior)&&prior!=m)throw new InvalidOperationException("Conflicting imported material name: "+m.name);mats[m.name]=m;}
  SortedSet<string> names=new SortedSet<string>(StringComparer.Ordinal);int expectedFace=model.first_face;
  foreach(Face f in model.faces){if(f==null||f.face!=expectedFace++||string.IsNullOrEmpty(f.material)||f.vertices==null||f.uv0==null||f.uv2==null||f.vertices.Length<3||f.uv0.Length!=f.vertices.Length||f.uv2.Length!=f.vertices.Length)throw new InvalidDataException("Invalid or unordered source face corner data in model "+modelIndex+".");for(int c=0;c<f.uv2.Length;c++){V2 l=f.uv2[c];if(!Finite(l.x)||!Finite(l.y)||(f.lightmapped?(l.x<0f||l.x>1f||l.y<0f||l.y>1f):(l.x!=-1f||l.y!=-1f)))throw new InvalidDataException("Face lightmap UV2 does not match its lit/unlit source state.");}if(!mats.ContainsKey(f.material))throw new InvalidDataException("Imported material missing: "+f.material);names.Add(f.material);}
  List<Vector3> vs=new List<Vector3>();List<Vector2> uv=new List<Vector2>(),uv2=new List<Vector2>();Dictionary<string,Bucket> buckets=new Dictionary<string,Bucket>(StringComparer.Ordinal);foreach(string n in names)buckets.Add(n,new Bucket());
  int lit=0;foreach(Face f in model.faces){int first=vs.Count;for(int i=0;i<f.vertices.Length;i++){V3 v=f.vertices[i];V2 t=f.uv0[i],l=f.uv2[i];if(!Finite(v.x)||!Finite(v.y)||!Finite(v.z)||!Finite(t.x)||!Finite(t.y)||!Finite(l.x)||!Finite(l.y))throw new InvalidDataException("Non-finite BSP face data.");vs.Add(new Vector3(v.x,v.y,v.z));uv.Add(new Vector2(t.x,t.y));uv2.Add(new Vector2(l.x,l.y));}
   Bucket b=buckets[f.material];for(int i=1;i<f.vertices.Length-1;i++){b.indices.Add(first);b.indices.Add(first+i);b.indices.Add(first+i+1);}if(f.lightmapped)lit++;}
  if(lit!=model.lightmapped_face_count)throw new InvalidDataException("Per-model lightmapped face count mismatch.");
  Mesh mesh=new Mesh{name="de_dust2_model_"+modelIndex.ToString("00")+"_uv2",indexFormat=vs.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};mesh.SetVertices(vs);mesh.SetUVs(0,uv);mesh.SetUVs(1,uv2);mesh.subMeshCount=names.Count;
  Material[] materials=new Material[names.Count];int sub=0;foreach(string n in names){mesh.SetTriangles(buckets[n].indices,sub,false);materials[sub++]=mats[n];}mesh.RecalculateNormals();mesh.RecalculateBounds();
  EnsureOutputFolder();Mesh existing=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);if(existing==null)AssetDatabase.CreateAsset(mesh,meshPath);else{EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);mesh=existing;}
  GameObject root=new GameObject(modelIndex==0?"World Geometry":"Geometry"),go=new GameObject("BSP_Model_"+modelIndex.ToString("00"));go.transform.SetParent(root.transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=materials;
  if(modelIndex==0)root.AddComponent<CSMDust2SourceLightmapMetadata>().Configure(package.source_sha256,model.face_count,lit,atlas);
  return root;
 }
 static void LoadSourcePackage(){
  if(package!=null&&atlas!=null)return;AssetDatabase.Refresh();
  if(!File.Exists(MeshJson)||!File.Exists(AtlasRaw)||!File.Exists(AtlasJson))throw new FileNotFoundException("Missing local Dust2 lightmap import package; run the reference pipeline first.");
  package=JsonUtility.FromJson<Package>(File.ReadAllText(MeshJson));AtlasMeta meta=JsonUtility.FromJson<AtlasMeta>(File.ReadAllText(AtlasJson));
  const string hash="15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286";
  if(package==null||package.schema_version!=2||package.map!="de_dust2"||package.models==null||package.models.Length!=package.model_count||package.model_count!=43||package.source_sha256!=hash||
     meta==null||meta.source_sha256!=hash||meta.atlas==null||meta.atlas.width!=package.atlas_width||meta.atlas.height!=package.atlas_height||meta.atlas.format!="RGB24 raw")throw new InvalidDataException("Dust2 mesh package, atlas metadata, or pinned BSP hash mismatch.");
  int total=0,lit=0,nextFace=0;for(int i=0;i<package.models.Length;i++){Model m=package.models[i];if(m.model_index!=i||m.first_face!=nextFace||m.faces==null||m.faces.Length!=m.face_count)throw new InvalidDataException("BSP model face ranges are missing, duplicated, or unordered.");nextFace+=m.face_count;total+=m.face_count;lit+=m.lightmapped_face_count;}
  if(total!=package.total_face_count||lit!=package.total_lightmapped_face_count||total!=5383||lit!=4002)throw new InvalidDataException("Dust2 mesh package aggregate counts mismatch with the approved 5,383-face / 4,002-lit-face BSP.");
  byte[] raw=File.ReadAllBytes(AtlasRaw);if(raw.LongLength!=(long)package.atlas_width*package.atlas_height*3)throw new InvalidDataException("Atlas byte count mismatch.");FlipRows(raw,package.atlas_width,package.atlas_height);
  EnsureOutputFolder();atlas=AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);if(atlas!=null&&(atlas.width!=package.atlas_width||atlas.height!=package.atlas_height))throw new InvalidOperationException("Existing local atlas asset dimensions differ.");
  if(atlas==null){atlas=new Texture2D(package.atlas_width,package.atlas_height,TextureFormat.RGB24,false,true){name="de_dust2_source_lightmap",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};AssetDatabase.CreateAsset(atlas,AtlasPath);}
  atlas.LoadRawTextureData(raw);atlas.Apply(false,false);EditorUtility.SetDirty(atlas);
 }
 static void FlipRows(byte[] b,int w,int h){int n=checked(w*3);byte[] row=new byte[n];for(int y=0;y<h/2;y++){int a=y*n,z=(h-1-y)*n;Buffer.BlockCopy(b,a,row,0,n);Buffer.BlockCopy(b,z,b,a,n);Buffer.BlockCopy(row,0,b,z,n);}}
 static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
 static void EnsureOutputFolder(){Folder("Assets/_Project/Art");Folder("Assets/_Project/Art/Maps");Folder("Assets/_Project/Art/Maps/de_dust2");Folder(Out.TrimEnd('/'));}
 static void Folder(string p){if(AssetDatabase.IsValidFolder(p))return;int i=p.LastIndexOf('/');Folder(p.Substring(0,i));AssetDatabase.CreateFolder(p.Substring(0,i),p.Substring(i+1));}
}}
#endif

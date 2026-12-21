#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace CounterStrikeMemories.Editor
{
    /// <summary>Imports the locally supplied AK-47 SMD/BMP package. Proprietary source assets stay local.</summary>
    public static class CSMAk47SmdImporter
    {
        private const float GoldSrcToMeters = 0.0254f;
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private sealed class Bone { public int Id, Parent; public string Name; public Vector3 Position; public Quaternion Rotation; }
        private sealed class Vertex { public int Bone; public Vector3 Position, Normal; public Vector2 Uv; }
        private sealed class Geometry
        {
            public readonly List<Vertex> Vertices = new List<Vertex>();
            public readonly List<string> Materials = new List<string>();
            public readonly List<List<int>> Triangles = new List<List<int>>();
        }
        private sealed class Frame { public int Time; public readonly Dictionary<int, Pose> Poses = new Dictionary<int, Pose>(); }
        private struct Pose { public Vector3 Position; public Quaternion Rotation; }
        private sealed class Smd
        {
            public readonly List<Bone> Bones = new List<Bone>();
            public readonly List<Frame> Frames = new List<Frame>();
            public Geometry Geometry;
        }

        [MenuItem("Counter-Strike Memories/Import Local AK-47 SMD Package...")]
        private static void ImportMenu()
        {
            string source = EditorUtility.OpenFolderPanel("Select extracted AK-47 SMD/BMP package", "", "");
            if (string.IsNullOrEmpty(source)) return;
            string output = EditorUtility.SaveFolderPanel("Select output folder inside Assets", "Assets", "AK47");
            if (string.IsNullOrEmpty(output)) return;
            string assets = Path.GetFullPath(Application.dataPath);
            string fullOutput = Path.GetFullPath(output);
            if (!fullOutput.StartsWith(assets + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Output must be a folder below this Unity project's Assets directory.");
            string assetPath = "Assets" + fullOutput.Substring(assets.Length).Replace('\\', '/');
            try
            {
                Import(source, assetPath);
                EditorUtility.DisplayDialog("AK-47 import", "SMD geometry, skeleton, textures, animation clips and prefab generated. Camera placement and visual fidelity still require review.", "OK");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("AK-47 import failed", ex.Message, "OK");
            }
        }

        public static void Import(string sourceDirectory, string outputAssetFolder)
        {
            if (!Directory.Exists(sourceDirectory)) throw new DirectoryNotFoundException(sourceDirectory);
            string source = Path.GetFullPath(sourceDirectory);
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", outputAssetFolder));
            string assets = Path.GetFullPath(Application.dataPath);
            if (!output.StartsWith(assets + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Output must be under Assets.");
            Directory.CreateDirectory(output);
            CopyTextures(source, output);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Smd weapon = Parse(Path.Combine(source, "weapon.smd"), true);
            Smd hands = Parse(Path.Combine(source, "hands.smd"), true);
            EnsureSameSkeleton(weapon.Bones, hands.Bones);

            var rootObject = new GameObject("AK47_ViewModel");
            Transform root = rootObject.transform;
            Transform rig = new GameObject("Rig").transform;
            rig.SetParent(root, false);
            Transform[] bones = BuildRig(weapon.Bones, rig);

            string assetRoot = outputAssetFolder.TrimEnd('/');
            CreateSkinnedPart("Weapon", weapon.Geometry, bones, rig, assetRoot);
            CreateSkinnedPart("Hands", hands.Geometry, bones, rig, assetRoot);

            var clips = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
            foreach (string file in Directory.GetFiles(source, "anim_*.smd").OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                Smd animation = Parse(file, false);
                EnsureSameSkeleton(weapon.Bones, animation.Bones);
                string name = Path.GetFileNameWithoutExtension(file).Substring(5);
                float fps = ReadSequenceFps(source, name);
                AnimationClip clip = BuildClip(name, animation, bones, root, fps);
                string clipPath = assetRoot + "/Animations/" + name + ".anim";
                EnsureAssetDirectory(clipPath);
                AssetDatabase.CreateAsset(clip, clipPath);
                clips.Add(name, clip);
            }

            Animator animator = rootObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = BuildAnimator(assetRoot, clips);
            string prefabPath = assetRoot + "/AK47_ViewModel.prefab";
            EnsureAssetDirectory(prefabPath);
            PrefabUtility.SaveAsPrefabAsset(rootObject, prefabPath);
            UnityEngine.Object.DestroyImmediate(rootObject);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void CopyTextures(string source, string output)
        {
            foreach (string file in Directory.GetFiles(source).Where(x => x.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase)))
            {
                string destination = Path.Combine(output, Path.GetFileName(file));
                if (!File.Exists(destination)) File.Copy(file, destination);
            }
        }

        private static void EnsureAssetDirectory(string assetPath)
        {
            string directory = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(directory) || AssetDatabase.IsValidFolder(directory)) return;
            string[] parts = directory.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static Smd Parse(string path, bool readGeometry)
        {
            string[] lines = File.ReadAllLines(path);
            var smd = new Smd();
            int i = 0;
            while (i < lines.Length)
            {
                string section = lines[i++].Trim();
                if (section == "nodes")
                {
                    while (i < lines.Length && lines[i].Trim() != "end")
                    {
                        string line = lines[i++].Trim();
                        if (line.Length == 0) continue;
                        int quote1 = line.IndexOf('"'), quote2 = line.IndexOf('"', quote1 + 1);
                        int id = int.Parse(line.Substring(0, line.IndexOf(' ')), Invariant);
                        string name = line.Substring(quote1 + 1, quote2 - quote1 - 1);
                        int parent = int.Parse(line.Substring(quote2 + 1).Trim(), Invariant);
                        smd.Bones.Add(new Bone { Id = id, Name = name, Parent = parent });
                    }
                    i++;
                }
                else if (section == "skeleton")
                {
                    while (i < lines.Length)
                    {
                        string line = lines[i++].Trim();
                        if (line == "end") break;
                        if (!line.StartsWith("time ", StringComparison.Ordinal)) continue;
                        var frame = new Frame { Time = int.Parse(line.Substring(5), Invariant) };
                        smd.Frames.Add(frame);
                        while (i < lines.Length)
                        {
                            string poseLine = lines[i].Trim();
                            if (poseLine == "end" || poseLine == "triangles" || poseLine.StartsWith("time ", StringComparison.Ordinal)) break;
                            i++;
                            if (poseLine.Length == 0) continue;
                            string[] p = poseLine.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                            int id = int.Parse(p[0], Invariant);
                            Vector3 pos = new Vector3(F(p[1]), F(p[2]), F(p[3]));
                            Vector3 euler = new Vector3(F(p[4]), F(p[5]), F(p[6])) * Mathf.Rad2Deg;
                            bool animationFile = Path.GetFileName(path).StartsWith("anim_", StringComparison.OrdinalIgnoreCase);
                            // Undo the exporter-only StudioMDL +90 degree root convention.
                            if (animationFile && smd.Bones[id].Parent < 0)
                            {
                                pos = new Vector3(-pos.y, pos.x, pos.z);
                                euler.z += 90f;
                            }
                            Quaternion rotation = Quaternion.Euler(euler);
                            frame.Poses[id] = new Pose { Position = ConvertPosition(pos), Rotation = ConvertRotation(rotation) };
                            if (!animationFile && smd.Frames.Count == 1)
                            {
                                smd.Bones[id].Position = pos;
                                smd.Bones[id].Rotation = rotation;
                            }
                        }
                    }
                }
                else if (section == "triangles" && readGeometry)
                {
                    smd.Geometry = new Geometry();
                    while (i < lines.Length)
                    {
                        string material = lines[i++].Trim();
                        if (material == "end") break;
                        int materialIndex = smd.Geometry.Materials.IndexOf(material);
                        if (materialIndex < 0)
                        {
                            materialIndex = smd.Geometry.Materials.Count;
                            smd.Geometry.Materials.Add(material);
                            smd.Geometry.Triangles.Add(new List<int>());
                        }
                        int a = AddVertex(smd.Geometry, lines[i++]);
                        int b = AddVertex(smd.Geometry, lines[i++]);
                        int c = AddVertex(smd.Geometry, lines[i++]);
                        // GoldSrc-to-Unity basis conversion reverses handedness, so reverse triangle winding.
                        smd.Geometry.Triangles[materialIndex].Add(a);
                        smd.Geometry.Triangles[materialIndex].Add(c);
                        smd.Geometry.Triangles[materialIndex].Add(b);
                    }
                }
            }
            if (smd.Bones.Count == 0 || smd.Frames.Count == 0)
                throw new InvalidDataException("SMD has no skeleton/frames: " + path);
            return smd;
        }

        private static int AddVertex(Geometry geometry, string line)
        {
            string[] p = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length < 9) throw new InvalidDataException("Invalid SMD vertex record.");
            geometry.Vertices.Add(new Vertex
            {
                Bone = int.Parse(p[0], Invariant),
                Position = ConvertPosition(new Vector3(F(p[1]), F(p[2]), F(p[3]))),
                Normal = ConvertDirection(new Vector3(F(p[4]), F(p[5]), F(p[6]))),
                Uv = new Vector2(F(p[7]), F(p[8]))
            });
            return geometry.Vertices.Count - 1;
        }

        private static float F(string value) => float.Parse(value, NumberStyles.Float, Invariant);
        private static Vector3 ConvertPosition(Vector3 p) => new Vector3(p.x, p.z, p.y) * GoldSrcToMeters;
        private static Vector3 ConvertDirection(Vector3 p) => new Vector3(p.x, p.z, p.y).normalized;
        private static Quaternion ConvertRotation(Quaternion q)
        {
            Matrix4x4 basis = Matrix4x4.identity;
            basis.m11 = 0; basis.m22 = 0; basis.m12 = 1; basis.m21 = 1;
            return (basis * Matrix4x4.Rotate(q) * basis.inverse).rotation;
        }

        private static Transform[] BuildRig(List<Bone> source, Transform parent)
        {
            var result = new Transform[source.Count];
            for (int i = 0; i < source.Count; i++)
            {
                Bone b = source[i];
                var go = new GameObject(b.Name);
                Transform t = go.transform;
                t.SetParent(b.Parent >= 0 ? result[b.Parent] : parent, false);
                t.localPosition = ConvertPosition(b.Position);
                t.localRotation = ConvertRotation(b.Rotation);
                result[i] = t;
            }
            return result;
        }

        private static void EnsureSameSkeleton(List<Bone> a, List<Bone> b)
        {
            if (a.Count != b.Count) throw new InvalidDataException("SMD skeleton bone count mismatch.");
            for (int i = 0; i < a.Count; i++)
                if (a[i].Id != b[i].Id || a[i].Name != b[i].Name || a[i].Parent != b[i].Parent)
                    throw new InvalidDataException("SMD skeleton hierarchy mismatch at bone " + i);
        }

        private static void CreateSkinnedPart(string name, Geometry geometry, Transform[] bones, Transform rig, string assetRoot)
        {
            var mesh = new Mesh { name = "AK47_" + name + "_Mesh" };
            mesh.vertices = geometry.Vertices.Select(v => v.Position).ToArray();
            mesh.normals = geometry.Vertices.Select(v => v.Normal).ToArray();
            mesh.uv = geometry.Vertices.Select(v => v.Uv).ToArray();
            var weights = new BoneWeight[geometry.Vertices.Count];
            for (int i = 0; i < weights.Length; i++)
            {
                int bone = geometry.Vertices[i].Bone;
                if (bone < 0 || bone >= bones.Length) throw new InvalidDataException("Vertex references an invalid bone.");
                weights[i].boneIndex0 = bone; weights[i].weight0 = 1f;
            }
            mesh.boneWeights = weights;
            mesh.subMeshCount = geometry.Triangles.Count;
            for (int i = 0; i < geometry.Triangles.Count; i++) mesh.SetTriangles(geometry.Triangles[i], i, false);
            mesh.bindposes = bones.Select(b => b.worldToLocalMatrix * rig.localToWorldMatrix).ToArray();
            mesh.RecalculateBounds();

            string meshPath = assetRoot + "/Meshes/" + name + ".asset";
            EnsureAssetDirectory(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);
            var go = new GameObject(name);
            go.transform.SetParent(rig, false);
            var renderer = go.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = mesh;
            renderer.bones = bones;
            renderer.rootBone = rig; // Shared parent for the model's multiple GoldSrc root bones.

            var materials = new List<Material>();
            foreach (string materialName in geometry.Materials)
            {
                string texturePath = assetRoot + "/" + materialName;
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                if (texture == null) throw new FileNotFoundException("Missing imported texture: " + texturePath);
                string matPath = assetRoot + "/Materials/" + Path.GetFileNameWithoutExtension(materialName) + ".mat";
                EnsureAssetDirectory(matPath);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    Shader shader = Shader.Find("Standard");
                    if (shader == null) throw new InvalidOperationException("Built-in Standard shader is unavailable.");
                    mat = new Material(shader) { name = Path.GetFileNameWithoutExtension(materialName), mainTexture = texture };
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                materials.Add(mat);
            }
            renderer.sharedMaterials = materials.ToArray();
            renderer.updateWhenOffscreen = false;
        }

        private static float ReadSequenceFps(string source, string sequenceName)
        {
            string manifest = File.ReadAllText(Path.Combine(source, "conversion_manifest.json"));
            string escaped = Regex.Escape(sequenceName);
            System.Text.RegularExpressions.Match match = Regex.Match(manifest, "\"name\"\\s*:\\s*\"" + escaped + "\"\\s*,\\s*\"fps\"\\s*:\\s*([0-9]+(?:\\.[0-9]+)?)");
            if (!match.Success) throw new InvalidDataException("Sequence FPS missing from conversion_manifest.json: " + sequenceName);
            return F(match.Groups[1].Value);
        }

        private static AnimationClip BuildClip(string name, Smd smd, Transform[] bones, Transform animatorRoot, float fps)
        {
            var clip = new AnimationClip { name = name, frameRate = fps };
            foreach (Frame frame in smd.Frames)
                foreach (var pair in frame.Poses)
                {
                    Transform bone = bones[pair.Key];
                    string path = AnimationUtility.CalculateTransformPath(bone, animatorRoot);
                    float time = frame.Time / fps;
                    AddCurve(clip, path, "m_LocalPosition.x", pair.Value.Position.x, time);
                    AddCurve(clip, path, "m_LocalPosition.y", pair.Value.Position.y, time);
                    AddCurve(clip, path, "m_LocalPosition.z", pair.Value.Position.z, time);
                    AddRotationCurves(clip, path, pair.Value.Rotation, time);
                }
            clip.EnsureQuaternionContinuity();
            return clip;
        }

        private static void AddCurve(AnimationClip clip, string path, string property, float value, float time)
        {
            var binding = EditorCurveBinding.FloatCurve(path, typeof(Transform), property);
            AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding) ?? new AnimationCurve();
            curve.AddKey(new Keyframe(time, value));
            AnimationUtility.SetEditorCurve(clip, binding, curve);
        }

        private static void AddRotationCurves(AnimationClip clip, string path, Quaternion q, float time)
        {
            string[] properties = { "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
            float[] values = { q.x, q.y, q.z, q.w };
            for (int i = 0; i < 4; i++)
            {
                var binding = EditorCurveBinding.FloatCurve(path, typeof(Transform), properties[i]);
                AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding) ?? new AnimationCurve();
                curve.AddKey(new Keyframe(time, values[i]));
                AnimationUtility.SetEditorCurve(clip, binding, curve);
            }
        }

        private static AnimatorController BuildAnimator(string root, Dictionary<string, AnimationClip> clips)
        {
            string path = root + "/AK47.controller";
            EnsureAssetDirectory(path);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState bindPose = machine.defaultState;
            bindPose.name = "BindPose";
            foreach (string trigger in new[] { "Draw", "Fire", "Reload", "ReloadFinished", "ReloadCancelled" })
                controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
            AddActionState(machine, bindPose, clips, "draw", "Draw");
            AddActionState(machine, bindPose, clips, "shoot1", "Fire");
            AddActionState(machine, bindPose, clips, "reload", "Reload", "ReloadFinished", "ReloadCancelled");
            return controller;
        }

        private static void AddActionState(AnimatorStateMachine machine, AnimatorState bindPose,
            Dictionary<string, AnimationClip> clips, string clipName, string trigger, params string[] interrupts)
        {
            if (!clips.TryGetValue(clipName, out AnimationClip clip)) return;
            AnimatorState state = machine.AddState(clipName);
            state.motion = clip;
            AnimatorStateTransition enter = bindPose.AddTransition(state);
            enter.hasExitTime = false; enter.duration = 0.03f;
            enter.AddCondition(AnimatorConditionMode.If, 0, trigger);
            AnimatorStateTransition exit = state.AddTransition(bindPose);
            exit.hasExitTime = true; exit.exitTime = 1f; exit.duration = 0.03f;
            foreach (string interrupt in interrupts)
            {
                AnimatorStateTransition cancel = state.AddTransition(bindPose);
                cancel.hasExitTime = false; cancel.duration = 0.03f;
                cancel.AddCondition(AnimatorConditionMode.If, 0, interrupt);
            }
        }
    }
}
#endif

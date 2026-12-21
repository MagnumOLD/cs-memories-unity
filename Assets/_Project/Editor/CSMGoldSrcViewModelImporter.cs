#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using CounterStrikeMemories.Combat;
using CounterStrikeMemories.Player;

namespace CounterStrikeMemories.Editor
{
    /// <summary>QC-driven importer for the approved original modcs GoldSrc first-person weapon models.</summary>
    public static class CSMGoldSrcViewModelImporter
    {
        private const float GoldSrcMetersPerUnit = 0.0254f;
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        private static readonly string[] ModelNames = {
            "v_ak47", "v_aug", "v_awp", "v_deagle", "v_elite", "v_fiveseven", "v_g3sg1",
            "v_glock18", "v_m4a1", "v_mp5", "v_p228", "v_scout", "v_sg552", "v_usp", "v_xm1014"
        };

        [Serializable] private sealed class Manifest { public ModelRecord[] models; }
        [Serializable] private sealed class ModelRecord
        {
            public string model;
            public string model_name;
            public string original_internal_name;
            public float scale;
            public BodyRecord[] reference_bodies;
            public AttachmentRecord[] attachments;
            public HitboxRecord[] hitboxes;
            public ControllerRecord[] bone_controllers;
            public string[] textures;
            public TextureModeRecord[] texture_render_modes;
            public SequenceRecord[] sequences;
            public string[] warnings;
        }
        [Serializable] private sealed class BodyRecord { public string name; public string smd; }
        [Serializable] private sealed class AttachmentRecord { public int index; public string bone; public float[] position_goldsrc; public bool valid; }
        [Serializable] private sealed class HitboxRecord { public int group; public string bone; public float[] minimum_goldsrc; public float[] maximum_goldsrc; }
        [Serializable] private sealed class ControllerRecord { public int index; public string bone; public string type; public float minimum; public float maximum; }
        [Serializable] private sealed class TextureModeRecord { public string texture; public string mode; }
        [Serializable] private sealed class SequenceRecord
        {
            public string name;
            public string[] source_smd;
            public float fps;
            public bool loop;
            public ActivityRecord activity;
            public BlendRecord blend;
            public EventRecord[] events;
        }
        [Serializable] private sealed class ActivityRecord { public string name; public float weight; }
        [Serializable] private sealed class BlendRecord { public string axis; public float minimum; public float maximum; }
        [Serializable] private sealed class EventRecord { public int id; public int frame; public string options; }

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

        [MenuItem("Counter-Strike Memories/Import Friend First-Person Weapon Models...")]
        private static void ImportAllMenu()
        {
            string source = EditorUtility.OpenFolderPanel("Select converted friend viewmodel folder", "", "");
            if (string.IsNullOrEmpty(source)) return;
            string output = EditorUtility.SaveFolderPanel("Select output folder inside Assets", "Assets", "FriendViewModels");
            if (string.IsNullOrEmpty(output)) return;
            string outputAssetPath = ToAssetPath(output);
            try
            {
                CopySounds(source, outputAssetPath);
                for (int i = 0; i < ModelNames.Length; i++)
                {
                    EditorUtility.DisplayProgressBar("GoldSrc viewmodel import", "Importing " + ModelNames[i], i / (float)ModelNames.Length);
                    ImportModel(Path.Combine(source, ModelNames[i]), outputAssetPath + "/" + ModelNames[i]);
                }
                EditorUtility.DisplayDialog("GoldSrc viewmodel import",
                    "All 15 supplied first-person weapon model asset sets were generated. Unity Editor visual and Play Mode validation is still required.", "OK");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("GoldSrc viewmodel import failed", ex.Message, "OK");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        [MenuItem("Counter-Strike Memories/Import Friend AK-47 ViewModel...")]
        private static void ImportAk47Menu() => ImportSingle("v_ak47");

        [MenuItem("Counter-Strike Memories/Import Friend M4A1 ViewModel...")]
        private static void ImportM4A1Menu() => ImportSingle("v_m4a1");

        private static void ImportSingle(string model)
        {
            string source = EditorUtility.OpenFolderPanel("Select converted friend viewmodel folder", "", "");
            if (string.IsNullOrEmpty(source)) return;
            string output = EditorUtility.SaveFolderPanel("Select output folder inside Assets", "Assets", model);
            if (string.IsNullOrEmpty(output)) return;
            try
            {
                string outputAssetPath = ToAssetPath(output);
                CopySounds(source, outputAssetPath);
                ImportModel(Path.Combine(source, model), outputAssetPath);
                EditorUtility.DisplayDialog(model + " import", "Meshes, animations, QC events, attachments, Animator and prefab generated. Visual validation remains required.", "OK");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog(model + " import failed", ex.Message, "OK");
            }
        }

        private static string ToAssetPath(string folder)
        {
            string assets = Path.GetFullPath(Application.dataPath);
            string full = Path.GetFullPath(folder);
            if (!full.StartsWith(assets + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Output must be a folder below this Unity project's Assets directory.");
            return "Assets" + full.Substring(assets.Length).Replace('\\', '/');
        }

        public static void ImportModel(string sourceDirectory, string outputAssetFolder)
        {
            string source = Path.GetFullPath(sourceDirectory);
            if (!Directory.Exists(source)) throw new DirectoryNotFoundException(source);
            string manifestPath = Path.Combine(Directory.GetParent(source)?.FullName ?? source, "viewmodel_import_manifest.json");
            if (!File.Exists(manifestPath)) throw new FileNotFoundException("viewmodel_import_manifest.json not found beside model folders.", manifestPath);
            Manifest manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(manifestPath));
            ModelRecord model = manifest.models.FirstOrDefault(x => string.Equals(x.model, Path.GetFileName(source), StringComparison.OrdinalIgnoreCase));
            if (model == null) throw new InvalidDataException("Model is absent from viewmodel_import_manifest.json: " + source);
            if (model.warnings != null)
                foreach (string warning in model.warnings) Debug.LogWarning("[" + model.model + "] " + warning);
            if (model.reference_bodies == null || model.reference_bodies.Length == 0) throw new InvalidDataException("Viewmodel has no reference bodies: " + model.model);

            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", outputAssetFolder));
            string assets = Path.GetFullPath(Application.dataPath);
            if (!output.StartsWith(assets + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Output must be under Assets.");
            Directory.CreateDirectory(output);
            string assetRoot = outputAssetFolder.TrimEnd('/');
            CopyTextures(source, output);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Smd reference = Parse(Path.Combine(source, model.reference_bodies[0].smd), true, model.scale);
            ValidateReference(model, reference);
            GameObject prefabRoot = new GameObject(model.model);
            try
            {
                Transform rig = new GameObject("Rig").transform;
                rig.SetParent(prefabRoot.transform, false);
                Transform[] bones = BuildRig(reference.Bones, rig);

                foreach (BodyRecord body in model.reference_bodies)
                {
                    Smd bodySmd = string.Equals(body.smd, model.reference_bodies[0].smd, StringComparison.OrdinalIgnoreCase)
                        ? reference : Parse(Path.Combine(source, body.smd), true, model.scale);
                    EnsureSameSkeleton(reference.Bones, bodySmd.Bones, body.smd);
                    CreateSkinnedPart(model.model, body.name + "_" + Path.GetFileNameWithoutExtension(body.smd),
                        bodySmd.Geometry, bones, rig, assetRoot);
                }

                var clips = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
                var sequenceClips = new Dictionary<string, AnimationClip[]>(StringComparer.OrdinalIgnoreCase);
                var runtimeSequences = new List<CSMGoldSrcWeaponViewModelData.Sequence>();
                foreach (SequenceRecord sequence in model.sequences)
                {
                    if (sequence.blend != null)
                        throw new InvalidDataException("Unexpected blended viewmodel sequence requires explicit blend thresholds: " + sequence.name);
                    if (sequence.source_smd == null || sequence.source_smd.Length != 1)
                        throw new InvalidDataException("Expected one SMD source per viewmodel sequence: " + sequence.name);
                    string smdName = sequence.source_smd[0];
                    if (!clips.TryGetValue(smdName, out AnimationClip clip))
                    {
                        Smd animation = Parse(Path.Combine(source, smdName.Replace('/', Path.DirectorySeparatorChar) + ".smd"), false, model.scale);
                        EnsureSameSkeleton(reference.Bones, animation.Bones, smdName);
                        clip = BuildClip(model.model + "_" + Path.GetFileName(smdName), animation, bones,
                            prefabRoot.transform, sequence.fps, sequence.loop);
                        string clipPath = assetRoot + "/Animations/" + SanitizeAssetName(smdName) + ".anim";
                        EnsureAssetDirectory(clipPath);
                        CreateOrReplaceAsset(clip, clipPath);
                        clips.Add(smdName, clip);
                    }
                    sequenceClips.Add(sequence.name, new[] { clip });
                    runtimeSequences.Add(ToRuntimeSequence(sequence));
                }

                string idleName = FindIdleSequence(model.sequences);
                if (string.IsNullOrEmpty(idleName))
                {
                    idleName = "__reference_idle";
                    AnimationClip idleClip = BuildClip(model.model + "_ReferenceIdle", reference, bones,
                        prefabRoot.transform, 30f, true);
                    string idlePath = assetRoot + "/Animations/__reference_idle.anim";
                    EnsureAssetDirectory(idlePath);
                    CreateOrReplaceAsset(idleClip, idlePath);
                    sequenceClips[idleName] = new[] { idleClip };
                    runtimeSequences.Add(new CSMGoldSrcWeaponViewModelData.Sequence
                    {
                        name = idleName, fps = 30f, loop = true,
                        sourceSmd = new[] { model.reference_bodies[0].smd },
                        events = Array.Empty<CSMGoldSrcWeaponViewModelData.Event>()
                    });
                }

                Transform skeletonRoot = bones.FirstOrDefault(x => x.parent == rig);
                Avatar avatar = AvatarBuilder.BuildGenericAvatar(prefabRoot, skeletonRoot != null ? skeletonRoot.name : string.Empty);
                if (avatar == null || !avatar.isValid)
                    throw new InvalidDataException("Unity could not build a valid Generic Avatar for " + model.model);
                avatar.name = model.model + "_Avatar";
                string avatarPath = assetRoot + "/Avatar.asset";
                EnsureAssetDirectory(avatarPath);
                CreateOrReplaceAsset(avatar, avatarPath);

                Animator animator = prefabRoot.AddComponent<Animator>();
                animator.avatar = avatar;
                animator.applyRootMotion = false;
                animator.runtimeAnimatorController = BuildAnimator(assetRoot, sequenceClips, model.sequences, idleName);

                var data = ScriptableObject.CreateInstance<CSMGoldSrcWeaponViewModelData>();
                data.Initialize(model.model, model.original_internal_name, idleName, runtimeSequences.ToArray(),
                    ToRuntimeAttachments(model.attachments, model.scale), ToRuntimeHitboxes(model.hitboxes, model.scale),
                    model.warnings ?? Array.Empty<string>(), ToRuntimeTextureModes(model.texture_render_modes),
                    ToRuntimeControllers(model.bone_controllers));
                string dataPath = assetRoot + "/" + model.model + "_ViewModelData.asset";
                EnsureAssetDirectory(dataPath);
                CreateOrReplaceAsset(data, dataPath);

                CSMGoldSrcViewModelAnimator driver = prefabRoot.AddComponent<CSMGoldSrcViewModelAnimator>();
                driver.Initialize(animator, data);
                CreateAttachments(bones, model.attachments, driver, model.scale);

                string prefabPath = assetRoot + "/" + model.model + ".prefab";
                EnsureAssetDirectory(prefabPath);
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                ValidateGeneratedPrefab(prefabPath, model, runtimeSequences.Count);
            }
            finally { UnityEngine.Object.DestroyImmediate(prefabRoot); }
        }

        private static void ValidateGeneratedPrefab(string prefabPath, ModelRecord model, int expectedSequenceCount)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) throw new InvalidDataException("Generated viewmodel prefab could not be loaded: " + prefabPath);
            Animator animator = prefab.GetComponent<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isValid)
                throw new InvalidDataException(model.model + ": generated viewmodel has no valid Generic Avatar.");
            if (!(animator.runtimeAnimatorController is AnimatorController controller))
                throw new InvalidDataException(model.model + ": generated viewmodel has no Animator Controller.");

            var states = controller.layers[0].stateMachine.states;
            if (states.Length < expectedSequenceCount)
                throw new InvalidDataException(model.model + ": Animator state count is lower than the QC sequence count.");
            foreach (SequenceRecord sequence in model.sequences)
                if (!states.Any(x => string.Equals(x.state.name, sequence.name, StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidDataException(model.model + ": missing Animator state " + sequence.name);

            SkinnedMeshRenderer[] renderers = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (renderers.Length < model.reference_bodies.Length)
                throw new InvalidDataException(model.model + ": one or more reference body meshes were not imported.");
            foreach (SkinnedMeshRenderer renderer in renderers)
            {
                if (renderer.sharedMesh == null || renderer.rootBone == null ||
                    renderer.bones == null || renderer.bones.Length != renderer.sharedMesh.bindposes.Length)
                    throw new InvalidDataException(model.model + ": invalid skinned mesh binding on " + renderer.name);
                if (renderer.sharedMaterials.Length != renderer.sharedMesh.subMeshCount)
                    throw new InvalidDataException(model.model + ": material/submesh count mismatch on " + renderer.name);
            }

            CSMGoldSrcViewModelAnimator driver = prefab.GetComponent<CSMGoldSrcViewModelAnimator>();
            if (driver == null || driver.ModelData == null || driver.ModelData.Sequences.Length != expectedSequenceCount)
                throw new InvalidDataException(model.model + ": runtime viewmodel metadata is missing or incomplete.");
            foreach (AttachmentRecord attachment in model.attachments ?? Array.Empty<AttachmentRecord>())
                if (attachment.valid && driver.GetAttachment(attachment.index) == null)
                    throw new InvalidDataException(model.model + ": imported attachment missing: " + attachment.index);
        }

        private static string FindIdleSequence(SequenceRecord[] sequences)
        {
            string[] candidates = { "idle", "idle1", "idle2", "idle3" };
            foreach (string candidate in candidates)
            {
                SequenceRecord match = sequences.FirstOrDefault(x => string.Equals(x.name, candidate, StringComparison.OrdinalIgnoreCase));
                if (match != null) return match.name;
            }
            return null;
        }

        private static void ValidateReference(ModelRecord model, Smd reference)
        {
            if (reference.Geometry == null || reference.Geometry.Vertices.Count == 0)
                throw new InvalidDataException("Reference mesh has no triangles: " + model.model);
            foreach (Vertex vertex in reference.Geometry.Vertices)
                if (vertex.Bone < 0 || vertex.Bone >= reference.Bones.Count)
                    throw new InvalidDataException("Reference mesh has invalid bone index: " + model.model);
            foreach (AttachmentRecord attachment in model.attachments ?? Array.Empty<AttachmentRecord>())
            {
                if (!attachment.valid) continue;
                if (!reference.Bones.Any(b => b.Name == attachment.bone))
                    throw new InvalidDataException("Attachment references unknown bone: " + model.model + "/" + attachment.bone);
            }
        }

        private static string SanitizeAssetName(string name) =>
            string.Join("_", name.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries));

        private static void CopySounds(string sourceRoot, string outputAssetFolder)
        {
            string sourceSounds = Path.Combine(sourceRoot, "sound");
            if (!Directory.Exists(sourceSounds)) return;
            string destinationRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", outputAssetFolder, "Resources", "Sounds"));
            Directory.CreateDirectory(destinationRoot);
            foreach (string file in Directory.GetFiles(sourceSounds, "*.wav", SearchOption.AllDirectories))
            {
                string relative = file.Substring(sourceSounds.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string destination = Path.Combine(destinationRoot, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                File.Copy(file, destination, true);
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static void CopyTextures(string source, string output)
        {
            foreach (string file in Directory.GetFiles(Path.Combine(source, "textures"), "*", SearchOption.AllDirectories)
                .Where(x => x.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase)))
                File.Copy(file, Path.Combine(output, Path.GetFileName(file)), true);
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

        private static void CreateOrReplaceAsset(UnityEngine.Object asset, string path)
        {
            if (AssetDatabase.LoadMainAssetAtPath(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
        }

        private static Smd Parse(string path, bool readGeometry, float modelScale)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("SMD source missing.", path);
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
                        int q1 = line.IndexOf('"'), q2 = line.IndexOf('"', q1 + 1);
                        if (q1 < 0 || q2 <= q1) throw new InvalidDataException("Invalid SMD node: " + line);
                        string[] prefix = line.Substring(0, q1).Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                        smd.Bones.Add(new Bone
                        {
                            Id = int.Parse(prefix[0], Invariant),
                            Name = line.Substring(q1 + 1, q2 - q1 - 1),
                            Parent = int.Parse(line.Substring(q2 + 1).Trim(), Invariant)
                        });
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
                            if (p.Length < 7) throw new InvalidDataException("Invalid SMD pose in " + path);
                            int id = int.Parse(p[0], Invariant);
                            Vector3 pos = ConvertPosition(new Vector3(F(p[1]), F(p[2]), F(p[3])), modelScale);
                            Vector3 euler = new Vector3(F(p[4]), F(p[5]), F(p[6])) * Mathf.Rad2Deg;
                            Quaternion rotation = ConvertRotation(Quaternion.Euler(euler));
                            frame.Poses[id] = new Pose { Position = pos, Rotation = rotation };
                            if (id < 0 || id >= smd.Bones.Count) throw new InvalidDataException("Invalid bone index in " + path);
                            if (smd.Frames.Count == 1)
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
                        if (material.Length == 0) continue;
                        int materialIndex = smd.Geometry.Materials.FindIndex(x => string.Equals(x, material, StringComparison.OrdinalIgnoreCase));
                        if (materialIndex < 0)
                        {
                            materialIndex = smd.Geometry.Materials.Count;
                            smd.Geometry.Materials.Add(material);
                            smd.Geometry.Triangles.Add(new List<int>());
                        }
                        int a = AddVertex(smd.Geometry, lines[i++], modelScale);
                        int b = AddVertex(smd.Geometry, lines[i++], modelScale);
                        int c = AddVertex(smd.Geometry, lines[i++], modelScale);
                        smd.Geometry.Triangles[materialIndex].Add(a);
                        smd.Geometry.Triangles[materialIndex].Add(c);
                        smd.Geometry.Triangles[materialIndex].Add(b);
                    }
                }
            }
            if (smd.Bones.Count == 0 || smd.Frames.Count == 0) throw new InvalidDataException("SMD has no skeleton/frames: " + path);
            return smd;
        }

        private static int AddVertex(Geometry geometry, string line, float modelScale)
        {
            string[] p = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length < 9) throw new InvalidDataException("Invalid SMD vertex record.");
            geometry.Vertices.Add(new Vertex
            {
                Bone = int.Parse(p[0], Invariant),
                Position = ConvertPosition(new Vector3(F(p[1]), F(p[2]), F(p[3])), modelScale),
                Normal = ConvertDirection(new Vector3(F(p[4]), F(p[5]), F(p[6]))),
                Uv = new Vector2(F(p[7]), F(p[8]))
            });
            return geometry.Vertices.Count - 1;
        }

        private static float F(string value) => float.Parse(value, NumberStyles.Float, Invariant);
        private static Vector3 ConvertPosition(Vector3 p, float scale) => new Vector3(p.x, p.z, p.y) * (GoldSrcMetersPerUnit * scale);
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
                Bone bone = source[i];
                if (bone.Id != i || bone.Parent >= i || bone.Parent < -1)
                    throw new InvalidDataException("Invalid bone order or parent: " + bone.Name);
                var go = new GameObject(bone.Name);
                Transform transform = go.transform;
                transform.SetParent(bone.Parent >= 0 ? result[bone.Parent] : parent, false);
                transform.localPosition = bone.Position;
                transform.localRotation = bone.Rotation;
                result[i] = transform;
            }
            return result;
        }

        private static void EnsureSameSkeleton(List<Bone> a, List<Bone> b, string source)
        {
            if (a.Count != b.Count) throw new InvalidDataException("Skeleton bone count mismatch: " + source);
            for (int i = 0; i < a.Count; i++)
                if (a[i].Id != b[i].Id || a[i].Name != b[i].Name || a[i].Parent != b[i].Parent)
                    throw new InvalidDataException("Skeleton hierarchy mismatch at bone " + i + ": " + source);
        }

        private static GameObject CreateSkinnedPart(string model, string name, Geometry geometry,
            Transform[] bones, Transform rig, string assetRoot)
        {
            if (geometry == null || geometry.Vertices.Count == 0) throw new InvalidDataException("Empty reference geometry: " + name);
            var mesh = new Mesh { name = model + "_" + SanitizeAssetName(name) + "_Mesh" };
            if (geometry.Vertices.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = geometry.Vertices.Select(v => v.Position).ToArray();
            mesh.normals = geometry.Vertices.Select(v => v.Normal).ToArray();
            mesh.uv = geometry.Vertices.Select(v => v.Uv).ToArray();
            var weights = new BoneWeight[geometry.Vertices.Count];
            for (int i = 0; i < weights.Length; i++)
            {
                int bone = geometry.Vertices[i].Bone;
                if (bone < 0 || bone >= bones.Length) throw new InvalidDataException("Invalid vertex bone index.");
                weights[i].boneIndex0 = bone; weights[i].weight0 = 1f;
            }
            mesh.boneWeights = weights;
            mesh.subMeshCount = geometry.Triangles.Count;
            for (int i = 0; i < geometry.Triangles.Count; i++) mesh.SetTriangles(geometry.Triangles[i], i, false);
            mesh.bindposes = bones.Select(b => b.worldToLocalMatrix * rig.localToWorldMatrix).ToArray();
            mesh.RecalculateBounds();

            string meshPath = assetRoot + "/Meshes/" + SanitizeAssetName(name) + ".asset";
            EnsureAssetDirectory(meshPath);
            CreateOrReplaceAsset(mesh, meshPath);
            var go = new GameObject(name);
            go.transform.SetParent(rig, false);
            var renderer = go.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = mesh;
            renderer.bones = bones;
            renderer.rootBone = bones.FirstOrDefault(x => x.parent == rig) ?? rig;

            var materials = new List<Material>();
            foreach (string materialName in geometry.Materials)
            {
                string fileName = Path.GetFileName(materialName);
                string texturePath = FindAssetTexture(assetRoot, fileName);
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                if (texture == null) throw new FileNotFoundException("Imported viewmodel texture missing: " + fileName);
                string materialPath = assetRoot + "/Materials/" + Path.GetFileNameWithoutExtension(fileName) + ".mat";
                EnsureAssetDirectory(materialPath);
                Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (material == null)
                {
                    Shader shader = Shader.Find("Standard");
                    if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
                    if (shader == null) throw new InvalidOperationException("No compatible Lit shader found.");
                    material = new Material(shader) { name = Path.GetFileNameWithoutExtension(fileName) };
                    CreateOrReplaceAsset(material, materialPath);
                }
                material.mainTexture = texture;
                EditorUtility.SetDirty(material);
                materials.Add(material);
            }
            renderer.sharedMaterials = materials.ToArray();
            return go;
        }

        private static string FindAssetTexture(string assetRoot, string fileName)
        {
            foreach (string guid in AssetDatabase.FindAssets(Path.GetFileNameWithoutExtension(fileName) + " t:Texture2D", new[] { assetRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.Equals(Path.GetFileName(path), fileName, StringComparison.OrdinalIgnoreCase)) return path;
            }
            throw new FileNotFoundException("Texture asset not found: " + fileName);
        }

        private static AnimationClip BuildClip(string name, Smd smd, Transform[] bones, Transform root, float fps, bool loop)
        {
            if (fps <= 0f) throw new InvalidDataException("Invalid sequence FPS: " + name);
            var clip = new AnimationClip { name = name, frameRate = fps };
            var curves = new Dictionary<string, AnimationCurve>();
            foreach (Frame frame in smd.Frames)
            {
                float time = frame.Time / fps;
                foreach (var pair in frame.Poses)
                {
                    string path = AnimationUtility.CalculateTransformPath(bones[pair.Key], root);
                    Pose pose = pair.Value;
                    AddCurve(curves, path, "m_LocalPosition.x", pose.Position.x, time);
                    AddCurve(curves, path, "m_LocalPosition.y", pose.Position.y, time);
                    AddCurve(curves, path, "m_LocalPosition.z", pose.Position.z, time);
                    AddCurve(curves, path, "m_LocalRotation.x", pose.Rotation.x, time);
                    AddCurve(curves, path, "m_LocalRotation.y", pose.Rotation.y, time);
                    AddCurve(curves, path, "m_LocalRotation.z", pose.Rotation.z, time);
                    AddCurve(curves, path, "m_LocalRotation.w", pose.Rotation.w, time);
                }
            }
            float terminalTime = (smd.Frames.Max(frame => frame.Time) + 1f) / fps;
            foreach (var item in curves)
            {
                AnimationCurve curve = item.Value;
                if (curve.length > 0)
                {
                    Keyframe last = curve.keys[curve.length - 1];
                    if (last.time < terminalTime) curve.AddKey(new Keyframe(terminalTime, last.value));
                }
                int split = item.Key.IndexOf('|');
                AnimationUtility.SetEditorCurve(clip,
                    EditorCurveBinding.FloatCurve(item.Key.Substring(0, split), typeof(Transform), item.Key.Substring(split + 1)), curve);
            }
            clip.EnsureQuaternionContinuity();
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return clip;
        }

        private static void AddCurve(Dictionary<string, AnimationCurve> curves, string path, string property, float value, float time)
        {
            string key = path + "|" + property;
            if (!curves.TryGetValue(key, out AnimationCurve curve)) curves.Add(key, curve = new AnimationCurve());
            curve.AddKey(new Keyframe(time, value));
        }

        private static AnimatorController BuildAnimator(string assetRoot, Dictionary<string, AnimationClip[]> clips,
            SequenceRecord[] sequences, string idleName)
        {
            string controllerPath = assetRoot + "/ViewModel.controller";
            EnsureAssetDirectory(controllerPath);
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null) AssetDatabase.DeleteAsset(controllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState defaultState = null;
            foreach (SequenceRecord sequence in sequences)
            {
                if (!clips.TryGetValue(sequence.name, out AnimationClip[] source)) continue;
                AnimatorState state = machine.AddState(sequence.name);
                state.motion = source[0];
                if (sequence.events != null && sequence.events.Length > 0)
                {
                    CSMGoldSrcSequenceEventBehaviour behaviour = state.AddStateMachineBehaviour<CSMGoldSrcSequenceEventBehaviour>();
                    behaviour.Initialize(sequence.events.Select(x => new CSMGoldSrcWeaponViewModelData.Event {
                        id = x.id, frame = x.frame, options = x.options
                    }).ToArray(), source[0].length * sequence.fps, sequence.loop);
                }
                if (string.Equals(sequence.name, idleName, StringComparison.OrdinalIgnoreCase)) defaultState = state;
            }
            if (!clips.TryGetValue(idleName, out AnimationClip[] idleClips)) throw new InvalidDataException("Idle state clip missing: " + idleName);
            if (defaultState == null)
            {
                defaultState = machine.AddState(idleName);
                defaultState.motion = idleClips[0];
            }
            machine.defaultState = defaultState;
            return controller;
        }

        private static void CreateAttachments(Transform[] bones, AttachmentRecord[] source, CSMGoldSrcViewModelAnimator driver, float modelScale)
        {
            if (source == null) return;
            foreach (AttachmentRecord item in source)
            {
                if (!item.valid) continue;
                Transform bone = bones.First(x => string.Equals(x.name, item.bone, StringComparison.Ordinal));
                var attachment = new GameObject("Attachment_" + item.index).transform;
                attachment.SetParent(bone, false);
                attachment.localPosition = ConvertPosition(new Vector3(item.position_goldsrc[0], item.position_goldsrc[1], item.position_goldsrc[2]), modelScale);
                driver.RegisterAttachment(item.index, attachment);
            }
        }

        private static CSMGoldSrcWeaponViewModelData.Sequence ToRuntimeSequence(SequenceRecord source) =>
            new CSMGoldSrcWeaponViewModelData.Sequence {
                name = source.name, fps = source.fps, loop = source.loop,
                sourceSmd = source.source_smd,
                activity = source.activity != null ? source.activity.name : string.Empty,
                blendAxis = source.blend != null ? source.blend.axis : string.Empty,
                blendMinimum = source.blend != null ? source.blend.minimum : 0f,
                blendMaximum = source.blend != null ? source.blend.maximum : 0f,
                events = source.events == null ? Array.Empty<CSMGoldSrcWeaponViewModelData.Event>() :
                    source.events.Select(x => new CSMGoldSrcWeaponViewModelData.Event { id = x.id, frame = x.frame, options = x.options }).ToArray()
            };

        private static CSMGoldSrcWeaponViewModelData.Attachment[] ToRuntimeAttachments(AttachmentRecord[] source, float modelScale)
        {
            if (source == null) return Array.Empty<CSMGoldSrcWeaponViewModelData.Attachment>();
            return source.Select(x => new CSMGoldSrcWeaponViewModelData.Attachment {
                index = x.index, bone = x.bone, valid = x.valid,
                localPosition = x.valid ? ConvertPosition(new Vector3(x.position_goldsrc[0], x.position_goldsrc[1], x.position_goldsrc[2]), modelScale) : Vector3.zero
            }).ToArray();
        }

        private static CSMGoldSrcWeaponViewModelData.Hitbox[] ToRuntimeHitboxes(HitboxRecord[] source, float modelScale)
        {
            if (source == null) return Array.Empty<CSMGoldSrcWeaponViewModelData.Hitbox>();
            return source.Select(x => new CSMGoldSrcWeaponViewModelData.Hitbox {
                group = x.group, bone = x.bone,
                minimum = ConvertPosition(new Vector3(x.minimum_goldsrc[0], x.minimum_goldsrc[1], x.minimum_goldsrc[2]), modelScale),
                maximum = ConvertPosition(new Vector3(x.maximum_goldsrc[0], x.maximum_goldsrc[1], x.maximum_goldsrc[2]), modelScale)
            }).ToArray();
        }

        private static CSMGoldSrcWeaponViewModelData.BoneController[] ToRuntimeControllers(ControllerRecord[] source)
        {
            if (source == null) return Array.Empty<CSMGoldSrcWeaponViewModelData.BoneController>();
            return source.Select(x => new CSMGoldSrcWeaponViewModelData.BoneController {
                index = x.index, bone = x.bone, type = x.type, minimum = x.minimum, maximum = x.maximum
            }).ToArray();
        }

        private static CSMGoldSrcWeaponViewModelData.TextureRenderMode[] ToRuntimeTextureModes(TextureModeRecord[] source)
        {
            if (source == null) return Array.Empty<CSMGoldSrcWeaponViewModelData.TextureRenderMode>();
            return source.Select(x => new CSMGoldSrcWeaponViewModelData.TextureRenderMode { texture = x.texture, mode = x.mode }).ToArray();
        }

        private static Vector3 ConvertPosition(Vector3 p, float scale) => new Vector3(p.x, p.z, p.y) * (GoldSrcMetersPerUnit * scale);
    }
}
#endif
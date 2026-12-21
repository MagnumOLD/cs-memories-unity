#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.SceneManagement;
using CounterStrikeMemories.Combat;
using CounterStrikeMemories.Player;

namespace CounterStrikeMemories.Editor
{
    /// <summary>
    /// Imports one or all classic GoldSrc player models from the FWGS mdldec SMD/QC conversion.
    /// Source MDLs and generated derived assets stay local to the developer's Unity project.
    /// </summary>
    public static class CSMClassicPlayerModelImporter
    {
        private const float GoldSrcToMeters = 0.0254f;
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        private static readonly string[] ModelNames = { "gign", "urban", "arctic", "gsg9", "guerilla", "leet", "sas", "terror", "vip" };
        private const string BundledGignPackageAssetPath = "Assets/SourceAssets/Converted/classic-gign-conversion.zip";
        private const string BundledGignOutputAssetPath = "Assets/_Project/Art/PlayerModels/GIGN";

        [Serializable] private sealed class Manifest { public ModelRecord[] models; }
        [Serializable] private sealed class ModelRecord
        {
            public string model;
            public string model_name;
            public BodyRecord[] reference_bodies;
            public BodyGroupRecord[] bodygroups;
            public AttachmentRecord[] attachments;
            public HitboxRecord[] hitboxes;
            public ControllerRecord[] bone_controllers;
            public string[] textures;
            public TextureModeRecord[] texture_render_modes;
            public SequenceRecord[] sequences;
        }
        [Serializable] private sealed class BodyRecord { public string name; public string smd; }
        [Serializable] private sealed class BodyGroupRecord { public string name; public BodyOptionRecord[] options; }
        [Serializable] private sealed class BodyOptionRecord { public string type; public string smd; }
        [Serializable] private sealed class AttachmentRecord { public int index; public string bone; public float[] position_goldsrc; }
        [Serializable] private sealed class HitboxRecord { public int group; public string bone; public float[] minimum_goldsrc; public float[] maximum_goldsrc; }
        [Serializable] private sealed class ControllerRecord { public string name; public string bone; public string type; public float minimum; public float maximum; }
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
            public string[] movement_flags;
        }
        [Serializable] private sealed class ActivityRecord { public string name; public float weight; }
        [Serializable] private sealed class BlendRecord { public string axis; public float minimum; public float maximum; public float[] thresholds; }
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

        public static bool ImportBundledGignIfNeeded()
        {
            const string prefabPath = BundledGignOutputAssetPath + "/GIGN.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
                return true;

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string package = Path.Combine(projectRoot, BundledGignPackageAssetPath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(package))
            {
                Debug.LogWarning("Bundled original classic GIGN conversion package is missing: " + package);
                return false;
            }

            string extractionRoot = Path.Combine(projectRoot, "Library", "CSM", "ClassicGignConversion");
            if (Directory.Exists(extractionRoot))
                Directory.Delete(extractionRoot, true);
            Directory.CreateDirectory(extractionRoot);
            string rootPrefix = extractionRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            using (FileStream file = File.OpenRead(package))
            using (ZipArchive archive = new ZipArchive(file, ZipArchiveMode.Read))
            {
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    string relative = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
                    string destination = Path.GetFullPath(Path.Combine(extractionRoot, relative));
                    if (!destination.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Unsafe path in GIGN conversion package: " + entry.FullName);
                    if (entry.FullName.EndsWith("/", StringComparison.Ordinal))
                    {
                        Directory.CreateDirectory(destination);
                        continue;
                    }
                    Directory.CreateDirectory(Path.GetDirectoryName(destination));
                    using (Stream input = entry.Open())
                    using (FileStream output = File.Create(destination))
                        input.CopyTo(output);
                }
            }

            string modelFolder = Path.Combine(extractionRoot, "gign");
            if (!Directory.Exists(modelFolder) || !File.Exists(Path.Combine(extractionRoot, "player_import_manifest.json")))
                throw new InvalidDataException("Bundled GIGN package is missing its model folder or manifest.");
            ImportModel(modelFolder, BundledGignOutputAssetPath);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
        }

        [MenuItem("Counter-Strike Memories/Import Classic Player Model (GIGN)...")]
        private static void ImportGignMenu() => ImportSelected("gign");

        [MenuItem("Counter-Strike Memories/Import Classic Player Model (Urban)...")]
        private static void ImportUrbanMenu() => ImportSelected("urban");

        [MenuItem("Counter-Strike Memories/Import All Classic Player Models...")]
        private static void ImportAllMenu()
        {
            string source = EditorUtility.OpenFolderPanel("Select extracted classic player conversion folder", "", "");
            if (string.IsNullOrEmpty(source)) return;
            string output = EditorUtility.SaveFolderPanel("Select output folder inside Assets", "Assets", "ClassicPlayerModels");
            if (string.IsNullOrEmpty(output)) return;
            string outputAssetPath = ToAssetPath(output);
            try
            {
                foreach (string model in ModelNames)
                {
                    EditorUtility.DisplayProgressBar("Classic player import", "Importing " + model, Array.IndexOf(ModelNames, model) / (float)ModelNames.Length);
                    ImportModel(Path.Combine(source, model), outputAssetPath + "/" + model.ToUpperInvariant());
                }
                if (SceneManager.GetActiveScene().path == "Assets/_Project/Scenes/de_dust2.unity")
                    CSMDust2LocalPlayerBuilder.BindImportedGignModel(outputAssetPath + "/GIGN/GIGN.prefab");
                EditorUtility.DisplayDialog("Classic player import", "All nine player model asset sets were generated. Visual fidelity, Animator playback and runtime integration still require Unity Editor inspection.", "OK");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Classic player import failed", ex.Message, "OK");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        private static void ImportSelected(string model)
        {
            string source = EditorUtility.OpenFolderPanel("Select extracted classic player conversion folder", "", "");
            if (string.IsNullOrEmpty(source)) return;
            string modelFolder = Path.Combine(source, model);
            string output = EditorUtility.SaveFolderPanel("Select output folder inside Assets", "Assets", model.ToUpperInvariant());
            if (string.IsNullOrEmpty(output)) return;
            try
            {
                ImportModel(modelFolder, ToAssetPath(output));
                if (model == "gign" && SceneManager.GetActiveScene().path == "Assets/_Project/Scenes/de_dust2.unity")
                    CSMDust2LocalPlayerBuilder.BindImportedGignModel(ToAssetPath(output) + "/GIGN.prefab");
                EditorUtility.DisplayDialog(model.ToUpperInvariant() + " import", "Meshes, textures, skeleton, sequence clips, blend trees, QC metadata and prefab generated. Visual and Play Mode validation remain necessary.", "OK");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog(model.ToUpperInvariant() + " import failed", ex.Message, "OK");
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
            if (!Directory.Exists(sourceDirectory)) throw new DirectoryNotFoundException(sourceDirectory);
            string source = Path.GetFullPath(sourceDirectory);
            string manifestPath = Path.Combine(Path.GetDirectoryName(source), "player_import_manifest.json");
            if (!File.Exists(manifestPath))
                manifestPath = Path.Combine(Directory.GetParent(source)?.FullName ?? source, "player_import_manifest.json");
            if (!File.Exists(manifestPath)) throw new FileNotFoundException("player_import_manifest.json not found beside the model folders.", manifestPath);

            Manifest manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(manifestPath));
            ModelRecord model = manifest.models.FirstOrDefault(x => string.Equals(x.model, Path.GetFileName(source), StringComparison.OrdinalIgnoreCase));
            if (model == null) throw new InvalidDataException("Model is absent from player_import_manifest.json: " + source);
            if (model.reference_bodies == null || model.reference_bodies.Length == 0) throw new InvalidDataException("Model has no reference body.");

            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", outputAssetFolder));
            string assets = Path.GetFullPath(Application.dataPath);
            if (!output.StartsWith(assets + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Output must be under Assets.");
            Directory.CreateDirectory(output);
            string assetRoot = outputAssetFolder.TrimEnd('/');
            CopyTextures(source, output);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            string referencePath = Path.Combine(source, model.reference_bodies[0].smd.Replace('/', Path.DirectorySeparatorChar));
            Smd reference = Parse(referencePath, true);
            ValidateReference(model, reference);
            Transform root = null;
            GameObject prefabRoot = new GameObject(model.model.ToUpperInvariant());
            try
            {
                root = prefabRoot.transform;
                Transform rig = new GameObject("Rig").transform;
                rig.SetParent(root, false);
                Transform[] bones = BuildRig(reference.Bones, rig);

                foreach (BodyRecord body in model.reference_bodies)
                {
                    Smd bodySmd = body.smd == model.reference_bodies[0].smd ? reference :
                        Parse(Path.Combine(source, body.smd.Replace('/', Path.DirectorySeparatorChar)), true);
                    EnsureSameSkeleton(reference.Bones, bodySmd.Bones, body.smd);
                    CreateSkinnedPart(model.model, body.name, bodySmd.Geometry, bones, rig, assetRoot);
                }

                var bodygroupRuntime = prefabRoot.AddComponent<CSMGoldSrcPlayerModelInstance>();
                bodygroupRuntime.InitializePrefabMetadata(model.model);

                if (model.bodygroups != null)
                {
                    foreach (BodyGroupRecord group in model.bodygroups)
                    {
                        if (group.options == null) continue;
                        foreach (BodyOptionRecord option in group.options)
                        {
                            if (string.Equals(option.type, "blank", StringComparison.OrdinalIgnoreCase))
                            {
                                bodygroupRuntime.RegisterBodygroupOption(group.name, "blank", null);
                                continue;
                            }
                            if (!string.Equals(option.type, "studio", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(option.smd)) continue;
                            Smd accessory = Parse(Path.Combine(source, option.smd.Replace('/', Path.DirectorySeparatorChar)), true);
                            EnsureSameSkeleton(reference.Bones, accessory.Bones, option.smd);
                            GameObject accessoryObject = CreateSkinnedPart(model.model, group.name + "_" + option.smd, accessory.Geometry, bones, rig, assetRoot);
                            accessoryObject.SetActive(false);
                            bodygroupRuntime.RegisterBodygroupOption(group.name, option.smd, accessoryObject);
                        }
                    }
                }

                CreateAttachments(prefabRoot.transform, bones, model.attachments, bodygroupRuntime);
                CreateHitboxes(prefabRoot.transform, bones, model.hitboxes);
                CreateControllers(prefabRoot.transform, bones, model.bone_controllers);

                var clips = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
                var sequenceClips = new Dictionary<string, AnimationClip[]>(StringComparer.OrdinalIgnoreCase);
                var sequenceMetadata = new List<CSMGoldSrcPlayerModelData.Sequence>();
                if (model.sequences == null) throw new InvalidDataException("No sequences in QC manifest.");
                foreach (SequenceRecord sequence in model.sequences)
                {
                    if (sequence.source_smd == null || sequence.source_smd.Length == 0) throw new InvalidDataException("Sequence has no source SMD: " + sequence.name);
                    var sources = new AnimationClip[sequence.source_smd.Length];
                    for (int i = 0; i < sequence.source_smd.Length; i++)
                    {
                        string smdName = sequence.source_smd[i];
                        string key = smdName.Replace('\\', '/');
                        if (!clips.TryGetValue(key, out AnimationClip clip))
                        {
                            Smd animation = Parse(Path.Combine(source, key.Replace('/', Path.DirectorySeparatorChar) + ".smd"), false);
                            EnsureSameSkeleton(reference.Bones, animation.Bones, key);
                            clip = BuildClip(model.model + "_" + Path.GetFileName(key), animation, bones, prefabRoot.transform, sequence.fps, sequence.loop);
                            string clipPath = assetRoot + "/Animations/" + SanitizeAssetName(key) + ".anim";
                            EnsureAssetDirectory(clipPath);
                            CreateOrReplaceAsset(clip, clipPath);
                            clips.Add(key, clip);
                        }
                        sources[i] = clip;
                    }
                    sequenceClips.Add(sequence.name, sources);
                    sequenceMetadata.Add(ToRuntimeSequence(sequence));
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
                animator.runtimeAnimatorController = BuildAnimator(assetRoot, sequenceClips, model.sequences);
                var modelData = ScriptableObject.CreateInstance<CSMGoldSrcPlayerModelData>();
                modelData.Initialize(model.model, model.model_name, sequenceMetadata.ToArray(),
                    ToRuntimeAttachments(model.attachments), ToRuntimeHitboxes(model.hitboxes),
                    ToRuntimeControllers(model.bone_controllers), ToRuntimeBodygroups(model.bodygroups),
                    ToRuntimeTextureModes(model.texture_render_modes));
                string dataPath = assetRoot + "/" + model.model.ToUpperInvariant() + "_ModelData.asset";
                EnsureAssetDirectory(dataPath);
                CreateOrReplaceAsset(modelData, dataPath);
                bodygroupRuntime.SetModelData(modelData);
                var animationDriver = prefabRoot.AddComponent<CSMGoldSrcPlayerAnimationDriver>();
                animationDriver.Initialize(animator, modelData);

                string prefabPath = assetRoot + "/" + model.model.ToUpperInvariant() + ".prefab";
                EnsureAssetDirectory(prefabPath);
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                ValidateGeneratedPrefab(prefabPath, model, sequenceMetadata.Count);
            }
            finally { UnityEngine.Object.DestroyImmediate(prefabRoot); }
        }

        private static void ValidateGeneratedPrefab(string prefabPath, ModelRecord model, int expectedSequenceCount)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) throw new InvalidDataException("Generated player prefab could not be loaded: " + prefabPath);
            Animator animator = prefab.GetComponent<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isValid)
                throw new InvalidDataException(model.model + ": generated prefab has no valid Generic Avatar.");
            if (!(animator.runtimeAnimatorController is AnimatorController controller))
                throw new InvalidDataException(model.model + ": generated prefab has no Animator Controller.");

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

            CSMGoldSrcPlayerModelData data = prefab.GetComponent<CSMGoldSrcPlayerAnimationDriver>()?.ModelData;
            if (data == null || data.Sequences.Length != expectedSequenceCount)
                throw new InvalidDataException(model.model + ": runtime sequence metadata is missing or incomplete.");
            CSMGoldSrcPlayerModelInstance instance = prefab.GetComponent<CSMGoldSrcPlayerModelInstance>();
            if (instance == null) throw new InvalidDataException(model.model + ": runtime model instance component missing.");
            int expectedHitboxes = model.hitboxes != null ? model.hitboxes.Length : 0;
            if (prefab.GetComponentsInChildren<CSMHitbox>(true).Length != expectedHitboxes)
                throw new InvalidDataException(model.model + ": imported hitbox count does not match QC.");
            if (model.attachments != null)
                foreach (AttachmentRecord attachment in model.attachments)
                    if (instance.GetAttachment(attachment.index) == null)
                        throw new InvalidDataException(model.model + ": imported attachment missing: " + attachment.index);
        }

        private static void ValidateReference(ModelRecord model, Smd reference)
        {
            if (reference.Geometry == null || reference.Geometry.Vertices.Count == 0) throw new InvalidDataException("Reference SMD has no triangles.");
            if (reference.Bones.Count == 0) throw new InvalidDataException("Reference SMD has no bones.");
            foreach (Vertex vertex in reference.Geometry.Vertices)
                if (vertex.Bone < 0 || vertex.Bone >= reference.Bones.Count)
                    throw new InvalidDataException("Reference mesh has an invalid bone index.");
            if (model.attachments != null)
                foreach (AttachmentRecord attachment in model.attachments)
                    if (!reference.Bones.Any(b => b.Name == attachment.bone))
                        throw new InvalidDataException("Attachment bone not found: " + attachment.bone);
            if (model.hitboxes != null)
                foreach (HitboxRecord hitbox in model.hitboxes)
                    if (!reference.Bones.Any(b => b.Name == hitbox.bone))
                        throw new InvalidDataException("Hitbox bone not found: " + hitbox.bone);
        }

        private static string SanitizeAssetName(string name) =>
            string.Join("_", name.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries));

        private static void CopyTextures(string source, string output)
        {
            foreach (string file in Directory.GetFiles(Path.Combine(source, "textures"), "*", SearchOption.AllDirectories)
                .Where(x => x.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase)))
            {
                string destination = Path.Combine(output, Path.GetFileName(file));
                File.Copy(file, destination, true);
            }
        }

        private static void CreateOrReplaceAsset(UnityEngine.Object asset, string assetPath)
        {
            if (AssetDatabase.LoadMainAssetAtPath(assetPath) != null)
                AssetDatabase.DeleteAsset(assetPath);
            AssetDatabase.CreateAsset(asset, assetPath);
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
                        int quote1 = line.IndexOf('"'), quote2 = line.IndexOf('"', quote1 + 1);
                        if (quote1 < 0 || quote2 <= quote1) throw new InvalidDataException("Invalid SMD node: " + line);
                        string[] prefix = line.Substring(0, quote1).Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                        string parentText = line.Substring(quote2 + 1).Trim();
                        int id = int.Parse(prefix[0], Invariant);
                        int parent = int.Parse(parentText, Invariant);
                        smd.Bones.Add(new Bone { Id = id, Name = line.Substring(quote1 + 1, quote2 - quote1 - 1), Parent = parent });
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
                            Vector3 pos = new Vector3(F(p[1]), F(p[2]), F(p[3]));
                            Vector3 euler = new Vector3(F(p[4]), F(p[5]), F(p[6])) * Mathf.Rad2Deg;
                            Quaternion rotation = ConvertRotation(Quaternion.Euler(euler));
                            frame.Poses[id] = new Pose { Position = ConvertPosition(pos), Rotation = rotation };
                            if (id < 0 || id >= smd.Bones.Count) throw new InvalidDataException("SMD pose references invalid bone in " + path);
                            if (smd.Frames.Count == 1)
                            {
                                smd.Bones[id].Position = ConvertPosition(pos);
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
                        int a = AddVertex(smd.Geometry, lines[i++]);
                        int b = AddVertex(smd.Geometry, lines[i++]);
                        int c = AddVertex(smd.Geometry, lines[i++]);
                        smd.Geometry.Triangles[materialIndex].Add(a);
                        smd.Geometry.Triangles[materialIndex].Add(c);
                        smd.Geometry.Triangles[materialIndex].Add(b);
                    }
                }
            }
            if (smd.Bones.Count == 0 || smd.Frames.Count == 0) throw new InvalidDataException("SMD has no skeleton/frames: " + path);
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
                if (b.Id != i || (b.Parent >= i) || b.Parent < -1) throw new InvalidDataException("SMD bone order/parent is invalid at " + b.Name);
                var go = new GameObject(b.Name);
                Transform t = go.transform;
                t.SetParent(b.Parent >= 0 ? result[b.Parent] : parent, false);
                t.localPosition = b.Position;
                t.localRotation = b.Rotation;
                result[i] = t;
            }
            return result;
        }

        private static void EnsureSameSkeleton(List<Bone> a, List<Bone> b, string source)
        {
            if (a.Count != b.Count) throw new InvalidDataException("SMD skeleton bone count mismatch: " + source);
            for (int i = 0; i < a.Count; i++)
                if (a[i].Id != b[i].Id || a[i].Name != b[i].Name || a[i].Parent != b[i].Parent)
                    throw new InvalidDataException("SMD skeleton hierarchy mismatch at bone " + i + ": " + source);
        }

        private static GameObject CreateSkinnedPart(string model, string name, Geometry geometry, Transform[] bones, Transform rig, string assetRoot)
        {
            if (geometry == null || geometry.Vertices.Count == 0) throw new InvalidDataException("Empty geometry: " + name);
            var mesh = new Mesh { name = model.ToUpperInvariant() + "_" + SanitizeAssetName(name) + "_Mesh" };
            if (geometry.Vertices.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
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
                if (texture == null) throw new FileNotFoundException("Missing imported texture: " + fileName);
                string matPath = assetRoot + "/Materials/" + Path.GetFileNameWithoutExtension(fileName) + ".mat";
                EnsureAssetDirectory(matPath);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    Shader shader = Shader.Find("Standard");
                    if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
                    if (shader == null) throw new InvalidOperationException("No compatible Lit shader found for imported player materials.");
                    mat = new Material(shader) { name = Path.GetFileNameWithoutExtension(fileName), mainTexture = texture };
                    CreateOrReplaceAsset(mat, matPath);
                }
                mat.mainTexture = texture;
                EditorUtility.SetDirty(mat);
                materials.Add(mat);
            }
            renderer.sharedMaterials = materials.ToArray();
            renderer.updateWhenOffscreen = false;
            return go;
        }

        private static string FindAssetTexture(string assetRoot, string fileName)
        {
            string[] guids = AssetDatabase.FindAssets(Path.GetFileNameWithoutExtension(fileName) + " t:Texture2D", new[] { assetRoot });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.Equals(Path.GetFileName(path), fileName, StringComparison.OrdinalIgnoreCase)) return path;
            }
            throw new FileNotFoundException("Imported texture was not found: " + fileName);
        }

        private static void CreateAttachments(Transform root, Transform[] bones, AttachmentRecord[] attachments, CSMGoldSrcPlayerModelInstance instance)
        {
            if (attachments == null) return;
            foreach (AttachmentRecord item in attachments)
            {
                Transform bone = bones.First(x => string.Equals(x.name, item.bone, StringComparison.Ordinal));
                var attachment = new GameObject("Attachment_" + item.index).transform;
                attachment.SetParent(bone, false);
                attachment.localPosition = ConvertPosition(new Vector3(item.position_goldsrc[0], item.position_goldsrc[1], item.position_goldsrc[2]));
                instance.RegisterAttachment(item.index, attachment);
            }
        }

        private static void CreateHitboxes(Transform root, Transform[] bones, HitboxRecord[] hitboxes)
        {
            if (hitboxes == null) return;
            int index = 0;
            foreach (HitboxRecord item in hitboxes)
            {
                Transform bone = bones.First(x => string.Equals(x.name, item.bone, StringComparison.Ordinal));
                Vector3 min = ConvertPosition(new Vector3(item.minimum_goldsrc[0], item.minimum_goldsrc[1], item.minimum_goldsrc[2]));
                Vector3 max = ConvertPosition(new Vector3(item.maximum_goldsrc[0], item.maximum_goldsrc[1], item.maximum_goldsrc[2]));
                Vector3 low = Vector3.Min(min, max), high = Vector3.Max(min, max);
                var hitbox = new GameObject("Hitbox_" + index++ + "_Group" + item.group).transform;
                hitbox.SetParent(bone, false);
                hitbox.localPosition = (low + high) * 0.5f;
                BoxCollider collider = hitbox.gameObject.AddComponent<BoxCollider>();
                collider.size = high - low;
                CSMHitbox hitRegion = hitbox.gameObject.AddComponent<CSMHitbox>();
                CSMHitRegion region = item.group == 1 ? CSMHitRegion.Head :
                    item.group == 2 ? CSMHitRegion.Chest :
                    item.group == 3 ? CSMHitRegion.Stomach :
                    (item.group == 4 || item.group == 5) ? CSMHitRegion.Arm :
                    (item.group == 6 || item.group == 7) ? CSMHitRegion.Leg : CSMHitRegion.Generic;
                hitRegion.Initialize(region);
            }
        }

        private static void CreateControllers(Transform root, Transform[] bones, ControllerRecord[] controllers)
        {
            if (controllers == null) return;
            var component = root.gameObject.AddComponent<CSMGoldSrcBoneController>();
            foreach (ControllerRecord item in controllers)
            {
                Transform bone = bones.FirstOrDefault(x => string.Equals(x.name, item.bone, StringComparison.Ordinal));
                if (bone != null) component.Register(item.name, bone, item.type, item.minimum, item.maximum);
            }
        }

        private static AnimationClip BuildClip(string name, Smd smd, Transform[] bones, Transform animatorRoot, float fps, bool loop)
        {
            if (fps <= 0f) throw new InvalidDataException("Invalid FPS for sequence " + name);
            var clip = new AnimationClip { name = name, frameRate = fps };
            var curves = new Dictionary<string, AnimationCurve>();
            foreach (Frame frame in smd.Frames)
            {
                float time = frame.Time / fps;
                foreach (var pair in frame.Poses)
                {
                    Transform bone = bones[pair.Key];
                    string path = AnimationUtility.CalculateTransformPath(bone, animatorRoot);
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
                string path = item.Key.Substring(0, split);
                string property = item.Key.Substring(split + 1);
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property), curve);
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

        private static AnimatorController BuildAnimator(string assetRoot, Dictionary<string, AnimationClip[]> clips, SequenceRecord[] sequences)
        {
            string controllerPath = assetRoot + "/" + "Player.controller";
            EnsureAssetDirectory(controllerPath);
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
                AssetDatabase.DeleteAsset(controllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("CSM_BlendXR", AnimatorControllerParameterType.Float);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState defaultState = null;
            foreach (SequenceRecord sequence in sequences)
            {
                if (!clips.TryGetValue(sequence.name, out AnimationClip[] sourceClips)) continue;
                Motion motion;
                if (sequence.blend != null)
                {
                    if (sourceClips.Length != 9 || sequence.blend.thresholds == null || sequence.blend.thresholds.Length != 9)
                        throw new InvalidDataException("Directional blend must contain nine source clips and thresholds: " + sequence.name);
                    var tree = new BlendTree
                    {
                        name = sequence.name + "_XR_Blend",
                        blendType = BlendTreeType.Simple1D,
                        blendParameter = "CSM_BlendXR",
                        useAutomaticThresholds = false
                    };
                    for (int i = 0; i < sourceClips.Length; i++) tree.AddChild(sourceClips[i], sequence.blend.thresholds[i]);
                    string treePath = assetRoot + "/BlendTrees/" + SanitizeAssetName(sequence.name) + ".asset";
                    EnsureAssetDirectory(treePath);
                    CreateOrReplaceAsset(tree, treePath);
                    motion = tree;
                }
                else
                {
                    if (sourceClips.Length != 1) throw new InvalidDataException("Non-blended sequence has multiple clips: " + sequence.name);
                    motion = sourceClips[0];
                }
                AnimatorState state = machine.AddState(sequence.name);
                state.motion = motion;
                if (sequence.events != null && sequence.events.Length > 0)
                {
                    CSMGoldSrcSequenceEventBehaviour eventBehaviour = state.AddStateMachineBehaviour<CSMGoldSrcSequenceEventBehaviour>();
                    eventBehaviour.Initialize(ToRuntimeSequence(sequence).events,
                        sourceClips[0].length * sequence.fps, sequence.loop);
                }
                if (string.Equals(sequence.name, "idle1", StringComparison.OrdinalIgnoreCase)) defaultState = state;
            }
            if (defaultState == null) throw new InvalidDataException("No idle1 sequence available for default Animator state.");
            machine.defaultState = defaultState;
            return controller;
        }


        private static CSMGoldSrcPlayerModelData.Attachment[] ToRuntimeAttachments(AttachmentRecord[] source)
        {
            if (source == null) return Array.Empty<CSMGoldSrcPlayerModelData.Attachment>();
            return source.Select(x => new CSMGoldSrcPlayerModelData.Attachment
            {
                index = x.index, bone = x.bone,
                localPosition = ConvertPosition(new Vector3(x.position_goldsrc[0], x.position_goldsrc[1], x.position_goldsrc[2]))
            }).ToArray();
        }

        private static CSMGoldSrcPlayerModelData.Hitbox[] ToRuntimeHitboxes(HitboxRecord[] source)
        {
            if (source == null) return Array.Empty<CSMGoldSrcPlayerModelData.Hitbox>();
            return source.Select(x => new CSMGoldSrcPlayerModelData.Hitbox
            {
                group = x.group, bone = x.bone,
                minimum = ConvertPosition(new Vector3(x.minimum_goldsrc[0], x.minimum_goldsrc[1], x.minimum_goldsrc[2])),
                maximum = ConvertPosition(new Vector3(x.maximum_goldsrc[0], x.maximum_goldsrc[1], x.maximum_goldsrc[2]))
            }).ToArray();
        }

        private static CSMGoldSrcPlayerModelData.BoneController[] ToRuntimeControllers(ControllerRecord[] source)
        {
            if (source == null) return Array.Empty<CSMGoldSrcPlayerModelData.BoneController>();
            return source.Select(x => new CSMGoldSrcPlayerModelData.BoneController
            {
                name = x.name, bone = x.bone, type = x.type, minimum = x.minimum, maximum = x.maximum
            }).ToArray();
        }

        private static CSMGoldSrcPlayerModelData.Bodygroup[] ToRuntimeBodygroups(BodyGroupRecord[] source)
        {
            if (source == null) return Array.Empty<CSMGoldSrcPlayerModelData.Bodygroup>();
            return source.Select(x => new CSMGoldSrcPlayerModelData.Bodygroup
            {
                name = x.name,
                options = x.options == null ? Array.Empty<string>() :
                    x.options.Select(option => string.Equals(option.type, "blank", StringComparison.OrdinalIgnoreCase) ? "blank" : option.smd).ToArray()
            }).ToArray();
        }


        private static CSMGoldSrcPlayerModelData.TextureRenderMode[] ToRuntimeTextureModes(TextureModeRecord[] source)
        {
            if (source == null) return Array.Empty<CSMGoldSrcPlayerModelData.TextureRenderMode>();
            return source.Select(x => new CSMGoldSrcPlayerModelData.TextureRenderMode
            {
                texture = x.texture, mode = x.mode
            }).ToArray();
        }

        private static CSMGoldSrcPlayerModelData.Sequence ToRuntimeSequence(SequenceRecord source)
        {
            return new CSMGoldSrcPlayerModelData.Sequence
            {
                name = source.name,
                fps = source.fps,
                loop = source.loop,
                activity = source.activity != null ? source.activity.name : string.Empty,
                blendAxis = source.blend != null ? source.blend.axis : string.Empty,
                blendMinimum = source.blend != null ? source.blend.minimum : 0f,
                blendMaximum = source.blend != null ? source.blend.maximum : 0f,
                sourceClips = source.source_smd,
                events = source.events == null ? Array.Empty<CSMGoldSrcPlayerModelData.Event>() :
                    source.events.Select(x => new CSMGoldSrcPlayerModelData.Event { id = x.id, frame = x.frame, options = x.options }).ToArray(),
                movementFlags = source.movement_flags ?? Array.Empty<string>()
            };
        }
    }
}
#endif
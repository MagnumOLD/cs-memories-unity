#if UNITY_EDITOR
using System;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEngine;

namespace CounterStrikeMemories.Editor
{
    /// <summary>
    /// Imports the approved modcs.zip AK-47 first-person model from the committed
    /// conversion package. QC-declared WAV events are routed at runtime by CSMWeaponViewModel.
    /// </summary>
    public static class CSMModcsWeaponViewModelImportMenu
    {
        private const string BundledPackageAssetPath = "Assets/SourceAssets/Converted/modcs-weapon-conversion.zip";
        private const string BundledOutputAssetPath = "Assets/_Project/Art/Weapons/AK47";

        [MenuItem("Counter-Strike Memories/Import modcs AK-47 ViewModel from Package...")]
        private static void ImportAk47()
        {
            string package = EditorUtility.OpenFilePanel("Select converted modcs weapon package", "", "zip");
            if (string.IsNullOrEmpty(package))
                return;
            string output = EditorUtility.SaveFolderPanel("Choose output folder inside Assets", "Assets", "ModcsAK47");
            if (string.IsNullOrEmpty(output))
                return;

            try
            {
                ImportPackage(package, output);
                EditorUtility.DisplayDialog("modcs AK-47 import",
                    "The original archive AK-47 model, animations, attachments, hitboxes, and WAV files were imported. " +
                    "Visual alignment and Play Mode verification still need to be performed in Unity.", "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("modcs AK-47 import failed", exception.Message, "OK");
            }
        }

        public static bool ImportBundledAk47IfNeeded()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string package = Path.Combine(projectRoot, BundledPackageAssetPath.Replace('/', Path.DirectorySeparatorChar));
            string prefabPath = BundledOutputAssetPath + "/v_ak47.prefab";
            string firstSoundPath = BundledOutputAssetPath + "/Resources/Sounds/weapons/ak47-1.wav";
            string secondSoundPath = BundledOutputAssetPath + "/Resources/Sounds/weapons/ak47-2.wav";

            try
            {
                bool complete = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null &&
                    AssetDatabase.LoadAssetAtPath<AudioClip>(firstSoundPath) != null &&
                    AssetDatabase.LoadAssetAtPath<AudioClip>(secondSoundPath) != null;
                if (!complete)
                {
                    if (!File.Exists(package))
                    {
                        Debug.LogWarning("Bundled original modcs weapon package is missing: " + package);
                        return false;
                    }
                    string output = Path.Combine(projectRoot, BundledOutputAssetPath.Replace('/', Path.DirectorySeparatorChar));
                    ImportPackage(package, output);
                }
                else
                {
                    CSMDust2LocalPlayerBuilder.BindImportedAk47ViewModel(prefabPath);
                    CSMDust2LocalPlayerBuilder.BindImportedAk47Audio(firstSoundPath, secondSoundPath);
                }

                return AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return false;
            }
        }

        private static void ImportPackage(string package, string output)
        {
            string extractionRoot = ExtractPackage(package);
            string modelsRoot = Path.Combine(extractionRoot, "modcs", "models");
            string modelFolder = Path.Combine(modelsRoot, "v_ak47");
            string manifest = Path.Combine(modelsRoot, "viewmodel_import_manifest.json");
            string soundsFolder = Path.Combine(extractionRoot, "modcs", "sound");

            if (!Directory.Exists(modelFolder))
                throw new DirectoryNotFoundException("Converted v_ak47 folder not found: " + modelFolder);
            if (!File.Exists(manifest))
                throw new FileNotFoundException("viewmodel_import_manifest.json not found: " + manifest);
            if (!Directory.Exists(soundsFolder))
                throw new DirectoryNotFoundException("Converted archive sound folder not found: " + soundsFolder);

            string assetPath = ToAssetPath(output);
            CopySounds(soundsFolder, Path.Combine(output, "Resources", "Sounds"));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            CSMGoldSrcViewModelImporter.ImportModel(modelFolder, assetPath);
            CSMDust2LocalPlayerBuilder.BindImportedAk47ViewModel(assetPath + "/v_ak47.prefab");
            CSMDust2LocalPlayerBuilder.BindImportedAk47Audio(
                assetPath + "/Resources/Sounds/weapons/ak47-1.wav",
                assetPath + "/Resources/Sounds/weapons/ak47-2.wav");
            AssetDatabase.SaveAssets();
        }

        private static string ExtractPackage(string package)
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string destinationRoot = Path.Combine(projectRoot, "Library", "CSM", "ModcsWeaponConversion");
            if (Directory.Exists(destinationRoot))
                Directory.Delete(destinationRoot, true);
            Directory.CreateDirectory(destinationRoot);

            string rootPrefix = destinationRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            using (FileStream file = File.OpenRead(package))
            using (ZipArchive archive = new ZipArchive(file, ZipArchiveMode.Read))
            {
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    string relative = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
                    string destination = Path.GetFullPath(Path.Combine(destinationRoot, relative));
                    if (!destination.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Unsafe path in conversion package: " + entry.FullName);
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
            return destinationRoot;
        }

        private static string ToAssetPath(string folder)
        {
            string assets = Path.GetFullPath(Application.dataPath);
            string full = Path.GetFullPath(folder);
            if (!full.StartsWith(assets + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Output must be a folder below this Unity project's Assets directory.");
            return "Assets" + full.Substring(assets.Length).Replace('\\', '/');
        }

        private static void CopySounds(string source, string destination)
        {
            Directory.CreateDirectory(destination);
            foreach (string file in Directory.GetFiles(source, "*.wav", SearchOption.AllDirectories))
            {
                string relative = file.Substring(source.Length)
                    .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string target = Path.Combine(destination, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(file, target, true);
            }
        }
    }
}
#endif

#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CounterStrikeMemories.Editor
{
    /// <summary>
    /// Imports the approved modcs.zip AK-47 first-person model through the shared
    /// GoldSrc viewmodel importer. The archive's WAV files are copied unchanged;
    /// event-to-audio routing remains explicit and is not guessed here.
    /// </summary>
    public static class CSMModcsWeaponViewModelImportMenu
    {
        [MenuItem("Counter-Strike Memories/Import modcs AK-47 ViewModel...")]
        private static void ImportAk47()
        {
            string modelsRoot = EditorUtility.OpenFolderPanel(
                "Select converted modcs/models folder", "", "");
            if (string.IsNullOrEmpty(modelsRoot))
                return;

            string modelFolder = Path.Combine(modelsRoot, "v_ak47");
            string manifest = Path.Combine(modelsRoot, "viewmodel_import_manifest.json");
            string soundsFolder = Path.GetFullPath(Path.Combine(modelsRoot, "..", "sound"));
            if (!Directory.Exists(modelFolder))
                throw new DirectoryNotFoundException("Converted v_ak47 folder not found: " + modelFolder);
            if (!File.Exists(manifest))
                throw new FileNotFoundException("viewmodel_import_manifest.json not found: " + manifest);
            if (!Directory.Exists(soundsFolder))
                throw new DirectoryNotFoundException("Converted archive sound folder not found: " + soundsFolder);

            string output = EditorUtility.SaveFolderPanel(
                "Choose output folder inside Assets", "Assets", "ModcsAK47");
            if (string.IsNullOrEmpty(output))
                return;

            string assetPath = ToAssetPath(output);
            try
            {
                CopySounds(soundsFolder, Path.Combine(output, "Resources", "Sounds"));
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                CSMGoldSrcViewModelImporter.ImportModel(modelFolder, assetPath);
                EditorUtility.DisplayDialog(
                    "modcs AK-47 import",
                    "The archive AK-47 viewmodel assets and original WAV files were imported. " +
                    "Unity visual validation and explicit audio-event routing remain separate tasks.",
                    "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("modcs AK-47 import failed", exception.Message, "OK");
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

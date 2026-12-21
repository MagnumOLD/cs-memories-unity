#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace CounterStrikeMemories.Editor
{
    /// <summary>
    /// Entry point for the cloud Unity Editor batch-mode validation.
    /// Unity itself performs project opening, package resolution, asset import,
    /// script compilation and then invokes this method.
    /// </summary>
    public static class CSMCloudUnityValidation
    {
        private const string ExpectedUnityVersion = "6000.6.12f1";
        private const string ReportDirectory = "build/UnityEditorValidation";
        private const string ReportPath = ReportDirectory + "/unity-editor-validation.json";

        [Serializable]
        private sealed class ValidationReport
        {
            public string unityVersion;
            public string projectPath;
            public string platform;
            public string result;
            public int importedAssetCount;
            public int editorAssemblyCount;
            public int sceneAssetCount;
            public int enabledBuildSceneCount;
            public string[] editorAssemblies;
            public string[] buildScenes;
            public string note;
        }

        public static void Run()
        {
            bool failed = false;
            string[] assemblyNames = Array.ConvertAll(
                CompilationPipeline.GetAssemblies(),
                assembly => assembly.name);

            string[] scenes = Array.ConvertAll(
                EditorBuildSettings.scenes,
                scene => scene.path);

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string projectVersionPath = Path.Combine(
                projectRoot,
                "ProjectSettings/ProjectVersion.txt");

            string configuredVersion = File.Exists(projectVersionPath)
                ? File.ReadAllText(projectVersionPath).Trim()
                : string.Empty;

            bool versionMatches = configuredVersion.Contains(ExpectedUnityVersion);
            if (!versionMatches)
            {
                Debug.LogError(
                    "Cloud validation expected Unity " + ExpectedUnityVersion +
                    " but ProjectVersion.txt contains: " + configuredVersion);
                failed = true;
            }

            int assetCount = AssetDatabase.GetAllAssetPaths().Length;
            int sceneCount = AssetDatabase.FindAssets("t:Scene").Length;

            bool gameAssemblyExists = Array.IndexOf(assemblyNames, "Assembly-CSharp") >= 0;
            if (!gameAssemblyExists)
            {
                Debug.LogError(
                    "Unity did not produce the expected Assembly-CSharp assembly. " +
                    "Check the Editor log for script compilation errors.");
                failed = true;
            }

            string reportPath = Path.Combine(projectRoot, ReportPath);
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            ValidationReport report = new ValidationReport
            {
                unityVersion = Application.unityVersion,
                projectPath = projectRoot,
                platform = EditorUserBuildSettings.activeBuildTarget.ToString(),
                result = failed ? "failed" : "passed",
                importedAssetCount = assetCount,
                editorAssemblyCount = assemblyNames.Length,
                sceneAssetCount = sceneCount,
                enabledBuildSceneCount = scenes.Length,
                editorAssemblies = assemblyNames,
                buildScenes = scenes,
                note = "A successful report confirms that Unity Editor opened the project, resolved packages, imported assets and compiled scripts. It does not claim that a production scene exists or that gameplay/rendering has been tested."
            };

            File.WriteAllText(reportPath, JsonUtility.ToJson(report, true));
            AssetDatabase.SaveAssets();

            if (failed)
            {
                Debug.LogError("Cloud Unity Editor validation failed. Report: " + reportPath);
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log(
                "CLOUD UNITY EDITOR VALIDATION PASSED. Unity " + Application.unityVersion +
                "; assets: " + assetCount +
                "; assemblies: " + assemblyNames.Length +
                "; scenes: " + sceneCount +
                "; enabled build scenes: " + scenes.Length +
                ". Report: " + reportPath);

            EditorApplication.Exit(0);
        }
    }
}
#endif

using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using VrLessons.Editor;

namespace EdoMuseum.Editor
{
    public static class MuseumProject
    {
        private const string ScenePath = "Assets/Museum/EdoMuseum.unity";
        private static readonly string[] MuseumShaders = { "Standard", "Unlit/Color", "Unlit/Texture" };

        [InitializeOnLoadMethod]
        private static void OnFirstOpen()
        {
            if (!Application.isBatchMode && !System.IO.File.Exists("Assets/XR/XRGeneralSettings.asset"))
                EditorApplication.delayCall += Prepare;
        }

        [MenuItem("Museum/Open Edo Museum")]
        public static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Prepare();
                EditorSceneManager.OpenScene(ScenePath);
            }
        }

        public static void Prepare()
        {
            LessonProject.ConfigureOpenXR();
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            var included = settings.FindProperty("m_AlwaysIncludedShaders");
            foreach (string name in MuseumShaders)
            {
                var shader = Shader.Find(name);
                if (shader == null)
                    throw new InvalidOperationException("Required museum shader is unavailable: " + name);

                bool found = false;
                for (int i = 0; i < included.arraySize; i++)
                    found |= included.GetArrayElementAtIndex(i).objectReferenceValue == shader;
                if (!found)
                    included.GetArrayElementAtIndex(included.arraySize++).objectReferenceValue = shader;
            }

            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        public static void BuildWindows()
        {
            Prepare();
            string target = System.Environment.GetEnvironmentVariable("EDO_BUILD_PATH");
            if (String.IsNullOrEmpty(target))
                target = "Build/EdoMuseum.exe";
            var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, target, BuildTarget.StandaloneWindows64,
                BuildOptions.Development);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException(report.summary.result.ToString());

            Debug.Log("MUSEUM BUILD SUCCEEDED: " + report.summary.outputPath);
        }
    }
}

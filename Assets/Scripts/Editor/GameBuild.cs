using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PehliTankhwah.EditorTools
{
    public static class GameBuild
    {
        [MenuItem("Pehli Tankhwah/Make test .exe")]
        public static void Test() => Make("Build/Test/PehliTankhwah.exe", BuildOptions.Development);

        [MenuItem("Pehli Tankhwah/Make final .exe")]
        public static void Final() => Make("Build/Final/PehliTankhwah.exe", BuildOptions.None);

        static void Make(string path, BuildOptions options)
        {
            GreyBoxBuilder.FillBuildSettings();
            var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, path, BuildTarget.StandaloneWindows64, options);
            Debug.Log($"Build {report.summary.result}: {path}, {report.summary.totalSize / 1048576} MB, {report.summary.totalErrors} errors");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}

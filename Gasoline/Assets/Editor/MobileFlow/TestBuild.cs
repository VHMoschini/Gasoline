using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// APK de teste sem abrir a janela da Unity (gasta bem menos memória):
    /// Unity.exe -batchmode -quit -projectPath . -buildTarget Android -executeMethod Gasoline.EditorTools.TestBuild.Apk -apk Builds/Teste/Nome.apk
    /// </summary>
    public static class TestBuild
    {
        public static void Apk()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-apk");
            BuildPlayerOptions o = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = at >= 0 ? args[at + 1] : "Builds/Teste/Gasoline-teste-novo.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            BuildResult result = BuildPipeline.BuildPlayer(o).summary.result;
            Debug.Log("[TestBuild] " + result + " " + o.locationPathName);
            if (Application.isBatchMode) EditorApplication.Exit(result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}

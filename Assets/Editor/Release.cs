using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace Tideglass.Editor
{
    public static class Release
    {
        // Invoke with -buildTarget and -executeMethod Tideglass.Editor.Release.Build.
        public static void Build()
        {
            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.FindIndex(arguments, arg => arg.Equals("-buildTarget", StringComparison.OrdinalIgnoreCase));
            if (index>=0 && index+1<arguments.Length &&
                Enum.TryParse(arguments[index+1],true,out BuildTarget requested) && target!=requested)
                throw new InvalidOperationException($"Requested {requested}, but Unity loaded {target}. Check platform support.");
            string output = target switch
            {
                BuildTarget.StandaloneLinux64 => "Linux/Tideglass.x86_64",
                BuildTarget.StandaloneWindows64 => "Windows/Tideglass.exe",
                BuildTarget.StandaloneOSX => "Mac/Tideglass.app",
                BuildTarget.Android => "Tideglass.apk",
                BuildTarget.iOS => "iOS",
                _ => throw new NotSupportedException(target.ToString())
            };
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Tideglass.unity" },
                locationPathName = Path.Combine("Builds", output),
                target = target
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"{target} build failed with {report.summary.totalErrors} errors.");
        }
    }
}

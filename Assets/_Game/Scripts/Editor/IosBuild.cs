using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Batchmode-friendly iOS Xcode project build. Invoke headless via:
    ///   Unity -batchmode -quit -projectPath &lt;path&gt; -executeMethod Game.Editor.IosBuild.Build -logFile &lt;path&gt;
    /// Builds every enabled scene from the Editor Build Settings list (index order preserved)
    /// to an Xcode project at Builds/iOS. Does not launch Xcode or archive/sign — that's a
    /// manual step after this produces the Xcode project.
    /// </summary>
    public static class IosBuild
    {
        private const string OutputPath = "Builds/iOS";

        public static void Build()
        {
            var scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogError("[IosBuild] BUILD FAILED: no enabled scenes in Build Settings.");
                return;
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.iOS,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[IosBuild] BUILD SUCCEEDED: totalErrors={summary.totalErrors}, outputPath={summary.outputPath}");
            }
            else
            {
                Debug.LogError($"[IosBuild] BUILD FAILED: result={summary.result}, totalErrors={summary.totalErrors}, outputPath={summary.outputPath}");
            }
        }
    }
}

using System;
using System.IO;
using System.Linq;
using Data.Narrative;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace After.Narrative.Editor
{
    public static class NarrativePilotBuild
    {
        private static readonly string[] Keys =
        {
            NarrativeManifest.Introduction, "clear.rubble",
            "build.EnergyFarm", "upgrade.EnergyFarm.2", "dismantle.EnergyFarm",
            "build.WaterExtractor", "upgrade.WaterExtractor.2", "dismantle.WaterExtractor"
        };

        public static NarrativeValidator Validate()
        {
            var assignments = NarrativeManifest.Load();
            var scope = Keys.ToDictionary(key => key, key => assignments[key]);
            var report = NarrativeValidator.Check(DialoguePreview.Pilot, scope);
            if (!report.IsValid || report.Pools.Values.Any(p => p.InitiallyEligible != NarrativeValidator.LinesPerEvent))
                throw new BuildFailedException("Invalid pilot: " + string.Join(" | ", report.Errors.Take(8)));
            return report;
        }

        // Build-local define and files. Ordinary builds never import pilot content into Resources.
        [MenuItem("Tools/A.F.T.E.R./Narrative/Build Windows pilot")]
        public static void Build()
        {
            Validate();
            var output = Environment.GetEnvironmentVariable("AFTER_PILOT_OUTPUT");
            if (string.IsNullOrWhiteSpace(output))
                output = Path.GetFullPath("Builds/NarrativePilot-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
            if (Directory.Exists(output) && Directory.EnumerateFileSystemEntries(output).Any())
                throw new BuildFailedException("Select an empty pilot output folder.");

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = Path.Combine(output, "AfterPilot.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
                extraScriptingDefines = new[] { "AFTER_NARRATIVE_PILOT" }
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Pilot build failed: " + report.summary.result);

            var assets = Path.Combine(output, "AfterPilot_Data", "StreamingAssets");
            Directory.CreateDirectory(assets);
            File.Copy(DialoguePreview.AtlasPath, Path.Combine(assets, DialoguePreview.AtlasFile));
            File.Copy(DialoguePreview.ScriptPath, Path.Combine(assets, DialoguePreview.ScriptFile));
            Debug.Log($"Narrative pilot built at {output}");
        }
    }
}

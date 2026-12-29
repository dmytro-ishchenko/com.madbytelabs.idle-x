using System;
using System.IO;
using System.Linq;
using Data.Narrative;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace After.Narrative.Editor
{
    public static class NarrativeCatalogAudit
    {
        public const string CatalogPath = "Assets/AssetDataBase/Narrative/Dialogue.asset";
        private const string ReportPath = "Library/NarrativeCatalogCoverage.csv";
        private const string IssuesPath = "Library/NarrativeCatalogIssues.txt";

        [MenuItem("Tools/A.F.T.E.R./Narrative/Audit catalogs")]
        public static void Audit()
        {
            var report = Run();
            if (!report.IsValid)
                Debug.LogWarning($"Narrative content is incomplete. See {IssuesPath}.");
        }

        [MenuItem("Tools/A.F.T.E.R./Narrative/Validate release")]
        public static void ValidateRelease()
        {
            var report = Run();
            if (!report.IsValid)
                throw new BuildFailedException($"Narrative validation failed. See {IssuesPath}. " +
                    string.Join(" | ", report.Errors.Take(5)));
        }

        private static NarrativeValidator Run()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<DialogueCatalog>(CatalogPath);
            var report = NarrativeValidator.Check(catalog, NarrativeManifest.Load());
            var rows = report.Pools.OrderBy(p => p.Key, StringComparer.Ordinal).Select(pair =>
            {
                var pool = pair.Value;
                return $"{pair.Key},{pool.SpeakerId},{NarrativeValidator.LinesPerEvent}," +
                    $"{pool.Authored},{pool.Approved},{pool.InitiallyEligible}," +
                    $"{Math.Max(0, NarrativeValidator.LinesPerEvent - pool.Approved)}";
            });
            File.WriteAllLines(ReportPath, rows.Prepend(
                "event_key,speaker_id,required,authored,approved,initially_eligible,missing_approved"));
            File.WriteAllLines(IssuesPath, report.Errors);
            Debug.Log($"Narrative audit: {report.Pools.Count} events, {report.Errors.Count} issues. See {ReportPath}.");
            return report;
        }
    }
}

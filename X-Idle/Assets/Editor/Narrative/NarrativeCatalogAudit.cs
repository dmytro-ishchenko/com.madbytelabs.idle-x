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
        public const string CatalogPath = DialogueCatalog.AuthoringPath;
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

        [MenuItem("Tools/A.F.T.E.R./Narrative/Stage approved catalog")]
        public static void Stage()
        {
            ValidateRelease();
            const string folder = "Assets/Resources/Narrative";
            const string path = folder + "/Dialogue.asset";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/Resources", "Narrative");

            var source = AssetDatabase.LoadAssetAtPath<DialogueCatalog>(CatalogPath);
            var pack = AssetDatabase.LoadAssetAtPath<DialogueCatalog>(path);
            if (!pack)
            {
                if (File.Exists(path)) throw new InvalidDataException(path);
                pack = ScriptableObject.CreateInstance<DialogueCatalog>();
                AssetDatabase.CreateAsset(pack, path);
                pack.Cast = ScriptableObject.CreateInstance<CharacterCatalog>();
                pack.Lore = ScriptableObject.CreateInstance<FactCatalog>();
                AssetDatabase.AddObjectToAsset(pack.Cast, pack);
                AssetDatabase.AddObjectToAsset(pack.Lore, pack);
            }

            // Keep the serialised snapshot independent of later edits in all three authoring catalogs.
            var cast = pack.Cast;
            var facts = pack.Lore;
            if (!cast || !facts || AssetDatabase.GetAssetPath(cast) != path || AssetDatabase.GetAssetPath(facts) != path)
                throw new InvalidDataException("Expected an embedded cast and facts in " + path);
            EditorUtility.CopySerialized(source.Cast, cast);
            EditorUtility.CopySerialized(source.Lore, facts);
            EditorUtility.CopySerialized(source, pack);
            pack.Cast = cast;
            pack.Lore = facts;
            EditorUtility.SetDirty(cast);
            EditorUtility.SetDirty(facts);
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssetIfDirty(pack);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var staged = NarrativeValidator.Check(AssetDatabase.LoadAssetAtPath<DialogueCatalog>(path), NarrativeManifest.Load());
            if (!staged.IsValid) throw new InvalidDataException(string.Join(" | ", staged.Errors.Take(5)));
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

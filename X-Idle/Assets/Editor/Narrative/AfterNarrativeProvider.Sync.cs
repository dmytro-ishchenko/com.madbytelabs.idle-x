using System;
using System.IO;
using System.Linq;
using Data.Narrative;
using UnityEditor;
using Object = UnityEngine.Object;

namespace After.Narrative.Editor
{
    public sealed partial class AfterNarrativeProvider
    {
        private const string ReleasePath = "Assets/Resources/Narrative/Dialogue.asset";

        public Action StageEnglishChange(string key, string previous, string next, Action<Object> recordAsset)
        {
            if (RestorationStory.IsLine(key))
                return RestorationTextEdit.Prepare(key, previous, next);

            var authoring = LoadCatalog();
            var release = AssetDatabase.LoadAssetAtPath<DialogueCatalog>(ReleasePath);
            if (!release) throw new InvalidDataException("Missing " + ReleasePath);

            var source = authoring.Lines.SingleOrDefault(line => line.Id == key);
            var staged = release.Lines.SingleOrDefault(line => line.Id == key);
            if (source == null && staged == null) return null; // A localization-only entry.

            var original = EnglishCopy(source, key, previous, DialogueCatalog.AuthoringPath);
            var published = EnglishCopy(staged, key, previous, ReleasePath);
            recordAsset(authoring);
            recordAsset(release);
            original.Text = published.Text = next;
            EditorUtility.SetDirty(authoring);
            EditorUtility.SetDirty(release);
            return null;
        }

        private static Translation EnglishCopy(DialogueLine line, string key, string previous, string path)
        {
            var copy = line?.Translations?.SingleOrDefault(t => t?.Locale == "en");
            if (copy == null || copy.Text != previous)
                throw new InvalidDataException($"English copy for '{key}' is missing or differs in {path}. Reconcile it before saving.");
            return copy;
        }
    }
}

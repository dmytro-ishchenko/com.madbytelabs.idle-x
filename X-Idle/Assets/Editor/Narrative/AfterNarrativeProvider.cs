using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Data.Narrative;
using MadByteLabs.Localization.Editor;
using MadByteLabs.Narrative.Editor;
using Unity.Localization.Editor;
using UnityEditor;

namespace After.Narrative.Editor
{
    public sealed partial class AfterNarrativeProvider : INarrativeProvider, INarrativeSourceSync
    {
        public string CollectionName => "Dialogue";

        public IEnumerable<NarrativeOwner> GetOwners()
        {
            var cast = LoadCatalog().Cast;
            if (!cast || cast.Characters == null)
                throw new InvalidDataException("Missing cast in " + DialogueCatalog.AuthoringPath);

            var characters = Collection(LoadProject(), "Characters");
            foreach (var person in cast.Characters)
            {
                if (person == null)
                    throw new InvalidDataException("Empty character in " + AssetDatabase.GetAssetPath(cast));

                yield return new NarrativeOwner(person.Id,
                    English(characters, person.Id + ".name", person.Names),
                    NarrativeOwnerKind.Character,
                    English(characters, person.Id + ".role", person.Roles),
                    person.Portrait);
            }
        }

        public IEnumerable<NarrativeLine> GetLines()
        {
            var project = LoadProject();
            var dialogue = Collection(project, CollectionName);
            var catalog = LoadCatalog();
            var story = RestorationStory.Load();
            if (catalog.Lines == null || story.Length == 0)
                throw new InvalidDataException("Missing dialogue lines or restoration story.");

            var authored = new HashSet<string>(StringComparer.Ordinal);
            foreach (var line in catalog.Lines.Concat(story))
            {
                if (line == null || string.IsNullOrWhiteSpace(line.Id))
                    throw new InvalidDataException("Expected a dialogue line with a localization key.");

                var entry = dialogue.SharedData.GetEntry(line.Id);
                var note = entry == null ? null : project.Find(dialogue, entry.Id);
                authored.Add(line.Id);
                // Restoration milestones have no weighted dialogue category.
                var category = line.EventKey == RestorationStory.EventKey ? null : line.Category.ToString();
                yield return new NarrativeLine(line.Id, line.SpeakerId, line.EventKey, category, note?.Context);
            }

            // Keep keys that have only been authored in the localization table accessible.
            foreach (var entry in dialogue.SharedData.Entries)
            {
                if (authored.Contains(entry.Key)) continue;

                var note = project.Find(dialogue, entry.Id);
                yield return new NarrativeLine(entry.Key, note?.Speaker, context: note?.Context);
            }
        }

        private static DialogueCatalog LoadCatalog()
        {
            // The Resources copy is a staged snapshot that can lag behind the authoring catalog.
            var catalog = AssetDatabase.LoadAssetAtPath<DialogueCatalog>(DialogueCatalog.AuthoringPath);
            if (!catalog) throw new InvalidDataException("Missing " + DialogueCatalog.AuthoringPath);
            return catalog;
        }

        private static TranslationProject LoadProject()
        {
            var project = TranslationProject.Load();
            if (!project) throw new InvalidDataException("Missing " + TranslationProject.Path);
            return project;
        }

        private static ResourceTableCollection Collection(TranslationProject project, string name)
        {
            var collection = project.Tables.SingleOrDefault(t => t && t.TableCollectionName == name);
            if (!collection || !collection.SharedData)
                throw new InvalidDataException($"Missing localization collection '{name}'.");
            return collection;
        }

        private static string English(ResourceTableCollection table, string key, Translation[] fallback)
        {
            var entry = table.SharedData.GetEntry(key);
            var text = entry == null ? null : TranslationProject.Text(table, entry.Id, "en");
            return string.IsNullOrWhiteSpace(text)
                ? fallback?.FirstOrDefault(t => t?.Locale == "en")?.Text
                : text;
        }
    }
}

using System.Linq;
using After.Narrative.Editor;
using Data.Narrative;
using MadByteLabs.Localization.Editor;
using MadByteLabs.Narrative.Editor;
using NUnit.Framework;
using UnityEditor;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class AfterNarrativeProviderTests
    {
        private NarrativeIndex m_index;
        private DialogueCatalog m_catalog;
        private TranslationProject m_project;

        [SetUp]
        public void ReadAuthoringData()
        {
            m_catalog = AssetDatabase.LoadAssetAtPath<DialogueCatalog>(DialogueCatalog.AuthoringPath);
            m_project = TranslationProject.Load();
            m_index = new NarrativeIndex(new AfterNarrativeProvider());
        }

        [Test]
        public void EnglishFallbacksMatchTheDialogueTable()
        {
            var release = AssetDatabase.LoadAssetAtPath<DialogueCatalog>("Assets/Resources/Narrative/Dialogue.asset");
            var dialogue = m_project.Tables.Single(t => t.TableCollectionName == m_index.CollectionName);
            var staged = release.Lines.ToDictionary(l => l.Id);
            foreach (var line in m_catalog.Lines.Concat(RestorationStory.Load()))
            {
                var entry = dialogue.SharedData.GetEntry(line.Id);
                string text = TranslationProject.Text(dialogue, entry.Id, "en");
                Assert.That(line.Translations.Single(t => t.Locale == "en").Text, Is.EqualTo(text), line.Id);
                if (RestorationStory.IsLine(line.Id)) continue;
                Assert.That(staged.TryGetValue(line.Id, out var copy), Is.True, line.Id);
                Assert.That(copy.Translations.Single(t => t.Locale == "en").Text, Is.EqualTo(text), line.Id);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MismatchedFallbackIsRejectedBeforeRecordingChanges(bool milestone)
        {
            var line = milestone ? RestorationStory.Load().First() : m_catalog.Lines.First();
            var provider = new AfterNarrativeProvider();
            string original = line.Translations.Single(t => t.Locale == "en").Text;
            Assert.Throws<System.IO.InvalidDataException>(() => provider.StageEnglishChange(
                line.Id, original + " conflicting edit", original, _ => Assert.Fail("Unexpected asset mutation")));
        }

        [Test]
        public void CastUsesEnglishNamesRolesAndAuthoringPortraits()
        {
            var characters = m_project.Tables.Single(t => t.TableCollectionName == "Characters");
            var owners = m_index.Owners.Where(o => o.Kind == NarrativeOwnerKind.Character).ToArray();
            Assert.That(owners.Select(o => o.Id), Is.EqualTo(m_catalog.Cast.Characters.Select(c => c.Id)));
            foreach (var person in m_catalog.Cast.Characters)
            {
                Assert.That(m_index.TryGetOwner(person.Id, out var owner), Is.True, person.Id);
                var name = characters.SharedData.GetEntry(person.Id + ".name");
                var role = characters.SharedData.GetEntry(person.Id + ".role");
                Assert.That(owner.DisplayName, Is.EqualTo(TranslationProject.Text(characters, name.Id, "en")), person.Id);
                Assert.That(owner.Role, Is.EqualTo(TranslationProject.Text(characters, role.Id, "en")), person.Id);
                Assert.That(owner.Portrait, Is.EqualTo(person.Portrait), person.Id);
            }
        }

        [Test]
        public void CatalogAndMilestonesRetainTheirSpeakersAndEvents()
        {
            var story = RestorationStory.Load();
            Assert.That(story, Is.Not.Empty);
            var source = m_catalog.Lines.Concat(story).ToArray();
            Assert.That(m_index.Lines.Take(source.Length).Select(l => l.Id), Is.EqualTo(source.Select(l => l.Id)));
            foreach (var line in source)
            {
                Assert.That(m_index.TryGetLine(line.Id, out var found), Is.True, line.Id);
                Assert.That(found.OwnerId, Is.EqualTo(line.SpeakerId), line.Id);
                Assert.That(found.EventKey, Is.EqualTo(line.EventKey), line.Id);
                var category = RestorationStory.IsLine(line.Id) ? null : line.Category.ToString();
                Assert.That(found.Category, Is.EqualTo(category), line.Id);
            }
        }

        [Test]
        public void EveryDialogueKeyResolvesToItsSpeakerContextAndBothTexts()
        {
            Assert.That(m_index.CollectionName, Is.EqualTo("Dialogue"));
            var dialogue = m_project.Tables.Single(t => t.TableCollectionName == m_index.CollectionName);
            Assert.That(m_index.Lines.Select(l => l.Id), Is.EquivalentTo(dialogue.SharedData.Entries.Select(e => e.Key)));
            foreach (var entry in dialogue.SharedData.Entries)
            {
                Assert.That(m_index.TryGetLine(entry.Key, out var line), Is.True, entry.Key);
                var note = m_project.Find(dialogue, entry.Id);
                Assert.That(line.OwnerId, Is.EqualTo(note?.Speaker), entry.Key);
                Assert.That(line.Context, Is.EqualTo(note?.Context), entry.Key);
                Assert.That(TranslationProject.Text(dialogue, entry.Id, "en"), Is.Not.Empty, entry.Key);
                Assert.That(TranslationProject.Text(dialogue, entry.Id, "uk"), Is.Not.Empty, entry.Key);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using After.Narrative.Editor;
using Data.Narrative;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class NarrativeCatalogTests
    {
        private const string Source = "https://example.org/fixture";
        private const string Key = "upgrade.EnergyFarm.2";
        private const string Speaker = "speaker.tessa";
        private DialogueCatalog m_dialogue;
        private CharacterCatalog m_cast;
        private FactCatalog m_lore;
        private Sprite m_portrait;
        private IReadOnlyDictionary<string, string> m_manifest;
        private DialogueLine First => m_dialogue.Lines[0];
        private StoryFact Fact => m_lore.Facts[0];

        [SetUp]
        public void CreateFixture()
        {
            m_portrait = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero);
            m_dialogue = ScriptableObject.CreateInstance<DialogueCatalog>();
            m_cast = ScriptableObject.CreateInstance<CharacterCatalog>();
            m_lore = ScriptableObject.CreateInstance<FactCatalog>();
            m_dialogue.Cast = m_cast;
            m_dialogue.Lore = m_lore;
            m_dialogue.Locales = new[] { "en", "uk" };
            Populate(new Dictionary<string, string> { [Key] = Speaker });
        }

        [TearDown]
        public void DestroyFixture()
        {
            Object.DestroyImmediate(m_portrait);
            Object.DestroyImmediate(m_dialogue);
            Object.DestroyImmediate(m_lore);
            Object.DestroyImmediate(m_cast);
        }

        private static Translation[] Both(string value) => new[]
        {
            new Translation { Locale = "en", Text = "English " + value },
            new Translation { Locale = "uk", Text = "Українська " + value }
        };

        private void Populate(IReadOnlyDictionary<string, string> manifest)
        {
            m_manifest = manifest;
            m_cast.Characters = manifest.Values.Distinct().Select(id => new NarrativeCharacter
            {
                Id = id, Status = Approval.Approved, SourceUrl = Source,
                Portrait = m_portrait, Names = Both(id), Roles = Both("role")
            }).ToArray();
            m_lore.Facts = new[]
            {
                new StoryFact
                {
                    Id = "fact.power", SourceUrl = Source, Summary = "Power", Status = Approval.Approved,
                    KnownBy = new[] { Speaker }
                }
            };
            m_dialogue.Lines = manifest.SelectMany(pair => Enumerable.Range(1, 10).Select(i => new DialogueLine
            {
                Id = $"dlg.{pair.Key}.{i}", EventKey = pair.Key, SpeakerId = pair.Value,
                Status = Approval.Published, SourceUrl = Source, Translations = Both($"{pair.Key} {i}")
            })).ToArray();
        }

        private NarrativeValidator Check() => NarrativeValidator.Check(m_dialogue, m_manifest);

        private void Reject(string reason)
        {
            var audit = Check();
            Assert.That(audit.IsValid, Is.False);
            Assert.That(string.Join("\n", audit.Errors), Does.Contain(reason));
        }

        [Test]
        public void ProjectCastMatchesTheVerifiedManifest()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<DialogueCatalog>(NarrativeCatalogAudit.CatalogPath);
            var manifest = NarrativeManifest.Load();
            Assert.That(catalog.ContentVersion, Is.EqualTo(NarrativeCatalog.CurrentContentVersion),
                "Capture the same revision as the current dialogue pack.");
            Assert.That(manifest.Count, Is.EqualTo(138));
            Assert.That(manifest[NarrativeManifest.Introduction], Is.EqualTo("speaker.marcus"));
            Assert.That(manifest["clear.rubble"], Is.EqualTo("speaker.viktor"));
            Assert.That(manifest["upgrade.RadioTower.5"], Is.EqualTo("speaker.iris"));
            Assert.That(manifest["upgrade.Workshop.20"], Is.EqualTo("speaker.arthur"));
            Assert.That(manifest.ContainsKey("upgrade.RadioTower.6"), Is.False);
            Assert.That(manifest.ContainsKey("build.MainBuilding"), Is.False);
            CollectionAssert.AreEquivalent(manifest.Values.Distinct(), catalog.Cast.Characters.Select(c => c.Id));
            Assert.That(catalog.Lore, Is.Not.Null);
        }

        [Test]
        public void TwoLanguagesCoverEveryKeyWithoutChangingTheProjectAssets()
        {
            Populate(NarrativeManifest.Load());
            var audit = Check();
            Assert.That(audit.Errors, Is.Empty);
            Assert.That(audit.Pools.Values.Sum(p => p.InitiallyEligible), Is.EqualTo(1380));
            Assert.That(AssetDatabase.Contains(m_dialogue), Is.False);
            Assert.That(AssetDatabase.Contains(m_portrait), Is.False);
        }

        [Test]
        public void APartialFixtureCannotPassTheLaunchManifest()
        {
            Assert.That(Check().Errors, Is.Empty);
            Assert.That(NarrativeValidator.Check(m_dialogue, NarrativeManifest.Load()).IsValid, Is.False);
        }

        [TestCase(9)]
        [TestCase(11)]
        public void RequiresExactlyTenApprovedLines(int count)
        {
            m_dialogue.Lines = m_dialogue.Lines.Append(new DialogueLine
            {
                Id = "dlg.extra", SpeakerId = Speaker, EventKey = Key, SourceUrl = Source,
                Status = Approval.Approved, Translations = Both("extra")
            }).Take(count).ToArray();
            Reject("expected 10 approved lines");
        }

        [TestCase("id", "duplicate or retired ID")]
        [TestCase("retired", "duplicate or retired ID")]
        [TestCase("crossCatalog", "duplicate or retired ID")]
        [TestCase("draft", "not approved for release")]
        [TestCase("draftFact", "not approved for release")]
        [TestCase("portrait", "missing portrait")]
        [TestCase("source", "source URL")]
        [TestCase("factSource", "source URL")]
        [TestCase("wrongSpeaker", "expected speaker")]
        [TestCase("event", "unknown event")]
        [TestCase("level", "unknown event")]
        [TestCase("version", "mismatched content version")]
        [TestCase("schema", "unsupported schema")]
        [TestCase("weight", "invalid weight")]
        [TestCase("role", "missing translation")]
        [TestCase("translation", "missing translation")]
        [TestCase("duplicateLocale", "duplicate or blank translation")]
        [TestCase("blank", "duplicate or blank translation")]
        [TestCase("duplicateText", "duplicate text in uk")]
        [TestCase("empty", "Invalid, duplicate or retired ID")]
        [TestCase("untranslated", "At least one locale")]
        public void RejectsInvalidReleaseData(string change, string reason)
        {
            switch (change)
            {
                case "id": First.Id = m_dialogue.Lines[1].Id; break;
                case "retired": m_dialogue.RetiredIds = new[] { First.Id }; break;
                case "crossCatalog": Fact.Id = Speaker; break;
                case "draft": First.Status = Approval.Draft; break;
                case "draftFact": Fact.Status = Approval.InReview; break;
                case "portrait": m_cast.Characters[0].Portrait = null; break;
                case "source": First.SourceUrl = null; break;
                case "factSource": Fact.SourceUrl = "no link"; break;
                case "wrongSpeaker": First.SpeakerId = "speaker.nora"; break;
                case "event": First.EventKey = "clear.radiation"; break;
                case "level": First.EventKey = "upgrade.EnergyFarm.3"; break;
                case "version": m_lore.ContentVersion++; break;
                case "schema": m_cast.SchemaVersion++; break;
                case "weight": First.Weight = 0; break;
                case "role": m_cast.Characters[0].Roles = null; break;
                case "translation": First.Translations = First.Translations.Take(1).ToArray(); break;
                case "duplicateLocale": First.Translations[1].Locale = "EN"; break;
                case "blank": First.Translations[0].Text = " \t"; break;
                case "duplicateText":
                    First.Translations[1].Text = "  УКРАЇНСЬКА \n upgrade.EnergyFarm.2   2  ";
                    break;
                case "empty": m_dialogue.Lines[1] = null; break;
                case "untranslated": m_dialogue.Locales = Array.Empty<string>(); break;
                default: Assert.Fail(change); break;
            }
            Reject(reason);
        }

        [Test]
        public void PrerequisitesNeedKnownReferencesAndCannotDependOnThemselves()
        {
            First.SourceFactIds = new[] { "fact.missing" };
            First.RequiredDialogueIds = new[] { First.Id };
            First.RequiredFlags = new[] { "flag.missing" };
            Reject("unknown or repeated reference 'fact.missing'");
            Reject("unknown or repeated reference 'flag.missing'");
            Reject("cyclic or unreachable");
        }

        [Test]
        public void TheSpeakerMustKnowTheFactAtTheTimeOfDelivery()
        {
            Populate(NarrativeManifest.Load());
            var line = m_dialogue.Lines.First(l => l.SpeakerId == "speaker.nora");
            line.SourceFactIds = new[] { Fact.Id };
            Fact.MinimumStage = RevealStage.Investigation;
            Reject("speaker does not know");
            Reject("premature reveal");
        }

        [Test]
        public void FlagsAndFactsCannotUnlockEachOtherInACycle()
        {
            First.SourceFactIds = new[] { Fact.Id };
            First.GrantedFlags = new[] { "flag.power" };
            Fact.RequiredFlags = new[] { "flag.power" };
            Reject("cyclic or unreachable");
            m_dialogue.Lines[1].GrantedFlags = First.GrantedFlags;
            var audit = Check();
            Assert.That(audit.Errors, Is.Empty);
            Assert.That(audit.Pools[Key].InitiallyEligible, Is.EqualTo(9));
        }

        [Test]
        public void RequiredStoryUnlocksCannotBeGrantedByAmbientLines()
        {
            m_lore.ExternalFlags = new[] { "story.chapter" };
            First.GrantedFlags = m_lore.ExternalFlags;
            Reject("cannot grant external story flag");
        }

        [Test]
        public void ADelayedFactNeedsItsOwnGateAndValidPredecessors()
        {
            var later = new StoryFact
            {
                Id = "fact.history", SourceUrl = Source, Summary = "Prior history",
                Status = Approval.Approved, KnownBy = new[] { Speaker },
                MinimumStage = RevealStage.Investigation
            };
            Fact.RequiredFactIds = new[] { later.Id };
            m_lore.Facts = new[] { Fact, later };
            Reject("requires a later reveal stage");
            Fact.MinimumStage = RevealStage.Investigation;
            First.MinimumStage = RevealStage.Investigation;
            First.SourceFactIds = new[] { Fact.Id };
            Assert.That(Check().Errors, Is.Empty);
            later.RequiredFactIds = new[] { Fact.Id };
            Reject("cyclic or unreachable");
        }

        [Test]
        public void IntroductionAlternativesCannotRequireEachOther()
        {
            Populate(NarrativeManifest.Load());
            var intro = m_dialogue.Lines.Where(l => l.EventKey == NarrativeManifest.Introduction).ToArray();
            intro[0].RequiredDialogueIds = new[] { intro[1].Id };
            Reject("first introduction cannot depend on earlier dialogue");
        }

        [Test]
        public void ExternalStoryProgressDoesNotSupplyOpeningDialogue()
        {
            m_lore.ExternalFlags = new[] { "story.chapter" };
            foreach (var line in m_dialogue.Lines)
                line.RequiredFlags = m_lore.ExternalFlags;
            Reject("no eligible opening line");
            First.RequiredFlags = Array.Empty<string>();
            Assert.That(Check().Errors, Is.Empty);
        }
    }
}

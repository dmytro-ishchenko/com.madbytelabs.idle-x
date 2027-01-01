using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using After.Narrative.Editor;
using Data.ContentLibrary;
using Data.Enum;
using Data.Model;
using Data.Narrative;
using Data.Persistent;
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

        private static NarrativeEvent Upgrade(int id, int target = 2)
        {
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            Assert.That(assets.TryGetBuildingTemplateByType(BuildingType.EnergyFarm, out var farm), Is.True);
            var site = new BuildingModel("farm", DistrictName.CityCore, farm, target);
            var plot = new PlaceholderModel(site.Id, site.DistrictOwner, farm.Id, PlaceHolderStatus.Occupied,
                PlaceHolderType.InnerRingA);
            var job = ConstructionJob.Restore(new ConstructionJobSaveModel
            {
                JobId = id.ToString("x32"), Kind = ConstructionJobKind.Upgrade, State = ConstructionJobState.Completed,
                DistrictOwner = site.DistrictOwner, PlotId = site.Id, BuildingTemplateId = farm.Id,
                CurrentLevel = target - 1, TargetLevel = target, CompletesAtUtcMs = 1000 + id
            });
            return NarrativeEvent.Completed(job, plot, site, offline: false);
        }

        [Test]
        public void StagedCatalogMatchesEveryApprovedRecordWithoutReferencingTheWorkingCopies()
        {
            var working = AssetDatabase.LoadAssetAtPath<DialogueCatalog>(NarrativeCatalogAudit.CatalogPath);
            var staged = Resources.Load<DialogueCatalog>("Narrative/Dialogue");
            Assert.That(staged, Is.Not.Null);
            Assert.That(staged, Is.Not.SameAs(working));
            Assert.That(staged.Cast, Is.Not.SameAs(working.Cast));
            Assert.That(staged.Lore, Is.Not.SameAs(working.Lore));
            var manifest = NarrativeManifest.Load();
            var report = NarrativeValidator.Check(staged, manifest);
            Assert.That(report.Errors, Is.Empty);
            Assert.That(report.Pools.Count, Is.EqualTo(138));
            Assert.That(report.Pools.Values.All(p => p.Approved == 10 && p.InitiallyEligible == 10), Is.True);
            Assert.That(staged.Cast.Characters.Length, Is.EqualTo(9));
            Assert.That(staged.Lore.Facts.Length, Is.EqualTo(9));
            Assert.That(staged.Lines.Length, Is.EqualTo(1380));
            Assert.That(JsonUtility.ToJson(staged.Cast), Is.EqualTo(JsonUtility.ToJson(working.Cast)));
            Assert.That(JsonUtility.ToJson(staged.Lore), Is.EqualTo(JsonUtility.ToJson(working.Lore)));
            CollectionAssert.AreEqual(working.Locales, staged.Locales);
            CollectionAssert.AreEqual(working.RetiredIds, staged.RetiredIds);
            CollectionAssert.AreEqual(working.Lines.Select(line => JsonUtility.ToJson(line)),
                staged.Lines.Select(line => JsonUtility.ToJson(line)));
        }

        [Test]
        public void LaunchSelectorExhaustsEachGameplayKeyAcrossARestart()
        {
            var pack = Resources.Load<DialogueCatalog>("Narrative/Dialogue");
            var selector = DialogueSelector.Create(pack);
            foreach (var key in NarrativeManifest.Load().Keys.Where(k => k != NarrativeManifest.Introduction))
            {
                var parts = key.Split('.');
                var kind = parts[0] switch
                {
                    "clear" => ConstructionJobKind.ClearRubble,
                    "build" => ConstructionJobKind.Build,
                    "upgrade" => ConstructionJobKind.Upgrade,
                    "dismantle" => (ConstructionJobKind?)null,
                    _ => throw new ArgumentException(key)
                };
                var type = kind == ConstructionJobKind.ClearRubble
                    ? BuildingType.DestroyedBuilding : Enum.Parse<BuildingType>(parts[1]);
                int level = parts.Length == 3 ? int.Parse(parts[2]) : 1;
                AssertTenDrawsAndExhaustion(pack, selector, key, type, kind, level);
            }
        }

        [Test]
        public void LaunchPortraitsAreDistinctAndMatchTheirSpeakersInReview()
        {
            var source = AssetDatabase.LoadAssetAtPath<DialogueCatalog>(NarrativeCatalogAudit.CatalogPath);
            var preview = DialoguePreview.Catalog.Cast.Characters.ToDictionary(c => c.Id);
            Assert.That(source.Cast.Characters.Length, Is.EqualTo(9));
            foreach (var person in source.Cast.Characters)
            {
                var sprite = person.Portrait;
                Assert.That(sprite, Is.Not.Null, person.Id);
                Assert.That("speaker." + sprite.name.ToLowerInvariant(), Is.EqualTo(person.Id));
                Assert.That(sprite.rect.size, Is.EqualTo(Vector2.one * 384), person.Id);
                Assert.That(AssetDatabase.Contains(sprite), Is.True, person.Id);
                Assert.That(preview[person.Id].Portrait, Is.SameAs(sprite), person.Id);
            }
        }

        [Test]
        public void LaunchCopyHasTenStableEnglishSlotsForEveryActiveKey()
        {
            var source = AssetDatabase.LoadAssetAtPath<DialogueCatalog>(NarrativeCatalogAudit.CatalogPath);
            var manifest = NarrativeManifest.Load();
            var preview = DialoguePreview.Catalog;
            Assert.That(preview, Is.Not.SameAs(source));
            Assert.That(preview.Cast, Is.Not.SameAs(source.Cast));
            Assert.That(AssetDatabase.Contains(preview), Is.False);
            var report = NarrativeValidator.Check(preview, manifest);
            Assert.That(report.Errors, Is.Empty);
            Assert.That(report.Pools.Values.All(p => p.InitiallyEligible == 10), Is.True);
            Assert.That(source.Lines.Length, Is.EqualTo(1380));
            Assert.That(source.Lines.Select(l => l.Id).Distinct().Count(), Is.EqualTo(1380));
            Assert.That(source.Locales, Does.Contain("en"));

            foreach (var pool in source.Lines.GroupBy(l => l.EventKey))
            {
                string[] parts = pool.Key.Split('.');
                string name = System.Text.RegularExpressions.Regex.Replace(parts[1], "(?<!^)[A-Z]", "_$0")
                    .ToLowerInvariant();
                string stem = parts[0] switch
                {
                    "intro" => "hq.introduce",
                    "clear" => "plot.rubble.clear",
                    "upgrade" => $"{name}.upgrade.l{int.Parse(parts[2]):00}",
                    _ => name + "." + parts[0]
                };
                CollectionAssert.AreEquivalent(Enumerable.Range(1, 10).Select(i => $"dlg.{stem}.{i:000}"),
                    pool.Select(l => l.Id), pool.Key);
                Assert.That(pool.All(l => l.SpeakerId == manifest[pool.Key]), Is.True, pool.Key);
                Assert.That(pool.All(l => l.Status is Approval.InReview or Approval.Approved or Approval.Published),
                    Is.True, pool.Key);
            }

            // The in-memory review must not unlock unapproved lines in the normal selector.
            var release = DialogueSelector.Create(source);
            foreach (var line in source.Lines.Where(l => l.Status == Approval.InReview))
                Assert.That(release == null || !release.TryGetLine(line.Id, out _), Is.True, line.Id);
        }

        [Test]
        public void LaunchReviewKeepsEachUpgradeLevelSeparateAfterRestart()
        {
            var selector = DialogueSelector.Create(DialoguePreview.Catalog);
            var events = Enumerable.Range(2, 19)
                .SelectMany(level => Enumerable.Range(1, 11).Select(i => Upgrade(level * 100 + i, level))).ToList();
            var progress = new DialogueProgress();
            progress.Resolve(selector, events.Take(57).ToArray());
            progress = new DialogueProgress(progress.Snapshot());
            progress.Resolve(selector, events);
            var decisions = progress.Snapshot().Decisions;
            Assert.That(decisions.Count, Is.EqualTo(events.Count));
            for (int i = 0; i < events.Count; i++)
            {
                var decision = decisions[i];
                if (i % 11 == 10)
                    Assert.That(decision.Result, Is.EqualTo(DialogueResult.Exhausted));
                else
                    Assert.That(selector.Card(decision, events[i]), Is.Not.Null, events[i].EventKey);
            }
        }

        [Test]
        public void PilotMatchesTheEightReviewedEventsAndKeepsLegacyPreviewIds()
        {
            var report = NarrativePilotBuild.Validate();
            Assert.That(report.Pools.Count, Is.EqualTo(8));
            var pilot = DialoguePreview.Pilot;
            Assert.That(pilot.Lines.Length, Is.EqualTo(80));
            var preview = DialoguePreview.Catalog;
            Assert.That(preview.Lines.Select(l => l.Id).Distinct().Count(), Is.EqualTo(preview.Lines.Length));
            foreach (var pair in report.Pools)
            {
                var lines = pilot.Lines.Where(l => l.EventKey == pair.Key).ToArray();
                Assert.That(lines.Length, Is.EqualTo(10));
                Assert.That(lines.All(l => l.SpeakerId == pair.Value.SpeakerId), Is.True);
                Assert.That(lines.Any(l => l.Id == "preview." + pair.Key), Is.True);
                CollectionAssert.AreEquivalent(lines.Select(l => l.Id),
                    preview.Lines.Where(l => l.EventKey == pair.Key).Select(l => l.Id));
            }
        }

        [TestCase("build.EnergyFarm", BuildingType.EnergyFarm, ConstructionJobKind.Build)]
        [TestCase("build.WaterExtractor", BuildingType.WaterExtractor, ConstructionJobKind.Build)]
        [TestCase("upgrade.EnergyFarm.2", BuildingType.EnergyFarm, ConstructionJobKind.Upgrade)]
        [TestCase("upgrade.WaterExtractor.2", BuildingType.WaterExtractor, ConstructionJobKind.Upgrade)]
        [TestCase("dismantle.EnergyFarm", BuildingType.EnergyFarm, null)]
        [TestCase("dismantle.WaterExtractor", BuildingType.WaterExtractor, null)]
        [TestCase("clear.rubble", BuildingType.EnergyFarm, ConstructionJobKind.ClearRubble)]
        public void PilotDrawsEachRepeatablePoolWithoutReplacement(string key, BuildingType type,
            ConstructionJobKind? kind)
        {
            var pack = DialoguePreview.Pilot;
            AssertTenDrawsAndExhaustion(pack, DialogueSelector.Create(pack), key, type, kind,
                kind == ConstructionJobKind.Upgrade ? 2 : 1);
        }

        private static void AssertTenDrawsAndExhaustion(DialogueCatalog pack, DialogueSelector selector,
            string key, BuildingType type, ConstructionJobKind? kind, int level)
        {
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            Assert.That(assets.TryGetBuildingTemplateByType(type, out var template), Is.True);
            var events = new List<NarrativeEvent>();
            for (int i = 1; i <= 11; i++)
            {
                var site = new BuildingModel("plot" + i, DistrictName.CityCore, template, level);
                var plot = new PlaceholderModel(site.Id, site.DistrictOwner, template.Id,
                    kind == ConstructionJobKind.ClearRubble ? PlaceHolderStatus.Locked : PlaceHolderStatus.Occupied,
                    PlaceHolderType.InnerRingA);
                if (!kind.HasValue)
                {
                    events.Add(NarrativeEvent.Dismantled(plot, site, 1000 + i));
                    continue;
                }
                var job = ConstructionJob.Restore(new ConstructionJobSaveModel
                {
                    JobId = i.ToString("x32"), Kind = kind.Value, State = ConstructionJobState.Completed,
                    DistrictOwner = site.DistrictOwner, PlotId = site.Id, BuildingTemplateId = template.Id,
                    CurrentLevel = site.Level - 1, TargetLevel = kind == ConstructionJobKind.ClearRubble ? 0 : level,
                    CompletesAtUtcMs = 1000 + i
                });
                events.Add(NarrativeEvent.Completed(job, plot, site, offline: i % 2 == 0));
            }

            var progress = new DialogueProgress();
            progress.Resolve(selector, events.Take(5).ToArray());
            progress = new DialogueProgress(progress.Snapshot());
            progress.Resolve(selector, events);
            var decisions = progress.Snapshot().Decisions;
            Assert.That(decisions.Count, Is.EqualTo(11), key);
            CollectionAssert.AreEquivalent(pack.Lines.Where(l => l.EventKey == key).Select(l => l.Id),
                decisions.Take(10).Select(d => d.LineId), key);
            Assert.That(decisions.Last().Result, Is.EqualTo(DialogueResult.Exhausted), key);
        }

        [Test]
        public void TenReservationsSurviveReplayAndNeverBorrowFromAnotherLevel()
        {
            Populate(new Dictionary<string, string> { [Key] = Speaker, ["upgrade.EnergyFarm.3"] = Speaker });
            var selector = DialogueSelector.Create(m_dialogue);
            var entries = Enumerable.Range(1, 11).Select(i => Upgrade(i)).ToList();
            entries.Insert(1, entries[0]);
            var progress = new DialogueProgress();
            progress.Resolve(selector, entries);
            Assert.That(progress.Pending, Is.Empty);
            var snapshot = progress.Snapshot();
            Assert.That(snapshot.Decisions.Count, Is.EqualTo(11));
            Assert.That(snapshot.Decisions.Last().Result, Is.EqualTo(DialogueResult.Exhausted));
            Assert.That(snapshot.Decisions.Last().LineId, Is.Null);
            progress.MarkSaved();
            CollectionAssert.AreEquivalent(m_dialogue.Lines.Where(l => l.EventKey == Key).Select(l => l.Id),
                progress.Pending.Select(d => d.LineId));
            var resumed = new DialogueProgress(snapshot);
            entries.Add(Upgrade(12, 3));
            resumed.Resolve(selector, entries);
            resumed.MarkSaved();
            CollectionAssert.AreEqual(progress.Pending.Select(d => d.LineId), resumed.Pending.Take(10).Select(d => d.LineId));
            Assert.That(resumed.Pending.Count, Is.EqualTo(11));
            Assert.That(resumed.Pending.Last().LineId, Does.StartWith("dlg.upgrade.EnergyFarm.3."));
        }

        [Test]
        public void WeightedDrawIsReproducibleAcrossReorderingAndSupportsLargeWeights()
        {
            m_dialogue.Lines = m_dialogue.Lines.Take(2).ToArray();
            var light = First;
            var heavy = m_dialogue.Lines[1];
            light.Weight = 1000000000;
            heavy.Weight = 2000000000;
            var first = DialogueSelector.Create(m_dialogue);
            Array.Reverse(m_dialogue.Lines);
            var second = DialogueSelector.Create(m_dialogue);
            var entry = Upgrade(1);
            var progress = new DialogueProgress();
            int picked = 0;
            for (int i = 1; i <= 1000; i++)
            {
                string seed = i.ToString("x32");
                var decision = first.Select(entry, progress, seed);
                Assert.That(second.Select(entry, progress, seed).LineId, Is.EqualTo(decision.LineId));
                if (decision.LineId == heavy.Id)
                    picked++;
            }
            Assert.That(picked, Is.InRange(600, 730));
        }

        [Test]
        public void DraftRetiredMissingTranslationAndUnknownKnowledgeStaySilent()
        {
            var lines = m_dialogue.Lines;
            lines[0].Status = Approval.InReview;
            lines[1].Status = Approval.Draft;
            m_dialogue.RetiredIds = new[] { lines[2].Id };
            lines[3].Translations[1].Text = " ";
            lines[4].Weight = 0;
            lines[5].SpeakerId = "unknown";
            lines[6].SourceFactIds = new[] { Fact.Id };
            Fact.KnownBy = Array.Empty<string>();
            lines[7].SourceFactIds = new[] { "unknown" };
            lines[8].MinimumStage = RevealStage.Investigation;
            lines[9].RequiredFlags = new[] { "locked" };
            var progress = new DialogueProgress();
            progress.Resolve(DialogueSelector.Create(m_dialogue), new[] { Upgrade(1) });
            Assert.That(progress.Snapshot().Decisions.Single().Result, Is.EqualTo(DialogueResult.Gated));
        }

        [Test]
        public void OnlyConfirmedPresentationUnlocksFollowUpAndGatedEventsStaySilent()
        {
            m_dialogue.Lines = m_dialogue.Lines.Take(2).ToArray();
            First.GrantedFlags = new[] { "heard" };
            var next = m_dialogue.Lines[1];
            next.RequiredDialogueIds = new[] { First.Id };
            next.SourceFactIds = new[] { Fact.Id };
            Fact.RequiredFlags = First.GrantedFlags;
            var selector = DialogueSelector.Create(m_dialogue);
            var progress = new DialogueProgress();
            var entries = new List<NarrativeEvent> { Upgrade(1), Upgrade(2) };
            progress.Resolve(selector, entries);
            Assert.That(progress.ConfirmPresentation(selector, First.Id), Is.False);
            progress.MarkSaved();
            Assert.That(progress.Pending.Single().LineId, Is.EqualTo(First.Id));
            Assert.That(progress.HasFlag("heard"), Is.False);
            Assert.That(progress.BeginPresentation(First.Id), Is.True);
            progress.MarkSaved();
            Assert.That(progress.ConfirmPresentation(selector, First.Id), Is.True);
            Assert.That(progress.ConfirmPresentation(selector, First.Id), Is.False);
            progress = new DialogueProgress(progress.Snapshot());
            Assert.That(progress.HasFlag("heard"), Is.True);
            Assert.That(progress.Pending, Is.Empty);
            entries.Add(Upgrade(3));
            progress.Resolve(selector, entries);
            progress.MarkSaved();
            Assert.That(progress.Pending.Single().LineId, Is.EqualTo(next.Id));
            Assert.That(progress.Pending.Single().EventId, Is.EqualTo(entries.Last().EventId));
            Assert.That(progress.Snapshot().Decisions[1].Result, Is.EqualTo(DialogueResult.Gated));
        }

        [Test]
        public void MandatoryClueUsesOnlyMainStoryProgressAndNeverNeedsAnotherCityAction()
        {
            var clue = new DialogueLine
            {
                EventKey = DialogueCatalog.StoryClue, Id = "clue.power", SpeakerId = Speaker, SourceUrl = Source,
                Status = Approval.Approved, Translations = Both("clue"), SourceFactIds = new[] { Fact.Id },
                RequiredFlags = new[] { "power" }, MinimumStage = RevealStage.Investigation
            };
            m_dialogue.Lines = m_dialogue.Lines.Append(clue).ToArray();
            m_lore.ExternalFlags = new[] { "power", "investigated" };
            Fact.RequiredFactIds = new[] { "fact.prior" };
            var prior = new StoryFact
            {
                Id = "fact.prior", Status = Approval.Published, Summary = "Earlier fact",
                KnownBy = new[] { Speaker }, SourceUrl = Source, RequiredFlags = new[] { "investigated" }
            };
            m_lore.Facts = new[] { Fact, prior };
            Assert.That(Check().Errors, Is.Empty);
            var selector = DialogueSelector.Create(m_dialogue);
            var progress = new DialogueProgress();
            var events = Array.Empty<NarrativeEvent>();
            Assert.That(progress.AdvanceStory(selector, RevealStage.Recovery, new[] { "power" }), Is.True);
            progress.Resolve(selector, events);
            Assert.That(progress.AdvanceStory(selector, RevealStage.Investigation, Array.Empty<string>()), Is.True);
            progress.Resolve(selector, events);
            Assert.That(progress.Snapshot().Decisions, Is.Empty);
            Assert.That(progress.AdvanceStory(selector, RevealStage.Recovery, new[] { "investigated" }), Is.False);
            Assert.That(progress.AdvanceStory(selector, RevealStage.Investigation, new[] { "invalid" }), Is.False);
            Assert.That(progress.AdvanceStory(selector, RevealStage.Investigation, new[] { "investigated" }), Is.True);
            progress.Resolve(selector, events);
            progress = new DialogueProgress(progress.Snapshot());
            progress.Resolve(selector, events);
            Assert.That(progress.Snapshot().Decisions.Single().LineId, Is.EqualTo(clue.Id));
            progress.PrepareJournal(selector, new NarrativeEventLog(events), events);
            progress.MarkSaved();
            Assert.That(progress.Read(clue.Id), Is.True);
            progress.MarkSaved();
            Assert.That(progress.Entries.Single().Unread, Is.False);
            prior.RequiredFlags = new[] { "random" };
            First.GrantedFlags = prior.RequiredFlags;
            Reject("story clue must depend only on external");
            prior.RequiredFlags = Array.Empty<string>();
            clue.RequiredDialogueIds = new[] { First.Id };
            Reject("story clue must depend only on external");
        }

        [Test]
        public void JournalDismissesReadReactionsWithoutReplayingOrUnblockingGatedEntries()
        {
            var selector = DialogueSelector.Create(m_dialogue);
            var events = new List<NarrativeEvent> { Upgrade(1), Upgrade(2, 3) };
            var log = new NarrativeEventLog(events);
            var progress = new DialogueProgress();
            progress.Resolve(selector, events);
            progress.PrepareJournal(selector, log, events);
            Assert.That(progress.Entries, Is.Empty);
            progress.MarkSaved();

            var entry = progress.Entries.Single();
            Assert.That(entry.Unread, Is.True);
            Assert.That(entry.Level, Is.EqualTo(2));
            Assert.That(progress.Pending, Is.Empty);
            Assert.That(progress.Snapshot().Inbox.Single(), Is.EqualTo(entry.Id));
            Assert.That(progress.Read("dlg.upgrade.EnergyFarm.3.1"), Is.False);
            Assert.That(progress.Read(entry.Id), Is.True);
            Assert.That(progress.Read(entry.Id), Is.False);
            Assert.That(progress.Snapshot().Decisions.Count, Is.EqualTo(2));
            Assert.That(progress.Snapshot().Presented.Single(), Is.EqualTo(entry.Id));

            var restored = new DialogueProgress(progress.Snapshot());
            restored.PrepareJournal(null, log, events);
            restored.MarkSaved();
            Assert.That(restored.UnreadCount, Is.Zero);
            Assert.That(restored.Entries, Is.Empty);
            Assert.That(restored.Pending, Is.Empty);
            Assert.That(restored.Read(entry.Id), Is.False);
            Assert.That(restored.Snapshot().Decisions.Single(d => d.LineId == entry.Id).Copy.Text, Is.EqualTo(entry.Text));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void JournalKeepsReactionsThatGrantStoryProgress(bool grantsProgress)
        {
            if (grantsProgress)
                foreach (var line in m_dialogue.Lines)
                    line.GrantedFlags = new[] { "met.tessa" };
            var selector = DialogueSelector.Create(m_dialogue);
            var events = new List<NarrativeEvent> { Upgrade(1) };
            var log = new NarrativeEventLog(events);
            var progress = new DialogueProgress();
            progress.Resolve(selector, events);
            progress.PrepareJournal(selector, log, events);
            progress.MarkSaved();
            string id = progress.Entries.Single().Id;
            Assert.That(progress.Read(id), Is.True);
            progress.MarkSaved();
            Assert.That(progress.Entries.Count, Is.EqualTo(grantsProgress ? 1 : 0));

            var restored = new DialogueProgress(progress.Snapshot());
            restored.Resolve(selector, events);
            restored.PrepareJournal(selector, log, events);
            restored.MarkSaved();
            Assert.That(restored.UnreadCount, Is.Zero);
            Assert.That(restored.Entries.Count, Is.EqualTo(grantsProgress ? 1 : 0));
            Assert.That(restored.HasFlag("met.tessa"), Is.EqualTo(grantsProgress));
            Assert.That(restored.Pending, Is.Empty);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OnlyAChangedSourceRetiresTheSavedCopy(bool changeSource)
        {
            var events = new List<NarrativeEvent> { Upgrade(1) };
            var log = new NarrativeEventLog(events);
            var selector = DialogueSelector.Create(m_dialogue);
            var progress = new DialogueProgress();
            progress.Resolve(selector, events);
            progress.PrepareJournal(selector, log, events);
            progress.MarkSaved();
            var saved = progress.Entries.Single();
            var snapshot = progress.Snapshot();
            var line = m_dialogue.Lines.Single(l => l.Id == saved.Id);
            line.Translations.Single(t => t.Locale == (changeSource ? "en" : "uk")).Text += " (edited)";

            var restored = new DialogueProgress(snapshot);
            selector = DialogueSelector.Create(m_dialogue);
            restored.PrepareJournal(selector, log, events);
            restored.MarkSaved();
            var entry = restored.Entries.Single();
            Assert.That(entry.Text, Is.EqualTo(saved.Text));
            Assert.That(entry.HasCurrentSource, Is.EqualTo(!changeSource));
            Assert.That(selector.Card(restored.Pending.Single(), events[0]) != null, Is.EqualTo(!changeSource));
            Assert.That(restored.Read(entry.Id), Is.True);
            Assert.That(restored.Presented(entry.Id), Is.EqualTo(!changeSource));
            Assert.That(restored.Read(entry.Id), Is.False);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void LegacyJournalPreferencesDoNotSuppressNewCardsOrReplayArchivedLines(int oldMode)
        {
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            var selector = DialogueSelector.Create(m_dialogue);
            var events = new List<NarrativeEvent> { Upgrade(1) };
            var progress = new DialogueProgress();
            progress.Resolve(selector, events);
            progress.PrepareJournal(selector, new NarrativeEventLog(events), events);
            progress.MarkSaved();
            var archived = progress.Entries.Single();
            progress.Archive(archived.Id);

            var save = UserData.CreateFresh(assets).ToSave(1000);
            save.NarrativeEvents = events;
            save.Dialogue = progress.Snapshot();
            var serializer = new Data.Loader.JsonSerializer();
            var legacy = serializer.Serialize(save)
                .Replace("\"Read\":", $"\"Notifications\":{oldMode},\"Read\":")
                .Replace("\"SpeakerId\":", "\"Story\":false,\"SpeakerId\":");
            Assert.That(legacy, Does.Contain("\"Notifications\"").And.Contain("\"Story\""));
            var loaded = serializer.Deserialize(legacy);
            Assert.That(loaded.Dialogue.IsValid(events, 6), Is.True);
            var restored = new DialogueProgress(loaded.Dialogue);
            events.Add(Upgrade(2));
            restored.Resolve(selector, events);
            restored.PrepareJournal(selector, new NarrativeEventLog(events), events);
            restored.MarkSaved();
            Assert.That(restored.Pending.Single().EventId, Is.EqualTo(events.Last().EventId));
            Assert.That(restored.Entries.Last().Text, Is.EqualTo(archived.Text));
            Assert.That(restored.UnreadCount, Is.EqualTo(2));
            loaded.Dialogue = restored.Snapshot();
            Assert.That(serializer.Serialize(loaded), Does.Not.Contain("\"Notifications\"").And.Not.Contain("\"Story\""));
        }

        [Test]
        public void SchemaFiveMigratesPresentedAsReadAndInterruptedAsUnread()
        {
            var events = new List<NarrativeEvent> { Upgrade(1), Upgrade(2) };
            var selector = DialogueSelector.Create(m_dialogue);
            var progress = new DialogueProgress();
            progress.Resolve(selector, events);
            var save = progress.Snapshot();
            save.Read = null;
            save.Presented = new[] { save.Decisions[0].LineId };
            save.Inbox = new[] { save.Decisions[1].LineId };
            Assert.That(save.IsValid(events, 5), Is.True);
            Assert.That(save.IsValid(events, 6), Is.False);
            var restored = new DialogueProgress(save);
            restored.PrepareJournal(selector, new NarrativeEventLog(events), events);
            restored.MarkSaved();
            Assert.That(restored.Entries.Single(e => e.Unread).Id, Is.EqualTo(save.Inbox[0]));
            var migrated = restored.Snapshot();
            Assert.That(migrated.IsValid(events, 6), Is.True);
            migrated.Read = new[] { "unknown" };
            Assert.That(migrated.IsValid(events, 6), Is.False);
        }

        [Test]
        public void SchemaFourReservationsSurviveMigrationWithoutAnInbox()
        {
            var progress = new DialogueProgress();
            var events = new List<NarrativeEvent> { Upgrade(1), Upgrade(2) };
            progress.Resolve(DialogueSelector.Create(m_dialogue), events);
            var snapshot = progress.Snapshot();
            snapshot.Inbox = null;
            Assert.That(snapshot.IsValid(events, 4), Is.True);
            Assert.That(snapshot.IsValid(events, 5), Is.False);
            var restored = new DialogueProgress(snapshot);
            Assert.That(restored.Pending.Count, Is.EqualTo(2));
            Assert.That(restored.Snapshot().Inbox, Is.Empty);
        }

        private sealed class TestClock : Data.Processor.IProcessor
        {
            public bool IsStarted { get; private set; }
            public event Action OnProcess;
            public void StartProcess(float tickTime) => IsStarted = true;
            public void StopProcess() => IsStarted = false;
            public void Tick() => OnProcess?.Invoke();
        }

        [Test]
        public void NarrativeMigrationRetryRestartAndResetKeepOnlyCommittedReservations()
        {
            Populate(new Dictionary<string, string> { [NarrativeEvent.HeadquartersKey] = "speaker.marcus" });
            foreach (var line in m_dialogue.Lines)
                line.GrantedFlags = new[] { "introduced" };
            var folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            var path = Path.Combine(folder, "SaveModel.json");
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            var loader = new Data.Loader.UserDataLoader(path);
            var clock = new TestClock();
            long now = 1000;
            Data.ApplicationData Start()
            {
                clock = new TestClock();
                var app = new Data.ApplicationData(new Data.Loader.UserDataLoader(path), clock,
                    () => now, () => now, assets, dialogue: m_dialogue);
                app.InitApplicationData(null);
                app.SetCurrentDistrict(DistrictName.CityCore);
                return app;
            }

            try
            {
                var city = UserData.CreateFresh(assets);
                Assert.That(city.TryIntroduceHeadquarters(now * 1000), Is.True);
                var snapshot = city.ToSave(now);
                var legacy = new SaveModel(now, snapshot.PlaceHolders, snapshot.Buildings, snapshot.Resources,
                    3, snapshot.Tutorial, snapshot.Jobs) { NarrativeEvents = snapshot.NarrativeEvents };
                Assert.That(loader.Save(legacy), Is.True);
                Directory.CreateDirectory(path + ".tmp");
                var app = Start();
                Assert.That(app.PendingDialogue, Is.Empty);
                Assert.That(((IDialogueJournal)app).Entries, Is.Empty);
                Assert.That(loader.Load(assets).SchemaVersion, Is.EqualTo(3));
                Directory.Delete(path + ".tmp");
                now += Data.ApplicationData.RetryIntervalSeconds;
                clock.Tick();
                var selected = app.PendingDialogue.Single();
                Assert.That(selected.EventId, Is.EqualTo(NarrativeEvent.HeadquartersKey));
                Assert.That(loader.Load(assets).Dialogue.Decisions.Single().LineId, Is.EqualTo(selected.LineId));
                Assert.That(loader.Load(assets).Dialogue.Flags, Is.Empty);
                Array.Reverse(m_dialogue.Lines);
                app = Start();
                Assert.That(app.PendingDialogue.Single().LineId, Is.EqualTo(selected.LineId));
                IDialogueFeed feed = app;
                Assert.That(feed.Peek(DistrictName.Ironworks), Is.Null);
                Assert.That(feed.Peek(DistrictName.CityCore).Id, Is.EqualTo(selected.LineId));
                Directory.CreateDirectory(path + ".tmp");
                Assert.That(feed.Begin(selected.LineId), Is.False);
                Assert.That(loader.Load(assets).Dialogue.Inbox, Is.Empty);
                Directory.Delete(path + ".tmp");
                Assert.That(feed.Begin(selected.LineId), Is.True);
                var interrupted = loader.Load(assets).Dialogue;
                Assert.That(interrupted.Inbox.Single(), Is.EqualTo(selected.LineId));
                Assert.That(interrupted.Presented, Is.Empty);
                Assert.That(interrupted.Flags, Is.Empty);
                var recovered = new DialogueProgress(interrupted);
                Assert.That(recovered.Pending, Is.Empty);
                Assert.That(recovered.ConfirmPresentation(DialogueSelector.Create(m_dialogue), selected.LineId), Is.False);
                recovered.PrepareJournal(DialogueSelector.Create(m_dialogue), new NarrativeEventLog(snapshot.NarrativeEvents),
                    snapshot.NarrativeEvents);
                recovered.MarkSaved();
                Assert.That(recovered.Entries.Single().Unread, Is.True);
                Assert.That(recovered.Read(selected.LineId), Is.True);
                Assert.That(recovered.HasFlag("introduced"), Is.True);
                Assert.That(recovered.Read(selected.LineId), Is.False);
                Assert.That(recovered.Snapshot().Inbox, Is.Empty);
                feed.Confirm(selected.LineId);
                app = Start();
                Assert.That(app.PendingDialogue, Is.Empty);
                var saved = loader.Load(assets);
                Assert.That(saved.Dialogue.Presented.Single(), Is.EqualTo(selected.LineId));
                Assert.That(saved.Dialogue.Flags.Single(), Is.EqualTo("introduced"));
                IDialogueJournal journal = app;
                Assert.That(journal.UnreadCount, Is.EqualTo(1));
                journal.Read(selected.LineId);
                journal.Read(selected.LineId);
                app = Start();
                journal = app;
                Assert.That(journal.UnreadCount, Is.Zero);
                Assert.That(journal.Entries.Single().Id, Is.EqualTo(selected.LineId));
                saved = loader.Load(assets);
                saved.Dialogue.Decisions.Add(selected);
                File.WriteAllText(path, new Data.Loader.JsonSerializer().Serialize(saved));
                Assert.That(loader.Load(assets).Dialogue.Decisions.Count, Is.EqualTo(1));
                app.ResetProgress();
                var fresh = loader.Load(assets).Dialogue;
                Assert.That(fresh.Seed, Is.Not.EqualTo(saved.Dialogue.Seed));
                Assert.That(fresh.Decisions, Is.Empty);
                Assert.That(fresh.Flags, Is.Empty);
                Assert.That(journal.Entries, Is.Empty);
            }
            finally
            {
                if (Directory.Exists(folder))
                    Directory.Delete(folder, true);
            }
        }

        [Test]
        public void EmptyDraftOrIncompatiblePackLeavesEventsAvailableForTheApprovedRevision()
        {
            var progress = new DialogueProgress();
            var entries = new[] { Upgrade(1) };
            var lines = m_dialogue.Lines;
            m_dialogue.Lines = Array.Empty<DialogueLine>();
            progress.Resolve(DialogueSelector.Create(m_dialogue), entries);
            m_dialogue.Lines = lines;
            foreach (var line in lines)
                line.Status = Approval.Draft;
            progress.Resolve(DialogueSelector.Create(m_dialogue), entries);
            First.Status = Approval.Published;
            m_lore.ContentVersion++;
            progress.Resolve(DialogueSelector.Create(m_dialogue), entries);
            Assert.That(progress.Snapshot().Decisions, Is.Empty);
            m_lore.ContentVersion--;
            progress.Resolve(DialogueSelector.Create(m_dialogue), entries);
            Assert.That(progress.Snapshot().Decisions.Single().LineId, Is.EqualTo(First.Id));
        }

        [Test]
        public void OfflineReservationsKeepJobOrderAndSurviveASecondLoad()
        {
            Populate(new Dictionary<string, string>
            {
                ["build.EnergyFarm"] = Speaker, ["build.ScrapYard"] = "speaker.mara"
            });
            var folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            var path = Path.Combine(folder, "SaveModel.json");
            var balance = Object.Instantiate(Resources.Load<Data.ContentLibrary.Templates.ConstructionBalanceTemplate>(
                "ConstructionBalance"));
            JsonUtility.FromJsonOverwrite("{\"m_queueCapacity\":2}", balance);
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            long now = 1000;
            Data.ApplicationData Start()
            {
                var app = new Data.ApplicationData(new Data.Loader.UserDataLoader(path), new TestClock(),
                    () => now, () => now, assets, balance: balance, dialogue: m_dialogue);
                app.InitApplicationData(null);
                app.SetCurrentDistrict(DistrictName.CityCore);
                return app;
            }

            try
            {
                var app = Start();
                var plots = app.UserPlaceHolderData.Values.Where(p => p.DistrictOwner == DistrictName.CityCore &&
                    p.Status == PlaceHolderStatus.Unlocked).ToArray();
                var types = new[] { BuildingType.EnergyFarm, BuildingType.ScrapYard };
                for (int i = 0; i < types.Length; i++)
                {
                    Assert.That(assets.TryGetBuildingTemplateByType(types[i], out var template), Is.True);
                    app.BuildingProcess(new Data.Events.BuildingProcessEventArgs(plots[i].Id, template.Id,
                        BuildingActionType.CreateBuildingRequest));
                }
                var jobs = app.ActiveJobs.Concat(app.QueuedJobs).Select(job => job.JobId).ToArray();
                Assert.That(jobs.Length, Is.EqualTo(2));
                Assert.That(app.PendingDialogue, Is.Empty);
                now += 120;
                app = Start();
                CollectionAssert.AreEqual(jobs, app.PendingDialogue.Select(d => d.EventId));
                var lines = app.PendingDialogue.Select(d => d.LineId).ToArray();
                Assert.That(lines[0], Does.StartWith("dlg.build.EnergyFarm."));
                Assert.That(lines[1], Does.StartWith("dlg.build.ScrapYard."));
                CollectionAssert.AreEqual(lines, Start().PendingDialogue.Select(d => d.LineId));
            }
            finally
            {
                Object.DestroyImmediate(balance);
                if (Directory.Exists(folder))
                    Directory.Delete(folder, true);
            }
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

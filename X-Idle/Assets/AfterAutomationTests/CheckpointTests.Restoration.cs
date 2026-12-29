using System;
using System.IO;
using System.Linq;
using Data.Enum;
using Data.Events;
using Data.Loader;
using Data.Model;
using Data.Narrative;
using Data.Persistent;
using Data.Restoration;
using NUnit.Framework;
using UnityEngine;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class CheckpointTests
    {
        private SaveModel WriteSchemaSix()
        {
            var save = Read();
            var old = new SaveModel(save.Time, save.PlaceHolders, save.Buildings, save.Resources, 6,
                save.Tutorial, save.Jobs, save.Millisecond)
            {
                NarrativeEvents = save.NarrativeEvents,
                Dialogue = save.Dialogue,
                PreviewDialogue = save.PreviewDialogue
            };
            var json = new JsonSerializer().Serialize(old);
            Assert.That(json, Does.Not.Contain("\"Restoration\":"));
            File.WriteAllText(m_path, json);
            Assert.That(Read().SchemaVersion, Is.EqualTo(6));
            return old;
        }

        private static void AssertEmptyRestoration(SaveModel save, long startMs)
        {
            Assert.That(save.SchemaVersion, Is.EqualTo(8));
            Assert.That(save.Restoration.Receipts, Is.Empty);
            Assert.That(save.Restoration.TrackingStartedAtUtcMs, Is.EqualTo(startMs));
            Assert.That(save.Restoration.CurrentObjectiveId, Is.EqualTo("1"));
            Assert.That(save.Restoration.Completed, Is.Empty);
            Assert.That(save.Restoration.Produced, Is.Empty);
        }

        // Synthetic history exercises the checkpoint format without evaluating or granting rewards.
        private SaveModel PopulatedCheckpoint()
        {
            var save = UserData.CreateFresh(m_assets).ToSave(m_now);
            var progress = save.Restoration;
            progress.CurrentObjectiveId = "6";
            progress.Produced.Add(new ProductionTotal { Resource = GameResourceType.Parts, Amount = 400.125 });
            progress.Completed.Add(new RestorationCompletion
            {
                ObjectiveId = "4", RewardId = "restoration.4", CompletedAtUtcMs = m_now * 1000,
                ContentVersion = 1, Unlocks = new[] { new RestorationUnlock { Kind = UnlockKind.MinimumCrews, Value = 2 } }
            });
            progress.Completed.Add(new RestorationCompletion
            {
                ObjectiveId = "5", RewardId = "restoration.5", CompletedAtUtcMs = m_now * 1000,
                ContentVersion = 2, Unlocks = new[] { new RestorationUnlock { Kind = UnlockKind.MinimumQueueSlots, Value = 2 } },
                Modifiers = new[] { new RestorationModifier { Kind = ModifierKind.StoragePercent, Value = 20 } }
            });
            return save;
        }

        [Test]
        public void RestorationFreshCityAndResetUseIndependentTrackingBoundaries()
        {
            m_milliseconds = 321;
            var app = StartSession();
            AssertEmptyRestoration(Read(), 1000321);
            app.OnApplicationQuit();
            var loader = new UserDataLoader(m_path);
            Assert.That(loader.Save(PopulatedCheckpoint()), Is.True);
            app = StartSession();
            Assert.That(Read().Restoration.Completed.Count, Is.EqualTo(2));
            Advance(5);
            app.ResetProgress();
            AssertEmptyRestoration(Read(), 1005321);
            StartSession();
            AssertEmptyRestoration(Read(), 1005321);
        }

        [Test]
        public void RestorationMigrationPreservesPaidWorkQueueTutorialAndBothJournals()
        {
            JsonUtility.FromJsonOverwrite("{\"m_crewCount\":1,\"m_queueCapacity\":2}", m_balance);
            var preview = CreateSession(DialoguePreview.Catalog);
            preview.InitApplicationData(null);
            preview.SetCurrentDistrict(DistrictName.CityCore);
            var drafts = (IDialogueJournal)preview;
            drafts.Read(drafts.Entries.Single().Id);
            preview.OnApplicationQuit();

            var app = StartSession();
            var journal = (IDialogueJournal)app;
            journal.Read(journal.Entries.Single().Id);
            app.UserResources.SetGameResource(GameResourceType.Scrap, 70);
            app.UserResources.SetGameResource(GameResourceType.Parts, 8);
            m_milliseconds = 175;
            Build(app, BuildingType.Warehouse);
            foreach (var type in new[] { BuildingType.EnergyFarm, BuildingType.ScrapYard })
            {
                var plot = app.UserPlaceHolderData.Values.First(p => p.DistrictOwner == DistrictName.CityCore &&
                    p.Status == PlaceHolderStatus.Unlocked && app.QueuedJobs.All(j => j.PlotId != p.Id));
                Assert.That(m_assets.TryGetBuildingTemplateByType(type, out var template), Is.True);
                app.BuildingProcess(new BuildingProcessEventArgs(plot.Id, template.Id, BuildingActionType.CreateBuildingRequest));
            }
            app.SaveTutorial(new TutorialSave("queue", new[] { "first", "second" }, false));
            var old = WriteSchemaSix();
            Assert.That(old.Jobs.Count, Is.EqualTo(3));
            Assert.That(old.Dialogue.Read.Length, Is.EqualTo(1));
            Assert.That(old.PreviewDialogue.Read.Length, Is.EqualTo(1));
            m_now++;
            var resumed = StartSession();
            var migrated = Read();
            AssertEmptyRestoration(migrated, 1001175);
            Assert.That(Read(".bak").SchemaVersion, Is.EqualTo(6));
            Assert.That(resumed.ActiveJobs.Single().JobId, Is.EqualTo(old.Jobs[0].JobId));
            Assert.That(resumed.ActiveJobs.Single().CompletesAtUtcMs, Is.EqualTo(old.Jobs[0].CompletesAtUtcMs));
            CollectionAssert.AreEqual(old.Jobs.Skip(1).Select(j => j.JobId), resumed.QueuedJobs.Select(j => j.JobId));
            Assert.That(resumed.UserResources.GetGameResourceValue(GameResourceType.Scrap), Is.EqualTo(45));
            Assert.That(resumed.UserResources.GetGameResourceValue(GameResourceType.Parts), Is.EqualTo(8));
            Assert.That(migrated.Tutorial.Key, Is.EqualTo("queue"));
            CollectionAssert.AreEqual(old.Tutorial.Completed, migrated.Tutorial.Completed);
            Assert.That(migrated.Tutorial.Skipped, Is.False);
            CollectionAssert.AreEqual(old.NarrativeEvents.Select(e => e.EventId), migrated.NarrativeEvents.Select(e => e.EventId));
            foreach (var pair in new[] { (old.Dialogue, migrated.Dialogue), (old.PreviewDialogue, migrated.PreviewDialogue) })
            {
                Assert.That(pair.Item2.Seed, Is.EqualTo(pair.Item1.Seed));
                CollectionAssert.AreEqual(pair.Item1.Read, pair.Item2.Read);
                CollectionAssert.AreEqual(pair.Item1.Decisions.Select(d => d.LineId), pair.Item2.Decisions.Select(d => d.LineId));
            }
            Advance(2);
            Assert.That(resumed.ActiveJobs.Single().JobId, Is.EqualTo(old.Jobs[1].JobId));
            Assert.That(resumed.QueuedJobs.Single().JobId, Is.EqualTo(old.Jobs[2].JobId));
            AssertEmptyRestoration(Read(), 1001175);
        }

        [Test]
        public void RestorationDoesNotBackfillOfflineIncomeOnMigration()
        {
            var app = StartSession();
            Build(app, BuildingType.EnergyFarm);
            Advance(3);
            app.OnApplicationQuit();
            WriteSchemaSix();
            m_now += 30;
            var resumed = StartSession();
            Assert.That(resumed.UserResources.GetGameResourceValue(GameResourceType.Energy), Is.Positive);
            AssertEmptyRestoration(Read(), 1033000);
            StartSession();
            AssertEmptyRestoration(Read(), 1033000);
        }

        [Test]
        public void RestorationRetryKeepsTheFirstMigrationBoundary()
        {
            StartSession();
            WriteSchemaSix();
            Directory.CreateDirectory(m_path + ".tmp");
            m_now += 10;
            StartSession();
            Assert.That(Read().SchemaVersion, Is.EqualTo(6));
            Directory.Delete(m_path + ".tmp");
            Advance(5);
            AssertEmptyRestoration(Read(), 1010000);
            Assert.That(Read(".bak").SchemaVersion, Is.EqualTo(6));
        }

        [Test]
        public void RestorationHistorySurvivesReloadWithoutSharingSnapshotObjects()
        {
            var loader = new UserDataLoader(m_path);
            Assert.That(loader.Save(PopulatedCheckpoint()), Is.True);
            var saved = loader.Load(m_assets);
            var city = new UserData(m_assets, saved);
            saved.Restoration.Completed[0].Unlocks[0].Value = 99;
            saved.Restoration.Produced.Clear();
            var next = city.ToSave(++m_now);
            city.Restoration.Completed[1].Modifiers[0].Value = 99;
            city.Restoration.Produced[0].Amount = 0;
            Assert.That(loader.Save(next), Is.True);
            StartSession();
            var restored = Read().Restoration;
            Assert.That(restored.CurrentObjectiveId, Is.EqualTo("6"));
            Assert.That(restored.Produced.Single().Amount, Is.EqualTo(400.125));
            Assert.That(restored.Completed[0].Unlocks.Single().Value, Is.EqualTo(2));
            Assert.That(restored.Completed[1].ContentVersion, Is.EqualTo(2));
            Assert.That(restored.Completed[1].Modifiers.Single().Value, Is.EqualTo(20));
            Assert.That(restored.Completed[1].RewardId, Is.EqualTo("restoration.5"));
        }

        [TestCase("missing")]
        [TestCase("future start")]
        [TestCase("negative")]
        [TestCase("nonfinite")]
        [TestCase("duplicate resource")]
        [TestCase("bad resource")]
        [TestCase("duplicate objective")]
        [TestCase("current completed")]
        [TestCase("duplicate reward")]
        [TestCase("future completion")]
        [TestCase("bad version")]
        [TestCase("invalid modifier")]
        [TestCase("invalid unlock")]
        public void RestorationCorruptionCannotDisplaceTheLastValidCity(string problem)
        {
            var loader = new UserDataLoader(m_path);
            Assert.That(loader.Save(PopulatedCheckpoint()), Is.True);
            var bad = PopulatedCheckpoint();
            var state = bad.Restoration;
            switch (problem)
            {
                case "missing": bad.Restoration = null; break;
                case "future start": state.TrackingStartedAtUtcMs++; break;
                case "negative": state.Produced[0].Amount = -1; break;
                case "nonfinite": state.Produced[0].Amount = double.NaN; break;
                case "duplicate resource": state.Produced.Add(state.Produced[0]); break;
                case "bad resource": state.Produced[0].Resource = GameResourceType.Storage; break;
                case "duplicate objective": state.Completed[1].ObjectiveId = "4"; break;
                case "current completed": state.CurrentObjectiveId = "5"; break;
                case "duplicate reward": state.Completed[1].RewardId = "RESTORATION.4"; break;
                case "future completion": state.Completed[1].CompletedAtUtcMs++; break;
                case "bad version": state.Completed[0].ContentVersion = 0; break;
                case "invalid modifier": state.Completed[1].Modifiers[0].Value = -1; break;
                case "invalid unlock": state.Completed[1].Unlocks[0].Value = 3; break;
                default: Assert.Fail(problem); break;
            }
            Assert.That(loader.Save(bad), Is.False);
            Assert.That(File.Exists(m_path + ".bak"), Is.False);
            File.Copy(m_path, m_path + ".bak");
            File.WriteAllText(m_path, new JsonSerializer().Serialize(bad));
            var recovered = loader.Load(m_assets);
            Assert.That(recovered.Restoration.CurrentObjectiveId, Is.EqualTo("6"));
            Assert.That(recovered.Dialogue.Seed, Is.Not.EqualTo(bad.Dialogue.Seed));
            Assert.That(loader.Save(recovered), Is.True);
            Assert.That(Read(".bak").Dialogue.Seed, Is.EqualTo(recovered.Dialogue.Seed));
        }

        [TestCase("\"Unlocks\":[{\"Kind\":1,\"Value\":2}", "\"Unlocks\":[{\"Kind\":1}")]
        [TestCase("\"Modifiers\":[{\"Kind\":2,\"Value\":20}", "\"Modifiers\":[{\"Value\":20}")]
        [TestCase("\"Produced\":", "\"MissingProduced\":")]
        [TestCase("\"Completed\":", "\"MissingCompleted\":")]
        public void RestorationIncompletePayloadUsesBackupInsteadOfDefaults(string original, string damaged)
        {
            var backup = PopulatedCheckpoint();
            Assert.That(new UserDataLoader(m_path + ".bak").Save(backup), Is.True);
            var payload = new JsonSerializer().Serialize(PopulatedCheckpoint());
            Assert.That(payload, Does.Contain(original));
            File.WriteAllText(m_path, payload.Replace(original, damaged));
            Assert.That(Read().Dialogue.Seed, Is.EqualTo(backup.Dialogue.Seed));
        }

        [Test]
        public void RestorationInterruptedWriteRecoversOnlyTheLastCommittedBenefits()
        {
            var loader = new UserDataLoader(m_path);
            var committed = PopulatedCheckpoint();
            Assert.That(loader.Save(committed), Is.True);
            var staged = PopulatedCheckpoint();
            staged.Restoration.Completed.RemoveAt(1);
            staged.Restoration.CurrentObjectiveId = "5";
            File.WriteAllText(m_path + ".tmp", new JsonSerializer().Serialize(staged));
            Assert.That(loader.Load(m_assets).Restoration.CurrentObjectiveId, Is.EqualTo("6"));
            File.WriteAllText(m_path, "{");
            var recovered = loader.Load(m_assets);
            Assert.That(recovered.Restoration.CurrentObjectiveId, Is.EqualTo("5"));
            Assert.That(loader.Save(recovered), Is.True);
            Assert.That(Read(".bak").Restoration.Completed.Count, Is.EqualTo(1));
        }
    }
}

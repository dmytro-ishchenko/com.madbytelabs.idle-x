using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Data;
using Data.ContentLibrary;
using Data.ContentLibrary.Templates;
using Data.Enum;
using Data.Events;
using Data.Loader;
using Data.Model;
using Data.Narrative;
using Data.Persistent;
using Data.Processor;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class ConstructionSchedulerTests
    {
        private sealed class Clock : IProcessor
        {
            public bool IsStarted { get; private set; }
            public event Action OnProcess;
            public void StartProcess(float tickTime) => IsStarted = true;
            public void StopProcess() => IsStarted = false;
            public void Tick() => OnProcess.Invoke();
        }

        private AssetLibrary m_assets;
        private ConstructionBalanceTemplate m_balance;
        private ApplicationData m_app;
        private Clock m_clock;
        private long m_now;
        private int m_fraction;
        private string m_folder;
        private string SavePath => Path.Combine(m_folder, "SaveModel.json");
        private PlaceholderModel[] m_city;
        private PlaceholderModel m_ironworks;
        private BuildingModel m_hq;

        [SetUp]
        public void SetUp()
        {
            m_assets = Resources.Load<AssetLibrary>("AssetLibrary");
            m_balance = Object.Instantiate(Resources.Load<ConstructionBalanceTemplate>("ConstructionBalance"));
            m_folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            m_now = 1000;
            m_fraction = 0;
            StartSession();
        }

        private void StartSession(bool enterCity = true)
        {
            m_clock = new Clock();
            m_app = new ApplicationData(new UserDataLoader(SavePath), m_clock,
                () => m_now, () => m_now, utcMilliseconds: () => m_now * 1000 + m_fraction, balance: m_balance);
            m_app.InitApplicationData(null);
            if (enterCity)
                m_app.SetCurrentDistrict(DistrictName.CityCore);
            m_city = m_app.UserPlaceHolderData.Values.Where(p =>
                p.DistrictOwner == DistrictName.CityCore && p.Status == PlaceHolderStatus.Unlocked).ToArray();
            m_ironworks = m_app.UserPlaceHolderData.Values.First(p =>
                p.DistrictOwner == DistrictName.Ironworks && p.Status == PlaceHolderStatus.Unlocked);
            m_hq = m_app.UserBuildings.Single(b => b.Template.BuildingContext.BuildingType == BuildingType.MainBuilding);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_balance);
            if (Directory.Exists(m_folder))
                Directory.Delete(m_folder, true);
        }

        private void EnableQueue() => JsonUtility.FromJsonOverwrite("{\"m_queueCapacity\":2}", m_balance);

        private void Advance(int seconds)
        {
            for (int i = 0; i < seconds; i++)
            {
                m_now++;
                m_clock.Tick();
            }
        }

        private void Build(PlaceholderModel plot, BuildingType type)
        {
            Assert.That(m_assets.TryGetBuildingTemplateByType(type, out var template), Is.True);
            m_app.BuildingProcess(new BuildingProcessEventArgs(plot.Id, template.Id,
                BuildingActionType.CreateBuildingRequest));
        }

        private float Scrap
        {
            get => m_app.UserResources.GetGameResourceValue(GameResourceType.Scrap);
            set => m_app.UserResources.SetGameResource(GameResourceType.Scrap, value);
        }

        [Test]
        public void NarrativeIntroductionRequiresCityEntryAndNeverTreatsResetAsConstruction()
        {
            var intro = m_app.NarrativeEvents.Single();
            Assert.That(intro.Kind, Is.EqualTo(NarrativeEventKind.HeadquartersIntroduced));
            Assert.That(intro.EventKey, Is.EqualTo("intro.MainBuilding"));
            Assert.That(intro.InstanceId, Is.EqualTo(m_hq.Id));
            Assert.That(intro.Source, Is.EqualTo(NarrativeEventSource.CityEntry));
            m_app.SetCurrentDistrict(DistrictName.CityCore);
            m_app.SetCurrentDistrict(DistrictName.Ironworks);
            m_app.SetCurrentDistrict(DistrictName.CityCore);
            Assert.That(m_app.NarrativeEvents.Single(), Is.SameAs(intro));

            Build(m_city[0], BuildingType.EnergyFarm);
            m_app.ResetProgress();
            Advance(30);
            Assert.That(m_app.NarrativeEvents, Is.Empty);
            m_app.SetCurrentDistrict(DistrictName.Ironworks);
            Assert.That(m_app.NarrativeEvents, Is.Empty);
            m_app.SetCurrentDistrict(DistrictName.CityCore);
            Assert.That(m_app.NarrativeEvents.Single().EventId, Is.EqualTo(intro.EventId));
        }

        [Test]
        public void NarrativeMigratesExistingCityWithoutInventingHistoryOrRepeatingIntroduction()
        {
            Build(m_city[0], BuildingType.EnergyFarm);
            Advance(15);
            var farmId = m_city[0].Id;
            Build(m_city[1], BuildingType.ScrapYard);
            var job = m_app.ActiveJobs.Single();
            var loader = new UserDataLoader(SavePath);
            var city = loader.Load(m_assets);
            Assert.That(loader.Save(new SaveModel(city.Time, city.PlaceHolders, city.Buildings, city.Resources,
                2, city.Tutorial, city.Jobs, city.Millisecond)), Is.True);

            StartSession(enterCity: false);
            Assert.That(m_app.NarrativeEvents, Is.Empty);
            Assert.That(m_app.ActiveJobs.Single().JobId, Is.EqualTo(job.JobId));
            Assert.That(m_app.UserBuildingsData.BuildingsMap[farmId].Template.BuildingContext.BuildingType,
                Is.EqualTo(BuildingType.EnergyFarm));
            Assert.That(loader.Load(m_assets).SchemaVersion, Is.EqualTo(SaveModel.CurrentSchemaVersion));

            m_now++;
            StartSession();
            var introduction = m_app.NarrativeEvents.Single();
            Assert.That(introduction.EventId, Is.EqualTo(NarrativeEvent.HeadquartersKey));
            Assert.That(introduction.OccurredAtUtcMs, Is.EqualTo(m_now * 1000));
            m_now += 30;
            StartSession();
            CollectionAssert.AreEqual(new[] { introduction.EventId, job.JobId },
                m_app.NarrativeEvents.Select(e => e.EventId));
            Assert.That(m_app.NarrativeEvents[0].OccurredAtUtcMs, Is.EqualTo(introduction.OccurredAtUtcMs));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NarrativeRetriesFailedCompletionOrRecoversPaidJobAfterRestart(bool restart)
        {
            Build(m_city[0], BuildingType.EnergyFarm);
            var job = m_app.ActiveJobs.Single();
            var paid = File.ReadAllText(SavePath);
            Directory.CreateDirectory(SavePath + ".tmp");
            Advance(15);
            Assert.That(m_app.ActiveJobs, Is.Empty);
            Assert.That(m_app.NarrativeEvents.Count, Is.EqualTo(1));
            Assert.That(File.ReadAllText(SavePath), Is.EqualTo(paid));
            Directory.Delete(SavePath + ".tmp");

            if (restart)
                StartSession();
            else
            {
                Advance(4);
                Assert.That(m_app.NarrativeEvents.Count, Is.EqualTo(1));
                Advance(1);
            }

            var completed = m_app.NarrativeEvents.Single(e => e.EventId == job.JobId);
            Assert.That(completed.Source, Is.EqualTo(restart
                ? NarrativeEventSource.OfflineCompletion : NarrativeEventSource.Player));
            Assert.That(completed.OccurredAtUtcMs, Is.EqualTo(job.CompletesAtUtcMs));
            StartSession();
            Assert.That(m_app.ActiveJobs, Is.Empty);
            Assert.That(m_app.NarrativeEvents.Count, Is.EqualTo(2));
            Assert.That(m_app.NarrativeEvents.Last().EventId, Is.EqualTo(job.JobId));
        }

        [Test]
        public void NarrativeRejectsDuplicateCompletionAndRecoversConsistentBackup()
        {
            Build(m_city[0], BuildingType.EnergyFarm);
            var job = m_app.ActiveJobs.Single();
            Advance(15);
            var loader = new UserDataLoader(SavePath);
            var city = loader.Load(m_assets);
            city.NarrativeEvents.Add(city.NarrativeEvents.Last());
            File.WriteAllText(SavePath, new JsonSerializer().Serialize(city));
            Assert.That(loader.Load(m_assets).Jobs.Single().JobId, Is.EqualTo(job.JobId));
            StartSession();
            Assert.That(m_app.ActiveJobs, Is.Empty);
            Assert.That(m_app.NarrativeEvents.Single(e => e.EventId == job.JobId).Source,
                Is.EqualTo(NarrativeEventSource.OfflineCompletion));
        }

        [Test]
        public void NarrativeIgnoresPreviewFailedRequestsAndCancelledOrders()
        {
            EnableQueue();
            Assert.That(m_assets.TryGetBuildingTemplateByType(BuildingType.Warehouse, out var warehouse), Is.True);
            m_app.GetCreateBuildingContext(warehouse);
            m_app.GetUpgradeBuildingContext(m_hq);
            Build(m_city[0], BuildingType.Warehouse);
            m_app.BuildingProcess(new BuildingProcessEventArgs(m_hq.Id, m_hq.Template.Id,
                BuildingActionType.DismantleBuildingRequest));
            Assert.That(m_app.ActiveJobs, Is.Empty);
            Build(m_city[0], BuildingType.EnergyFarm);
            Build(m_city[1], BuildingType.ScrapYard);
            Assert.That(m_app.TryCancelQueuedJob(m_app.QueuedJobs.Single().JobId), Is.True);
            Advance(14);
            Assert.That(m_app.NarrativeEvents.Count, Is.EqualTo(1));
            Advance(15);
            CollectionAssert.AreEqual(new[] { "intro.MainBuilding", "build.EnergyFarm" },
                m_app.NarrativeEvents.Select(entry => entry.EventKey));
        }

        [Test]
        public void NarrativeRecordsFreeBuildAndPromotedJobOnceAtTheirOwnDeadlines()
        {
            EnableQueue();
            Build(m_city[0], BuildingType.EnergyFarm);
            Build(m_city[1], BuildingType.ScrapYard);
            var farm = m_app.ActiveJobs.Single();
            var yard = m_app.QueuedJobs.Single();
            var events = m_app.NarrativeEvents;
            Assert.That(events.Count, Is.EqualTo(1));
            m_app.OnConstructionCompleted += job =>
                Assert.That(events.Count(entry => entry.EventId == job.JobId), Is.EqualTo(1));
            Advance(15);
            Assert.That(yard.State, Is.EqualTo(ConstructionJobState.Active));
            Assert.That(events.Count, Is.EqualTo(2));
            var first = events.Last();
            Assert.That(first.EventId, Is.EqualTo(farm.JobId));
            Assert.That(first.CycleId, Is.EqualTo(1));
            Assert.That(first.ContentVersion, Is.EqualTo(NarrativeCatalog.CurrentContentVersion));
            Assert.That(first.PreviousPlotStatus, Is.EqualTo(PlaceHolderStatus.Unlocked));
            Assert.That(first.PreviousLevel, Is.Zero);
            Assert.That(first.TargetLevel, Is.EqualTo(1));
            Assert.That(first.Source, Is.EqualTo(NarrativeEventSource.Player));
            Assert.That(first.OccurredAtUtcMs, Is.EqualTo(farm.CompletesAtUtcMs));

            Advance(10);
            m_app.SetPaused(true);
            m_now += 100;
            m_app.SetPaused(false);
            Assert.That(events.Count, Is.EqualTo(3));
            Assert.That(events.Last().EventId, Is.EqualTo(yard.JobId));
            Assert.That(events.Last().OccurredAtUtcMs, Is.EqualTo(yard.CompletesAtUtcMs));

            var replay = NarrativeEvent.Completed(farm, m_app.UserPlaceHolderData[farm.PlotId],
                m_app.UserBuildingsData.BuildingsMap[farm.PlotId], offline: true);
            var log = new NarrativeEventLog();
            Assert.That(log.TryRecord(first), Is.True);
            Assert.That(log.TryRecord(replay), Is.False);
            Assert.That(log.Entries, Is.Empty);
            log.MarkSaved();
            Assert.That(log.TryRecord(replay), Is.False);
            Assert.That(log.Entries.Single(), Is.SameAs(first));
        }

        [Test]
        public void NarrativeSnapshotsSurviveUpgradesDemolitionAndRebuildingOnTheSamePlot()
        {
            var plot = m_city[0];
            Build(plot, BuildingType.EnergyFarm);
            Advance(15);
            var farm = m_app.UserBuildingsData.BuildingsMap[plot.Id];
            var templateId = farm.Template.Id;
            var remove = new BuildingProcessEventArgs(plot.Id, templateId, BuildingActionType.DismantleBuildingRequest);
            Scrap = 100;
            var upgrade = m_app.GetUpgradeBuildingContext(farm).Request;
            m_app.BuildingProcess(upgrade);
            m_app.BuildingProcess(remove);
            Advance(5);
            m_app.BuildingProcess(upgrade);
            m_app.BuildingProcess(m_app.GetUpgradeBuildingContext(farm).Request);
            Advance(10);
            m_app.BuildingProcess(remove);
            m_app.BuildingProcess(remove);
            var removed = m_app.NarrativeEvents.Last();
            Assert.That(farm.Template.BuildingContext.BuildingType, Is.EqualTo(BuildingType.DestroyedBuilding));
            Assert.That(farm.Level, Is.EqualTo(1));

            Build(plot, BuildingType.EnergyFarm);
            Advance(15);
            m_app.BuildingProcess(remove);
            var events = m_app.NarrativeEvents;
            CollectionAssert.AreEqual(new[]
            {
                "intro.MainBuilding", "build.EnergyFarm", "upgrade.EnergyFarm.2", "upgrade.EnergyFarm.3",
                "dismantle.EnergyFarm", "build.EnergyFarm", "dismantle.EnergyFarm"
            }, events.Select(entry => entry.EventKey));
            Assert.That(events[2].PreviousLevel, Is.EqualTo(1));
            Assert.That(events[2].TargetLevel, Is.EqualTo(2));
            Assert.That(events[3].PreviousLevel, Is.EqualTo(2));
            Assert.That(events[3].TargetLevel, Is.EqualTo(3));
            Assert.That(removed.Type, Is.EqualTo(BuildingType.EnergyFarm));
            Assert.That(removed.TemplateId, Is.EqualTo(templateId));
            Assert.That(removed.PreviousLevel, Is.EqualTo(3));
            Assert.That(removed.TargetLevel, Is.Zero);
            Assert.That(removed.PreviousPlotStatus, Is.EqualTo(PlaceHolderStatus.Occupied));
            Assert.That(events.Last().PreviousLevel, Is.EqualTo(1));
            Assert.That(events.Select(entry => entry.EventId).Distinct().Count(), Is.EqualTo(events.Count));
            StartSession();
            CollectionAssert.AreEqual(events.Select(e => e.EventId), m_app.NarrativeEvents.Select(e => e.EventId));
            CollectionAssert.AreEqual(events.Select(e => e.EventKey), m_app.NarrativeEvents.Select(e => e.EventKey));
            var restored = m_app.NarrativeEvents.Single(e => e.EventId == removed.EventId);
            Assert.That(restored.TemplateId, Is.EqualTo(templateId));
            Assert.That(restored.PreviousLevel, Is.EqualTo(3));
            Assert.That(restored.ContentVersion, Is.EqualTo(removed.ContentVersion));
            Assert.That(restored.CycleId, Is.EqualTo(removed.CycleId));
            var replay = new NarrativeEventLog();
            Assert.That(replay.TryRecord(removed), Is.True);
            Assert.That(replay.TryRecord(removed), Is.False);
            Assert.That(replay.TryRecord(events.Last()), Is.True);
        }

        [Test]
        public void NarrativeKeepsOfflineDeadlinesWhenAnEntireQueueFinishesDuringAbsence()
        {
            EnableQueue();
            m_hq.SetLevel(2);
            Scrap = 300;
            m_app.UserResources.SetGameResource(GameResourceType.Parts, 10);
            var rubble = m_app.UserPlaceHolderData.Values.Single(p =>
                p.DistrictOwner == DistrictName.CityCore && p.HasRubble);
            Build(m_city[0], BuildingType.EnergyFarm);
            Build(m_city[1], BuildingType.ScrapYard);
            m_app.UnlockPlaceHolder(new UnlockPlaceholderEventArgs(rubble.Id));
            var jobs = m_app.ActiveJobs.Concat(m_app.QueuedJobs).ToArray();
            Assert.That(jobs.Length, Is.EqualTo(3));
            m_app.SetPaused(true);
            m_now += 120;
            m_app.SetPaused(false);
            var completions = m_app.NarrativeEvents.Skip(1).ToArray();
            CollectionAssert.AreEqual(jobs.Select(job => job.JobId), completions.Select(entry => entry.EventId));
            CollectionAssert.AreEqual(jobs.Select(job => job.CompletesAtUtcMs),
                completions.Select(entry => entry.OccurredAtUtcMs));
            Assert.That(completions.All(entry => entry.Source == NarrativeEventSource.OfflineCompletion), Is.True);
            Assert.That(completions.Last().PreviousPlotStatus, Is.EqualTo(PlaceHolderStatus.Locked));
            Assert.That(completions.Last().PlotId, Is.EqualTo(rubble.Id));
            Assert.That(completions.Last().TemplateId, Is.Null);
            Assert.That(completions.Last().Type, Is.Null);

            m_now -= 90;
            StartSession();
            Assert.That(m_app.ActiveJobs, Is.Empty);
            Assert.That(m_app.QueuedJobs, Is.Empty);
            CollectionAssert.AreEqual(completions.Select(e => e.EventId),
                m_app.NarrativeEvents.Skip(1).Select(e => e.EventId));
            CollectionAssert.AreEqual(completions.Select(e => e.OccurredAtUtcMs),
                m_app.NarrativeEvents.Skip(1).Select(e => e.OccurredAtUtcMs));
            Assert.That(m_app.UserPlaceHolderData[rubble.Id].Status, Is.EqualTo(PlaceHolderStatus.Unlocked));
        }

        [Test]
        public void RestartKeepsPaidWorkAndQueueOrderAcrossBalanceChangesAndClockRollback()
        {
            EnableQueue();
            m_fraction = 750;
            Scrap = 100;
            Build(m_city[0], BuildingType.Warehouse);
            Build(m_city[1], BuildingType.EnergyFarm);
            Build(m_city[2], BuildingType.ScrapYard);
            var active = m_app.ActiveJobs.Single();
            var queue = m_app.QueuedJobs.Select(j => j.JobId).ToArray();
            Assert.That(queue.Length, Is.EqualTo(2));

            JsonUtility.FromJsonOverwrite("{\"m_queueCapacity\":0,\"m_fastTimers\":true}", m_balance);
            m_fraction = 100;
            StartSession();
            Assert.That(m_app.UtcMilliseconds, Is.EqualTo(1000750));
            var restored = m_app.ActiveJobs.Single();
            Assert.That(restored.JobId, Is.EqualTo(active.JobId));
            Assert.That(restored.StartedAtUtcMs, Is.EqualTo(1000750));
            Assert.That(restored.DurationMs, Is.EqualTo(60000));
            Assert.That(m_app.UserBuildingsData.BuildingsMap[restored.PlotId].ConstructionSeconds, Is.EqualTo(60));
            Assert.That(m_app.QueuedJobs.Select(j => j.JobId), Is.EqualTo(queue));
            Assert.That(m_app.TryCancelQueuedJob(queue[0]), Is.True);

            m_now += 60;
            m_fraction = 749;
            StartSession();
            Assert.That(m_app.ActiveJobs.Single().RemainingMs(m_app.UtcMilliseconds), Is.EqualTo(1));
            Assert.That(m_app.QueuedJobs.Single().JobId, Is.EqualTo(queue[1]));
            m_fraction++;
            StartSession();
            Assert.That(m_app.ActiveJobs.Single().JobId, Is.EqualTo(queue[1]));
            Assert.That(m_app.ActiveJobs.Single().StartedAtUtcMs, Is.EqualTo(active.CompletesAtUtcMs));
            Assert.That(m_app.ActiveJobs.Single().DurationMs, Is.EqualTo(3000));
            Assert.That(Scrap, Is.EqualTo(75));
        }

        [Test]
        public void OfflineChainMatchesLiveProductionIncludingTheFirstAffordableTick()
        {
            EnableQueue();
            Scrap = 25;
            Build(m_city[0], BuildingType.EnergyFarm);
            Build(m_city[1], BuildingType.Warehouse);
            Build(m_city[2], BuildingType.ScrapYard);
            Scrap = 0;
            m_app.SaveTutorial(m_app.Tutorial);
            var checkpoint = File.ReadAllText(SavePath);
            var live = new List<ConstructionJob>();
            m_app.OnConstructionCompleted += live.Add;
            Advance(600);
            Assert.That(live.Count, Is.EqualTo(3));
            Assert.That(live.Last().Kind, Is.EqualTo(ConstructionJobKind.Build));
            Assert.That(live.Last().PlotId, Is.EqualTo(m_city[1].Id));
            Assert.That(live.Last().StartedAtUtcMs, Is.GreaterThan(live[1].CompletesAtUtcMs));
            var stocks = m_app.UserResources.Resources.ToArray();

            File.WriteAllText(SavePath, checkpoint);
            StartSession();
            var offline = m_app.GetOfflineReward().CompletedJobs;
            Assert.That(offline.Select(j => (j.JobId, j.StartedAtUtcMs, j.CompletesAtUtcMs)),
                Is.EqualTo(live.Select(j => (j.JobId, j.StartedAtUtcMs, j.CompletesAtUtcMs))));
            Assert.That(m_app.UserResources.Resources, Is.EquivalentTo(stocks));
            Assert.That(m_app.QueuedJobs, Is.Empty);
            StartSession();
            Assert.That(m_app.GetOfflineReward().CompletedJobs, Is.Empty);
            Assert.That(m_app.UserResources.Resources, Is.EquivalentTo(stocks));
        }

        [Test]
        public void ResumeAndRestartFinishUpgradeAndClearanceWithoutLiveEffectsOrDoublePayment()
        {
            EnableQueue();
            m_hq.SetLevel(2);
            Build(m_city[0], BuildingType.EnergyFarm);
            Advance(15);
            var farm = m_app.UserBuildingsData.BuildingsMap[m_city[0].Id];
            var rubble = m_app.UserPlaceHolderData.Values.Single(p =>
                p.DistrictOwner == DistrictName.CityCore && p.HasRubble);
            Scrap = 300;
            m_app.UserResources.SetGameResource(GameResourceType.Parts, 10);
            Build(m_city[1], BuildingType.Warehouse);
            m_app.BuildingProcess(m_app.GetUpgradeBuildingContext(farm).Request);
            m_app.UnlockPlaceHolder(new UnlockPlaceholderEventArgs(rubble.Id));
            var queue = m_app.QueuedJobs.ToArray();
            Assert.That(queue.Length, Is.EqualTo(2));
            int events = 0;
            m_app.OnQueueOrderChanged += _ => events++;
            m_app.OnConstructionStarted += _ => events++;
            m_app.OnConstructionCompleted += _ => events++;
            m_app.SetPaused(true);
            m_now += 62;
            m_app.SetPaused(false);
            Assert.That(events, Is.Zero);
            Assert.That(m_app.GetOfflineReward().CompletedJobs.Count, Is.EqualTo(1));
            Assert.That(m_app.ActiveJobs.Single().JobId, Is.EqualTo(queue[0].JobId));
            Assert.That(farm.Level, Is.EqualTo(1));
            float paid = Scrap;

            m_now += 3;
            StartSession();
            Assert.That(m_app.UserBuildingsData.BuildingsMap[farm.Id].Level, Is.EqualTo(2));
            Assert.That(m_app.GetOfflineReward().CompletedJobs.Single().JobId, Is.EqualTo(queue[0].JobId));
            var upgrade = m_app.NarrativeEvents.Single(e => e.EventId == queue[0].JobId);
            Assert.That(upgrade.Source, Is.EqualTo(NarrativeEventSource.OfflineCompletion));
            Assert.That(upgrade.EventKey, Is.EqualTo("upgrade.EnergyFarm.2"));
            Assert.That(m_app.ActiveJobs.Single().JobId, Is.EqualTo(queue[1].JobId));
            Assert.That(m_app.UserPlaceHolderData[rubble.Id].HasRubble, Is.True);
            Assert.That(Scrap, Is.EqualTo(paid - 150));
            m_now += 15;
            StartSession();
            Assert.That(m_app.UserPlaceHolderData[rubble.Id].Status, Is.EqualTo(PlaceHolderStatus.Unlocked));
            Assert.That(m_app.GetOfflineReward().CompletedJobs.Single().JobId, Is.EqualTo(queue[1].JobId));
            var clearance = m_app.NarrativeEvents.Single(e => e.EventId == queue[1].JobId);
            Assert.That(clearance.Source, Is.EqualTo(NarrativeEventSource.OfflineCompletion));
            Assert.That(clearance.EventKey, Is.EqualTo("clear.rubble"));
            Assert.That(m_app.ActiveJobs, Is.Empty);
            Assert.That(Scrap, Is.EqualTo(paid - 150));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void LegacyPaidWorkGetsOneStableIdAndKeepsItsDeadline(int version)
        {
            Scrap = 50;
            Build(m_city[0], BuildingType.Warehouse);
            var loader = new UserDataLoader(SavePath);
            var save = loader.Load(m_assets);
            var deadline = m_app.ActiveJobs.Single().CompletesAtUtcMs;
            Assert.That(loader.Save(new SaveModel(save.Time, save.PlaceHolders, save.Buildings,
                save.Resources, version)), Is.True);
            JsonUtility.FromJsonOverwrite("{\"m_fastTimers\":true}", m_balance);
            m_now += 20;
            StartSession();
            var restored = m_app.ActiveJobs.Single();
            Assert.That(restored.CompletesAtUtcMs, Is.EqualTo(deadline));
            Assert.That(restored.StartedAtUtcMs, Is.LessThanOrEqualTo(save.Time * 1000L));
            Assert.That(loader.Load(m_assets).SchemaVersion, Is.EqualTo(SaveModel.CurrentSchemaVersion));
            StartSession();
            Assert.That(m_app.ActiveJobs.Single().JobId, Is.EqualTo(restored.JobId));
            Assert.That(Scrap, Is.EqualTo(25));
        }

        [Test]
        public void CrewDispatchContinuesAfterOfflineProductionCap()
        {
            EnableQueue();
            Build(m_city[0], BuildingType.EnergyFarm);
            Build(m_city[1], BuildingType.ScrapYard);
            var loader = new UserDataLoader(SavePath);
            var save = loader.Load(m_assets);
            const int delay = UserDataProcessor.OfflineLimitSeconds + 30;
            var active = save.Jobs.Single(j => j.State == ConstructionJobState.Active);
            active.CompletesAtUtcMs = active.StartedAtUtcMs + delay * 1000L;
            var site = save.Buildings.Single(b => b.Id == active.PlotId);
            save.Buildings[save.Buildings.IndexOf(site)] = new BuildingSaveModel(site.DistrictOwner,
                site.Id, site.BuildingTemplateId, site.Level, site.Construction, active.CompletesAtUtcMs);
            Assert.That(loader.Save(save), Is.True);

            m_now += delay + 50;
            StartSession();
            var report = m_app.GetOfflineReward();
            Assert.That(report.Time, Is.EqualTo(UserDataProcessor.OfflineLimitSeconds));
            Assert.That(report.CompletedJobs.Count, Is.EqualTo(2));
            Assert.That(report.CompletedJobs[1].StartedAtUtcMs, Is.EqualTo(active.CompletesAtUtcMs));
            Assert.That(m_app.UserResources.GetGameResourceValue(GameResourceType.Energy), Is.Zero);
        }

        [TestCase("duplicate")]
        [TestCase("deadline")]
        [TestCase("orphan")]
        public void InconsistentJobsFallBackToLastValidCheckpoint(string corruption)
        {
            EnableQueue();
            Build(m_city[0], BuildingType.EnergyFarm);
            Build(m_city[1], BuildingType.ScrapYard);
            var loader = new UserDataLoader(SavePath);
            var save = loader.Load(m_assets);
            var expected = save.Jobs.Select(j => j.JobId).ToArray();
            if (corruption == "duplicate")
                save.Jobs[1].JobId = save.Jobs[0].JobId;
            else if (corruption == "deadline")
                save.Jobs[0].CompletesAtUtcMs++;
            else
                save.Jobs.RemoveAt(0);
            Assert.That(loader.Save(save), Is.True);
            StartSession();
            Assert.That(m_app.ActiveJobs.Concat(m_app.QueuedJobs).Select(j => j.JobId), Is.EqualTo(expected));
        }

        [Test]
        public void DefaultProfileRejectsAnExtraOrderAndUsesRealDeadlines()
        {
            Build(m_city[0], BuildingType.EnergyFarm);
            Scrap = 50;
            Build(m_city[1], BuildingType.Warehouse);
            Assert.That(m_app.ActiveJobs.Single().DurationMs, Is.EqualTo(15000));
            Assert.That(m_app.QueuedJobs, Is.Empty);
            Assert.That(Scrap, Is.EqualTo(50));
            Assert.That(m_app.CanBuildAny(), Is.False);
            Advance(14);
            Assert.That(m_app.IsPlotReserved(m_city[0].Id), Is.True);
            Advance(1);
            Build(m_city[1], BuildingType.Warehouse);
            Assert.That(m_app.ActiveJobs.Single().DurationMs, Is.EqualTo(60000));
            Assert.That(Scrap, Is.EqualTo(25));
        }

        [Test]
        public void DistrictChangesPreserveOrderAndOnlyStartingWorkSpendsResources()
        {
            EnableQueue();
            m_hq.SetLevel(3);
            var started = new List<string>();
            var completed = new List<string>();
            m_app.OnConstructionStarted += job => started.Add(job.PlotId);
            m_app.OnConstructionCompleted += job => completed.Add(job.PlotId);
            Scrap = 50;
            Build(m_city[0], BuildingType.EnergyFarm);
            Build(m_ironworks, BuildingType.Warehouse);
            Assert.That(m_app.QueuedJobs, Is.Empty);
            m_app.SetCurrentDistrict(DistrictName.Ironworks);
            Build(m_ironworks, BuildingType.Warehouse);
            m_app.SetCurrentDistrict(DistrictName.CityCore);
            Build(m_city[1], BuildingType.ScrapYard);
            Build(m_city[2], BuildingType.Warehouse);
            Assert.That(m_app.QueuedJobs.Count, Is.EqualTo(2));
            Assert.That(m_app.IsPlotReserved(m_city[2].Id), Is.False);
            Assert.That(started, Is.EqualTo(new[] { m_city[0].Id }));
            Assert.That(Scrap, Is.EqualTo(50));
            var first = m_app.QueuedJobs[0];
            Advance(15);
            Assert.That(m_app.ActiveJobs.Single(), Is.SameAs(first));
            Assert.That(first.StartedAtUtcMs, Is.EqualTo(1015000));
            Assert.That(m_app.UserPlaceHolderData[m_ironworks.Id].Status, Is.EqualTo(PlaceHolderStatus.Occupied));
            Assert.That(Scrap, Is.EqualTo(25));
            Advance(70);
            Assert.That(started, Is.EqualTo(new[] { m_city[0].Id, m_ironworks.Id, m_city[1].Id }));
            Assert.That(completed, Is.EqualTo(started));
            Assert.That(m_app.ActiveJobs, Is.Empty);
        }

        [Test]
        public void BlockedOrderRetainsItsPositionAndRetriesOnProductionTicks()
        {
            EnableQueue();
            Scrap = 25;
            Build(m_city[0], BuildingType.EnergyFarm);
            Build(m_city[1], BuildingType.Warehouse);
            Build(m_city[2], BuildingType.ScrapYard);
            var waiting = m_app.QueuedJobs[0];
            Scrap = 0;
            Advance(15);
            Assert.That(m_app.ActiveJobs.Single().PlotId, Is.EqualTo(m_city[2].Id));
            Assert.That(m_app.QueuedJobs.Single(), Is.SameAs(waiting));
            Advance(10);
            Assert.That(m_app.ActiveJobs, Is.Empty);
            Assert.That(waiting.PaymentSettled, Is.False);
            Scrap = 25;
            Advance(1);
            Assert.That(m_app.ActiveJobs.Single(), Is.SameAs(waiting));
            Assert.That(Scrap, Is.LessThan(1));
        }

        [Test]
        public void QueuedStarterReservesTheWaiverAndCancellationReleasesIt()
        {
            EnableQueue();
            Build(m_city[0], BuildingType.ScrapYard);
            Build(m_city[1], BuildingType.EnergyFarm);
            Build(m_city[2], BuildingType.EnergyFarm);
            Assert.That(m_assets.TryGetBuildingTemplateByType(BuildingType.EnergyFarm, out var farm), Is.True);
            Assert.That(m_app.GetCreateBuildingContext(farm).Resources.Single().RequireAmount, Is.EqualTo(60));
            var first = m_app.QueuedJobs.Single();
            Assert.That(m_app.TryCancelQueuedJob(first.JobId), Is.True);
            Assert.That(m_app.GetCreateBuildingContext(farm).Resources, Is.Null);
            Build(m_city[2], BuildingType.EnergyFarm);
            Advance(10);
            Assert.That(m_app.ActiveJobs.Single().PlotId, Is.EqualTo(m_city[2].Id));
            Assert.That(Scrap, Is.Zero);
        }

        [Test]
        public void ReservationsProtectPlotsAndCopyLimitsUntilCancellation()
        {
            EnableQueue();
            var orders = new List<ConstructionJobState>();
            m_app.OnQueueOrderChanged += job => orders.Add(job.State);
            Scrap = 100;
            Build(m_city[0], BuildingType.Warehouse);
            Build(m_city[1], BuildingType.Warehouse);
            Build(m_city[1], BuildingType.EnergyFarm);
            Build(m_city[2], BuildingType.Warehouse);
            Assert.That(m_app.GetAvailableBuilding().Any(b =>
                b.BuildingContext.BuildingType == BuildingType.Warehouse), Is.False);
            var pending = m_app.QueuedJobs.Single();
            Assert.That(m_app.TryCancelQueuedJob(m_app.ActiveJobs.Single().JobId), Is.False);
            Assert.That(m_app.TryCancelQueuedJob(pending.JobId), Is.True);
            Assert.That(m_app.TryCancelQueuedJob(pending.JobId), Is.False);
            Assert.That(orders, Is.EqualTo(new[] { ConstructionJobState.Queued, ConstructionJobState.Cancelled }));
            Assert.That(m_app.IsPlotReserved(pending.PlotId), Is.False);
            Build(m_city[2], BuildingType.Warehouse);
            Assert.That(m_app.QueuedJobs.Single().PlotId, Is.EqualTo(m_city[2].Id));
            Assert.That(Scrap, Is.EqualTo(75));
        }

        [Test]
        public void SimultaneousCompletionsReleaseBothCrewsBeforeDispatch()
        {
            JsonUtility.FromJsonOverwrite("{\"m_crewCount\":2,\"m_queueCapacity\":2,\"m_fastTimers\":true}", m_balance);
            Scrap = 100;
            Build(m_city[0], BuildingType.EnergyFarm);
            Build(m_city[1], BuildingType.ScrapYard);
            Build(m_city[2], BuildingType.Warehouse);
            Build(m_city[3], BuildingType.Warehouse);
            var waiting = m_app.QueuedJobs.ToArray();
            var transitions = new List<ConstructionJobState>();
            m_app.OnConstructionCompleted += job => transitions.Add(job.State);
            m_app.OnConstructionStarted += job => transitions.Add(job.State);
            Advance(3);
            Assert.That(transitions, Is.EqualTo(new[] { ConstructionJobState.Completed, ConstructionJobState.Completed,
                ConstructionJobState.Active, ConstructionJobState.Active }));
            Assert.That(m_app.QueuedJobs, Is.Empty);
            Assert.That(m_app.ActiveJobs, Is.EqualTo(waiting));
            Assert.That(Scrap, Is.EqualTo(50));
        }

        [Test]
        public void UpgradeKeepsProductionAndBlocksDemolitionUntilCompletion()
        {
            EnableQueue();
            Build(m_city[0], BuildingType.EnergyFarm);
            Advance(15);
            var farm = m_app.UserBuildingsData.BuildingsMap[m_city[0].Id];
            Scrap = 100;
            Build(m_city[1], BuildingType.ScrapYard);
            var upgrade = m_app.GetUpgradeBuildingContext(farm).Request;
            m_app.BuildingProcess(upgrade);
            m_app.BuildingProcess(upgrade);
            m_app.BuildingProcess(new BuildingProcessEventArgs(farm.Id, farm.Template.Id,
                BuildingActionType.DismantleBuildingRequest));
            Assert.That(m_app.QueuedJobs.Single().Kind, Is.EqualTo(ConstructionJobKind.Upgrade));
            Assert.That(m_app.CanUpgradeBuilding(farm.Id), Is.False);
            Assert.That(farm.IsBusy, Is.False);
            Advance(10);
            Assert.That(farm.Construction, Is.EqualTo(ConstructionStatus.Upgrading));
            Assert.That(m_app.ActiveJobs.Single().DurationMs, Is.EqualTo(5000));
            m_app.UserResources.SetGameResource(GameResourceType.Energy, 0);
            Advance(4);
            Assert.That(farm.Level, Is.EqualTo(1));
            Assert.That(m_app.UserResources.GetGameResourceValue(GameResourceType.Energy), Is.Positive);
            Advance(1);
            Assert.That(farm.Level, Is.EqualTo(2));
            m_app.BuildingProcess(upgrade);
            Assert.That(m_app.ActiveJobs, Is.Empty);
        }

        [Test]
        public void ClearanceSharesCrewsAndReservesThePlotThroughTheDeadline()
        {
            EnableQueue();
            m_hq.SetLevel(2);
            var rubble = m_app.UserPlaceHolderData.Values.Single(p =>
                p.DistrictOwner == DistrictName.CityCore && p.HasRubble);
            Build(m_city[0], BuildingType.EnergyFarm);
            Scrap = 150;
            m_app.UserResources.SetGameResource(GameResourceType.Parts, 10);
            var request = new UnlockPlaceholderEventArgs(rubble.Id);
            m_app.UnlockPlaceHolder(request);
            m_app.UnlockPlaceHolder(request);
            Assert.That(m_app.QueuedJobs.Single().Kind, Is.EqualTo(ConstructionJobKind.ClearRubble));
            Assert.That(Scrap, Is.EqualTo(150));
            Advance(15);
            Assert.That(m_app.ActiveJobs.Single().PlotId, Is.EqualTo(rubble.Id));
            Assert.That(Scrap, Is.Zero);
            Advance(14);
            Build(rubble, BuildingType.ScrapYard);
            Assert.That(m_app.UserPlaceHolderData[rubble.Id].HasRubble, Is.True);
            Assert.That(m_app.QueuedJobs, Is.Empty);
            Advance(1);
            Assert.That(m_app.UserPlaceHolderData[rubble.Id].Status, Is.EqualTo(PlaceHolderStatus.Unlocked));
            Assert.That(m_app.IsPlotReserved(rubble.Id), Is.False);
        }

        [Test]
        public void ReducingCapacityKeepsPaidJobsAndResetDropsEveryReservation()
        {
            JsonUtility.FromJsonOverwrite("{\"m_crewCount\":2,\"m_queueCapacity\":2}", m_balance);
            Scrap = 50;
            Build(m_city[0], BuildingType.EnergyFarm);
            Build(m_city[1], BuildingType.ScrapYard);
            Build(m_city[2], BuildingType.Warehouse);
            JsonUtility.FromJsonOverwrite("{\"m_crewCount\":1,\"m_queueCapacity\":0}", m_balance);
            Assert.That(m_app.ActiveJobs.Count, Is.EqualTo(2));
            Advance(10);
            Assert.That(m_app.ActiveJobs.Single().PlotId, Is.EqualTo(m_city[0].Id));
            Assert.That(m_app.QueuedJobs.Single().PlotId, Is.EqualTo(m_city[2].Id));
            m_app.ResetProgress();
            Assert.That(m_app.ActiveJobs, Is.Empty);
            Assert.That(m_app.QueuedJobs, Is.Empty);
            Assert.That(m_city.Any(p => m_app.IsPlotReserved(p.Id)), Is.False);
        }
    }
}

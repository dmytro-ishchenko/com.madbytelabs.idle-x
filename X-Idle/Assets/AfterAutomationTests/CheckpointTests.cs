using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Data;
using Data.ContentLibrary;
using Data.ContentLibrary.Templates.Placeholder;
using Data.Enum;
using Data.Events;
using Data.Loader;
using Data.Persistent;
using Data.Processor;
using NUnit.Framework;
using MadByteLabs.Analytics;
using UnityEngine;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class CheckpointTests
    {
        private sealed class ManualTicks : IProcessor
        {
            public bool IsStarted { get; private set; }
            public int Starts { get; private set; }
            public event Action OnProcess;
            public void StartProcess(float tickTime)
            {
                Assert.That(IsStarted, Is.False);
                Assert.That(tickTime, Is.EqualTo(1));
                Starts++;
                IsStarted = true;
            }

            public void StopProcess() => IsStarted = false;
            public void Tick()
            {
                if (IsStarted) OnProcess?.Invoke();
            }
        }

        private IAssetLibrary m_assets;
        private IPlaceholderMapTemplate m_placeholders;
        private string m_folder;
        private string m_path;
        private long m_now;
        private int m_milliseconds;
        private double m_realtime;
        private ManualTicks m_ticks;

        [SetUp]
        public void SetUp()
        {
            m_assets = Resources.Load<AssetLibrary>("AssetLibrary");
            m_placeholders = Resources.Load<PlaceholderMapTemplate>("PlaceholderMap");
            m_folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            m_path = Path.Combine(m_folder, "SaveModel.json");
            m_now = 1000;
            m_milliseconds = 0;
            m_realtime = 0;
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(m_folder)) Directory.Delete(m_folder, true);
        }

        private ApplicationData CreateSession()
        {
            m_ticks = new ManualTicks();
            return new ApplicationData(new UserDataLoader(m_path), m_ticks, () => m_now,
                () => m_realtime, m_assets, m_placeholders, () => m_now * 1000 + m_milliseconds);
        }

        private ApplicationData StartSession()
        {
            var app = CreateSession();
            app.InitApplicationData(null);
            app.SetCurrentDistrict(DistrictName.CityCore);
            return app;
        }

        private void Advance(int seconds)
        {
            for (int i = 0; i < seconds; i++)
            {
                m_now++;
                m_realtime++;
                m_ticks.Tick();
            }
        }

        private string Build(ApplicationData app, BuildingType type)
        {
            var slot = app.UserPlaceHolderData.Values.First(p =>
                p.DistrictOwner == DistrictName.CityCore && p.Status == PlaceHolderStatus.Unlocked);
            Assert.That(m_assets.TryGetBuildingTemplateByType(type, out var template), Is.True);
            app.BuildingProcess(new BuildingProcessEventArgs(slot.Id, template.Id,
                BuildingActionType.CreateBuildingRequest));
            Assert.That(app.UserPlaceHolderData[slot.Id].Status, Is.EqualTo(PlaceHolderStatus.Occupied));
            return slot.Id;
        }

        private SaveModel Read(string suffix = "") => new UserDataLoader(m_path + suffix).Load(m_assets);

        private sealed class RecordingAnalytics : IAnalyticsProvider
        {
            public readonly List<string> Events = new();
            public readonly List<(bool Source, string Currency, float Amount, string ItemType, string ItemId)> Flows = new();

            public readonly List<(string EventId, float? Value)> DesignEvents = new();

            public void Track(string eventId, float? value)
            {
                Events.Add(eventId);
                DesignEvents.Add((eventId, value));
            }

            public void TrackResource(bool source, string currency, float amount, string itemType, string itemId) =>
                Flows.Add((source, currency, amount, itemType, itemId));
        }

        [Test]
        public void AnalyticsRecordsCommittedTransactionsAndAggregatedProduction()
        {
            var analytics = new RecordingAnalytics();
            AnalyticsService.Configure(analytics);
            try
            {
                var app = StartSession();
                var farm = Build(app, BuildingType.EnergyFarm);
                Build(app, BuildingType.ScrapYard);
                Assert.That(analytics.Events.Count(id => id == "building:build_started:CityCore:EnergyFarm:L1"), Is.EqualTo(1));
                var model = app.UserBuildings.Single(building => building.Id == farm);
                app.BuildingProcess(new BuildingProcessEventArgs(farm, model.Template.Id, BuildingActionType.CreateBuildingRequest));
                Assert.That(analytics.Events.Count(id => id == "transaction:rejected:build"), Is.EqualTo(1));
                Assert.That(analytics.Flows, Is.Empty);

                Advance(60);
                Assert.That(analytics.Events.Count(id => id == "building:build_completed:CityCore:EnergyFarm:L1"), Is.EqualTo(1));
                Assert.That(analytics.Flows.Count(flow => flow.Source && flow.Currency == "Energy" && flow.ItemType == "Production"), Is.EqualTo(1));
                Assert.That(analytics.Flows.Count(flow => !flow.Source && flow.Currency == "Energy" && flow.ItemType == "Production"), Is.EqualTo(1));
                Advance(25);
                var before = app.UserResources.GetGameResourceValue(GameResourceType.Scrap);
                Build(app, BuildingType.Warehouse);
                var spent = before - app.UserResources.GetGameResourceValue(GameResourceType.Scrap);
                var buildCosts = analytics.Flows.Where(flow => flow.ItemType == "Build").ToArray();
                Assert.That(buildCosts.Length, Is.EqualTo(1));
                Assert.That(buildCosts[0], Is.EqualTo((false, "Scrap", spent, "Build", "Warehouse")));

                app.SetPaused(true);
                m_now += 70;
                app.SetPaused(false);
                Assert.That(analytics.Events.Count(id => id == "offline:return_seconds"), Is.EqualTo(1));
                Assert.That(analytics.Flows.Any(flow => flow.Source && flow.ItemType == "OfflineProduction"), Is.True);
                app.OnApplicationQuit();

                foreach (var type in new[] { GameResourceType.Energy, GameResourceType.Scrap })
                {
                    float net = analytics.Flows.Where(flow => flow.Currency == type.ToString())
                        .Sum(flow => flow.Source ? flow.Amount : -flow.Amount);
                    Assert.That(net, Is.EqualTo(app.UserResources.GetGameResourceValue(type)).Within(0.002f));
                }
            }
            finally
            {
                AnalyticsService.Configure(null);
            }
        }


        [Test]
        public void AnalyticsReportsConstructionResourceAndLevelDeficits()
        {
            var analytics = new RecordingAnalytics();
            AnalyticsService.Configure(analytics);
            try
            {
                var app = StartSession();
                var slot = app.UserPlaceHolderData.Values.First(p =>
                    p.DistrictOwner == DistrictName.CityCore && p.Status == PlaceHolderStatus.Unlocked);
                Assert.That(m_assets.TryGetBuildingTemplateByType(BuildingType.Warehouse, out var warehouse), Is.True);
                var preview = app.GetCreateBuildingContext(warehouse);
                Assert.That(preview.Rejection.Reason, Is.EqualTo(Data.Model.BuildingRejectionReason.InsufficientResources));
                var cost = preview.Resources.Single();
                AfterAnalytics.TrackBuildUnavailable(preview, attempted: false);
                Assert.That(analytics.Events, Does.Contain("transaction:blocked_reason:build:InsufficientResources:Warehouse"));
                Assert.That(analytics.DesignEvents, Does.Contain(("transaction:blocked_shortage:build:Warehouse:Scrap",
                    (float?)(cost.RequireAmount - cost.Count))));
                Assert.That(analytics.Events, Does.Not.Contain("transaction:rejected:build"));

                app.BuildingProcess(new BuildingProcessEventArgs(slot.Id, warehouse.Id, BuildingActionType.CreateBuildingRequest));
                Assert.That(analytics.Events, Does.Contain("transaction:rejection_reason:build:InsufficientResources:Warehouse"));
                Assert.That(analytics.DesignEvents, Does.Contain(("transaction:shortage:build:Warehouse:Scrap",
                    (float?)(cost.RequireAmount - cost.Count))));
                Assert.That(analytics.Events.Count(id => id == "transaction:rejected:build"), Is.EqualTo(1));

                Assert.That(m_assets.TryGetBuildingTemplateByType(BuildingType.RadioTower, out var tower), Is.True);
                var towerPreview = app.GetCreateBuildingContext(tower);
                Assert.That(towerPreview.Rejection.Reason, Is.EqualTo(Data.Model.BuildingRejectionReason.RequiredBuildingLevel));
                Assert.That(towerPreview.Rejection.RequiredBuilding, Is.EqualTo(BuildingType.MainBuilding));
                app.BuildingProcess(new BuildingProcessEventArgs(slot.Id, tower.Id, BuildingActionType.CreateBuildingRequest));
                Assert.That(analytics.Events, Does.Contain("transaction:rejection_reason:build:RequiredBuildingLevel:RadioTower"));
                Assert.That(analytics.DesignEvents, Does.Contain(("transaction:requirement:build:RadioTower:MainBuilding",
                    (float?)towerPreview.Rejection.MissingLevels)));
                Assert.That(analytics.Flows, Is.Empty);
                Assert.That(slot.Status, Is.EqualTo(PlaceHolderStatus.Unlocked));

                var hq = app.UserBuildings.Single(b => b.Template.BuildingContext.BuildingType == BuildingType.MainBuilding);
                hq.SetLevel(4);
                towerPreview = app.GetCreateBuildingContext(tower);
                Assert.That(towerPreview.Rejection.Reason, Is.EqualTo(Data.Model.BuildingRejectionReason.InsufficientResources));
                Assert.That(towerPreview.Resources.Count, Is.GreaterThan(1));
                app.BuildingProcess(new BuildingProcessEventArgs(slot.Id, tower.Id, BuildingActionType.CreateBuildingRequest));
                foreach (var resource in towerPreview.Resources)
                    Assert.That(analytics.DesignEvents, Does.Contain(($"transaction:shortage:build:RadioTower:{resource.ResourceType}",
                        (float?)(resource.RequireAmount - resource.Count))));
                Assert.That(analytics.Events.Count(id => id == "transaction:rejected:build"), Is.EqualTo(3));
                Assert.That(analytics.Flows, Is.Empty);
                Assert.That(slot.Status, Is.EqualTo(PlaceHolderStatus.Unlocked));
            }
            finally
            {
                AnalyticsService.Configure(null);
            }
        }

        [Test]
        public void AnalyticsReportsUpgradeBusyShortageAndStaleRequest()
        {
            var analytics = new RecordingAnalytics();
            AnalyticsService.Configure(analytics);
            try
            {
                var app = StartSession();
                var id = Build(app, BuildingType.EnergyFarm);
                var farm = app.UserBuildings.Single(b => b.Id == id);
                var preview = app.GetUpgradeBuildingContext(farm);
                Assert.That(preview.CanUpgrade, Is.False);
                AfterAnalytics.TrackBlockedUpgrade(preview);
                Assert.That(analytics.Events, Does.Contain("transaction:blocked_reason:upgrade:ConstructionInProgress:EnergyFarm"));
                Assert.That(analytics.Events, Does.Not.Contain("transaction:rejected:upgrade"));
                app.BuildingProcess(preview.Request);
                Assert.That(analytics.Events, Does.Contain("transaction:rejection_reason:upgrade:ConstructionInProgress:EnergyFarm"));

                Advance(3);
                preview = app.GetUpgradeBuildingContext(farm);
                Assert.That(preview.Rejection.Reason, Is.EqualTo(Data.Model.BuildingRejectionReason.InsufficientResources));
                AfterAnalytics.TrackBlockedUpgrade(preview);
                app.BuildingProcess(preview.Request);
                Assert.That(analytics.Events, Does.Contain("transaction:rejection_reason:upgrade:InsufficientResources:EnergyFarm"));
                foreach (var resource in preview.RequirementsModel.Resources.Where(r => r.Count < r.RequireAmount))
                {
                    float missing = resource.RequireAmount - resource.Count;
                    Assert.That(analytics.DesignEvents, Does.Contain(($"transaction:blocked_shortage:upgrade:EnergyFarm:{resource.ResourceType}", (float?)missing)));
                    Assert.That(analytics.DesignEvents, Does.Contain(($"transaction:shortage:upgrade:EnergyFarm:{resource.ResourceType}", (float?)missing)));
                }
                Assert.That(analytics.Events.Count(eventId => eventId == "transaction:rejected:upgrade"), Is.EqualTo(2));
                Assert.That(analytics.Flows, Is.Empty);

                foreach (var resource in preview.RequirementsModel.Resources)
                    app.UserResources.SetGameResource(resource.ResourceType, resource.RequireAmount);
                app.BuildingProcess(preview.Request);
                Assert.That(farm.Construction, Is.EqualTo(ConstructionStatus.Upgrading));
                Assert.That(analytics.Events.Count(eventId => eventId == "transaction:rejected:upgrade"), Is.EqualTo(2));
                app.BuildingProcess(preview.Request);
                Assert.That(analytics.Events, Does.Contain("transaction:rejection_reason:upgrade:UpgradeInProgress:EnergyFarm"));
                Advance(3);
                app.BuildingProcess(preview.Request);
                Assert.That(analytics.Events, Does.Contain("transaction:rejection_reason:upgrade:StaleLevel:EnergyFarm"));
                Assert.That(analytics.Events.Count(eventId => eventId == "transaction:rejected:upgrade"), Is.EqualTo(4));
            }
            finally
            {
                AnalyticsService.Configure(null);
            }
        }

        [Test]
        public void TutorialSurvivesCityReloadAndClearsWithProgressReset()
        {
            var original = StartSession();
            var plot = Build(original, BuildingType.EnergyFarm);
            Advance(3);
            original.OnApplicationQuit();

            // Recreate the previous schema, where Tutorial was absent.
            var json = File.ReadAllText(m_path);
            File.WriteAllText(m_path, json.Replace(",\"Tutorial\":null", "").Replace("\"Tutorial\":null,", ""));
            Assert.That(File.ReadAllText(m_path), Does.Not.Contain("\"Tutorial\""));

            var migrated = StartSession();
            Assert.That(migrated.Tutorial, Is.Null);
            Assert.That(migrated.UserPlaceHolderData[plot].Status, Is.EqualTo(PlaceHolderStatus.Occupied));
            var steps = new[] { "power.build" };
            migrated.SaveTutorial(new TutorialSave("city/1", steps, false));
            steps[0] = "changed";
            Assert.That(Read().Tutorial.Completed, Is.EqualTo(new[] { "power.build" }));

            var resumed = StartSession();
            Assert.That(resumed.Tutorial.Key, Is.EqualTo("city/1"));
            Assert.That(resumed.Tutorial.Skipped, Is.False);
            resumed.SaveTutorial(new TutorialSave(resumed.Tutorial.Key, resumed.Tutorial.Completed, true));
            resumed.OnApplicationQuit();

            var skipped = StartSession();
            Assert.That(skipped.Tutorial.Skipped, Is.True);
            skipped.ResetProgress();
            Assert.That(StartSession().Tutorial, Is.Null);
        }

        [Test]
        public void BuildingEventsReportEachStartOnceAndDelayLevelChange()
        {
            var app = StartSession();
            var changes = new List<(string Action, string Id, int Level)>();
            app.OnBuildingCreated += building => changes.Add(("create", building.Id, building.Level));
            app.OnBuildingUpgradeStarted += building => changes.Add(("upgrade", building.Id, building.Level));

            var id = Build(app, BuildingType.EnergyFarm);
            var farm = app.UserBuildings.Single(building => building.Id == id);
            app.BuildingProcess(new BuildingProcessEventArgs(id, farm.Template.Id,
                BuildingActionType.CreateBuildingRequest));
            var upgrade = app.GetUpgradeBuildingContext(farm);
            Assert.That(upgrade.CanUpgrade, Is.False);
            app.BuildingProcess(upgrade.Request);
            Assert.That(changes, Is.EqualTo(new[] { ("create", id, 1) }));

            Advance(3);
            app.UserResources.SetGameResource(GameResourceType.Scrap, 100);
            app.BuildingProcess(upgrade.Request);
            Assert.That(farm.Level, Is.EqualTo(1));
            Assert.That(farm.Construction, Is.EqualTo(ConstructionStatus.Upgrading));
            Advance(3);
            app.UserResources.SetGameResource(GameResourceType.Scrap, 100);
            app.BuildingProcess(upgrade.Request); // Stale after the first upgrade.
            Assert.That(farm.Level, Is.EqualTo(2));
            Assert.That(changes, Is.EqualTo(new[] { ("create", id, 1), ("upgrade", id, 1) }));
        }

        [Test]
        public void ConstructionAndUpgradeKeepDeadlineAndProductionAcrossRestarts()
        {
            var app = StartSession();
            var id = Build(app, BuildingType.EnergyFarm);
            var saved = Read().Buildings.Single(b => b.Id == id);
            Assert.That(saved.Construction, Is.EqualTo(ConstructionStatus.Building));
            Assert.That(saved.CompletesAtUtcMs, Is.EqualTo(1003000));
            Advance(1);
            app = StartSession();
            var farm = app.UserBuildings.Single(b => b.Id == id);
            Assert.That(farm.IsConstructing, Is.True);
            Assert.That(farm.CompletesAtUtcMs, Is.EqualTo(1003000));
            Advance(2);
            Assert.That(farm.IsBusy, Is.False);
            Assert.That(app.UserResources.GetGameResourceValue(GameResourceType.Energy), Is.Zero);
            Advance(1);
            var rate = app.UserResources.GetGameResourceValue(GameResourceType.Energy);
            Assert.That(rate, Is.Positive);
            app.UserResources.SetGameResource(GameResourceType.Scrap, 100);
            var request = app.GetUpgradeBuildingContext(farm).Request;
            app.BuildingProcess(request);
            var paid = app.UserResources.GetGameResourceValue(GameResourceType.Scrap);
            app.BuildingProcess(request);
            Assert.That(app.UserResources.GetGameResourceValue(GameResourceType.Scrap), Is.EqualTo(paid));
            saved = Read().Buildings.Single(b => b.Id == id);
            Assert.That(saved.Construction, Is.EqualTo(ConstructionStatus.Upgrading));
            Assert.That(saved.CompletesAtUtcMs, Is.EqualTo(1007000));
            Advance(2);
            app = StartSession();
            farm = app.UserBuildings.Single(b => b.Id == id);
            Assert.That(farm.Level, Is.EqualTo(1));
            Assert.That(farm.Construction, Is.EqualTo(ConstructionStatus.Upgrading));
            Assert.That(app.UserResources.GetGameResourceValue(GameResourceType.Energy), Is.EqualTo(rate * 3).Within(.001));
            m_now += 2;
            app = StartSession();
            farm = app.UserBuildings.Single(b => b.Id == id);
            Assert.That(farm.Level, Is.EqualTo(2));
            Assert.That(farm.IsBusy, Is.False);
            Assert.That(Read().Buildings.Single(b => b.Id == id).CompletesAtUtcMs, Is.Zero);
            Assert.That(app.UserResources.GetGameResourceValue(GameResourceType.Energy), Is.GreaterThan(rate * 5));
            Assert.That(StartSession().UserBuildings.Single(b => b.Id == id).Level, Is.EqualTo(2));
        }

        [Test]
        public void ResumeHonorsMillisecondsEvenWithinTheSameSaveSecond()
        {
            m_milliseconds = 750;
            var app = StartSession();
            var id = Build(app, BuildingType.EnergyFarm);
            var farm = app.UserBuildings.Single(b => b.Id == id);
            Assert.That(farm.CompletesAtUtcMs, Is.EqualTo(1003750));
            app.SetPaused(true);
            m_now += 3;
            m_milliseconds = 749;
            app.SetPaused(false);
            Assert.That(farm.IsConstructing, Is.True);
            Assert.That(app.UserResources.GetGameResourceValue(GameResourceType.Energy), Is.Zero);
            app.SetPaused(true);
            m_milliseconds++;
            app.SetPaused(false);
            Assert.That(farm.IsBusy, Is.False);
            Assert.That(Read().Buildings.Single(b => b.Id == id).Construction, Is.EqualTo(ConstructionStatus.None));
        }

        [TestCase(AppStatus.None)]
        [TestCase(AppStatus.Initializing)]
        [TestCase(AppStatus.Init)]
        public void EarlyPauseDoesNotStartTicksOrOverwriteTheStartupCheckpoint(AppStatus when)
        {
            var app = CreateSession();
            int completions = 0;
            var states = new List<AppStatus>();
            void Suspend()
            {
                app.SetFocus(false);
                app.SetPaused(true);
                app.SetPaused(true);
            }

            app.OnAppStatusChanged += status =>
            {
                states.Add(status);
                if (status == when) Suspend();
                if (status == AppStatus.Init) Advance(1); // Time between the checkpoint and UI startup.
            };
            if (when == AppStatus.None) Suspend();
            app.InitApplicationData(() =>
            {
                completions++;
                Assert.That(app.AppStatus, Is.EqualTo(AppStatus.Pause));
                Assert.That(m_ticks.IsStarted, Is.False);
                Assert.That(app.UserBuildings, Is.Not.Empty);
            });
            app.InitApplicationData(() => completions++);
            Assert.That(completions, Is.EqualTo(1));
            Assert.That(states, Is.EqualTo(new[] { AppStatus.Initializing, AppStatus.Init, AppStatus.Pause }));
            Assert.That(m_ticks.Starts, Is.Zero);
            Assert.That(File.Exists(m_path + ".bak"), Is.False);
            Advance(3);
            app.SetPaused(false);
            Assert.That(app.AppStatus, Is.EqualTo(AppStatus.Pause));
            Advance(4);
            app.SetFocus(true);
            app.SetFocus(true);
            Assert.That(app.AppStatus, Is.EqualTo(AppStatus.Running));
            Assert.That(m_ticks.Starts, Is.EqualTo(1));
            Assert.That(app.GetOfflineReward().Time, Is.EqualTo(8));
            Assert.That(Read().Time, Is.EqualTo(1008));
        }

        [Test]
        public void FocusRestoredDuringInitDoesNotCreatePhantomOfflineProgress()
        {
            var app = CreateSession();
            app.SetFocus(false);
            app.OnAppStatusChanged += status =>
            {
                if (status == AppStatus.Init) app.SetFocus(true);
            };
            app.InitApplicationData(null);
            Assert.That(app.AppStatus, Is.EqualTo(AppStatus.Running));
            Assert.That(m_ticks.Starts, Is.EqualTo(1));
            Assert.That(app.GetOfflineReward(), Is.Null);
            Assert.That(File.Exists(m_path + ".bak"), Is.False);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SuspendDuringUiLoadPreservesProgressAndAppliesEachIntervalOnce(bool focusFirst)
        {
            var first = StartSession();
            Build(first, BuildingType.EnergyFarm);
            var yard = Build(first, BuildingType.ScrapYard);
            first.OnApplicationQuit();
            var expected = new Data.Model.UserData(m_assets, Read());
            Advance(5);

            var app = CreateSession();
            int completions = 0;
            app.InitApplicationData(() =>
            {
                completions++;
                Assert.That(app.GetOfflineReward().Time, Is.EqualTo(5));
                if (focusFirst) app.SetFocus(false);
                else app.SetPaused(true);
            });
            Assert.That(app.AppStatus, Is.EqualTo(AppStatus.Pause));
            Advance(2);
            app.SetFocus(false);
            app.SetPaused(true);
            Advance(3);
            if (focusFirst) app.SetFocus(true);
            else app.SetPaused(false);
            Assert.That(m_ticks.IsStarted, Is.False);
            Advance(2);
            app.SetPaused(false);
            app.SetFocus(true);
            app.SetPaused(false);
            Assert.That(completions, Is.EqualTo(1));
            Assert.That(m_ticks.Starts, Is.EqualTo(2));
            Assert.That(app.GetOfflineReward().Time, Is.EqualTo(7));
            Assert.That(app.UserPlaceHolderData[yard].Status, Is.EqualTo(PlaceHolderStatus.Occupied));
            var simulation = new UserDataProcessor();
            simulation.Init(m_assets, expected);
            simulation.UpdateAccordingCurrentTime(1000, 1012);
            Assert.That(app.UserResources.Resources, Is.EquivalentTo(expected.UserResources.Resources));
            var restarted = StartSession();
            Assert.That(restarted.GetOfflineReward().Time, Is.Zero);
            Assert.That(restarted.UserResources.Resources, Is.EquivalentTo(expected.UserResources.Resources));
        }

        [Test]
        public void RestartWithoutQuitReplaysOnlyTicksSinceLastSuccessfulCheckpoint()
        {
            var app = StartSession();
            Build(app, BuildingType.EnergyFarm);
            var yard = Build(app, BuildingType.ScrapYard);
            Advance(3);
            Assert.That(Read().Buildings.Single(b => b.Id == yard).Construction, Is.EqualTo(ConstructionStatus.None));
            Advance(29);
            Assert.That(Read().Time, Is.EqualTo(1003));
            Advance(1);
            Assert.That(Read().Time, Is.EqualTo(1033));
            Advance(29);
            Assert.That(Read().Time, Is.EqualTo(1033));

            // Abandon the old instance without any pause, focus or quit callback.
            var restarted = StartSession();
            Assert.That(restarted.GetOfflineReward().Time, Is.EqualTo(29));
            Assert.That(restarted.UserResources.Resources, Is.EquivalentTo(app.UserResources.Resources));
            Assert.That(restarted.UserPlaceHolderData[yard].Status, Is.EqualTo(PlaceHolderStatus.Occupied));
            Assert.That(Read().Time, Is.EqualTo(1062));
            Assert.That(StartSession().GetOfflineReward().Time, Is.Zero);
        }

        private sealed class MissingUnlockRules : IPlaceholderMapTemplate
        {
            public bool TryGetRequirementsByType(PlaceHolderType type,
                out PlaceholderStatusRequirementModel requirementModel)
            {
                requirementModel = null;
                return false;
            }
        }

        [Test]
        public void MissingUnlockRulesDisablePreviewAndPayment()
        {
            m_placeholders = new MissingUnlockRules();
            var app = PrepareUnlock(DistrictName.CityCore);
            var plot = app.UserPlaceHolderData.Values.Single(p =>
                p.DistrictOwner == DistrictName.CityCore && p.Status == PlaceHolderStatus.Locked);
            Assert.That(app.GetPlaceHolderRequirements(plot.Id).CanUpgrade, Is.False);
            app.UnlockPlaceHolder(new UnlockPlaceholderEventArgs(plot.Id));
            Assert.That(app.UserPlaceHolderData[plot.Id], Is.SameAs(plot));
            Assert.That(app.UserResources.GetGameResourceValue(GameResourceType.Scrap), Is.EqualTo(300));
            Assert.That(File.Exists(m_path + ".bak"), Is.False);
        }

        private ApplicationData PrepareUnlock(DistrictName district, bool buildTower = true)
        {
            var app = StartSession();
            var headquarters = app.UserBuildings.Single(building =>
                building.Template.BuildingContext.BuildingType == BuildingType.MainBuilding);
            headquarters.SetLevel(4);
            if (district == DistrictName.Ironworks && buildTower)
            {
                app.UserResources.SetGameResource(GameResourceType.Scrap, 120);
                app.UserResources.SetGameResource(GameResourceType.Parts, 30);
                app.UserResources.SetGameResource(GameResourceType.Food, 20);
                Build(app, BuildingType.RadioTower);
                Advance(3);
            }

            app.SetCurrentDistrict(district);
            app.UserResources.SetGameResource(GameResourceType.Scrap, 300);
            app.UserResources.SetGameResource(GameResourceType.Parts, 20);
            app.UserResources.SetGameResource(GameResourceType.Data, 20);
            return app;
        }

        [TestCase(DistrictName.CityCore, PlaceHolderStatus.Locked)]
        [TestCase(DistrictName.Ironworks, PlaceHolderStatus.Blocked)]
        public void UnlockChargesOnceAndSurvivesRestart(DistrictName district, PlaceHolderStatus status)
        {
            var app = PrepareUnlock(district);
            var plot = app.UserPlaceHolderData.Values.Single(p => p.DistrictOwner == district && p.Status == status);
            var request = new UnlockPlaceholderEventArgs(plot.Id);
            var preview = app.GetPlaceHolderRequirements(plot.Id);
            Assert.That(preview.CanUpgrade, Is.True);
            Assert.That(preview.Resources.Count, Is.EqualTo(district == DistrictName.CityCore ? 2 : 3));
            var resourceChanges = 0;
            var plotChanges = 0;
            app.OnUserResourcesChanged += _ => resourceChanges++;
            app.OnPlaceHolderStatusChanged += _ => plotChanges++;

            app.UnlockPlaceHolder(request);
            Assert.That(app.UserPlaceHolderData[plot.Id].Status, Is.EqualTo(PlaceHolderStatus.Unlocked));
            Assert.That(app.UserResources.GetGameResourceValue(GameResourceType.Scrap), Is.EqualTo(150));
            Assert.That(app.UserResources.GetGameResourceValue(GameResourceType.Parts), Is.EqualTo(10));
            Assert.That(app.UserResources.GetGameResourceValue(GameResourceType.Data),
                Is.EqualTo(district == DistrictName.CityCore ? 20 : 10));
            var primary = File.ReadAllText(m_path);
            var backup = File.ReadAllText(m_path + ".bak");

            // The remaining stock can pay the full price again.
            app.UnlockPlaceHolder(request);
            Assert.That(app.GetPlaceHolderRequirements(plot.Id).CanUpgrade, Is.False);
            Assert.That(resourceChanges, Is.EqualTo(1));
            Assert.That(plotChanges, Is.EqualTo(1));
            Assert.That(File.ReadAllText(m_path), Is.EqualTo(primary));
            Assert.That(File.ReadAllText(m_path + ".bak"), Is.EqualTo(backup));

            var restarted = StartSession();
            restarted.SetCurrentDistrict(district);
            restarted.UnlockPlaceHolder(request);
            Assert.That(restarted.UserPlaceHolderData[plot.Id].Status, Is.EqualTo(PlaceHolderStatus.Unlocked));
            foreach (var cost in preview.Resources)
            {
                Assert.That(restarted.UserResources.GetGameResourceValue(cost.ResourceType),
                    Is.EqualTo(cost.Count - cost.RequireAmount));
            }
        }

        [TestCase(DistrictName.CityCore, "insufficient")]
        [TestCase(DistrictName.Ironworks, "insufficient")]
        [TestCase(DistrictName.Ironworks, "missing tower")]
        [TestCase(DistrictName.CityCore, "low HQ")]
        [TestCase(DistrictName.CityCore, "wrong district")]
        [TestCase(DistrictName.CityCore, "occupied")]
        [TestCase(DistrictName.CityCore, "unlocked")]
        [TestCase(DistrictName.CityCore, "unknown")]
        [TestCase(DistrictName.CityCore, "null")]
        public void RejectedUnlockLeavesStateAndCheckpointsIntact(DistrictName district, string failure)
        {
            var app = PrepareUnlock(district, failure != "missing tower");
            var id = app.UserPlaceHolderData.Values.Single(p => p.DistrictOwner == district &&
                p.Status is PlaceHolderStatus.Locked or PlaceHolderStatus.Blocked).Id;
            switch (failure)
            {
                case "insufficient":
                    Assert.That(app.GetPlaceHolderRequirements(id).CanUpgrade, Is.True);
                    var last = district == DistrictName.CityCore ? GameResourceType.Parts : GameResourceType.Data;
                    app.UserResources.SetGameResource(last, 9);
                    break;
                case "low HQ":
                    app.UserBuildings.Single(b => b.Template.BuildingContext.BuildingType == BuildingType.MainBuilding)
                        .SetLevel(1);
                    break;
                case "wrong district":
                    app.SetCurrentDistrict(DistrictName.Ironworks);
                    break;
                case "occupied":
                    id = app.UserPlaceHolderData.Values.First(p => p.Status == PlaceHolderStatus.Occupied).Id;
                    break;
                case "unlocked":
                    id = app.UserPlaceHolderData.Values.First(p => p.Status == PlaceHolderStatus.Unlocked).Id;
                    break;
                case "unknown":
                    id = "unknown-plot";
                    break;
                case "null":
                    id = null;
                    break;
            }

            var primary = File.ReadAllText(m_path);
            var backup = File.Exists(m_path + ".bak") ? File.ReadAllText(m_path + ".bak") : null;
            var balances = app.UserResources.Resources.ToArray();
            var plots = app.UserPlaceHolderData.ToArray();
            var changes = 0;
            app.OnUserResourcesChanged += _ => changes++;
            app.OnPlaceHolderStatusChanged += _ => changes++;
            Assert.That(app.GetPlaceHolderRequirements(id).CanUpgrade, Is.False);
            app.UnlockPlaceHolder(new UnlockPlaceholderEventArgs(id));
            Assert.That(changes, Is.Zero);
            Assert.That(app.UserResources.Resources.ToArray(), Is.EquivalentTo(balances));
            Assert.That(app.UserPlaceHolderData.ToArray(), Is.EquivalentTo(plots));
            Assert.That(File.ReadAllText(m_path), Is.EqualTo(primary));
            Assert.That(File.Exists(m_path + ".bak") ? File.ReadAllText(m_path + ".bak") : null, Is.EqualTo(backup));
        }

        [Test]
        public void RejectedUpgradeDoesNotRotateCheckpoints()
        {
            var app = StartSession();
            var id = Build(app, BuildingType.EnergyFarm);
            var farm = app.UserBuildings.Single(building => building.Id == id);
            app.UserResources.SetGameResource(GameResourceType.Scrap, 100);
            Advance(3);
            var popup = app.GetUpgradeBuildingContext(farm);
            Assert.That(popup.CanUpgrade, Is.True);
            app.UserResources.SetGameResource(GameResourceType.Scrap, 0);
            var primary = File.ReadAllText(m_path);
            var backup = File.ReadAllText(m_path + ".bak");
            var changes = 0;
            app.OnUserResourcesChanged += _ => changes++;

            app.BuildingProcess(popup.Request);

            Assert.That(changes, Is.Zero);
            Assert.That(farm.Level, Is.EqualTo(1));
            Assert.That(File.ReadAllText(m_path), Is.EqualTo(primary));
            Assert.That(File.ReadAllText(m_path + ".bak"), Is.EqualTo(backup));
        }

        [Test]
        public void TransactionAtDeadlineKeepsThePreviousBackupAndRestartsTimer()
        {
            var app = StartSession();
            m_realtime += 30;
            m_now += 30;
            var slot = Build(app, BuildingType.EnergyFarm);
            Assert.That(Read().Time, Is.EqualTo(1030));
            Assert.That(Read(".bak").Time, Is.EqualTo(1000));
            Assert.That(Read(".bak").PlaceHolders.Single(p => p.Id == slot).PlaceHolderStatus,
                Is.EqualTo(PlaceHolderStatus.Unlocked));
            Assert.That(StartSession().UserPlaceHolderData[slot].Status, Is.EqualTo(PlaceHolderStatus.Occupied));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FocusAndPauseProduceOneCheckpointAndOneOfflineInterval(bool focusFirst)
        {
            var app = StartSession();
            Build(app, BuildingType.EnergyFarm);
            var states = new List<AppStatus>();
            app.OnAppStatusChanged += states.Add;
            Advance(7);
            if (focusFirst) app.SetFocus(false);
            else app.SetPaused(true);
            Assert.That(m_ticks.IsStarted, Is.False);
            Assert.That(Read().Time, Is.EqualTo(1007));
            Advance(2);
            app.SetPaused(true);
            app.SetFocus(false);
            Advance(3);
            if (focusFirst) app.SetPaused(false);
            else app.SetFocus(true);
            Assert.That(app.AppStatus, Is.EqualTo(AppStatus.Pause));
            Assert.That(Read().Time, Is.EqualTo(1007));
            Advance(4);
            app.SetFocus(true);
            app.SetPaused(false);
            Assert.That(app.GetOfflineReward().Time, Is.EqualTo(9));
            Assert.That(states, Is.EqualTo(new[] { AppStatus.Pause, AppStatus.Resuming, AppStatus.Running }));
            Assert.That(m_ticks.IsStarted, Is.True);
            Assert.That(Read().Time, Is.EqualTo(1016));
            Assert.That(Read(".bak").Time, Is.EqualTo(1007));
            Advance(3);
            app.OnApplicationQuit();
            Assert.That(Read().Time, Is.EqualTo(1019));
        }

        [Test]
        public void QuitWhilePausedDoesNotEraseOfflineTime()
        {
            var app = StartSession();
            Advance(3);
            app.SetPaused(true);
            Advance(8);
            app.OnApplicationQuit();
            Assert.That(Read().Time, Is.EqualTo(1003));
            Assert.That(StartSession().GetOfflineReward().Time, Is.EqualTo(8));
        }

        [TestCase("{")]
        [TestCase("this is not JSON")]
        [TestCase("{\"Time\":1000,\"Buildings\":[")]
        public void InvalidPrimaryIsRepairedWithoutReplacingTheValidBackup(string invalid)
        {
            StartSession();
            Advance(30);
            var backup = File.ReadAllText(m_path + ".bak");
            File.WriteAllText(m_path, invalid);
            var loader = new UserDataLoader(m_path);
            var recovered = loader.Load(m_assets);
            Assert.That(recovered.Time, Is.EqualTo(1000));
            Assert.That(loader.Save(recovered), Is.True);
            Assert.That(File.ReadAllText(m_path + ".bak"), Is.EqualTo(backup));
            Assert.That(File.ReadAllText(m_path), Is.EqualTo(backup));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OnlyValidTemporarySaveSurvivesAnotherInterruptedWrite(bool corruptFiles)
        {
            StartSession();
            var original = File.ReadAllText(m_path);
            File.Move(m_path, m_path + ".tmp");
            if (corruptFiles)
            {
                File.WriteAllText(m_path, "{");
                File.WriteAllText(m_path + ".bak", "invalid");
            }

            var loader = new UserDataLoader(m_path);
            var recovered = loader.Load(m_assets);
            Assert.That(recovered.Time, Is.EqualTo(1000));
            Assert.That(loader.Save(new Data.Model.UserData(m_assets, recovered).ToSave(1010)), Is.True);
            Assert.That(Read().Time, Is.EqualTo(1010));
            Assert.That(File.ReadAllText(m_path + ".bak"), Is.EqualTo(original));
            File.WriteAllText(m_path, "{");
            Assert.That(Read().Time, Is.EqualTo(1000));
        }

        [Test]
        public void FailedBackupPromotionLeavesTemporaryCheckpointAvailableForRetry()
        {
            StartSession();
            File.Move(m_path, m_path + ".tmp");
            var loader = new UserDataLoader(m_path);
            var recovered = loader.Load(m_assets);
            var next = new Data.Model.UserData(m_assets, recovered).ToSave(1020);

            Directory.CreateDirectory(m_path + ".bak");
            Assert.That(loader.Save(next), Is.False);
            Assert.That(Read(".tmp").Time, Is.EqualTo(1000));
            Directory.Delete(m_path + ".bak");
            Assert.That(loader.Save(next), Is.True);
            Assert.That(Read().Time, Is.EqualTo(1020));
            Assert.That(Read(".bak").Time, Is.EqualTo(1000));
        }

        [Test]
        public void FirstLaunchFallbackCannotOverwriteAnUnreadableSave()
        {
            StartSession();
            var original = File.ReadAllText(m_path);
            ApplicationData fallback;
            using (File.Open(m_path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                fallback = StartSession();
            }

            Advance(30);
            fallback.OnApplicationQuit();
            Assert.That(File.ReadAllText(m_path), Is.EqualTo(original));
            Assert.That(File.Exists(m_path + ".bak"), Is.False);
        }

        [Test]
        public void UnreadablePrimaryCannotBeOverwrittenByAnOlderBackup()
        {
            StartSession();
            Advance(30);
            var original = File.ReadAllText(m_path);
            var loader = new UserDataLoader(m_path);
            SaveModel recovered;
            using (File.Open(m_path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                recovered = loader.Load(m_assets);
            }

            Assert.That(recovered.Time, Is.EqualTo(1000));
            Assert.That(loader.Save(recovered), Is.False);
            Assert.That(File.ReadAllText(m_path), Is.EqualTo(original));
            Assert.That(loader.Load(m_assets).Time, Is.EqualTo(1030));
            Assert.That(loader.Save(recovered), Is.False);

            var restarted = new UserDataLoader(m_path);
            var latest = restarted.Load(m_assets);
            Assert.That(latest.Time, Is.EqualTo(1030));
            Assert.That(restarted.Save(latest), Is.True);
        }

        [Test]
        public void InterruptedReplacementKeepsCommittedProgressAheadOfTemporaryData()
        {
            StartSession();
            Advance(30);
            File.WriteAllText(m_path + ".tmp", new JsonSerializer().Serialize(
                new Data.Model.UserData(m_assets, Read()).ToSave(1040)));
            Assert.That(Read().Time, Is.EqualTo(1030));
            Assert.That(Read(".bak").Time, Is.EqualTo(1000));
        }

        [Test]
        public void FailedWriteRetriesWithoutReplacingTheLastGoodSave()
        {
            StartSession();
            // A directory at the temporary file path makes the write fail on all platforms.
            Directory.CreateDirectory(m_path + ".tmp");
            Advance(30);
            Assert.That(Read().Time, Is.EqualTo(1000));
            Directory.Delete(m_path + ".tmp");
            Advance(4);
            Assert.That(Read().Time, Is.EqualTo(1000));
            Advance(1);
            Assert.That(Read().Time, Is.EqualTo(1035));
            Assert.That(Read(".bak").Time, Is.EqualTo(1000));
        }
    }
}

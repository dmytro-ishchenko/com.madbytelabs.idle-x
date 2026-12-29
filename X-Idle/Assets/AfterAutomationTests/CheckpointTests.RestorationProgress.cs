using System.IO;
using System.Linq;
using Data.Enum;
using Data.Events;
using Data.Loader;
using Data.Model;
using Data.Persistent;
using Data.Processor;
using Data.Restoration;
using NUnit.Framework;
using R = Data.Enum.GameResourceType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class CheckpointTests
    {
        private static double Output(SaveModel save, R resource) =>
            save.Restoration.Produced.SingleOrDefault(t => t.Resource == resource)?.Amount ?? 0;

        private static RestorationObjective Goal(string id) =>
            RestorationCatalog.Load().Objectives.Single(o => o.Id == id);

        [Test]
        public void RestorationFirstGoalCountsOnlyFinishedLevelsAndNeverGrantsEarly()
        {
            var app = StartSession();
            var initial = app.Restoration;
            Assert.That(initial.ObjectiveId, Is.EqualTo("1"));
            Assert.That(initial.IsReady, Is.False);
            var farm = Build(app, BuildingType.EnergyFarm);
            var yard = Build(app, BuildingType.ScrapYard);
            Assert.That(app.Restoration.Buildings.All(row => row.HighestLevel == 0), Is.True);
            Advance(3);
            Assert.That(app.Restoration.Buildings.All(row => row.HighestLevel == 1 && !row.Met), Is.True);

            app.UserResources.SetGameResource(R.Scrap, 100);
            foreach (string id in new[] { farm, yard })
                app.BuildingProcess(app.GetUpgradeBuildingContext(app.UserBuildingsData.BuildingsMap[id]).Request);
            Assert.That(app.ActiveJobs.Count, Is.EqualTo(2));
            Assert.That(app.Restoration.Buildings.All(row => row.HighestLevel == 1 && !row.Met), Is.True);
            Advance(3);
            Assert.That(app.Restoration.ObjectiveId, Is.EqualTo("2"));
            Assert.That(initial.IsReady, Is.False);
            Assert.That(Read().Restoration.Completed.Single().ObjectiveId, Is.EqualTo("1"));
            var reopened = StartSession();
            Assert.That(reopened.Restoration.ObjectiveId, Is.EqualTo("2"));
            Assert.That(Read().Restoration.Completed.Count, Is.EqualTo(1));
        }

        [Test]
        public void RestorationCompletedFactSurvivesSpendingAndDismantling()
        {
            var app = StartSession();
            var farm = Build(app, BuildingType.EnergyFarm);
            Advance(3);
            app.OnApplicationQuit();
            var save = Read();
            save.Restoration.Completed.Add(new RestorationCompletion
            {
                ObjectiveId = "1", ContentVersion = 1, CompletedAtUtcMs = m_now * 1000,
                RewardId = "restoration.1", Modifiers = Goal("1").Reward.Modifiers
            });
            save.Restoration.CurrentObjectiveId = null;
            Assert.That(new UserDataLoader(m_path).Save(save), Is.True);
            app = StartSession();
            Assert.That(app.Restoration.ObjectiveId, Is.EqualTo("2"));
            app.UserResources.SetGameResource(R.Scrap, 60);
            app.SaveTutorial(app.Tutorial);
            Assert.That(app.Restoration.DeliveryAvailable, Is.True);
            Assert.That(app.Restoration.RequirementsMet, Is.False);
            Assert.That(app.UserResources.TrySpend(new[] { (R.Scrap, 60f) }), Is.True);
            var template = app.UserBuildingsData.BuildingsMap[farm].Template.Id;
            app.BuildingProcess(new BuildingProcessEventArgs(farm, template, BuildingActionType.DismantleBuildingRequest));
            Assert.That(app.UserPlaceHolderData[farm].Status, Is.EqualTo(PlaceHolderStatus.Unlocked));
            Assert.That(app.Restoration.DeliveryAvailable, Is.False);
            Assert.That(StartSession().Restoration.ObjectiveId, Is.EqualTo("2"));
            Assert.That(Read().Restoration.Completed.Single().RewardId, Is.EqualTo("restoration.1"));
        }

        [Test]
        public void RestorationOnlyPublishesSuccessfulCheckpoints()
        {
            var app = StartSession();
            var site = Build(app, BuildingType.EnergyFarm);
            var committed = app.Restoration;
            Directory.CreateDirectory(m_path + ".tmp");
            Advance(4);
            Assert.That(app.UserBuildingsData.BuildingsMap[site].IsBusy, Is.False);
            Assert.That(app.Restoration, Is.SameAs(committed));
            Assert.That(Output(Read(), R.Energy), Is.Zero);
            Directory.Delete(m_path + ".tmp");
            Advance(4);
            Assert.That(app.Restoration.Buildings.Single(b => b.Building == BuildingType.EnergyFarm).HighestLevel,
                Is.EqualTo(1));
            Assert.That(Output(Read(), R.Energy), Is.EqualTo((double)app.UserResources.GetGameResourceValue(R.Energy)));
        }

        [Test]
        public void RestorationStockAndDeliveryUseTheSameBalanceWithoutSpending()
        {
            var app = StartSession();
            app.UserResources.SetGameResource(R.Food, 50);
            app.UserResources.SetGameResource(R.Water, 59);
            app.SaveTutorial(app.Tutorial);
            var snapshot = Read();
            var status = RestorationStatus.Evaluate(Goal("3"), snapshot, m_assets, app.CanEnterDistrict);
            Assert.That(status.Stock.Single().Met, Is.True);
            Assert.That(status.DeliveryAvailable, Is.False);
            Assert.That(status.Delivery.Single(d => d.Resource == R.Food).Current, Is.EqualTo(50));
            Assert.That(status.Delivery.Single(d => d.Resource == R.Water).Current, Is.EqualTo(59));
            Assert.That(app.UserResources.GetGameResourceValue(R.Food), Is.EqualTo(50));
            Assert.That(snapshot.Restoration.Produced, Is.Empty);
        }

        [Test]
        public void RestorationGateNeedsTheCorrectSiteAndAcceptsAnOccupiedPlot()
        {
            var app = StartSession();
            var city = Read();
            var gate = Goal("5").Territory.Single();
            int index = city.PlaceHolders.FindIndex(p => p.Id == gate.PlotId);
            var plot = city.PlaceHolders[index];
            void SetPlot(DistrictName district, PlaceHolderStatus status) =>
                city.PlaceHolders[index] = new PlaceHolderSaveModel(district, plot.Id, plot.BuildingTemplateId,
                    plot.PlaceHolderType, status);
            bool IsOpen() => RestorationStatus.Evaluate(Goal("5"), city, m_assets, app.CanEnterDistrict)
                .Territory.Single().Met;

            Assert.That(IsOpen(), Is.False);
            SetPlot(DistrictName.CityCore, PlaceHolderStatus.Unlocked);
            Assert.That(IsOpen(), Is.False);
            SetPlot(DistrictName.Ironworks, PlaceHolderStatus.Unlocked);
            Assert.That(IsOpen(), Is.True);
            SetPlot(DistrictName.Ironworks, PlaceHolderStatus.Occupied);
            Assert.That(IsOpen(), Is.True);
            var district = RestorationStatus.Evaluate(Goal("7"), city, m_assets, app.CanEnterDistrict);
            Assert.That(district.Territory.Single(t => t.Check == TerritoryCheck.DistrictAccess).Met, Is.False);
            Assert.That(district.Territory.Single(t => t.District == DistrictName.CityCore).Met, Is.False);
        }

        [Test]
        public void RestorationGrantsAndExtraBuildingsCannotReplaceLifetimeOutput()
        {
            Assert.That(new UserDataLoader(m_path).Save(PopulatedCheckpoint()), Is.True);
            var app = StartSession();
            Assert.That(app.Restoration.ObjectiveId, Is.EqualTo("6"));
            app.UserResources.SetGameResource(R.Parts, 1200);
            app.UserResources.SetGameResource(R.Food, 800);
            app.UserResources.SetGameResource(R.Scrap, 100);
            Build(app, BuildingType.Warehouse);
            Advance(3);
            Build(app, BuildingType.Warehouse);
            Assert.That(app.Restoration.Buildings.Single().QualifyingCount, Is.EqualTo(1));
            Advance(3);
            Assert.That(app.Restoration.Buildings.Single().Met, Is.True);
            Assert.That(app.Restoration.DeliveryAvailable, Is.True);
            Assert.That(app.Restoration.Produced.Single().Current, Is.EqualTo(400.125));
            Assert.That(app.Restoration.IsReady, Is.False);
            Assert.That(app.UserResources.GetGameResourceValue(R.Parts), Is.EqualTo(1200));
        }

        [Test]
        public void RestorationForecastsAndFullStorageNeverAddOutput()
        {
            var app = StartSession();
            var id = Build(app, BuildingType.EnergyFarm);
            Advance(3);
            for (int i = 0; i < 5; i++)
            {
                app.GetBuildingCondition(id);
                app.GetResourceBalance();
                app.GetBuildingStatuses();
                app.GetResourceInfoContext(R.Energy);
            }
            app.SaveTutorial(app.Tutorial);
            Assert.That(Output(Read(), R.Energy), Is.Zero);
            var capacity = app.GetResourceBalance().Single(r => r.Type == R.Energy).Capacity;
            app.UserResources.SetGameResource(R.Energy, capacity - 0.125f);
            Advance(4);
            app.SaveTutorial(app.Tutorial);
            Assert.That(Output(Read(), R.Energy), Is.EqualTo(0.125));
            Assert.That(app.UserResources.TrySpend(new[] { (R.Energy, 1f) }), Is.True);
            Advance(1);
            app.SaveTutorial(app.Tutorial);
            Assert.That(Output(Read(), R.Energy), Is.EqualTo(1.125));
        }

        [Test]
        public void RestorationCountsGrossProductionBeforeDownstreamConsumption()
        {
            var app = StartSession();
            Build(app, BuildingType.EnergyFarm);
            Build(app, BuildingType.ScrapYard);
            Advance(3);
            double expected = app.GetResourceBalance().Single(r => r.Type == R.Energy).Production / 60d;
            Advance(1);
            app.SaveTutorial(app.Tutorial);
            var save = Read();
            Assert.That(Output(save, R.Energy), Is.EqualTo(expected).Within(0.00001));
            Assert.That(Output(save, R.Energy), Is.GreaterThan(app.UserResources.GetGameResourceValue(R.Energy)));
            Assert.That(Output(save, R.Scrap), Is.Positive);
        }

        [Test]
        public void RestorationOnlineOfflineAndReloadAgreeAcrossAJobDeadline()
        {
            var app = StartSession();
            Build(app, BuildingType.EnergyFarm);
            Build(app, BuildingType.ScrapYard);
            var start = Read();
            Advance(15);
            app.OnApplicationQuit();
            var online = Read();
            m_path = Path.Combine(m_folder, "away", "SaveModel.json");
            Assert.That(new UserDataLoader(m_path).Save(start), Is.True);
            var restored = StartSession();
            var offline = Read();
            foreach (var type in new[] { R.Energy, R.Scrap })
            {
                Assert.That(Output(offline, type), Is.Positive);
                Assert.That(Output(offline, type), Is.EqualTo(Output(online, type)));
            }
            restored.SetPaused(true);
            restored.SetFocus(false);
            restored.SetFocus(true);
            restored.SetPaused(false);
            restored.SetPaused(false);
            StartSession();
            Assert.That(Output(Read(), R.Energy), Is.EqualTo(Output(offline, R.Energy)));
        }

        [Test]
        public void RestorationOverlappingOfflineIntervalsOnlyProcessNewSeconds()
        {
            var app = StartSession();
            Build(app, BuildingType.EnergyFarm);
            Advance(3);
            var city = new UserData(m_assets, Read(), m_balance);
            var processor = new UserDataProcessor();
            processor.Init(m_assets, city);
            long start = m_now * 1000;
            Assert.That(processor.SimulateOffline(start, start + 2000, null).Time, Is.EqualTo(2));
            double first = city.Restoration.Produced.Single().Amount;
            Assert.That(processor.SimulateOffline(start, start + 2000, null).Time, Is.Zero);
            Assert.That(city.Restoration.Produced.Single().Amount, Is.EqualTo(first));
            Assert.That(processor.SimulateOffline(start + 1000, start + 3000, null).Time, Is.EqualTo(1));
            Assert.That(city.Restoration.Produced.Single().Amount, Is.EqualTo(first * 1.5).Within(0.00001));
        }

        [Test]
        public void RestorationMigrationCountsOnlyOutputAfterTheFirstCheckpoint()
        {
            var app = StartSession();
            Build(app, BuildingType.EnergyFarm);
            Advance(3);
            app.OnApplicationQuit();
            WriteSchemaSix();
            m_now += 30;
            app = StartSession();
            Assert.That(Output(Read(), R.Energy), Is.Zero);
            Assert.That(app.UserResources.TrySpend(new[] { (R.Energy, 1f) }), Is.True);
            Advance(1);
            app.SaveTutorial(app.Tutorial);
            Assert.That(Output(Read(), R.Energy), Is.EqualTo(1d));
            Assert.That(Read().Restoration.TrackingStartedAtUtcMs, Is.EqualTo(1033000));
        }

        [Test]
        public void RestorationCannotHarvestTheTailOfACappedAbsence()
        {
            var app = StartSession();
            Build(app, BuildingType.EnergyFarm);
            Advance(3);
            var city = new UserData(m_assets, Read(), m_balance);
            var processor = new UserDataProcessor();
            processor.Init(m_assets, city);
            long start = m_now * 1000;
            long cap = UserDataProcessor.OfflineLimitSeconds * 1000L;
            var absence = processor.SimulateOffline(start, start + cap + 60000, null);
            Assert.That(absence.Time, Is.EqualTo(UserDataProcessor.OfflineLimitSeconds));
            double before = city.Restoration.Produced.Single().Amount;
            Assert.That(city.UserResources.TrySpend(new[] { (R.Energy, 1f) }), Is.True);
            Assert.That(processor.SimulateOffline(start + cap, start + cap + 60000, null).Time, Is.Zero);
            Assert.That(city.Restoration.Produced.Single().Amount, Is.EqualTo(before));
        }

        [Test]
        public void RestorationUnknownOrFinishedObjectivesNeverRestartTheCampaign()
        {
            var catalog = RestorationCatalog.Load();
            var progress = PopulatedCheckpoint().Restoration;
            progress.CurrentObjectiveId = "missing";
            Assert.That(catalog.Current(progress), Is.Null);
            progress.CurrentObjectiveId = "9";
            Assert.That(catalog.Current(progress), Is.Null);
            progress.CurrentObjectiveId = null;
            progress.Completed = catalog.Objectives.Select(o => new RestorationCompletion { ObjectiveId = o.Id }).ToList();
            Assert.That(catalog.Current(progress), Is.Null);
        }
    }
}

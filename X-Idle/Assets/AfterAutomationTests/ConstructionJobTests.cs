using System;
using System.Linq;
using Data.ContentLibrary;
using Data.ContentLibrary.Templates;
using Data.Enum;
using Data.Model;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class ConstructionJobTests
    {
        private ConstructionBalanceTemplate m_balance;
        private AssetLibrary m_assets;

        [SetUp]
        public void LoadGameData()
        {
            m_balance = Resources.Load<ConstructionBalanceTemplate>("ConstructionBalance");
            m_assets = Resources.Load<AssetLibrary>("AssetLibrary");
            Assert.That(m_balance, Is.Not.Null);
            Assert.That(m_assets, Is.Not.Null);
        }

        [TestCase(BuildingType.EnergyFarm, 15)]
        [TestCase(BuildingType.ScrapYard, 10)]
        [TestCase(BuildingType.Warehouse, 60)]
        [TestCase(BuildingType.WaterExtractor, 30)]
        [TestCase(BuildingType.Greenhouse, 45)]
        [TestCase(BuildingType.Workshop, 120)]
        [TestCase(BuildingType.RadioTower, 300)]
        public void BuildAndUpgradeTablesCoverEachStandardBuilding(BuildingType type, int duration)
        {
            Assert.That(m_balance.TryGetBuildSeconds(type, out int seconds), Is.True);
            Assert.That(seconds, Is.EqualTo(duration));
            CheckLevels(type, 5, 10, 20, 45, 90, 180, 300, 600, 900, 1500, 2400, 3600, 5400, 7200,
                10800, 14400, 21600, 28800, 43200);
        }

        private void CheckLevels(BuildingType type, params int[] expected)
        {
            Assert.That(m_balance.TryGetUpgradeSeconds(type, 1, out _), Is.False);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.That(m_balance.TryGetUpgradeSeconds(type, i + 2, out int seconds), Is.True);
                Assert.That(seconds, Is.EqualTo(expected[i]), $"Target level {i + 2}");
            }
            Assert.That(m_balance.TryGetUpgradeSeconds(type, expected.Length + 2, out _), Is.False);
        }

        [Test]
        public void StartingCapacityAndHeadquartersUseTheirOwnRules()
        {
            Assert.That(m_balance.CrewCount, Is.EqualTo(1));
            Assert.That(m_balance.QueueCapacity, Is.Zero);
            Assert.That(m_balance.TryGetBuildSeconds(BuildingType.MainBuilding, out _), Is.False);
            Assert.That(m_balance.TryGetBuildSeconds(BuildingType.DestroyedBuilding, out _), Is.False);
            Assert.That(m_balance.TryGetUpgradeSeconds(BuildingType.DestroyedBuilding, 2, out _), Is.False);
            CheckLevels(BuildingType.MainBuilding, 30, 300, 3600, 21600);
        }

        [Test]
        public void ClearanceRequiresActualRubbleInEachDistrict()
        {
            var city = UserData.CreateFresh(m_assets);
            var plots = city.UserPlaceHolderData.PlaceHolderDataMap.Values;
            var inner = plots.Single(p => p.DistrictOwner == DistrictName.CityCore &&
                                          p.PlaceHolderType == PlaceHolderType.InnerRingB);
            var gate = plots.Single(p => p.DistrictOwner == DistrictName.Ironworks &&
                                         p.PlaceHolderType == PlaceHolderType.IronworksDataGate);
            Assert.That(m_balance.TryGetClearSeconds(inner, out int small), Is.True);
            Assert.That(small, Is.EqualTo(15));
            Assert.That(m_balance.TryGetClearSeconds(gate, out int industrial), Is.True);
            Assert.That(industrial, Is.EqualTo(600));
            Assert.Throws<ArgumentException>(() => ConstructionJob.QueueBuild(inner,
                m_assets.Buildings.First(t => t.BuildingContext.BuildingType == BuildingType.Warehouse), 100));
            var clear = ConstructionJob.QueueClear(gate, 100);
            Assert.That(clear.Kind, Is.EqualTo(ConstructionJobKind.ClearRubble));
            Assert.That(clear.PlotId, Is.EqualTo(gate.Id));
            Assert.That(clear.DistrictOwner, Is.EqualTo(DistrictName.Ironworks));
            Assert.That(clear.BuildingTemplateId, Is.Null);

            var locked = new PlaceholderModel(gate.Id, gate.DistrictOwner, gate.TemplateId,
                PlaceHolderStatus.Locked, gate.PlaceHolderType);
            Assert.That(m_balance.TryGetClearSeconds(locked, out _), Is.False);
            Assert.Throws<ArgumentException>(() => ConstructionJob.QueueClear(locked, 100));
        }

        [TestCase(PlaceHolderType.MiddleRing, 60)]
        [TestCase(PlaceHolderType.OuterRingA, 180)]
        [TestCase(PlaceHolderType.OuterRingB, 180)]
        [TestCase(PlaceHolderType.Ruins, 600)]
        public void ClearanceUsesTheConfiguredPlotType(PlaceHolderType type, int expected)
        {
            var plot = new PlaceholderModel("plot", DistrictName.CityCore, "empty", PlaceHolderStatus.Blocked, type);
            Assert.That(m_balance.TryGetClearSeconds(plot, out int seconds), Is.True);
            Assert.That(seconds, Is.EqualTo(expected));
        }

        [Test]
        public void FastTimersOverrideOnlyValidJobsAndLeaveTheAssetUntouched()
        {
            var copy = Object.Instantiate(m_balance);
            try
            {
                using var settings = new SerializedObject(copy);
                settings.FindProperty("m_fastTimers").boolValue = true;
                settings.FindProperty("m_crewCount").intValue = 3;
                settings.FindProperty("m_queueCapacity").intValue = 2;
                settings.ApplyModifiedPropertiesWithoutUndo();
                var rubble = new PlaceholderModel("plot", DistrictName.CityCore, "empty",
                    PlaceHolderStatus.Locked, PlaceHolderType.MiddleRing);
                Assert.That(copy.CrewCount, Is.EqualTo(3));
                Assert.That(copy.QueueCapacity, Is.EqualTo(2));
                Assert.That(copy.TryGetBuildSeconds(BuildingType.Workshop, out int build), Is.True);
                Assert.That(copy.TryGetUpgradeSeconds(BuildingType.MainBuilding, 5, out int upgrade), Is.True);
                Assert.That(copy.TryGetClearSeconds(rubble, out int clear), Is.True);
                Assert.That(new[] { build, upgrade, clear }, Is.All.EqualTo(3));
                Assert.That(copy.TryGetUpgradeSeconds(BuildingType.MainBuilding, 6, out _), Is.False);
                Assert.That(m_balance.TryGetClearSeconds(rubble, out int normal), Is.True);
                Assert.That(normal, Is.EqualTo(60));
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }

        private ConstructionJob NewBuild()
        {
            var plot = new PlaceholderModel("plot", DistrictName.CityCore, "empty",
                PlaceHolderStatus.Unlocked, PlaceHolderType.InnerRingA);
            Assert.That(m_assets.TryGetBuildingTemplateByType(BuildingType.Warehouse, out var template), Is.True);
            return ConstructionJob.QueueBuild(plot, template, 1000);
        }

        [Test]
        public void InsufficientFundsLeaveJobQueuedAndRetryChargesOnlyOnce()
        {
            var job = NewBuild();
            var wallet = new UserResources();
            var costs = new[] { (GameResourceType.Scrap, 10f), (GameResourceType.Parts, 1f) };
            wallet.SetGameResource(GameResourceType.Scrap, 30);
            Assert.That(job.TryStart(2000, 60, wallet, costs), Is.False);
            Assert.That(wallet.GetGameResourceValue(GameResourceType.Scrap), Is.EqualTo(30));
            Assert.That(job.State, Is.EqualTo(ConstructionJobState.Queued));
            Assert.That(job.PaymentSettled, Is.False);
            Assert.That(job.Progress(3000), Is.Zero);

            wallet.SetGameResource(GameResourceType.Parts, 2);
            Assert.That(job.TryStart(4000, 60, wallet, costs), Is.True);
            Assert.That(job.TryStart(5000, 3, wallet, costs), Is.False);
            Assert.That(job.TryCancel(), Is.False);
            Assert.That(wallet.GetGameResourceValue(GameResourceType.Scrap), Is.EqualTo(20));
            Assert.That(wallet.GetGameResourceValue(GameResourceType.Parts), Is.EqualTo(1));
            Assert.That(job.PaymentSettled, Is.True);
            Assert.That(job.QueuedAtUtcMs, Is.EqualTo(1000));
            Assert.That(job.StartedAtUtcMs, Is.EqualTo(4000));
            Assert.That(job.CompletesAtUtcMs, Is.EqualTo(64000));
        }

        [Test]
        public void UpgradeTracksTheExistingLevelAndCompletesOnceEvenAfterALongAbsence()
        {
            Assert.That(m_assets.TryGetBuildingTemplateByType(BuildingType.Warehouse, out var template), Is.True);
            var building = new BuildingModel("plot", DistrictName.CityCore, template, 19);
            var job = ConstructionJob.QueueUpgrade(building, 1000);
            Assert.That(job.CurrentLevel, Is.EqualTo(19));
            Assert.That(job.TargetLevel, Is.EqualTo(20));
            Assert.That(job.BuildingTemplateId, Is.EqualTo(template.Id));
            Assert.That(job.TryStart(2000, 43200, new UserResources(), Array.Empty<(GameResourceType, float)>()),
                Is.True);
            Assert.That(job.DurationMs, Is.EqualTo(43200000));
            Assert.That(job.Progress(-1), Is.Zero);
            Assert.That(job.Progress(21602000), Is.EqualTo(0.5));
            Assert.That(job.RemainingMs(43201999), Is.EqualTo(1));
            Assert.That(job.TryComplete(43201999), Is.False);
            Assert.That(job.Progress(50000000), Is.EqualTo(1));
            Assert.That(job.State, Is.EqualTo(ConstructionJobState.Active));
            Assert.That(job.TryComplete(43202000), Is.True);
            Assert.That(job.TryComplete(50000000), Is.False);
            Assert.That(job.State, Is.EqualTo(ConstructionJobState.Completed));
            Assert.That(job.Progress(0), Is.EqualTo(1));
            building.SetLevel(20);
            Assert.Throws<ArgumentException>(() => ConstructionJob.QueueUpgrade(building, 50000000));
        }

        [Test]
        public void InvalidStartsAndCancelledJobsNeverSpendResources()
        {
            var job = NewBuild();
            var costs = new[] { (GameResourceType.Scrap, 1f) };
            var wallet = new UserResources();
            wallet.SetGameResource(GameResourceType.Scrap, 10);
            Assert.That(job.JobId, Is.Not.Empty.And.Not.EqualTo(NewBuild().JobId));
            Assert.That(job.TryStart(999, 60, wallet, costs), Is.False);
            Assert.That(job.TryStart(1000, 0, wallet, costs), Is.False);
            Assert.That(job.TryStart(long.MaxValue, 60, wallet, costs), Is.False);
            Assert.That(job.TryStart(1000, 60, wallet, null), Is.False);
            Assert.That(job.TryCancel(), Is.True);
            Assert.That(job.TryCancel(), Is.False);
            Assert.That(job.TryStart(1000, 60, wallet, costs), Is.False);
            Assert.That(job.TryComplete(61000), Is.False);
            Assert.That(job.State, Is.EqualTo(ConstructionJobState.Cancelled));
            Assert.That(job.PaymentSettled, Is.False);
            Assert.That(wallet.GetGameResourceValue(GameResourceType.Scrap), Is.EqualTo(10));
        }
    }
}

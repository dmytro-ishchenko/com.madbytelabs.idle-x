using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Data.ContentLibrary;
using Data.ContentLibrary.Templates;
using Data.ContentLibrary.Templates.Placeholder;
using Data.Enum;
using Data.Events;
using Data.Factory;
using Data.Loader;
using Data.Model;
using Data.Persistent;
using Data.Processor;
using Data.Utility;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class EconomyCorrectnessTests
    {
        private AssetLibrary m_assets;
        private BuildingFactory m_factory;

        [SetUp]
        public void SetUp()
        {
            m_assets = Resources.Load<AssetLibrary>("AssetLibrary");
            Assert.That(m_assets, Is.Not.Null);
            m_factory = new BuildingFactory(m_assets);
        }

        [Test]
        public void BuildingDirectoryIncludesHeadquartersAndStorageButSkipsEmptyPlots()
        {
            var fresh = UserData.CreateFresh(m_assets);
            var initial = fresh.UserBuildingsData.GetBuiltGroups(fresh.UserPlaceHolderData.PlaceHolderDataMap);
            Assert.That(initial.Single().Key, Is.EqualTo(BuildingType.MainBuilding));

            var buildings = new UserBuildingsData();
            var plots = new Dictionary<string, PlaceholderModel>();
            void Add(string id, DistrictName district, BuildingType type, int level, PlaceHolderStatus status)
            {
                var template = Template(type);
                buildings.AddStartBuildingModel(id, new BuildingModel(id, district, template, level));
                plots.Add(id, new PlaceholderModel(id, district, template.Id, status, default));
            }

            Add("iron", DistrictName.Ironworks, BuildingType.Warehouse, 4, PlaceHolderStatus.Occupied);
            Add("east", DistrictName.CityCore, BuildingType.Warehouse, 1, PlaceHolderStatus.Occupied);
            Add("west", DistrictName.CityCore, BuildingType.Warehouse, 3, PlaceHolderStatus.Occupied);
            Add("idle", DistrictName.CityCore, BuildingType.Workshop, 1, PlaceHolderStatus.Occupied);
            Add("vacant", DistrictName.CityCore, BuildingType.DestroyedBuilding, 1, PlaceHolderStatus.Unlocked);
            Add("locked", DistrictName.Ironworks, BuildingType.Workshop, 1, PlaceHolderStatus.Locked);

            var groups = buildings.GetBuiltGroups(plots);
            Assert.That(groups.Select(group => group.Key),
                Is.EqualTo(new[] { BuildingType.Warehouse, BuildingType.Workshop }));
            Assert.That(groups[0].Select(building => building.Id), Is.EqualTo(new[] { "west", "east", "iron" }));
            Assert.That(groups[1].Single().Id, Is.EqualTo("idle"));
        }

        [Test]
        public void FreshCityStartsWithOnlyHeadquartersAndCanProgressWithoutGrants()
        {
            var user = UserData.CreateFresh(m_assets);
            var ownedBuildings = user.UserBuildingsData.BuildingsMap.Values.Where(building =>
                building.Template.BuildingContext.BuildingType != BuildingType.DestroyedBuilding).ToArray();
            Assert.That(ownedBuildings, Has.Length.EqualTo(1));
            Assert.That(ownedBuildings[0].DistrictOwner, Is.EqualTo(DistrictName.CityCore));
            Assert.That(ownedBuildings[0].Template.BuildingContext.BuildingType, Is.EqualTo(BuildingType.MainBuilding));
            Assert.That(ownedBuildings[0].Level, Is.EqualTo(1));

            var save = user.ToSave(1);
            Assert.That(save.PlaceHolders.Count(plot => plot.PlaceHolderStatus == PlaceHolderStatus.Occupied),
                Is.EqualTo(1));
            user = new UserData(m_assets, save);
            BuildStarterProducers(user);

            var processor = ProcessorFor(user);
            var open = user.UserPlaceHolderData.PlaceHolderDataMap.Values.Where(plot =>
                plot.DistrictOwner == DistrictName.CityCore && plot.Status == PlaceHolderStatus.Unlocked).ToArray();
            var locked = user.UserPlaceHolderData.PlaceHolderDataMap.Values.Single(plot =>
                plot.DistrictOwner == DistrictName.CityCore && plot.PlaceHolderType == PlaceHolderType.InnerRingB);
            var requirements = Resources.Load<PlaceholderMapTemplate>("PlaceholderMap");
            var warehouse = Template(BuildingType.Warehouse);
            var cost = warehouse.BuildingContext.CreateCost.CostModels.Single().Cost;
            var create = Request(open[0].Id, warehouse, BuildingActionType.CreateBuildingRequest);
            var hq = user.UserBuildingsData.BuildingsMap.Values.Single(building =>
                building.DistrictOwner == DistrictName.CityCore &&
                building.Template.BuildingContext.BuildingType == BuildingType.MainBuilding);

            Assert.That(Stock(user, GameResourceType.Scrap), Is.Zero);
            Assert.That(Stock(user, GameResourceType.Energy), Is.Zero);
            Assert.That(m_factory.TryCreateBuilding(DistrictName.CityCore, user, create, out _), Is.False);
            Assert.That(user.UserPlaceHolderData.PlaceHolderDataMap[open[0].Id].Status,
                Is.EqualTo(PlaceHolderStatus.Unlocked));
            Assert.That(DataUtility.TryUnlockPlaceHolder(locked.Id, requirements, user), Is.False);

            AdvanceChecked(user, processor, 80);
            var prePurchase = Stock(user, GameResourceType.Scrap);
            Assert.That(prePurchase, Is.GreaterThanOrEqualTo(cost));
            Assert.That(m_factory.TryCreateBuilding(DistrictName.CityCore, user, create, out var depot), Is.True);
            user.UserBuildingsData.CompleteDue(long.MaxValue);
            Assert.That(Stock(user, GameResourceType.Scrap), Is.EqualTo(prePurchase - cost).Within(0.001));
            Assert.That(m_factory.TryCreateBuilding(DistrictName.CityCore, user, create, out _), Is.False);
            Assert.That(Stock(user, GameResourceType.Scrap), Is.EqualTo(prePurchase - cost).Within(0.001));

            var scrapYard = user.UserBuildingsData.BuildingsMap.Values.Single(item =>
                item.Template.BuildingContext.BuildingType == BuildingType.ScrapYard);
            AdvanceChecked(user, processor, 44);
            Upgrade(user, scrapYard);
            AdvanceChecked(user, processor, 252);
            Upgrade(user, hq);
            Assert.That(hq.Level, Is.EqualTo(2));

            AdvanceChecked(user, processor, 73);
            Construct(user, DistrictName.CityCore, open[1].Id, BuildingType.WaterExtractor);
            AdvanceChecked(user, processor, 94);
            Construct(user, DistrictName.CityCore, open[2].Id, BuildingType.Greenhouse);
            AdvanceChecked(user, processor, 96);
            Upgrade(user, depot);
            AdvanceChecked(user, processor, 481);
            Upgrade(user, hq);
            Assert.That(hq.Level, Is.EqualTo(3));

            AdvanceChecked(user, processor, 160);
            Construct(user, DistrictName.CityCore, open[3].Id, BuildingType.Workshop);
            AdvanceChecked(user, processor, 394);
            var scrap = Stock(user, GameResourceType.Scrap);
            var parts = Stock(user, GameResourceType.Parts);
            Assert.That(DataUtility.TryUnlockPlaceHolder(locked.Id, requirements, user), Is.True);
            Assert.That(DataUtility.TryUnlockPlaceHolder(locked.Id, requirements, user), Is.False);
            Assert.That(Stock(user, GameResourceType.Scrap), Is.EqualTo(scrap - 150).Within(0.001));
            Assert.That(Stock(user, GameResourceType.Parts), Is.EqualTo(parts - 10).Within(0.001));

            var ironworks = user.UserPlaceHolderData.PlaceHolderDataMap.Values.Where(plot =>
                plot.DistrictOwner == DistrictName.Ironworks && plot.Status == PlaceHolderStatus.Unlocked).ToArray();
            AdvanceChecked(user, processor, 66);
            Construct(user, DistrictName.Ironworks, ironworks[0].Id, BuildingType.Warehouse);
            AdvanceChecked(user, processor, 92);
            Construct(user, DistrictName.Ironworks, ironworks[1].Id, BuildingType.WaterExtractor);
            AdvanceChecked(user, processor, 806);
            Upgrade(user, hq);
            AdvanceChecked(user, processor, 299);
            Construct(user, DistrictName.Ironworks, ironworks[2].Id, BuildingType.RadioTower);

            var dataGate = user.UserPlaceHolderData.PlaceHolderDataMap.Values.Single(plot =>
                plot.DistrictOwner == DistrictName.Ironworks && plot.PlaceHolderType == PlaceHolderType.IronworksDataGate);
            Assert.That(DataUtility.TryUnlockPlaceHolder(dataGate.Id, requirements, user), Is.False);
            AdvanceChecked(user, processor, 373);
            var data = Stock(user, GameResourceType.Data);
            Assert.That(DataUtility.TryUnlockPlaceHolder(dataGate.Id, requirements, user), Is.True);
            Assert.That(Stock(user, GameResourceType.Data), Is.EqualTo(data - 10).Within(0.001));
            Assert.That(DataUtility.TryUnlockPlaceHolder(dataGate.Id, requirements, user), Is.False);

            AdvanceChecked(user, processor, 290);
            var reloaded = new UserData(m_assets, user.ToSave(3601));
            Assert.That(reloaded.UserResources.Resources, Is.EquivalentTo(user.UserResources.Resources));
            Assert.That(reloaded.UserPlaceHolderData.PlaceHolderDataMap[dataGate.Id].Status, Is.EqualTo(PlaceHolderStatus.Unlocked));
            processor.Advance(300);
            Assert.That(ProcessorFor(reloaded).UpdateAccordingCurrentTime(3601, 3901).Time, Is.EqualTo(300));
            Assert.That(reloaded.UserResources.Resources, Is.EquivalentTo(user.UserResources.Resources));
            TestContext.WriteLine("Candidate 02 route reached HQ4, two cleared plots and all six stored resources at 60 minutes.");
        }

        [TestCase(0)]
        [TestCase(25)]
        public void ScrapCoverageIsIndependentOfOutputStock(float scrap)
        {
            var user = UserData.CreateFresh(m_assets);
            BuildStarterProducers(user);
            user.UserResources.SetGameResource(GameResourceType.Scrap, scrap);
            ProcessorFor(user).Advance(1);
            Assert.That(Stock(user, GameResourceType.Scrap) - scrap, Is.EqualTo(0.315f).Within(0.001f));
        }

        [Test]
        public void ResourceInfoRatesIncludeProducersAndConsumersAcrossDistricts()
        {
            var headquarters = new BuildingModel("hq", DistrictName.CityCore, Template(BuildingType.MainBuilding), 2);
            var cityScrap = new BuildingModel("city-scrap", DistrictName.CityCore, Template(BuildingType.ScrapYard), 1);
            var ironworksScrap = new BuildingModel("ironworks-scrap", DistrictName.Ironworks, Template(BuildingType.ScrapYard), 3);
            var workshop = new BuildingModel("workshop", DistrictName.Ironworks, Template(BuildingType.Workshop), 1);
            var user = new UserData(new UserPlaceHolderData(), new List<BuildingModel>
            {
                headquarters, cityScrap, ironworksScrap, workshop
            });
            var processor = ProcessorFor(user);

            float expectedProduction = 60 * (DataUtility.GetProductionAmount(headquarters, cityScrap) +
                DataUtility.GetProductionAmount(headquarters, ironworksScrap));
            var scrap = processor.GetResourceRates(GameResourceType.Scrap);
            Assert.That(scrap.Production, Is.EqualTo(expectedProduction).Within(0.001f));
            Assert.That(processor.GetResourceRates(GameResourceType.Energy).Use, Is.Positive);
            Assert.That(processor.GetResourceRates(GameResourceType.Water).Production, Is.Zero);
            Assert.That(Stock(user, GameResourceType.Scrap), Is.Zero);

            ironworksScrap.SetLevel(4);
            Assert.That(processor.GetResourceRates(GameResourceType.Scrap).Production,
                Is.GreaterThan(scrap.Production));
        }

        [Test]
        public void BalanceIncludesSameTickSupplyFromBothDistrictsWithoutChangingStocks()
        {
            var yard = UnityEngine.Object.Instantiate(Template(BuildingType.ScrapYard));
            var workshop = UnityEngine.Object.Instantiate(Template(BuildingType.Workshop));
            try
            {
                var source = new SerializedObject(yard);
                source.FindProperty("m_buildingContext.m_resourcesUse").arraySize = 0;
                source.FindProperty("m_buildingContext.m_buildingProduction.m_amount").floatValue = 1;
                source.ApplyModifiedPropertiesWithoutUndo();

                var sink = new SerializedObject(workshop);
                var inputs = sink.FindProperty("m_buildingContext.m_resourcesUse");
                inputs.arraySize = 1;
                var input = inputs.GetArrayElementAtIndex(0);
                Assert.That(m_assets.TryGetGameResource(GameResourceType.Scrap, out var scrap), Is.True);
                input.FindPropertyRelative("m_gameResource").objectReferenceValue = scrap;
                input.FindPropertyRelative("m_amount").floatValue = 4;
                sink.ApplyModifiedPropertiesWithoutUndo();

                var user = new UserData(new UserPlaceHolderData(), new List<BuildingModel>
                {
                    new BuildingModel("hq", DistrictName.CityCore, Template(BuildingType.MainBuilding), 1),
                    new BuildingModel("city", DistrictName.CityCore, yard, 1),
                    new BuildingModel("iron", DistrictName.Ironworks, yard, 1),
                    new BuildingModel("sink", DistrictName.Ironworks, workshop, 1)
                });
                var processor = ProcessorFor(user);
                var rows = processor.GetResourceBalance().ToDictionary(row => row.Type);
                var supply = rows[GameResourceType.Scrap];
                var statuses = processor.GetBuildingStatuses();
                Assert.That(statuses["city"], Is.EqualTo(BuildingStatus.Working));
                Assert.That(statuses["iron"], Is.EqualTo(BuildingStatus.Working));
                Assert.That(statuses["sink"], Is.EqualTo(BuildingStatus.Limited));
                Assert.That(supply.Output.Entries.Select(entry => entry.Building.Id), Is.EquivalentTo(new[] { "city", "iron" }));
                Assert.That(supply.Input.Entries.Single().Building.Id, Is.EqualTo("sink"));
                Assert.That(supply.Production, Is.Positive);
                Assert.That(supply.Output.Target, Is.EqualTo(supply.Production));
                Assert.That(supply.Output.Entries.All(entry => entry.Limit == RateLimit.None), Is.True);
                Assert.That(supply.Input.Target, Is.GreaterThan(supply.Consumption));
                Assert.That(supply.Net, Is.Zero.Within(0.001f));
                Assert.That(rows[GameResourceType.Parts].Net, Is.Positive);
                Assert.That(Stock(user, GameResourceType.Parts), Is.Zero);
                processor.Advance(1);
                Assert.That(Stock(user, GameResourceType.Parts) * 60,
                    Is.EqualTo(rows[GameResourceType.Parts].Net).Within(0.001f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(yard);
                UnityEngine.Object.DestroyImmediate(workshop);
            }
        }

        [TestCase(BuildingType.WaterExtractor, GameResourceType.Energy, GameResourceType.Water, 0.25f)]
        [TestCase(BuildingType.Greenhouse, GameResourceType.Energy, GameResourceType.Food, 0.18f)]
        [TestCase(BuildingType.Greenhouse, GameResourceType.Water, GameResourceType.Food, 0.18f)]
        [TestCase(BuildingType.Workshop, GameResourceType.Energy, GameResourceType.Parts, 0.12f)]
        [TestCase(BuildingType.Workshop, GameResourceType.Scrap, GameResourceType.Parts, 0.12f)]
        public void ActiveRecipeScalesStopsAndRestarts(BuildingType type, GameResourceType limiting,
            GameResourceType output, float baseAmount)
        {
            var building = new BuildingModel("producer", DistrictName.Ironworks, Template(type), 1);
            var user = new UserData(new UserPlaceHolderData(), new List<BuildingModel>
            {
                new BuildingModel("hq", DistrictName.CityCore, Template(BuildingType.MainBuilding), 4),
                building
            });
            var processor = ProcessorFor(user);
            var inputs = building.Template.BuildingContext.ResourcesUse
                .ToDictionary(input => input.GameResource.GameResourceType, input => input.Amount);
            Assert.That(inputs.ContainsKey(limiting), Is.True);
            foreach (var input in inputs)
                user.UserResources.SetGameResource(input.Key, input.Value * (input.Key == limiting ? 0.5f : 2f));

            processor.Advance(1);
            Assert.That(Stock(user, output), Is.EqualTo(baseAmount * 1.2f * 0.5f).Within(0.00001f));
            foreach (var input in inputs)
                Assert.That(Stock(user, input.Key), Is.EqualTo(input.Key == limiting ? 0f : input.Value * 1.5f)
                    .Within(0.00001f));

            var stopped = user.UserResources.Resources.ToDictionary(pair => pair.Key, pair => pair.Value);
            processor.Advance(1);
            foreach (var pair in stopped)
                Assert.That(Stock(user, pair.Key), Is.EqualTo(pair.Value));

            user.UserResources.SetGameResource(limiting, inputs[limiting]);
            processor.Advance(1);
            Assert.That(Stock(user, output), Is.EqualTo(baseAmount * 1.2f * 1.5f).Within(0.00001f));
            foreach (var input in inputs)
                Assert.That(Stock(user, input.Key), Is.EqualTo(input.Key == limiting ? 0f : input.Value * 0.5f)
                    .Within(0.00001f));
        }

        [Test]
        public void RadioTowerScalesDataAndBothInputsByFivePercentPerLevel()
        {
            var tower = new BuildingModel("tower", DistrictName.Ironworks, Template(BuildingType.RadioTower), 1);
            var user = new UserData(new UserPlaceHolderData(), new List<BuildingModel>
            {
                new BuildingModel("hq", DistrictName.CityCore, Template(BuildingType.MainBuilding), 4),
                tower
            });
            var processor = ProcessorFor(user);
            Assert.That(tower.Template.BuildingContext.MaxLevel, Is.EqualTo(5));
            for (int level = 1; level <= 5; level++)
            {
                tower.SetLevel(level);
                user.UserResources.SetGameResource(GameResourceType.Data, 0);
                user.UserResources.SetGameResource(GameResourceType.Energy, 5);
                user.UserResources.SetGameResource(GameResourceType.Parts, 1);
                processor.Advance(1);
                float factor = Mathf.Pow(1.05f, level - 1);
                Assert.That(Stock(user, GameResourceType.Data), Is.EqualTo(0.12f * factor).Within(0.00001f));
                Assert.That(Stock(user, GameResourceType.Energy), Is.EqualTo(5 - factor).Within(0.00001f));
                Assert.That(Stock(user, GameResourceType.Parts), Is.EqualTo(1 - 0.04f * factor).Within(0.00001f));
            }
        }

        [Test]
        public void StarvedRecipeUsesTheSameFractionOfEveryInputAndStopsWhenFull()
        {
            var workshop = UnityEngine.Object.Instantiate(Template(BuildingType.Workshop));
            try
            {
                Assert.That(m_assets.TryGetGameResource(GameResourceType.Scrap, out var scrap), Is.True);
                var serialized = new SerializedObject(workshop);
                var inputs = serialized.FindProperty("m_buildingContext.m_resourcesUse");
                Assert.That(m_assets.TryGetGameResource(GameResourceType.Energy, out var energy), Is.True);
                inputs.arraySize = 2;
                var energyInput = inputs.GetArrayElementAtIndex(0);
                energyInput.FindPropertyRelative("m_gameResource").objectReferenceValue = energy;
                energyInput.FindPropertyRelative("m_amount").floatValue = 2;
                var scrapInput = inputs.GetArrayElementAtIndex(1);
                scrapInput.FindPropertyRelative("m_gameResource").objectReferenceValue = scrap;
                scrapInput.FindPropertyRelative("m_amount").floatValue = 4;
                serialized.FindProperty("m_buildingContext.m_buildingProduction.m_amount").floatValue = 1;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                var user = new UserData(new UserPlaceHolderData(), new List<BuildingModel>
                {
                    new BuildingModel("hq", DistrictName.CityCore, Template(BuildingType.MainBuilding), 1),
                    new BuildingModel("workshop", DistrictName.CityCore, workshop, 1)
                });
                user.UserResources.SetGameResource(GameResourceType.Energy, 10);
                user.UserResources.SetGameResource(GameResourceType.Scrap, 2);
                var processor = ProcessorFor(user);
                Assert.That(processor.GetBuildingEfficiency(user.UserBuildingsData.BuildingsMap["workshop"]),
                    Is.EqualTo(0.5f).Within(0.001f));
                Assert.That(Stock(user, GameResourceType.Scrap), Is.EqualTo(2));
                var balance = processor.GetResourceBalance().ToDictionary(row => row.Type);
                var parts = balance[GameResourceType.Parts];
                var scrapFlow = balance[GameResourceType.Scrap];
                Assert.That(parts.Net, Is.EqualTo(31.5f).Within(0.001f));
                var producer = parts.Output.Entries.Single();
                Assert.That(producer.Building.Id, Is.EqualTo("workshop"));
                Assert.That(producer.Limit, Is.EqualTo(RateLimit.Input));
                Assert.That(processor.GetBuildingCondition(producer.Building).Limit, Is.EqualTo(RateLimit.Input));
                Assert.That(parts.Output.Target, Is.EqualTo(63f).Within(0.001f));
                Assert.That(scrapFlow.Input.Entries.Single().Building, Is.SameAs(producer.Building));
                Assert.That(scrapFlow.Input.Target, Is.EqualTo(240f).Within(0.001f));
                Assert.That(scrapFlow.Net, Is.EqualTo(-120f).Within(0.001f));
                Assert.That(scrapFlow.Stored, Is.EqualTo(2));
                Assert.That(Stock(user, GameResourceType.Scrap), Is.EqualTo(2));
                Assert.That(Stock(user, GameResourceType.Parts), Is.Zero);
                var caps = processor.Advance(1);
                Assert.That(processor.GetResourceBalance().Single(row => row.Type == GameResourceType.Parts)
                    .Production, Is.Zero);
                Assert.That(Stock(user, GameResourceType.Parts), Is.EqualTo(0.525f).Within(0.001));
                Assert.That(Stock(user, GameResourceType.Energy), Is.EqualTo(9).Within(0.001));
                Assert.That(Stock(user, GameResourceType.Scrap), Is.Zero);
                processor.Advance(1);
                Assert.That(Stock(user, GameResourceType.Energy), Is.EqualTo(9));

                user.UserResources.SetGameResource(GameResourceType.Parts,
                    caps.Single(item => item.Resource.GameResourceType == GameResourceType.Parts).Capacity);
                user.UserResources.SetGameResource(GameResourceType.Scrap, 4);
                var full = processor.GetResourceBalance().Single(row => row.Type == GameResourceType.Parts);
                Assert.That(processor.GetBuildingStatuses()["workshop"], Is.EqualTo(BuildingStatus.StorageFull));
                Assert.That(full.Stored, Is.EqualTo(full.Capacity));
                Assert.That(full.Output.Entries.Single().Limit, Is.EqualTo(RateLimit.Storage));
                var condition = processor.GetBuildingCondition(producer.Building);
                Assert.That(condition.Limit, Is.EqualTo(RateLimit.Storage));
                Assert.That(condition.Efficiency, Is.Zero);
                Assert.That(full.Output.Target, Is.EqualTo(parts.Output.Target));
                var idleInput = processor.GetResourceBalance().Single(row => row.Type == GameResourceType.Scrap).Input;
                Assert.That(idleInput.Entries.Single().Limit, Is.EqualTo(RateLimit.Storage));
                Assert.That(idleInput.Actual, Is.Zero);
                Assert.That(idleInput.Target, Is.EqualTo(240f).Within(0.001f));
                Assert.That(full.Production, Is.Zero);
                processor.Advance(1);
                Assert.That(Stock(user, GameResourceType.Scrap), Is.EqualTo(4));
                Assert.That(Stock(user, GameResourceType.Energy), Is.EqualTo(9));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(workshop);
            }
        }

        [Test]
        public void OfflineAndForegroundUseTheSameTicksAndRollbackDoesNotSimulate()
        {
            var online = UserData.CreateFresh(m_assets);
            var offline = UserData.CreateFresh(m_assets);
            BuildStarterProducers(online);
            BuildStarterProducers(offline);
            var onlineProcessor = ProcessorFor(online);
            var offlineProcessor = ProcessorFor(offline);
            Assert.That(offlineProcessor.UpdateAccordingCurrentTime(3601, 3600).Time, Is.Zero);
            Assert.That(Stock(offline, GameResourceType.Scrap), Is.Zero);

            foreach (var _ in Enumerable.Range(0, 3600))
                onlineProcessor.Advance(1);
            Assert.That(offlineProcessor.UpdateAccordingCurrentTime(1, 3601).Time, Is.EqualTo(3600));
            Assert.That(offline.UserResources.Resources, Is.EquivalentTo(online.UserResources.Resources));
            Assert.That(offlineProcessor.UpdateAccordingCurrentTime(1, long.MaxValue).Time,
                Is.EqualTo(UserDataProcessor.OfflineLimitSeconds));
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void NonFiniteStockAndCostsCannotChangeBalances(float invalid)
        {
            Assert.That(DataUtility.ValueToString(invalid), Is.EqualTo("—"));
            var stocks = new UserResources();
            stocks.SetGameResource(GameResourceType.Scrap, 42);
            stocks.SetGameResource(GameResourceType.Scrap, invalid);
            stocks.SetGameResource(GameResourceType.Energy, invalid);
            Assert.That(stocks.TrySpend(new[] { (GameResourceType.Scrap, 1f), (GameResourceType.Energy, invalid) }),
                Is.False);
            Assert.That(stocks.Resources.Count, Is.EqualTo(1));
            Assert.That(stocks.GetGameResourceValue(GameResourceType.Scrap), Is.EqualTo(42));
        }

        [TestCase(0f, 0f, 1f)]
        [TestCase(2f, 0f, 0f)]
        [TestCase(2f, 1f, 0.5f)]
        [TestCase(2f, 3f, 1f)]
        public void ProductionWithoutAnInputProducerUsesOnlyStoredStock(float usage, float stock, float expected)
        {
            var yard = UnityEngine.Object.Instantiate(Template(BuildingType.ScrapYard));
            try
            {
                SetYardInput(yard, usage);
                var (user, building) = CityWithYard(yard);
                user.UserResources.SetGameResource(GameResourceType.Energy, stock);
                var processor = ProcessorFor(user);
                Assert.That(processor.GetBuildingEfficiency(building), Is.EqualTo(expected));
                var status = expected == 0 ? BuildingStatus.MissingInput :
                    expected < 1 ? BuildingStatus.Limited : BuildingStatus.Working;
                Assert.That(processor.GetBuildingStatuses()[building.Id], Is.EqualTo(status));
                var rows = processor.GetResourceBalance().ToDictionary(row => row.Type);
                var energy = rows[GameResourceType.Energy];
                Assert.That(energy.Production, Is.Zero);
                Assert.That(energy.Consumption, Is.EqualTo(usage * expected * 60).Within(0.001f));
                Assert.That(Stock(user, GameResourceType.Energy), Is.EqualTo(stock));
                processor.Advance(1);
                Assert.That(Stock(user, GameResourceType.Energy), Is.EqualTo(stock - usage * expected));
                Assert.That(Stock(user, GameResourceType.Scrap), Is.EqualTo(0.315f * expected).Within(0.0001f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(yard);
            }
        }

        [TestCase("missing input")]
        [TestCase("missing output")]
        [TestCase("invalid input")]
        [TestCase("invalid output")]
        [TestCase("overflow input")]
        [TestCase("overflow output")]
        public void InvalidRecipeCannotSpendOrPublishInvalidRates(string failure)
        {
            var yard = UnityEngine.Object.Instantiate(Template(BuildingType.ScrapYard));
            try
            {
                var serialized = new SerializedObject(yard);
                var context = serialized.FindProperty("m_buildingContext");
                var input = context.FindPropertyRelative("m_resourcesUse").GetArrayElementAtIndex(0);
                var output = context.FindPropertyRelative("m_buildingProduction");
                switch (failure)
                {
                    case "missing input":
                        input.FindPropertyRelative("m_gameResource").objectReferenceValue = null;
                        break;
                    case "missing output":
                        output.FindPropertyRelative("m_resourcesTemplate").objectReferenceValue = null;
                        break;
                    case "invalid input":
                        input.FindPropertyRelative("m_amount").floatValue = float.NaN;
                        break;
                    case "invalid output":
                        output.FindPropertyRelative("m_amount").floatValue = float.PositiveInfinity;
                        break;
                    case "overflow input":
                        input.FindPropertyRelative("m_amount").floatValue = 1e37f;
                        break;
                    case "overflow output":
                        output.FindPropertyRelative("m_amount").floatValue = 1e37f;
                        break;
                }

                serialized.ApplyModifiedPropertiesWithoutUndo();
                var (user, building) = CityWithYard(yard);
                BuildingInfoBuilder.GetBuildingInfo(building, m_assets, user.UserBuildingsData, 1);
                BuildingInfoBuilder.GetProductionInfoModel(building, user.UserBuildingsData);
                BuildingInfoBuilder.GetUseResourcesModels(building);
                user.UserResources.SetGameResource(GameResourceType.Energy, 10);
                var processor = ProcessorFor(user);
                Assert.That(processor.GetResourceRates(GameResourceType.Scrap).Production, Is.Zero);
                Assert.That(processor.GetResourceRates(GameResourceType.Energy).Use, Is.Zero);
                Assert.That(processor.GetBuildingEfficiency(building), Is.Zero);
                Assert.That(processor.GetBuildingStatuses()[building.Id], Is.EqualTo(BuildingStatus.MissingInput));
                foreach (var row in processor.GetResourceBalance())
                {
                    Assert.That(row.Production, Is.Zero);
                    Assert.That(row.Consumption, Is.Zero);
                    Assert.That(float.IsFinite(row.Net) && float.IsFinite(row.Stored), Is.True);
                }

                processor.Advance(1);
                processor.UpdateAccordingCurrentTime(1, 61);
                Assert.That(Stock(user, GameResourceType.Energy), Is.EqualTo(10));
                Assert.That(Stock(user, GameResourceType.Scrap), Is.Zero);
                Assert.That(user.ToSave(61).Resources.All(item => float.IsFinite(item.Amount)), Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(yard);
            }
        }

        private static void SetYardInput(BuildingTemplate yard, float amount)
        {
            var serialized = new SerializedObject(yard);
            serialized.FindProperty("m_buildingContext.m_resourcesUse").GetArrayElementAtIndex(0)
                .FindPropertyRelative("m_amount").floatValue = amount;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private (UserData User, BuildingModel Building) CityWithYard(BuildingTemplate yard)
        {
            var building = new BuildingModel("yard", DistrictName.CityCore, yard, 1);
            var user = new UserData(new UserPlaceHolderData(), new List<BuildingModel>
            {
                new BuildingModel("hq", DistrictName.CityCore, Template(BuildingType.MainBuilding), 1),
                building
            });
            return (user, building);
        }

        [Test]
        public void MultiResourceCostsAreAtomicAndRejectNonFiniteValues()
        {
            var resources = new UserResources();
            resources.SetGameResource(GameResourceType.Energy, 10);
            resources.SetGameResource(GameResourceType.Scrap, 7);
            Assert.That(resources.TrySpend(new[]
            {
                (GameResourceType.Energy, 3f), (GameResourceType.Scrap, 4f), (GameResourceType.Scrap, 4f)
            }), Is.False);
            resources.SetGameResource(GameResourceType.Energy, float.NaN);
            Assert.That(resources.GetGameResourceValue(GameResourceType.Energy), Is.EqualTo(10));
            Assert.That(resources.GetGameResourceValue(GameResourceType.Scrap), Is.EqualTo(7));
        }

        [Test]
        public void CorruptPrimaryRecoversPriorCheckpointAndLegacyIsVersionedOnResave()
        {
            var folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                var path = Path.Combine(folder, "SaveModel.json");
                var serializer = new JsonSerializer();
                var user = UserData.CreateFresh(m_assets);
                var legacy = user.ToSave(100);
                File.WriteAllText(path, serializer.Serialize(new SaveModel(legacy.Time, legacy.PlaceHolders,
                    legacy.Buildings, legacy.Resources)).Replace("\"SchemaVersion\":0,", "")
                    .Replace(",\"Construction\":0", "").Replace(",\"CompletesAtUtcMs\":0", ""));
                var loader = new UserDataLoader(path);
                var loaded = loader.Load(m_assets);
                Assert.That(loaded, Is.Not.Null);
                Assert.That(loaded.SchemaVersion, Is.Zero);
                Assert.That(loaded.Buildings.All(b => b.Construction == ConstructionStatus.None &&
                                                      b.CompletesAtUtcMs == 0), Is.True);
                Assert.That(loader.Save(new UserData(m_assets, loaded).ToSave(200)), Is.True);
                Assert.That(loader.Load(m_assets).SchemaVersion, Is.EqualTo(SaveModel.CurrentSchemaVersion));
                File.WriteAllText(path + ".tmp", "{");
                Assert.That(loader.Load(m_assets).Time, Is.EqualTo(200));
                File.WriteAllText(path, "{");
                var recovered = loader.Load(m_assets);
                Assert.That(recovered, Is.Not.Null);
                Assert.That(recovered.Time, Is.EqualTo(100));
                Assert.That(loader.Save(new UserData(m_assets, recovered).ToSave(300)), Is.True);
                Assert.That(loader.Load(m_assets).Time, Is.EqualTo(300));
                Assert.That(File.ReadAllText(path + ".bak"), Does.Contain("\"Time\":100"));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [TestCase("null collections")]
        [TestCase("missing template")]
        [TestCase("future version")]
        public void InvalidOrNewerPrimaryFallsBackToLastValidCheckpoint(string failure)
        {
            var folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                var path = Path.Combine(folder, "SaveModel.json");
                var serializer = new JsonSerializer();
                var user = UserData.CreateFresh(m_assets);
                var loader = new UserDataLoader(path);
                Assert.That(loader.Save(user.ToSave(100)), Is.True);
                Assert.That(loader.Save(user.ToSave(200)), Is.True);
                var valid = user.ToSave(300);
                var invalid = failure == "null collections"
                    ? new SaveModel(300, null, null, null)
                    : new SaveModel(300, valid.PlaceHolders, valid.Buildings, valid.Resources,
                        failure == "future version" ? SaveModel.CurrentSchemaVersion + 1 : 0);
                if (failure == "missing template")
                {
                    var building = invalid.Buildings[0];
                    invalid.Buildings[0] = new BuildingSaveModel(building.DistrictOwner, building.Id,
                        "missing-template-fixture", building.Level);
                }
                var original = serializer.Serialize(invalid);
                File.WriteAllText(path, original);

                var recovered = loader.Load(m_assets);
                Assert.That(recovered, Is.Not.Null);
                Assert.That(recovered.Time, Is.EqualTo(100));
                if (failure == "future version")
                {
                    Assert.That(loader.Save(user.ToSave(400)), Is.False);
                    Assert.That(File.ReadAllText(path), Is.EqualTo(original));
                }
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void DismantlingWarehouseDiscardsExcessAndMakesOnlyMissingStarterFree()
        {
            var user = UserData.CreateFresh(m_assets);
            BuildStarterProducers(user);
            var open = user.UserPlaceHolderData.PlaceHolderDataMap.Values.Where(plot =>
                plot.DistrictOwner == DistrictName.CityCore && plot.Status == PlaceHolderStatus.Unlocked).ToArray();
            var secondFarm = Request(open[0].Id, Template(BuildingType.EnergyFarm),
                BuildingActionType.CreateBuildingRequest);
            Assert.That(m_factory.TryCreateBuilding(DistrictName.CityCore, user, secondFarm, out _), Is.False);
            Assert.That(DataUtility.GetCreateCosts(user.UserBuildingsData, Template(BuildingType.EnergyFarm))
                .Single().Cost, Is.EqualTo(60));
            var paidPreview = DataUtility.GetCreateBuildingRequirementContext(user.UserResources,
                user.UserBuildingsData, Template(BuildingType.EnergyFarm), m_assets);
            Assert.That(paidPreview.Resources.Single().RequireAmount, Is.EqualTo(60));
            var processor = ProcessorFor(user);
            AdvanceChecked(user, processor, 80);
            Construct(user, DistrictName.CityCore, open[0].Id, BuildingType.Warehouse);
            AdvanceChecked(user, processor, 1200);
            var warehouse = user.UserBuildingsData.BuildingsMap[open[0].Id];
            var loss = DataUtility.GetDismantleResourceLoss(m_assets, user.UserBuildingsData,
                user.UserResources, warehouse).ToDictionary(item => item.Type, item => item.Amount);
            Assert.That(loss[GameResourceType.Scrap], Is.EqualTo(100));
            Assert.That(loss[GameResourceType.Energy], Is.EqualTo(35));
            var dismantle = Request(warehouse.Id, warehouse.Template, BuildingActionType.DismantleBuildingRequest);
            Assert.That(m_factory.TryDismantleBuilding(m_assets, user, dismantle, out _), Is.True);
            Assert.That(Stock(user, GameResourceType.Scrap), Is.EqualTo(100));
            Assert.That(Stock(user, GameResourceType.Energy), Is.EqualTo(40));
            Assert.That(m_factory.TryDismantleBuilding(m_assets, user, dismantle, out _), Is.False);

            var farm = user.UserBuildingsData.BuildingsMap.Values.Single(item =>
                item.Template.BuildingContext.BuildingType == BuildingType.EnergyFarm);
            Assert.That(m_factory.TryDismantleBuilding(m_assets, user,
                Request(farm.Id, farm.Template, BuildingActionType.DismantleBuildingRequest), out _), Is.True);
            Assert.That(DataUtility.GetCreateCosts(user.UserBuildingsData, Template(BuildingType.EnergyFarm)).Count,
                Is.Zero);
            var freePreview = DataUtility.GetCreateBuildingRequirementContext(user.UserResources,
                user.UserBuildingsData, Template(BuildingType.EnergyFarm), m_assets);
            Assert.That(freePreview.Resources, Is.Null.Or.Empty);
            var stockBefore = Stock(user, GameResourceType.Scrap);
            Assert.That(m_factory.TryCreateBuilding(DistrictName.CityCore, user, secondFarm, out _), Is.True);
            Assert.That(Stock(user, GameResourceType.Scrap), Is.EqualTo(stockBefore));
        }

        [Test]
        public void RemovingSecondProducerDiscardsStockAboveReducedCapacity()
        {
            var user = UserData.CreateFresh(m_assets);
            BuildStarterProducers(user);
            user.UserResources.SetGameResource(GameResourceType.Scrap, 100);
            var plot = user.UserPlaceHolderData.PlaceHolderDataMap.Values.First(item =>
                item.DistrictOwner == DistrictName.CityCore && item.Status == PlaceHolderStatus.Unlocked);
            Construct(user, DistrictName.CityCore, plot.Id, BuildingType.ScrapYard);
            user.UserResources.SetGameResource(GameResourceType.Scrap, 200);
            var building = user.UserBuildingsData.BuildingsMap[plot.Id];
            var losses = DataUtility.GetDismantleResourceLoss(m_assets, user.UserBuildingsData,
                user.UserResources, building).ToArray();
            Assert.That(losses.Length, Is.EqualTo(1));
            Assert.That(losses[0].Type, Is.EqualTo(GameResourceType.Scrap));
            Assert.That(losses[0].Amount, Is.EqualTo(100));
            Assert.That(m_factory.TryDismantleBuilding(m_assets, user,
                Request(building.Id, building.Template, BuildingActionType.DismantleBuildingRequest), out _), Is.True);
            Assert.That(Stock(user, GameResourceType.Scrap), Is.EqualTo(100));
        }

        [Test]
        public void ProductionPreviewUsesRequestedLevel()
        {
            var user = UserData.CreateFresh(m_assets);
            BuildStarterProducers(user);
            var scrap = user.UserBuildingsData.BuildingsMap.Values.Single(item =>
                item.Template.BuildingContext.BuildingType == BuildingType.ScrapYard);
            var current = BuildingInfoBuilder.GetBuildingInfo(scrap, m_assets, user.UserBuildingsData, 1);
            var next = BuildingInfoBuilder.GetBuildingInfo(scrap, m_assets, user.UserBuildingsData, 2);
            Assert.That(current.effects.First().Value, Is.EqualTo("+19 /m"));
            Assert.That(next.effects.First().Value, Is.EqualTo("+27 /m"));
            Assert.That(scrap.Level, Is.EqualTo(1));
        }

        [Test]
        public void ExistingLockedIronworksPlotUsesNewRequirementWithoutResettingProgress()
        {
            var city = UserData.CreateFresh(m_assets);
            var save = city.ToSave(10);
            var index = save.PlaceHolders.FindIndex(item =>
                item.DistrictOwner == DistrictName.Ironworks && item.PlaceHolderType == PlaceHolderType.IronworksDataGate);
            Assert.That(index, Is.GreaterThanOrEqualTo(0));
            var plot = save.PlaceHolders[index];
            save.PlaceHolders[index] = new PlaceHolderSaveModel(plot.DistrictOwner, plot.Id, plot.BuildingTemplateId,
                PlaceHolderType.InnerRingB, PlaceHolderStatus.Blocked);
            var reloaded = new UserData(m_assets, save);
            Assert.That(reloaded.UserPlaceHolderData.PlaceHolderDataMap[plot.Id].PlaceHolderType,
                Is.EqualTo(PlaceHolderType.IronworksDataGate));
            Assert.That(reloaded.UserPlaceHolderData.PlaceHolderDataMap[plot.Id].Status,
                Is.EqualTo(PlaceHolderStatus.Blocked));
            save.PlaceHolders[index] = new PlaceHolderSaveModel(plot.DistrictOwner, plot.Id, plot.BuildingTemplateId,
                PlaceHolderType.InnerRingB, PlaceHolderStatus.Unlocked);
            reloaded = new UserData(m_assets, save);
            Assert.That(reloaded.UserPlaceHolderData.PlaceHolderDataMap[plot.Id].Status,
                Is.EqualTo(PlaceHolderStatus.Unlocked));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void InvalidConstructionPriceIsNotAFreeOffer(bool missingResource)
        {
            var user = UserData.CreateFresh(m_assets);
            var warehouse = UnityEngine.Object.Instantiate(Template(BuildingType.Warehouse));
            try
            {
                var costs = warehouse.BuildingContext.CreateCost.CostModels;
                costs.Clear();
                if (missingResource)
                {
                    costs.Add(new Data.ContentLibrary.Templates.Context.Building.ResourceCostModel());
                }

                var preview = DataUtility.GetCreateBuildingRequirementContext(user.UserResources,
                    user.UserBuildingsData, warehouse, m_assets);
                Assert.That(preview.HasValidCost, Is.False);
                Assert.That(DataUtility.GetCreateCosts(user.UserBuildingsData, warehouse), Is.Null);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(warehouse);
            }
        }

        private static PlaceholderModel OpenCityPlot(UserData user) =>
            user.UserPlaceHolderData.PlaceHolderDataMap.Values.First(plot =>
                plot.DistrictOwner == DistrictName.CityCore && plot.Status == PlaceHolderStatus.Unlocked);

        private static BuildingModel Headquarters(UserData user) =>
            user.UserBuildingsData.BuildingsMap.Values.Single(building =>
                building.Template.BuildingContext.BuildingType == BuildingType.MainBuilding);

        [TestCase(BuildingType.EnergyFarm)]
        [TestCase(BuildingType.ScrapYard)]
        [TestCase(BuildingType.Warehouse)]
        [TestCase(BuildingType.WaterExtractor)]
        [TestCase(BuildingType.Greenhouse)]
        [TestCase(BuildingType.Workshop)]
        [TestCase(BuildingType.RadioTower)]
        public void ConstructionChargesDisplayedPriceExactlyOnce(BuildingType type)
        {
            var user = UserData.CreateFresh(m_assets);
            Headquarters(user).SetLevel(4);
            var template = Template(type);
            if (type is BuildingType.EnergyFarm or BuildingType.ScrapYard)
            {
                var free = DataUtility.GetCreateBuildingRequirementContext(user.UserResources,
                    user.UserBuildingsData, template, m_assets);
                Assert.That(free.HasValidCost, Is.True);
                Assert.That(free.Resources, Is.Null.Or.Empty);
                Construct(user, DistrictName.CityCore, OpenCityPlot(user).Id, type);
                Assert.That(user.UserResources.Resources, Is.Empty);
            }

            var preview = DataUtility.GetCreateBuildingRequirementContext(user.UserResources,
                user.UserBuildingsData, template, m_assets);
            Assert.That(preview.HasValidCost && preview.MeetsRequirements, Is.True);
            Assert.That(preview.Resources, Is.Not.Empty);
            var expected = template.BuildingContext.CreateCost.CostModels
                .GroupBy(item => item.GameResource.GameResourceType)
                .ToDictionary(group => group.Key, group => group.Sum(item => item.Cost));
            Assert.That(preview.Resources.Count, Is.EqualTo(expected.Count));
            foreach (var row in preview.Resources)
            {
                Assert.That(row.RequireAmount, Is.EqualTo(expected[row.ResourceType]).And.Positive);
                user.UserResources.SetGameResource(row.ResourceType, row.RequireAmount);
            }

            var plot = OpenCityPlot(user);
            var request = Request(plot.Id, template, BuildingActionType.CreateBuildingRequest);
            var changes = 0;
            user.UserResources.OnUserResourcesChanged += _ => changes++;
            Assert.That(m_factory.TryCreateBuilding(plot.DistrictOwner, user, request, out var built), Is.True);
            Assert.That(built.Template.Id, Is.EqualTo(template.Id));
            Assert.That(user.UserPlaceHolderData.PlaceHolderDataMap[plot.Id].Status,
                Is.EqualTo(PlaceHolderStatus.Occupied));
            foreach (var (resource, amount) in expected)
            {
                Assert.That(Stock(user, resource), Is.Zero);
                user.UserResources.SetGameResource(resource, amount);
            }

            var serializer = new JsonSerializer();
            var beforeReplay = serializer.Serialize(user.ToSave(100));
            Assert.That(m_factory.TryCreateBuilding(plot.DistrictOwner, user, request, out _), Is.False);
            Assert.That(serializer.Serialize(user.ToSave(100)), Is.EqualTo(beforeReplay));
            Assert.That(changes, Is.EqualTo(1));
        }

        [TestCase("missing food")]
        [TestCase("low HQ")]
        [TestCase("wrong district")]
        [TestCase("wrong action")]
        public void RejectedConstructionLeavesAllResourcesAndPlotsIntact(string failure)
        {
            var user = UserData.CreateFresh(m_assets);
            Headquarters(user).SetLevel(failure == "low HQ" ? 3 : 4);
            var template = Template(BuildingType.RadioTower);
            var plot = OpenCityPlot(user);
            var district = failure == "wrong district" ? DistrictName.Ironworks : plot.DistrictOwner;
            var action = failure == "wrong action" ? BuildingActionType.DismantleBuildingRequest :
                BuildingActionType.CreateBuildingRequest;
            var request = Request(plot.Id, template, action);
            user.UserResources.SetGameResource(GameResourceType.Scrap, 120);
            user.UserResources.SetGameResource(GameResourceType.Parts, 30);
            user.UserResources.SetGameResource(GameResourceType.Food, failure == "missing food" ? 19 : 20);
            var serializer = new JsonSerializer();
            var before = serializer.Serialize(user.ToSave(100));
            var changes = 0;
            user.UserResources.OnUserResourcesChanged += _ => changes++;
            user.UserPlaceHolderData.OnPlaceHolderStatusChanged += _ => changes++;

            Assert.That(m_factory.TryCreateBuilding(district, user, request, out var result), Is.False);
            Assert.That(result, Is.Null);
            Assert.That(changes, Is.Zero);
            Assert.That(serializer.Serialize(user.ToSave(100)), Is.EqualTo(before));
        }

        private void AssertUpgradeRejected(UserData user, BuildingProcessEventArgs request)
        {
            var serializer = new JsonSerializer();
            var before = serializer.Serialize(user.ToSave(100));
            var notifications = 0;
            user.UserResources.OnUserResourcesChanged += _ => notifications++;
            user.UserPlaceHolderData.OnPlaceHolderStatusChanged += _ => notifications++;

            Assert.That(m_factory.TryUpgradeBuilding(user, request, out var result), Is.False);
            Assert.That(result, Is.Null);
            Assert.That(notifications, Is.Zero);
            Assert.That(serializer.Serialize(user.ToSave(100)), Is.EqualTo(before));
        }

        private UserData TowerCity(int level, bool includeHeadquarters, out BuildingModel tower)
        {
            var plots = new UserPlaceHolderData();
            var buildings = new List<BuildingModel>();
            BuildingModel Add(string id, BuildingType type, int currentLevel)
            {
                var model = new BuildingModel(id, DistrictName.CityCore, Template(type), currentLevel);
                buildings.Add(model);
                plots.AddPlaceHolder(id, new PlaceholderModel(id, model.DistrictOwner, model.Template.Id,
                    PlaceHolderStatus.Occupied, PlaceHolderType.Core));
                return model;
            }

            if (includeHeadquarters)
            {
                Add("hq", BuildingType.MainBuilding, 1);
            }

            tower = Add("tower", BuildingType.RadioTower, level);
            var user = new UserData(plots, buildings);
            user.UserResources.SetGameResource(GameResourceType.Scrap, 10000);
            user.UserResources.SetGameResource(GameResourceType.Parts, 10000);
            return user;
        }

        [TestCase(GameResourceType.Scrap)]
        [TestCase(GameResourceType.Parts)]
        public void UpgradeRechecksEveryBalanceAfterOpeningPopup(GameResourceType depleted)
        {
            var user = TowerCity(1, true, out var tower);
            var popup = DataUtility.GetUpgradeBuildingContext(tower, m_assets, user);
            Assert.That(popup.CanUpgrade, Is.True);
            user.UserResources.SetGameResource(depleted, 0);
            Assert.That(DataUtility.GetUpgradeBuildingContext(tower, m_assets, user).CanUpgrade, Is.False);
            AssertUpgradeRejected(user, popup.Request);
        }

        [TestCase(1, false)]
        [TestCase(4, true)]
        public void MissingOrUnderleveledHeadquartersBlocksUpgrade(int level, bool includeHeadquarters)
        {
            var user = TowerCity(level, includeHeadquarters, out var tower);
            var plot = user.UserPlaceHolderData.PlaceHolderDataMap[tower.Id];
            AssertUpgradeRejected(user, new BuildingProcessEventArgs(plot, tower.Level));
        }

        [Test]
        public void ExactUpgradeBudgetIsChargedOnceAndReplayCannotSpendAgain()
        {
            var user = TowerCity(1, true, out var tower);
            foreach (var item in tower.Template.BuildingContext.UpgradeCost.CostModels)
            {
                user.UserResources.SetGameResource(item.GameResource.GameResourceType, item.Cost * item.CostGrowth);
            }

            var popup = DataUtility.GetUpgradeBuildingContext(tower, m_assets, user);
            Assert.That(popup.CanUpgrade, Is.True);
            int changes = 0;
            user.UserResources.OnUserResourcesChanged += _ => changes++;
            Assert.That(m_factory.TryUpgradeBuilding(user, popup.Request, out var upgraded), Is.True);
            Assert.That(upgraded.Level, Is.EqualTo(1));
            user.UserBuildingsData.CompleteDue(upgraded.CompletesAtUtcMs);
            Assert.That(upgraded.Level, Is.EqualTo(2));
            Assert.That(Stock(user, GameResourceType.Scrap), Is.Zero);
            Assert.That(Stock(user, GameResourceType.Parts), Is.Zero);
            Assert.That(changes, Is.EqualTo(1));
            user.UserResources.SetGameResource(GameResourceType.Scrap, 10000);
            user.UserResources.SetGameResource(GameResourceType.Parts, 10000);
            AssertUpgradeRejected(user, popup.Request);
        }

        [Test]
        public void RebuildingIdenticalFarmInvalidatesOldUpgradePopup()
        {
            var user = UserData.CreateFresh(m_assets);
            BuildStarterProducers(user);
            var farm = user.UserBuildingsData.BuildingsMap.Values.Single(building =>
                building.Template.BuildingContext.BuildingType == BuildingType.EnergyFarm);
            user.UserResources.SetGameResource(GameResourceType.Scrap, 1000);
            var popup = DataUtility.GetUpgradeBuildingContext(farm, m_assets, user);
            Assert.That(popup.CanUpgrade, Is.True);
            var remove = Request(farm.Id, farm.Template, BuildingActionType.DismantleBuildingRequest);
            Assert.That(m_factory.TryDismantleBuilding(m_assets, user, remove, out _), Is.True);
            Construct(user, farm.DistrictOwner, farm.Id, BuildingType.EnergyFarm);
            user.UserResources.SetGameResource(GameResourceType.Scrap, 1000);
            AssertUpgradeRejected(user, popup.Request);
            var fresh = DataUtility.GetUpgradeBuildingContext(farm, m_assets, user);
            Assert.That(m_factory.TryUpgradeBuilding(user, fresh.Request, out _), Is.True);
        }

        private void Construct(UserData user, DistrictName district, string id, BuildingType type)
        {
            Assert.That(m_factory.TryCreateBuilding(district, user,
                Request(id, Template(type), BuildingActionType.CreateBuildingRequest), out _), Is.True, type.ToString());
            user.UserBuildingsData.CompleteDue(long.MaxValue);
        }

        private void BuildStarterProducers(UserData user)
        {
            var productionPlots = user.UserPlaceHolderData.PlaceHolderDataMap.Values.Where(plot =>
                plot.DistrictOwner == DistrictName.CityCore && plot.Status == PlaceHolderStatus.Unlocked).ToArray();
            Assert.That(productionPlots.Length, Is.GreaterThanOrEqualTo(2));
            Assert.That(m_factory.TryCreateBuilding(DistrictName.CityCore, user,
                Request(productionPlots[0].Id, Template(BuildingType.EnergyFarm), BuildingActionType.CreateBuildingRequest),
                out _), Is.True);
            Assert.That(m_factory.TryCreateBuilding(DistrictName.CityCore, user,
                Request(productionPlots[1].Id, Template(BuildingType.ScrapYard), BuildingActionType.CreateBuildingRequest),
                out _), Is.True);
            user.UserBuildingsData.CompleteDue(long.MaxValue);
        }

        private void Upgrade(UserData user, BuildingModel building)
        {
            var request = new BuildingProcessEventArgs(user.UserPlaceHolderData.PlaceHolderDataMap[building.Id],
                building.Level);
            Assert.That(m_factory.TryUpgradeBuilding(user, request, out _), Is.True, building.Template.Name);
            user.UserBuildingsData.CompleteDue(building.CompletesAtUtcMs);
            Assert.That(m_factory.TryUpgradeBuilding(user, request, out _), Is.False);
        }

        private BuildingTemplate Template(BuildingType type)
        {
            Assert.That(m_assets.TryGetBuildingTemplateByType(type, out var template), Is.True);
            return template;
        }

        private static void AdvanceChecked(UserData user, UserDataProcessor processor, int seconds)
        {
            for (var tick = 0; tick < seconds; tick++)
            foreach (var (resource, cap) in processor.Advance(1))
                Assert.That(Stock(user, resource.GameResourceType), Is.InRange(0, cap));
        }

        private UserDataProcessor ProcessorFor(UserData user)
        {
            var processor = new UserDataProcessor();
            processor.Init(m_assets, user);
            return processor;
        }

        private static float Stock(UserData user, GameResourceType type) => user.UserResources.GetGameResourceValue(type);

        private static BuildingProcessEventArgs Request(string plot, Data.Interface.IBuildingTemplate template,
            BuildingActionType action) => new(plot, template.Id, action);
    }
}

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

            AdvanceChecked(user, processor, 30);
            var prePurchase = Stock(user, GameResourceType.Scrap);
            Assert.That(prePurchase, Is.GreaterThanOrEqualTo(cost));
            Assert.That(Stock(user, GameResourceType.Energy), Is.Positive);
            Assert.That(m_factory.TryCreateBuilding(DistrictName.CityCore, user, create, out var depot), Is.True);
            Assert.That(Stock(user, GameResourceType.Scrap), Is.EqualTo(prePurchase - cost).Within(0.001));
            Assert.That(m_factory.TryCreateBuilding(DistrictName.CityCore, user, create, out _), Is.False);
            Assert.That(Stock(user, GameResourceType.Scrap), Is.EqualTo(prePurchase - cost).Within(0.001));

            AdvanceChecked(user, processor, 65);
            Upgrade(user, depot);
            Assert.That(m_factory.TryCreateBuilding(DistrictName.CityCore, user,
                Request(open[1].Id, warehouse, BuildingActionType.CreateBuildingRequest), out _), Is.True);
            AdvanceChecked(user, processor, 600);
            Upgrade(user, hq);
            AdvanceChecked(user, processor, 600);
            Upgrade(user, hq);

            var workshop = Template(BuildingType.Workshop);
            Assert.That(m_factory.TryCreateBuilding(DistrictName.CityCore, user,
                Request(open[2].Id, workshop, BuildingActionType.CreateBuildingRequest), out _), Is.True);
            AdvanceChecked(user, processor, 600);
            var scrap = Stock(user, GameResourceType.Scrap);
            var parts = Stock(user, GameResourceType.Parts);
            Assert.That(DataUtility.TryUnlockPlaceHolder(locked.Id, requirements, user), Is.True);
            Assert.That(DataUtility.TryUnlockPlaceHolder(locked.Id, requirements, user), Is.False);
            Assert.That(Stock(user, GameResourceType.Scrap), Is.EqualTo(scrap - 150).Within(0.001));
            Assert.That(Stock(user, GameResourceType.Parts), Is.EqualTo(parts - 10).Within(0.001));

            AdvanceChecked(user, processor, 3600 - 1895);

            TestContext.WriteLine($"Paid {cost} Scrap at 30 seconds, HQ L{hq.Level}, unlocked {locked.Id}; stocks bounded for the 60-minute route.");
        }

        [TestCase(0)]
        [TestCase(25)]
        public void ScrapCoverageIsIndependentOfOutputStock(float scrap)
        {
            var user = UserData.CreateFresh(m_assets);
            BuildStarterProducers(user);
            user.UserResources.SetGameResource(GameResourceType.Scrap, scrap);
            ProcessorFor(user).Advance(1);
            Assert.That(Stock(user, GameResourceType.Scrap) - scrap, Is.EqualTo(1.05f).Within(0.001f));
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
        public void StarvedRecipeUsesTheSameFractionOfEveryInputAndStopsWhenFull()
        {
            var workshop = UnityEngine.Object.Instantiate(Template(BuildingType.Workshop));
            try
            {
                Assert.That(m_assets.TryGetGameResource(GameResourceType.Scrap, out var scrap), Is.True);
                var serialized = new SerializedObject(workshop);
                var inputs = serialized.FindProperty("m_buildingContext.m_resourcesUse");
                var index = inputs.arraySize++;
                var extra = inputs.GetArrayElementAtIndex(index);
                extra.FindPropertyRelative("m_gameResource").objectReferenceValue = scrap;
                extra.FindPropertyRelative("m_amount").floatValue = 4;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                var user = new UserData(new UserPlaceHolderData(), new List<BuildingModel>
                {
                    new BuildingModel("hq", DistrictName.CityCore, Template(BuildingType.MainBuilding), 1),
                    new BuildingModel("workshop", DistrictName.CityCore, workshop, 1)
                });
                user.UserResources.SetGameResource(GameResourceType.Energy, 10);
                user.UserResources.SetGameResource(GameResourceType.Scrap, 2);
                var processor = ProcessorFor(user);
                var caps = processor.Advance(1);
                Assert.That(Stock(user, GameResourceType.Parts), Is.EqualTo(0.525f).Within(0.001));
                Assert.That(Stock(user, GameResourceType.Energy), Is.EqualTo(9).Within(0.001));
                Assert.That(Stock(user, GameResourceType.Scrap), Is.Zero);
                processor.Advance(1);
                Assert.That(Stock(user, GameResourceType.Energy), Is.EqualTo(9));

                user.UserResources.SetGameResource(GameResourceType.Parts,
                    caps.Single(item => item.Resource.GameResourceType == GameResourceType.Parts).Capacity);
                user.UserResources.SetGameResource(GameResourceType.Scrap, 4);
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
                    legacy.Buildings, legacy.Resources)).Replace("\"SchemaVersion\":0,", ""));
                var loader = new UserDataLoader(path);
                var loaded = loader.Load(m_assets);
                Assert.That(loaded, Is.Not.Null);
                Assert.That(loaded.SchemaVersion, Is.Zero);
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
        }

        private void Upgrade(UserData user, BuildingModel building)
        {
            var request = Request(building.Id, building.Template, BuildingActionType.UpgradeBuildingRequest,
                building.Level);
            Assert.That(m_factory.TryUpgradeBuilding(user, request, out _), Is.True, building.Template.Name);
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

        private static BuildingProcessEventArgs Request(string plot, Data.Interface.IBuildingTemplate template, BuildingActionType action,
            int? level = null) => new(plot, template.Id, action, level);
    }
}

using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Data.ContentLibrary;
using Data.Enum;
using Data.Model;
using Data.Restoration;
using Data.Utility;
using MadByteLabs.Localization;
using NUnit.Framework;
using TMPro;
using UI;
using UI.Controller;
using Unity.Localization;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class GameDataLocalizationTests
    {
        private Locale m_original;

        [SetUp]
        public async Task SetUp()
        {
            await Loc.InitializeAsync();
            m_original = LocalizationSettings.SelectedLocale;
        }

        [TearDown]
        public void TearDown() => LocalizationSettings.SelectedLocale = m_original;

        private static void Select(string code) =>
            LocalizationSettings.SelectedLocale = LocalizationSettings.Instance.GetLocale(code);

        [TestCase("en", "1.5K", "1M", "1,234.56", "0.25", "<0.01")]
        [TestCase("uk", "1,5\u00a0тис.", "1\u00a0млн", "1\u00a0234,56", "0,25", "<0,01")]
        public void SelectedLanguageControlsPrecisionAndUnits(string code, string thousand, string million,
            string stock, string cost, string minimum)
        {
            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(code == "en" ? "uk-UA" : "en-US");
                Select(code);
                Assert.That(UiFormat.Compact(999), Is.EqualTo("999"));
                Assert.That(UiFormat.Compact(1500), Is.EqualTo(thousand));
                Assert.That(UiFormat.Compact(999999), Is.EqualTo(million));
                Assert.That(UiFormat.Compact(float.MaxValue), Does.Contain("E+38"));
                Assert.That(UiFormat.Compact(float.NaN), Is.EqualTo("—"));
                Assert.That(UiFormat.Gain(float.PositiveInfinity), Is.EqualTo("—"));
                Assert.That(UiFormat.Loss(8.1f), Is.EqualTo("-8"));
                Assert.That(UiFormat.Stock(1234.56f), Is.EqualTo(stock));
                Assert.That(UiFormat.Whole(1234.99), Is.EqualTo(stock.Substring(0, stock.Length - 3)));
                Assert.That(UiFormat.Cost(0.25f), Is.EqualTo(cost));
                Assert.That(UiFormat.Cost(0.001f), Is.EqualTo(minimum));
                Assert.That(UiFormat.Percent(25), Is.EqualTo("25%"));
                Assert.That(WorkDisplay.Clock(65), Is.EqualTo("01:05"));
                Assert.That(WorkDisplay.Clock(90061), Is.EqualTo("25:01:01"));
                Assert.That(UiFormat.Clock(65, true), Is.EqualTo("00:01:05"));
            }
            finally { CultureInfo.CurrentCulture = previous; }
        }

        [TestCase("en")]
        [TestCase("uk")]
        public void CompactLabelsKeepValuesOrderSpacingAndMarkup(string code)
        {
            Select(code);
            Assert.That(UiFormat.Progress("3", "10"), Is.EqualTo("3 / 10"));
            Assert.That(UiFormat.Change("3", "10"), Is.EqualTo("3 → 10"));
            Assert.That(UiFormat.Group("3", true), Is.EqualTo("3    −"));
            Assert.That(UiFormat.Group("3", false), Is.EqualTo("3    +"));
            Assert.That(UiFormat.Unavailable, Is.EqualTo("—"));
            Assert.That(Loc.Get(LocKeys.Journal.UnreadOverflow, 99), Is.EqualTo("99+"));
            Assert.That(Loc.Get(LocKeys.Construction.WorkerCount, 2, 3), Is.EqualTo("2/3"));
            Assert.That(Loc.Get(LocKeys.Construction.QueuePosition, 2), Is.EqualTo("#2"));
            Assert.That(Loc.Get(LocKeys.Offline.JobLocation, "A", "B"), Is.EqualTo("A <size=80%>· B</size>"));
            var job = Loc.Get(LocKeys.Construction.JobLocation, "A", "B");
            Assert.That(job, Is.EqualTo("A\n<size=80%>B</size>"));
            Assert.That(Loc.Get(LocKeys.Construction.QueuedTitle, 2, job), Is.EqualTo("#2  " + job));
            Assert.That(Loc.Get(LocKeys.Construction.VisitTimer, UiFormat.Clock(65)), Is.EqualTo("01:05   ›"));
            var amounts = string.Join(Loc.Get(LocKeys.Construction.LossSeparator), "A", "B");
            Assert.That(Loc.Get(LocKeys.Construction.LossSummary, "1", "2", amounts), Is.EqualTo("1\n2\nA, B"));
            Assert.That(Loc.Get(LocKeys.Buildings.List.Production, "3 / 10", "A"),
                Is.EqualTo("3 / 10   ›\n<size=85%>A</size>"));
            Assert.That(Loc.Get(LocKeys.Restoration.StepNumber, 3), Is.EqualTo("03"));
            Assert.That(Loc.Get(LocKeys.Restoration.Delivery.StockChange, "10", "3"), Is.EqualTo("10  →  3"));
            var rewards = string.Join(Loc.Get(LocKeys.Restoration.Reward.Separator), "A", "B");
            Assert.That(Loc.Get(LocKeys.Restoration.Reward.Summary, rewards, "C"), Is.EqualTo("A  /  B\nC"));
        }

        [TestCase("en")]
        [TestCase("uk")]
        public void TutorialLabelsMatchTheirTargets(string code)
        {
            Select(code);
            void Check(string instruction, string label)
            {
                Assert.That(Loc.HasKey(label), Is.True, label);
                Assert.That(Loc.Get(instruction), Does.Contain(Loc.Get(label)), instruction);
            }

            Check(LocKeys.Tutorial.City.Map, LocKeys.Districts.CityCore.Name);
            Check(LocKeys.Tutorial.City.Enter, LocKeys.Districts.Enter);
            Check(LocKeys.Tutorial.Power.Choose, LocKeys.Buildings.EnergyFarm.Name);
            Check(LocKeys.Tutorial.Yard.Choose, LocKeys.Buildings.ScrapYard.Name);
            Check(LocKeys.Tutorial.Storage.Choose, LocKeys.Buildings.Warehouse.Name);
            Check(LocKeys.Tutorial.Power.Build, LocKeys.Construction.Build);
            Check(LocKeys.Tutorial.Yard.Build, LocKeys.Construction.Build);
            Check(LocKeys.Tutorial.Storage.Build, LocKeys.Construction.Build);
            Check(LocKeys.Tutorial.Production.Open, LocKeys.Buildings.ScrapYard.Name);
            Check(LocKeys.Tutorial.Production.Review, LocKeys.Common.Upgrade);
            Check(LocKeys.Tutorial.Hq.Open, LocKeys.Buildings.MainBuilding.Name);
            Check(LocKeys.Tutorial.Hq.Review, LocKeys.Common.Upgrade);
            Check(LocKeys.Tutorial.Menu.Buildings, LocKeys.Hud.Menu.Buildings);
            Check(LocKeys.Tutorial.Menu.Balance, LocKeys.Hud.Menu.Balance);
            Check(LocKeys.Tutorial.Work.CancelBody, LocKeys.Common.Cancel);
            Check(LocKeys.Tutorial.Protocol.Review, LocKeys.Restoration.Delivery.Review);
            Check(LocKeys.Tutorial.Protocol.Deliver, LocKeys.Restoration.Delivery.Deliver);
        }

        [Test]
        public void CrewAndSlotRewardsHandlePluralForms()
        {
            Select("en");
            Assert.That(Loc.Get(LocKeys.Restoration.Reward.Crews, 1), Is.EqualTo("1 shared crew"));
            Assert.That(Loc.Get(LocKeys.Restoration.Reward.Slots, 2), Is.EqualTo("2 shared waiting slots"));
            Select("uk");
            foreach (var (count, crews, slots) in new[]
            {
                (0, "спільних бригад", "місць у черзі"),
                (1, "спільна бригада", "місце в черзі"),
                (2, "спільні бригади", "місця в черзі"),
                (5, "спільних бригад", "місць у черзі"),
                (11, "спільних бригад", "місць у черзі"),
                (14, "спільних бригад", "місць у черзі"),
                (21, "спільна бригада", "місце в черзі"),
                (22, "спільні бригади", "місця в черзі")
            })
            {
                Assert.That(Loc.Get(LocKeys.Restoration.Reward.Crews, count), Is.EqualTo($"{count} {crews}"));
                Assert.That(Loc.Get(LocKeys.Restoration.Reward.Slots, count), Is.EqualTo($"{count} {slots}"));
            }
        }

        [TestCase("en")]
        [TestCase("uk")]
        public void TemplateDescriptionsResolveByType(string code)
        {
            Select(code);
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");

            void Check(string actual, string source)
            {
                if (string.IsNullOrEmpty(source))
                {
                    Assert.That(actual, Is.Empty);
                    return;
                }
                Assert.That(actual, Is.Not.Empty);
                if (code == "en") Assert.That(actual, Is.EqualTo(source));
                else Assert.That(actual, Is.Not.EqualTo(source));
            }

            foreach (var district in assets.Districts)
                Check(UiNames.DistrictDescription(district.DistrictName), district.Description);
            foreach (var building in assets.Buildings)
            {
                var type = building.BuildingContext.BuildingType;
                Check(UiNames.Building(type), building.Name);
                Check(UiNames.ShortDescription(type), building.ShortDescription);
                Check(UiNames.BuildingDescription(type), building.Description);
            }
            foreach (GameResourceType type in Enum.GetValues(typeof(GameResourceType)))
            {
                if (type == GameResourceType.None || !assets.TryGetGameResource(type, out var resource)) continue;
                if (type is not (GameResourceType.StorageBonus or GameResourceType.ProductionBonus))
                    Check(UiNames.Resource(type), resource.Name);
                Check(UiNames.ResourceDescription(type), resource.Description);
            }
        }

        [Test]
        public void DistrictAndObjectiveDescriptionsFollowStableIds()
        {
            var catalog = Resources.Load<RestorationCatalog>("Restoration/RestorationCatalog");
            Select("en");
            var districts = Enum.GetValues(typeof(DistrictName)).Cast<DistrictName>()
                .ToDictionary(id => id, UiNames.DistrictDescription);
            foreach (var district in districts.Values)
                Assert.That(district, Is.Not.Empty.And.Not.StartsWith("Districts."));
            foreach (var goal in catalog.Objectives)
            {
                Assert.That(UiNames.Objective(goal.Id), Is.EqualTo(goal.Title));
                Assert.That(UiNames.ObjectiveDescription(goal.Id), Is.EqualTo(goal.Description));
                Assert.That(UiNames.RewardDescription(goal.Id), Is.EqualTo(goal.Reward.Description));
            }
            Select("uk");
            foreach (var district in districts)
                Assert.That(UiNames.DistrictDescription(district.Key), Is.Not.Empty.And.Not.EqualTo(district.Value));
            foreach (var goal in catalog.Objectives)
            {
                Assert.That(UiNames.Objective(goal.Id), Is.Not.Empty.And.Not.EqualTo(goal.Title));
                Assert.That(UiNames.ObjectiveDescription(goal.Id), Is.Not.Empty.And.Not.EqualTo(goal.Description));
                Assert.That(UiNames.RewardDescription(goal.Id), Is.Not.Empty.And.Not.EqualTo(goal.Reward.Description));
            }
            Assert.That(Loc.Get(LocKeys.Districts.Required, DataUtility.IronworksHeadquartersLevel),
                Does.Contain(DataUtility.IronworksHeadquartersLevel.ToString()).And.Not.Contain("{"));
        }

#if UNITY_EDITOR
        [Test]
        public void HudRefreshesWithoutChangingTheStockOrWaitingForATick()
        {
            Select("en");
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Scripts/UI/Prefabs/UserInfoViewController.prefab");
            var instance = Object.Instantiate(prefab);
            try
            {
                var controller = instance.GetComponentInChildren<ResourcesViewController>(true);
                var resources = new UserResources();
                resources.SetGameResource(GameResourceType.Scrap, 1500);
                controller.UpdateUserResources(resources);
                var label = controller.GetComponentsInChildren<TMP_Text>(true).Single(t => t.text == "1.5K");
                Select("uk");
                Assert.That(label.text, Is.EqualTo("1,5\u00a0тис."));
                Assert.That(resources.GetGameResourceValue(GameResourceType.Scrap), Is.EqualTo(1500));
                controller.gameObject.SetActive(false);
                Select("en");
                controller.gameObject.SetActive(true);
                Assert.That(label.text, Is.EqualTo("1.5K"));
            }
            finally { Object.DestroyImmediate(instance); }
        }
#endif
    }
}

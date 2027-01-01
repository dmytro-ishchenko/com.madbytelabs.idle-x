using System.Collections;
using System.Linq;
using Data.ContentLibrary.Templates;
using Data.Enum;
using Data.Model;
using Data.Restoration;
using MadByteLabs.Localization;
using MadByteLabs.Tutorial;
using NUnit.Framework;
using TMPro;
using UI.Controller;
using UI.Enum;
using UI.Popup.Create;
using UI.Popup.Upgrade;
using Unity.Localization;
using UnityEngine;
using UnityEngine.TestTools;
using R = Data.Enum.GameResourceType;
using static Data.Enum.BuildingType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class FreshCityRouteTests
    {
        [UnityTest]
        public IEnumerator OpeningWithLegacyTerms() => PlayOpening(115, false);

        [UnityTest]
        public IEnumerator OpeningWithWaterFirst() => PlayOpening(115, true);

        [UnityTest]
        public IEnumerator OpeningWithWaterFirstAndHq92() => PlayOpening(92, true);

        [UnityTest]
        public IEnumerator OpeningWithCurrentTerms() => PlayOpening(69, true);

        private IEnumerator PlayOpening(int hqPrice, bool waterFirst, int gateSeconds = 0,
            SupplyRoute supply = SupplyRoute.None)
        {
            var init = Loc.InitializeAsync();
            yield return Until(() => init.IsCompleted, "initialize localization");
            init.GetAwaiter().GetResult();
            var originalLocale = LocalizationSettings.SelectedLocale;
            var catalog = Object.Instantiate(RestorationCatalog.Load());
            BuildingTemplate legacyHq = null;
            try
            {
                LocalizationSettings.SelectedLocale = LocalizationSettings.Instance.GetLocale("en");
                var checks = catalog.Objectives[2].Buildings;
                Assert.That(catalog.ContentVersion, Is.EqualTo(2));
                Assert.That(checks.First().Building, Is.EqualTo(WaterExtractor));
                if (!waterFirst)
                {
                    catalog.ContentVersion = 1;
                    System.Array.Reverse(checks);
                }
                if (supply == SupplyRoute.Prepared420)
                    catalog.Objectives.Single(o => o.Id == "7").Delivery.Single().Amount = 420;
                CreateSession(fastTimers: false, restoration: catalog);
                yield return StartMap();
                yield return Ready("Map");
                AssertStart();
                var hq = Building(MainBuilding);
                var original = (BuildingTemplate)hq.Template;
                if (hqPrice != 69)
                {
                    legacyHq = Object.Instantiate(original);
                    var cost = legacyHq.BuildingContext.UpgradeCost.CostModels.Single();
                    JsonUtility.FromJsonOverwrite(hqPrice == 92 ? "{\"m_levelTwoCost\":92}" : "{\"m_levelTwoCost\":0}", cost);
                    hq.SetTemplate(legacyHq);
                }

                yield return EnterCityCore();
                var guide = Find<TutorialController>();
                yield return Hint(guide, "power.plot");
                yield return Build(EnergyFarm);
                yield return Hint(guide, "yard.plot");
                yield return Build(ScrapYard);
                yield return Hint(guide, "storage.wait");
                Advance(80);
                yield return Hint(guide, "storage.plot");
                yield return Build(Warehouse);
                yield return Hint(guide, "production.open");
                yield return Upgrade(ScrapYard);
                yield return Hint(guide, "hq.wait");
                var costs = m_data.GetUpgradeBuildingContext(hq).RequirementsModel.Resources;
                Assert.That(costs.Single().RequireAmount, Is.EqualTo(hqPrice).Within(.001));
                Advance(300, costs);
                yield return Hint(guide, "hq.open");
                SelectPlot(hq.Id);
                yield return Hint(guide, "hq.review");
                TapTarget(guide.FindTarget("focus"));
                yield return Hint(guide, "hq.confirm");
                var labels = Field<Transform>(Find<UpgradeBuildingPopup>(), "m_requirementRows")
                    .GetComponentsInChildren<TMP_Text>();
                Assert.That(labels.Any(label => label.text.EndsWith($" / {hqPrice}", System.StringComparison.Ordinal)),
                    Is.True, "The displayed HQ2 price must match the debit.");
                float before = Stock(R.Scrap);
                TapTarget(guide.FindTarget("focus"));
                Assert.That(Stock(R.Scrap), Is.EqualTo(before - hqPrice).Within(.001));
                FinishJob(hq.Id, ConstructionJobKind.Upgrade);
                hq.SetTemplate(original);
                yield return Ready("CityCore");
                Assert.That(guide.Runner.Status, Is.EqualTo(TutorialStatus.Completed));
                yield return ExpandDistrictProtocol();
                yield return OpeningHint("Upgrade Energy Farm");
                yield return AffordableUpgrade(EnergyFarm);
                int first = m_ticks.Seconds;
                Assert.That(first, Is.LessThanOrEqualTo(600));
                yield return OpeningHint("Upgrade Warehouse");
                Assert.That(m_loader.Load(CityAssets).Restoration.Completed.Single().ObjectiveId, Is.EqualTo("1"));
                yield return AffordableUpgrade(Warehouse);
                yield return DeliverOpeningGoal("2");
                int second = m_ticks.Seconds;
                yield return OpeningHint(waterFirst ? "Build Water Extractor" : "Build Greenhouse");

                // Follow the shortcut once the pump can be built. The original checklist
                // puts the Greenhouse first even though it requires 10 Water from the pump.
                yield return AffordableUpgrade(ScrapYard);
                Advance(300, m_data.GetCreateBuildingContext(m_data.GetAvailableBuilding()
                    .Single(t => t.BuildingContext.BuildingType == WaterExtractor)).Resources);
                yield return OpenGoalPanel();
                TapTarget(m_popups.Restoration.Panel.Find("Action"));
                yield return Until(() => m_popups.IsShowing(PopupType.CreateBuilding), "open the site for 03");
                var picker = Find<CreateBuildingPopup>();
                var selected = picker.Selection.Template;
                Assert.That(selected.BuildingContext.BuildingType, Is.EqualTo(waterFirst ? WaterExtractor : Greenhouse));
                Assert.That(Stock(R.Water), Is.Zero);
                Assert.That(picker.Selection.IsAvailable, Is.EqualTo(waterFirst));
                if (!waterFirst)
                {
                    Assert.That(m_data.GetCreateBuildingContext(selected).Resources.Single(c => c.ResourceType == R.Water)
                        .RequireAmount, Is.EqualTo(10));
                    Click(picker.GetAvailableRow(WaterExtractor), "m_elementButton");
                }
                Click(picker, "m_createButton");
                int pump = m_ticks.Seconds;
                Assert.That(pump, Is.LessThan(900));
                FinishJob(Building(WaterExtractor).Id, ConstructionJobKind.Build);
                yield return Ready("CityCore");
                yield return AffordableUpgrade(WaterExtractor);
                yield return AffordableUpgrade(ScrapYard);
                yield return AffordableBuild(Greenhouse);
                yield return AffordableUpgrade(Greenhouse);
                yield return AffordableUpgrade(EnergyFarm);
                yield return AffordableUpgrade(WaterExtractor);
                yield return AffordableUpgrade(EnergyFarm);
                yield return AffordableUpgrade(Greenhouse);
                yield return DeliverOpeningGoal("3");
                int third = m_ticks.Seconds;
                Assert.That(Stock(R.Food), Is.LessThan(1));
                Assert.That(Stock(R.Water), Is.Positive);
                yield return OpeningHint("Upgrade HQ");
                yield return AffordableUpgrade(MainBuilding);
                Assert.That(Stock(R.Food), Is.GreaterThanOrEqualTo(15));
                yield return AffordableBuild(Workshop);
                Assert.That(Building(Workshop).Level, Is.EqualTo(1));
                Assert.That(m_loader.Load(CityAssets).Restoration.Receipts.Count, Is.EqualTo(2));
                Debug.Log($"PLAY_OPENING hq={hqPrice} waterFirst={waterFirst} first={first} second={second} " +
                    $"pump={pump} third={third} workshop={m_ticks.Seconds}");
                if (gateSeconds > 0) yield return PlayIndustry(gateSeconds);
                if (supply != SupplyRoute.None) yield return PlaySupply(supply);
            }
            finally
            {
                LocalizationSettings.SelectedLocale = originalLocale;
                if (legacyHq) Object.DestroyImmediate(legacyHq);
                Object.DestroyImmediate(catalog);
            }
        }

        private IEnumerator AffordableUpgrade(BuildingType type)
        {
            Advance(600, m_data.GetUpgradeBuildingContext(Building(type)).RequirementsModel.Resources);
            yield return Upgrade(type);
        }

        private IEnumerator AffordableBuild(BuildingType type)
        {
            var template = m_data.GetAvailableBuilding().Single(t => t.BuildingContext.BuildingType == type);
            Advance(600, m_data.GetCreateBuildingContext(template).Resources);
            yield return Build(type);
        }

        private static IEnumerator OpeningHint(string expected)
        {
            yield return null;
            var hud = GameObject.Find("RestorationHud").transform;
            var action = hud.Find("Details/Action").GetComponent<TMP_Text>();
            Assert.That(action.isActiveAndEnabled, Is.True);
            Assert.That(action.text, Is.EqualTo(expected));
            AssertProtocolFits(hud);
        }

        private IEnumerator OpenGoalPanel()
        {
            // The HUD is hidden until the first layout pass after a construction popup closes.
            yield return Until(() => GameObject.Find("RestorationHud") != null, "show the protocol HUD");
            TapTarget(GameObject.Find("RestorationHud").transform);
            var popup = m_popups.Restoration;
            yield return Until(() => popup.IsActive && popup.Panel.anchoredPosition == popup.RestingPosition,
                "open the current objective");
            AssertProtocolFits(popup.Panel);
        }

        private IEnumerator DeliverOpeningGoal(string id, int budget = 900)
        {
            for (int i = 0; i < budget && !m_data.GetRestorationPreview().Status.IsReady; i++) m_ticks.Step();
            Assert.That(m_data.Restoration.ObjectiveId, Is.EqualTo(id));
            yield return OpeningHint("Deliver supplies");
            var guide = Find<TutorialController>();
            if (id == "2")
                yield return ContextHint(guide, GameObject.Find("RestorationHud").transform.Find("Details/Task"),
                    "Supplies ready", "review");
            yield return OpenGoalPanel();
            var action = m_popups.Restoration.Panel.Find("Action");
            var label = action.Find("Label").GetComponent<TMP_Text>();
            Assert.That(label.text, Is.EqualTo("Review delivery"));
            float before = Stock(R.Scrap);
            if (id == "2")
                yield return ContextHint(guide, action, "Review delivery", "what you'll send");
            TapTarget(action);
            Assert.That(label.text, Is.EqualTo("Deliver"));
            if (id == "2")
            {
                yield return ContextHint(guide, action, "Deliver", "supplies");
                yield return null;
                Assert.That(GameObject.Find("Tutorial Overlay"), Is.Not.Null);
                Assert.That(Stock(R.Scrap), Is.EqualTo(before));
            }
            Assert.That(m_loader.Load(CityAssets).Restoration.Receipts.Any(r => r.ObjectiveId == id), Is.False);
            TapTarget(action);
            Assert.That(label.text, Is.EqualTo("Continue"));
            Assert.That(m_loader.Load(CityAssets).Restoration.Receipts.Count(r => r.ObjectiveId == id), Is.EqualTo(1));
            TapTarget(action);
            yield return Ready("CityCore");
        }
    }
}

#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Data.Enum;
using Data.Model;
using Data.Model.Popup;
using MadByteLabs.Localization;
using NUnit.Framework;
using TMPro;
using UI;
using UI.Controller;
using UI.Enum;
using UI.Event.Context;
using UI.Popup.Info;
using Unity.Localization;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class FreshCityRouteTests
    {
        [Test]
        public void PseudoLocalizationPreservesMarkupAndData()
        {
            const string text = "<size=80%>АБВГД</size>\n{count:N0} 12:30 ABCDE";
            Assert.That(LocalizationLayoutAudit.Expand(text, 30),
                Is.EqualTo("<size=80%>АББВГДД</size>\n{count:N0} 12:30 ABCDDE"));
            Assert.That(LocalizationLayoutAudit.Expand("00:30 +10% 1\u00a0200", 50), Is.EqualTo("00:30 +10% 1\u00a0200"));
        }

        [Test]
        public void PseudoLocalizationReportsOverflowAndRestoresOriginal()
        {
            var canvas = new GameObject("AuditCanvas", typeof(Canvas));
            try
            {
                canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var label = new GameObject("AuditLabel", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                label.transform.SetParent(canvas.transform, false);
                UiTypography.SingleLine(label, 40);
                label.text = "Settings";
                label.rectTransform.sizeDelta = new Vector2(label.preferredWidth + 2, 90);
                var issues = new List<string>();
                var labels = new[] { label };
                Assert.That(LocalizationLayoutAudit.Check(labels, 0, issues), Is.EqualTo(1));
                Assert.That(issues, Is.Empty);
                LocalizationLayoutAudit.Check(labels, 50, issues);
                Assert.That(issues.Single(), Does.Contain("AuditCanvas/AuditLabel").And.Contain("+50%"));
                Assert.That(label.text, Is.EqualTo("Settings"));
                issues.Clear();
                label.textWrappingMode = TextWrappingModes.Normal;
                label.rectTransform.sizeDelta = new Vector2(70, 500);
                LocalizationLayoutAudit.Check(labels, 0, issues);
                Assert.That(issues.Single(), Does.Contain("word split"));
                issues.Clear();
                UiTypography.SingleLine(label, 40);
                label.overflowMode = TextOverflowModes.Ellipsis;
                LocalizationLayoutAudit.Check(labels, 0, issues);
                Assert.That(issues, Has.Count.EqualTo(1));
                label.gameObject.SetActive(false);
                Assert.That(LocalizationLayoutAudit.Check(labels, 50, issues), Is.Zero);
            }
            finally { Object.DestroyImmediate(canvas); }
        }

        [UnityTest]
        public IEnumerator PseudoLocalizationChecksLiveLayoutsInBothLanguages()
        {
            var init = Loc.InitializeAsync();
            yield return Until(() => init.IsCompleted, "initialize localization");
            init.GetAwaiter().GetResult();
            var original = LocalizationSettings.SelectedLocale;
            var issues = new List<string>();
            try
            {
                yield return LoadMap();
                yield return Hint(Find<MadByteLabs.Tutorial.TutorialController>(), "city.map");
                TapTarget(GameObject.Find("Tutorial Overlay/Instruction/Skip").transform);
                yield return null;
                var menu = Find<MenuController>();
                var districts = Find<MapController>().GetComponentsInChildren<LocalizedText>()
                    .Select(binding => binding.GetComponent<TMP_Text>()).ToArray();
                var building = Building(BuildingType.MainBuilding);
                var icon = m_data.GetResourceInfoContext(GameResourceType.Scrap).ResourceIcon;
                var report = new OfflineReward(90, new() { new(icon, GameResourceType.Scrap, 173) },
                    new() { new(icon, GameResourceType.Scrap, 12500, 20000) },
                    new[] { ConstructionJob.QueueUpgrade(building, 0) }, System.Array.Empty<string>(),
                    System.Array.Empty<ConstructionJob>());
                foreach (var code in new[] { "en", "uk" })
                {
                    LocalizationSettings.SelectedLocale = LocalizationSettings.Instance.GetLocale(code);
                    menu.ToggleTarget.GetComponent<Toggle>().isOn = true;
                    yield return null;
                    Assert.That(Loc.CurrentLanguage, Is.EqualTo(code));
                    Probe(districts, 8);
                    Probe(menu.Panel.GetComponentsInChildren<TMP_Text>(), 5);
                    menu.HideMenu();
                    OpenMenu(MenuElement.Buildings);
                    var buildings = Find<BuildingsPopup>();
                    Click(buildings.GetComponentsInChildren<BuildingListRow>()[0], "m_button");
                    Click(buildings.GetComponentsInChildren<BuildingListRow>()[1], "m_button");
                    yield return null;
                    Probe(buildings.GetComponentInChildren<GoToBuildingPopup>().GetComponentsInChildren<TMP_Text>());
                    m_popups.CloseAllPopups();

                    foreach (var context in new IShowPopupContext[]
                    {
                        new ShowEmptyContext(PopupType.Settings),
                        new ShowEmptyContext(PopupType.ConfirmResetProgress),
                        new ShowOfflineRewardContext(PopupType.OfflineReward, report),
                        new ShowBuildingContext(PopupType.SelectBuilding, building),
                        new ShowSelectBuildingInfoContext(PopupType.BuildingInfo, m_data, building.Id, BuildingType.MainBuilding),
                        new ShowUpgradeBuildingContext(PopupType.UpgradeBuilding, m_data.GetUpgradeBuildingContext(building),
                            BuildingType.MainBuilding)
                    })
                    {
                        m_popups.ShowPopup(context);
                        yield return null;
                        Probe(m_popups.ActivePopup.Panel.GetComponentsInChildren<TMP_Text>());
                    }

                    foreach (var type in new[] { GameResourceType.Scrap, GameResourceType.Energy, GameResourceType.Water,
                                 GameResourceType.Food, GameResourceType.Parts, GameResourceType.Data })
                    {
                        m_popups.ShowPopup(new ShowResourceInfoContext(PopupType.ResourceInfo, m_data.GetResourceInfoContext(type)));
                        yield return null;
                        Probe(m_popups.ActivePopup.Panel.GetComponentsInChildren<TMP_Text>());
                    }

                    m_popups.CloseAllPopups();
                    TapTarget(GameObject.Find("RestorationHud").transform);
                    yield return null;
                    Probe(m_popups.Restoration.Panel.GetComponentsInChildren<TMP_Text>());
                    m_popups.CloseAllPopups();
                }
                Assert.That(issues, Is.Empty, string.Join("\n", issues.Distinct()));
            }
            finally { LocalizationSettings.SelectedLocale = original; }

            void Probe(TMP_Text[] labels, int minimum = 3)
            {
                var before = labels.Select(label => label.text).ToArray();
                foreach (int percent in new[] { 0, 30, 50 })
                    Assert.That(LocalizationLayoutAudit.Check(labels, percent, issues), Is.AtLeast(minimum), labels.First().name);
                CollectionAssert.AreEqual(before, labels.Select(label => label.text));
            }
        }
    }
}
#endif

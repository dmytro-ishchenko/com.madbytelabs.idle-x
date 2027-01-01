using System.Collections;
using Data.Enum;
using Data.Model;
using Data.Model.Popup;
using MadByteLabs.Localization;
using NUnit.Framework;
using TMPro;
using UI;
using UI.Enum;
using UI.Event.Context;
using UI.Popup;
using UI.Popup.Info;
using Unity.Localization;
using UnityEngine;
using UnityEngine.TestTools;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class FreshCityRouteTests
    {
        [UnityTest]
        public IEnumerator LocalizedPopupContentFitsBothLanguages()
        {
            var init = Loc.InitializeAsync();
            yield return Until(() => init.IsCompleted, "initialize localization");
            init.GetAwaiter().GetResult();
            var original = LocalizationSettings.SelectedLocale;
            try
            {
                yield return LoadMap();
                yield return Hint(Find<MadByteLabs.Tutorial.TutorialController>(), "city.map");
                TapTarget(GameObject.Find("Tutorial Overlay/Instruction/Skip").transform);
                yield return null;

                var building = Building(BuildingType.MainBuilding);
                var icon = m_data.GetResourceInfoContext(GameResourceType.Scrap).ResourceIcon;
                var report = new OfflineReward(90, new() { new(icon, GameResourceType.Scrap, 173) },
                    new() { new(icon, GameResourceType.Scrap, 12500, 20000) },
                    new[] { ConstructionJob.QueueUpgrade(building, 0) }, System.Array.Empty<string>(),
                    System.Array.Empty<ConstructionJob>());
                foreach (var code in new[] { "en", "uk" })
                {
                    LocalizationSettings.SelectedLocale = LocalizationSettings.Instance.GetLocale(code);
                    yield return null;
                    Assert.That(Loc.CurrentLanguage, Is.EqualTo(code));
                    foreach (var type in new[] { GameResourceType.Scrap, GameResourceType.Energy, GameResourceType.Water,
                                 GameResourceType.Food, GameResourceType.Parts, GameResourceType.Data })
                    {
                        m_popups.ShowPopup(new ShowResourceInfoContext(PopupType.ResourceInfo, m_data.GetResourceInfoContext(type)));
                        yield return null;
                        var resource = Find<ResourceInfoPopup>();
                        var description = Field<TMP_Text>(resource, "m_resourceDescription");
                        Assert.That(description.text, Is.EqualTo(UiNames.ResourceDescription(type)));
                        Assert.That(description.fontSize, Is.EqualTo(UiTypography.Body));
                        CheckSection(resource.Panel, "Tag/Chip");
                        AssertProtocolFits(resource.Panel);
                        Assert.That(description.rectTransform.rect.height, Is.GreaterThanOrEqualTo(description.preferredHeight - 1));
                        Assert.That(WorldRect(description.rectTransform).yMin,
                            Is.GreaterThan(WorldRect((RectTransform)resource.Panel.Find("Tag")).yMax));
                    }

                    m_popups.ShowPopup(new ShowOfflineRewardContext(PopupType.OfflineReward, report));
                    yield return null;
                    var panel = m_popups.ActivePopup.Panel;
                    foreach (var section in new[] { "City Work", "RESOURCES GAINED", "STORAGE" })
                        CheckSection(panel, section + "/Heading/Tab");
                    CheckInfoRows(panel);

                    m_popups.ShowPopup(new ShowBuildingContext(PopupType.SelectBuilding, building));
                    yield return null;
                    var selection = m_popups.ActivePopup;
                    var name = Field<TMP_Text>(selection, "m_name");
                    var level = Field<TMP_Text>(selection, "m_level");
                    foreach (BuildingType type in System.Enum.GetValues(typeof(BuildingType)))
                    {
                        if (type == BuildingType.DestroyedBuilding) continue;
                        BuildingSummary.Bind(name, level, type, 10);
                        AssertProtocolFits(selection.Panel);
                        Assert.That(name.textInfo.lineCount, Is.InRange(1, 2), name.text);
                        Assert.That(WorldRect(name.rectTransform).yMin, Is.GreaterThan(WorldRect(level.rectTransform).yMax));
                    }

                    m_popups.ShowPopup(new ShowSelectBuildingInfoContext(PopupType.BuildingInfo, m_data, building.Id,
                        BuildingType.MainBuilding));
                    yield return null;
                    CheckInfoRows(m_popups.ActivePopup.Panel);
                    m_popups.ShowPopup(new ShowUpgradeBuildingContext(PopupType.UpgradeBuilding,
                        m_data.GetUpgradeBuildingContext(building), BuildingType.MainBuilding));
                    yield return null;
                    CheckInfoRows(m_popups.ActivePopup.Panel);
                    CheckSection(m_popups.ActivePopup.Panel, "RequirementsViewport/Viewport/Content/Tag/Chip");
                    m_popups.CloseAllPopups();
                }
            }
            finally { LocalizationSettings.SelectedLocale = original; }
        }

        private static void CheckSection(RectTransform panel, string path)
        {
            Canvas.ForceUpdateCanvases();
            var plate = (RectTransform)panel.Find(path);
            var label = plate.GetComponentInChildren<TMP_Text>();
            CheckLine(label, UiTypography.Section);
            Assert.That(plate.rect.width, Is.GreaterThanOrEqualTo(label.preferredWidth + 84), label.text);
            Assert.That(plate.rect.width, Is.LessThanOrEqualTo(((RectTransform)plate.parent).rect.width));
        }

        private static void CheckInfoRows(RectTransform panel)
        {
            AssertProtocolFits(panel);
            var rows = panel.GetComponentsInChildren<InfoElement>();
            Assert.That(rows, Is.Not.Empty);
            foreach (var row in rows)
            {
                var rect = (RectTransform)row.transform;
                Assert.That(rect.rect.height, Is.LessThan(180), row.name);
                var name = Field<TMP_Text>(row, "m_name");
                var value = Field<TMP_Text>(row, "m_value");
                Assert.That(WorldRect(name.rectTransform).xMax, Is.LessThan(WorldRect(value.rectTransform).xMin), name.text);
                Assert.That(value.textInfo.lineCount, Is.EqualTo(1), value.text);
            }
        }

        private static void CheckRewardSpacing(RectTransform panel)
        {
            Rect Area(string path) => WorldRect((RectTransform)panel.Find(path));
            Assert.That(Area("Reward/Label").yMin, Is.GreaterThanOrEqualTo(Area("Reward/Value").yMax - .1f));
            Assert.That(Area("Reward").yMin, Is.GreaterThan(Area("Hint").yMax));
            Assert.That(Area("Hint").yMin, Is.GreaterThan(Area("Action").yMax));
            foreach (RectTransform child in panel)
                if (child.gameObject.activeSelf && child.name.StartsWith("Row"))
                    Assert.That(WorldRect(child).yMin, Is.GreaterThan(Area("Reward").yMax), child.name);
        }
    }
}

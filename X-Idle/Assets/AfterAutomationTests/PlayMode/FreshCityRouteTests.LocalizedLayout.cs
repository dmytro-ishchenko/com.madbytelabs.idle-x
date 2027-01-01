using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MadByteLabs.Localization;
using NUnit.Framework;
using TMPro;
using UI;
using UI.Controller;
using UI.Enum;
using UI.Popup;
using UI.Popup.Confirmation;
using UI.Popup.Info;
using Unity.Localization;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class FreshCityRouteTests
    {
        [UnityTest]
        public IEnumerator LocalizedControlsFitAfterSwitchingBothWays()
        {
            var init = Loc.InitializeAsync();
            yield return Until(() => init.IsCompleted, "initialize localization");
            init.GetAwaiter().GetResult();
            var original = LocalizationSettings.SelectedLocale;
            try
            {
                yield return LoadMap();
                var menu = Find<MenuController>();
                var map = Find<MapController>();
                var districts = map.GetComponentsInChildren<LocalizedText>();
                var popups = Field<IDictionary<PopupType, BasePopup>>(m_popups, "m_popupMap");
                menu.ToggleTarget.GetComponent<Toggle>().isOn = true;
                Assert.That(districts.Length, Is.EqualTo(8));
                float englishWidth = 0;
                foreach (var code in new[] { "en", "uk", "en" })
                {
                    LocalizationSettings.SelectedLocale = LocalizationSettings.Instance.GetLocale(code);
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    Assert.That(Loc.CurrentLanguage, Is.EqualTo(code));
                    foreach (var item in menu.GetComponentsInChildren<MenuElementController>())
                        CheckLine(item.GetComponentInChildren<TMP_Text>(), UiTypography.MenuItem);
                    if (englishWidth == 0) englishWidth = menu.Panel.rect.width;
                    else if (code == "uk") Assert.That(menu.Panel.rect.width, Is.GreaterThan(englishWidth));
                    else Assert.That(menu.Panel.rect.width, Is.EqualTo(englishWidth));

                    var badges = new List<Rect>();
                    foreach (var binding in districts)
                    {
                        var label = binding.GetComponent<TMP_Text>();
                        Assert.That(label.text, Is.EqualTo(Loc.Get(binding.Key)));
                        CheckLine(label, UiTypography.MapLabel);
                        var badge = (RectTransform)label.transform.parent;
                        Assert.That(badge.rect.width, Is.GreaterThanOrEqualTo(label.preferredWidth + 46), label.text);
                        var area = WorldRect(badge);
                        Assert.That(badges.Any(other => other.Overlaps(area)), Is.False, label.text);
                        badges.Add(area);
                    }

                    foreach (var (type, popup) in popups)
                    {
                        if (type is PopupType.Curtains or PopupType.Journal or PopupType.Restoration) continue;
                        CheckHeader(popup.Panel);
                        foreach (var actions in popup.Panel.GetComponentsInChildren<AdaptiveActions>())
                            CheckActions(actions);
                    }
                }

                OpenMenu(MenuElement.Buildings);
                var buildings = Find<BuildingsPopup>();
                Click(buildings.GetComponentsInChildren<BuildingListRow>()[0], "m_button");
                Click(buildings.GetComponentsInChildren<BuildingListRow>()[1], "m_button");
                var confirm = buildings.GetComponentInChildren<GoToBuildingPopup>();
                var visit = (RectTransform)confirm.transform.Find("Visit building");
                foreach (var code in new[] { "uk", "en" })
                {
                    LocalizationSettings.SelectedLocale = LocalizationSettings.Instance.GetLocale(code);
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    CheckHeader(visit);
                    CheckActions(visit.GetComponent<AdaptiveActions>());
                    Assert.That(visit.Find("Go to building/Label").GetComponent<TMP_Text>().text,
                        Is.EqualTo(Loc.Get(LocKeys.Common.Go)));
                }
                m_popups.CloseAllPopups();
                foreach (var code in new[] { "uk", "en" })
                {
                    LocalizationSettings.SelectedLocale = LocalizationSettings.Instance.GetLocale(code);
                    foreach (var type in new[] { PopupType.Journal, PopupType.Restoration })
                    {
                        TapTarget(type == PopupType.Restoration
                            ? GameObject.Find("RestorationHud").transform
                            : MessageCenter());
                        Assert.That(m_popups.IsShowing(type), Is.True);
                        yield return null;
                        Canvas.ForceUpdateCanvases();
                        CheckHeader(popups[type].Panel);
                        m_popups.CloseAllPopups();
                    }
                }

                var reset = Find<ConfirmResetProgress>().Panel.GetComponentInChildren<AdaptiveActions>();
                var caption = reset.transform.GetChild(1).GetComponentInChildren<TMP_Text>();
                string action = caption.text;
                caption.text = "OK";
                Canvas.ForceUpdateCanvases();
                Assert.That(reset.Stacked, Is.False);
                caption.text = "Підтвердити скидання";
                Canvas.ForceUpdateCanvases();
                Assert.That(reset.Stacked, Is.True);
                CheckActions(reset);
                caption.text = action;

                var header = reset.GetComponentInParent<PopupHeader>();
                var originalTitle = header.Title.text;
                float initialHeight = header.Title.rectTransform.parent.GetComponent<LayoutElement>().preferredHeight;
                header.Title.text = "ПІДТВЕРДИТИ СКИДАННЯ ПРОГРЕСУ МІСТА?";
                Canvas.ForceUpdateCanvases();
                header.Title.ForceMeshUpdate();
                Assert.That(header.Title.textInfo.lineCount, Is.EqualTo(2));
                Assert.That(header.Title.rectTransform.rect.height, Is.GreaterThan(initialHeight));
                Assert.That(header.Title.isTextOverflowing, Is.False);
                header.Title.text = originalTitle;
            }
            finally { LocalizationSettings.SelectedLocale = original; }
        }

        private static Rect WorldRect(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        private static void CheckLine(TMP_Text label, float size)
        {
            label.ForceMeshUpdate();
            Assert.That(label.characterHorizontalScale, Is.EqualTo(1f), label.text);
            Assert.That(label.fontSize, Is.EqualTo(size).Within(.01f), label.text);
            Assert.That(label.textInfo.lineCount, Is.EqualTo(1), label.text);
            Assert.That(label.isTextOverflowing || label.isTextTruncated, Is.False, label.text);
            Assert.That(label.preferredWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width + 1), label.text);
        }

        private static void CheckHeader(RectTransform panel)
        {
            var header = panel.GetComponent<PopupHeader>();
            Assert.That(header, Is.Not.Null, panel.parent.name);
            var label = header.Title;
            Assert.That(label.font, Is.SameAs(UI.Config.UIConfig.Instance.TutorialArtwork.Heading));
            CheckLine(label, UiTypography.Title);
            var rect = label.rectTransform;
            float expectedY = panel.Find("Header") ? -5f : -92f;
            Assert.That(rect.anchoredPosition.y / rect.localScale.y, Is.EqualTo(expectedY).Within(.01f), label.text);
            var title = WorldRect(rect);
            var close = WorldRect((RectTransform)panel.Find("Close"));
            Assert.That(title.xMax, Is.LessThan(close.xMin), label.text);
            Assert.That(title.center.x, Is.EqualTo(WorldRect(panel).center.x).Within(1), label.text);
        }

        private static void CheckActions(AdaptiveActions actions)
        {
            var buttons = actions.GetComponentsInChildren<Button>().Where(b => b.name != "Close").ToArray();
            Assert.That(buttons.Length, Is.EqualTo(2));
            var first = WorldRect((RectTransform)buttons[0].transform);
            var second = WorldRect((RectTransform)buttons[1].transform);
            Assert.That(first.Overlaps(second), Is.False);
            foreach (var button in buttons)
            {
                var label = button.GetComponentInChildren<TMP_Text>();
                CheckLine(label, UiTypography.Action);
                Assert.That(((RectTransform)button.transform).rect.width - label.preferredWidth,
                    Is.GreaterThanOrEqualTo(39), label.text);
            }
        }
    }
}

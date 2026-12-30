using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Data.Enum;
using Data.Narrative;
using UI.Popup.Info;
using MadByteLabs.Localization;
using MadByteLabs.Tutorial;
using NUnit.Framework;
using TMPro;
using UI;
using UI.Tutorial;
using Unity.Localization;
using UnityEngine;
using UnityEngine.TestTools;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class FreshCityRouteTests
    {
        [UnityTest]
        public IEnumerator LanguageChangeKeepsHeldDialogueAndJournalState()
        {
            var init = Loc.InitializeAsync();
            yield return Until(() => init.IsCompleted, "initialize localization");
            init.GetAwaiter().GetResult();
            var original = LocalizationSettings.SelectedLocale;
            try
            {
                var en = LocalizationSettings.Instance.GetLocale("en");
                var uk = LocalizationSettings.Instance.GetLocale("uk");
                LocalizationSettings.SelectedLocale = en;
                yield return LoadMap();
                yield return Hint(Find<TutorialController>(), "city.map");
                TapTarget(GameObject.Find("Tutorial Overlay/Instruction/Skip").transform);
                yield return EnterCityCore();
                yield return Until(() => GameObject.Find("DialogueCard") &&
                    GameObject.Find("DialogueCard").GetComponent<CanvasGroup>().alpha == 1, "HQ introduction");
                yield return null;

                var journal = (IDialogueJournal)m_data;
                var entry = journal.Entries.Single();
                var card = GameObject.Find("DialogueCard").transform;
                TapTarget(card);
                var message = card.Find("Message").GetComponent<TMP_Text>();
                Assert.That(message.text, Is.EqualTo(entry.Text));
                LocalizationSettings.SelectedLocale = uk;
                yield return null;
                string translated = Loc.Get("Dialogue." + entry.Id);
                Assert.That(translated, Is.Not.EqualTo(entry.Text));
                Assert.That(message.text, Is.EqualTo(translated));
                Assert.That(card.Find("Speaker").GetComponent<TMP_Text>().text,
                    Is.EqualTo(Loc.Get(LocKeys.Characters.Speaker.Marcus.Name)));
                Assert.That(card.Find("Role").GetComponent<TMP_Text>().text,
                    Is.EqualTo(Loc.Get(LocKeys.Characters.Speaker.Marcus.Role)));
                Assert.That(card.Find("Paused").gameObject.activeSelf, Is.True);
                Assert.That(journal.UnreadCount, Is.EqualTo(1));
                TapTarget(MessageCenter());
                yield return new WaitForSecondsRealtime(.5f);
                var panel = Find<JournalPopup>().Panel;
                var row = panel.Find("Entries/Message0");
                Assert.That(row.Find("Preview").GetComponent<TMP_Text>().text, Is.EqualTo(translated));
                TapTarget(panel.Find("Entries/Filter"));
                LocalizationSettings.SelectedLocale = en;
                yield return null;
                TapTarget(panel.Find("Speakers/Speaker1"));
                LocalizationSettings.SelectedLocale = uk;
                yield return null;
                Assert.That(panel.Find("Entries/Filter").GetComponentInChildren<TMP_Text>().text,
                    Does.Contain(Loc.Get(LocKeys.Characters.Speaker.Marcus.Name)));
                Assert.That(journal.UnreadCount, Is.EqualTo(1));
                TapTarget(row);
                yield return null;
                var detail = panel.Find("Detail/Text").GetComponent<TMP_Text>();
                Assert.That(detail.text, Is.EqualTo(translated));
                Assert.That(journal.UnreadCount, Is.Zero);
                LocalizationSettings.SelectedLocale = en;
                yield return null;
                Assert.That(detail.text, Is.EqualTo(entry.Text));
                Assert.That(journal.Entries.Single().Id, Is.EqualTo(entry.Id));
                Assert.That(journal.Entries.Single().Text, Is.EqualTo(entry.Text));
                Assert.That(journal.UnreadCount, Is.Zero);
                Assert.That(NarrativeText.Line("retired.line", entry.Text), Is.EqualTo(entry.Text));
            }
            finally { LocalizationSettings.SelectedLocale = original; }
        }

        [UnityTest]
        public IEnumerator TutorialChangesLanguageWithoutMovingFocusOrAdvancingProgress()
        {
            var init = Loc.InitializeAsync();
            yield return Until(() => init.IsCompleted, "initialize localization");
            init.GetAwaiter().GetResult();
            var original = LocalizationSettings.SelectedLocale;
            try
            {
                LocalizationSettings.SelectedLocale = LocalizationSettings.Instance.GetLocale("en");
                yield return LoadMap();
                var guide = Find<TutorialController>();
                yield return Hint(guide, "city.map");
                var card = GameObject.Find("Tutorial Overlay/Instruction").transform;
                var title = card.Find("Title").GetComponent<TMP_Text>();
                var body = card.Find("Message").GetComponent<TMP_Text>();
                var skip = card.Find("Skip").GetComponent<TMP_Text>();

                IEnumerator Switch(string code)
                {
                    var step = guide.Runner.Current;
                    var focus = guide.FindTarget("focus");
                    int completed = guide.Runner.CompletedCount;
                    string previous = title.text;
                    LocalizationSettings.SelectedLocale = LocalizationSettings.Instance.GetLocale(code);
                    yield return Until(() => title.text != previous, "refresh visible tutorial");
                    yield return Hint(guide, step.Id);
                    Assert.That(guide.Runner.CompletedCount, Is.EqualTo(completed));
                    Assert.That(guide.FindTarget("focus"), Is.SameAs(focus));
                    Assert.That(body.text, Is.EqualTo(Loc.Get(step.Message + "_body")));
                    Assert.That(skip.text, Is.EqualTo(Loc.Get(LocKeys.Tutorial.Skip)));
                }

                yield return Switch("uk");
                Assert.That(title.text, Is.EqualTo(Loc.Get(LocKeys.Tutorial.City.Map)));
                yield return EnterCityCore();
                yield return Build(BuildingType.EnergyFarm);
                yield return Hint(guide, "yard.plot");
                yield return Build(BuildingType.ScrapYard);
                yield return Hint(guide, "storage.wait");
                Assert.That(title.text, Does.Contain(UiNames.Resource(GameResourceType.Scrap)));
                yield return Switch("en");
                Assert.That(title.text, Does.Contain(UiNames.Resource(GameResourceType.Scrap)));
                Advance(80);
                yield return Hint(guide, "storage.plot");
            }
            finally { LocalizationSettings.SelectedLocale = original; }
        }

        [UnityTest]
        public IEnumerator TutorialCardsHaveDistinctKeysAndFitBothLanguages()
        {
            var sequence = Resources.Load<TutorialSequence>("CityCoreTutorial");
            Assert.That(sequence.GetStorageKey("default"), Is.EqualTo("MBL.Tutorial/default/after.city-core/1"));
            var steps = sequence.Build();
            var hints = typeof(CityTutorial).GetFields(BindingFlags.Static | BindingFlags.NonPublic)
                .Where(field => field.FieldType == typeof(TutorialStep))
                .Select(field => (TutorialStep)field.GetValue(null)).ToArray();
            Assert.That(steps.Length, Is.EqualTo(21));
            Assert.That(hints.Length, Is.EqualTo(18));
            Assert.That(steps.Concat(hints).Select(step => step.Message), Is.Unique);

            var init = Loc.InitializeAsync();
            yield return Until(() => init.IsCompleted, "initialize localization");
            init.GetAwaiter().GetResult();
            yield return LoadMap();
            var guide = Find<TutorialController>();
            yield return Hint(guide, "city.map");
            var overlay = Find<CityTutorialOverlay>();
            var card = GameObject.Find("Tutorial Overlay/Instruction").transform;
            var original = LocalizationSettings.SelectedLocale;
            var resolve = guide.ResolveText;
            var overflow = new List<string>();
            try
            {
                foreach (string code in new[] { "en", "uk" })
                {
                    LocalizationSettings.SelectedLocale = LocalizationSettings.Instance.GetLocale(code);
                    var args = new Dictionary<string, object>
                    {
                        ["cost"] = Loc.Get(LocKeys.Common.ResourceAmount, "100", UiNames.Resource(GameResourceType.Scrap)),
                        ["building"] = UiNames.Building(BuildingType.EnergyFarm)
                    };
                    guide.ResolveText = key => Loc.Get(key, args);
                    overlay.Hide();
                    foreach (var step in steps.Concat(hints))
                    {
                        if (hints.Contains(step)) overlay.ShowHint(step, () => { });
                        else overlay.Show(step);
                        Canvas.ForceUpdateCanvases();
                        foreach (var key in new[] { step.Message, step.Message + "_body" })
                        {
                            Assert.That(Loc.HasKey(key), Is.True, key);
                            Assert.That(guide.ResolveText(key), Is.Not.Empty.And.Not.EqualTo(key).And.Not.Contain("{"), key);
                        }
                        foreach (var label in card.GetComponentsInChildren<TMP_Text>())
                        {
                            label.ForceMeshUpdate();
                            if (label.isTextOverflowing || label.isTextTruncated)
                                overflow.Add($"{code} {step.Message} {label.name} {label.text}");
                        }
                    }
                }
                Assert.That(overflow, Is.Empty, string.Join("\n", overflow));
            }
            finally
            {
                overlay.Hide();
                guide.ResolveText = resolve;
                LocalizationSettings.SelectedLocale = original;
                overlay.Show(guide.Runner.Current);
            }
        }
    }
}

using System;
using System.Collections;
using System.IO;
using System.Linq;
using Data.Enum;
using Data.Model;
using Data.Narrative;
using Data.Persistent;
using Data.Restoration;
using MadByteLabs.Localization;
using NUnit.Framework;
using UI;
using TMPro;
using UI.Enum;
using UI.Popup.Info;
using UnityEngine;
using UnityEngine.TestTools;
using R = Data.Enum.GameResourceType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class FreshCityRouteTests
    {
        private IEnumerator PrepareFinalDelivery(bool produceSupplies = false)
        {
            CreateSession(fastTimers: false);
            var city = UserData.CreateFresh(CityAssets);
            var sequence = Resources.Load<MadByteLabs.Tutorial.TutorialSequence>("CityCoreTutorial");
            city.Tutorial = new TutorialSave(sequence.GetStorageKey("local"), Array.Empty<string>(), true);
            city.TryIntroduceHeadquarters(m_data.UtcMilliseconds);
            var save = city.ToSave(1000000);
            var catalog = RestorationCatalog.Load();
            foreach (var goal in catalog.Objectives.Take(9))
            {
                if (goal.Delivery.Length > 0)
                    save.Restoration.Receipts.Add(new RestorationReceipt
                    {
                        Id = Guid.NewGuid().ToString("N"), ObjectiveId = goal.Id, ContentVersion = catalog.ContentVersion,
                        TimeMs = save.Time * 1000, Amounts = goal.Delivery
                    });
                catalog.Complete(save.Restoration, goal, save.Time * 1000);
            }
            save.Restoration.RecordOutput(R.Scrap, 120000);
            Assert.That(CityAssets.TryGetBuildingTemplateByType(BuildingType.MainBuilding, out var hq), Is.True);
            save.Buildings.Single(b => b.BuildingTemplateId == hq.Id).SetLevel(5);
            Place(save, BuildingType.Warehouse, 16);
            Place(save, BuildingType.Warehouse, 13);
            Place(save, BuildingType.Workshop, 15);
            Place(save, BuildingType.RadioTower, 5);
            if (produceSupplies)
            {
                Place(save, BuildingType.EnergyFarm, 14);
                Place(save, BuildingType.ScrapYard, 4);
            }
            Assert.That(m_loader.Save(save), Is.True);

            yield return StartMap();
            yield return Until(() => m_popups.IsShowing(PopupType.OfflineReward), "load earlier milestones");
            m_popups.CloseAllPopups();
            yield return Ready("Map");
            var journal = (IDialogueJournal)m_data;
            TapTarget(MessageCenter());
            yield return new WaitForSecondsRealtime(.5f);
            Assert.That(Find<JournalPopup>().Panel.Find("Entries/Archive"), Is.Null);
            m_popups.CloseAllPopups();
            yield return Ready("Map");
            foreach (var old in journal.Entries.ToArray()) journal.Read(old.Id);
            yield return EnterCityCore();
            Assert.That(m_data.RestorationArchiveUnlocked, Is.False);
            if (produceSupplies) yield break;
            yield return ExpandDistrictProtocol();
            m_data.UserResources.SetGameResource(R.Parts, 25000);
            m_data.UserResources.SetGameResource(R.Data, 6000);
            m_data.UserResources.InvokeUpdateResources();
            yield return null;
        }

        [UnityTest]
        public IEnumerator FinaleFromEmptyStoresAllowsAnotherUpgrade()
        {
            yield return PrepareFinalDelivery(produceSupplies: true);
            Assert.That((Stock(R.Parts), Stock(R.Data)), Is.EqualTo((0f, 0f)));
            Assert.That(m_data.GetRestorationQuote().Result, Is.EqualTo(DeliveryResult.InsufficientStock));
            foreach (int hours in new[] { 6, 12 })
            {
                yield return IndustryReturn(hours * 3600);
                var report = m_data.GetOfflineReward();
                Assert.That(report.Time, Is.EqualTo(hours * 3600));
                Assert.That(report.CompletedObjectives, Is.Empty);
                Assert.That(m_loader.Load(CityAssets).Restoration.Receipts.Any(r => r.ObjectiveId == "10"), Is.False);
                Assert.That(m_data.GetRestorationPreview().Status.IsReady, Is.EqualTo(hours == 12));
                Debug.Log($"PLAY_FINALE hours={hours} parts={Stock(R.Parts)} data={Stock(R.Data)}");
                m_popups.CloseAllPopups();
                yield return Ready("CityCore");
            }

            float parts = Stock(R.Parts), data = Stock(R.Data);
            yield return DeliverOpeningGoal("10", 0);
            Assert.That(Stock(R.Parts), Is.EqualTo(parts - 25000).Within(.002));
            Assert.That(Stock(R.Data), Is.EqualTo(data - 6000).Within(.002));
            yield return Until(() => GameObject.Find("DialogueCard") &&
                GameObject.Find("DialogueCard").GetComponent<CanvasGroup>().alpha == 1, "closing card");
            var card = GameObject.Find("DialogueCard").transform;
            TapTarget(card.Find("Close"));
            yield return Until(() => !card.gameObject.activeSelf, "return to the city");
            yield return Upgrade(BuildingType.ScrapYard);

            var loaded = Reopen("after-upgrade");
            Assert.That(loaded.UserBuildings.Single(b => b.Template.BuildingContext.BuildingType == BuildingType.ScrapYard).Level,
                Is.EqualTo(5));
            Assert.That(loaded.Restoration, Is.Null);
            Assert.That(loaded.HeadquartersRestored && loaded.RestorationArchiveUnlocked, Is.True);
            Assert.That(loaded.UserBuildingsData.Economy.Production(R.Data, 100), Is.EqualTo(110));
            Assert.That(m_loader.Load(CityAssets).Restoration.Receipts.Count(r => r.ObjectiveId == "10"), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator RestorationFinaleRequiresSavedDeliveryAndKeepsTheCity()
        {
            yield return PrepareFinalDelivery();
            var headquarters = GameObject.Find("HQ_Relay_Art");
            var original = headquarters.GetComponentsInChildren<Renderer>(true);
            var journal = (IDialogueJournal)m_data;
            TapTarget(GameObject.Find("RestorationHud").transform);
            var panel = m_popups.Restoration.Panel;
            yield return Until(() => panel.anchoredPosition == m_popups.Restoration.RestingPosition, "final objective");
            var action = panel.Find("Action");
            TapTarget(action);
            var blocked = Path.Combine(m_folder, "SaveModel.json.tmp");
            Directory.CreateDirectory(blocked);
            TapTarget(action);
            Directory.Delete(blocked);
            Assert.That(m_data.HeadquartersRestored || m_data.RestorationArchiveUnlocked, Is.False);
            Assert.That((Stock(R.Parts), Stock(R.Data)), Is.EqualTo((25000f, 6000f)));
            Assert.That(Reopen("retry").Restoration.ObjectiveId, Is.EqualTo("10"));

            TapTarget(action);
            TapTarget(action);
            yield return null;
            CollectionAssert.AreEqual(original, headquarters.GetComponentsInChildren<Renderer>(true));
            Assert.That(m_data.HeadquartersRestored && m_data.RestorationArchiveUnlocked, Is.True);
            Assert.That((Stock(R.Parts), Stock(R.Data)), Is.EqualTo((0f, 0f)));
            Assert.That(panel.Find("Title").GetComponent<TMP_Text>().text, Is.EqualTo(Loc.Get(LocKeys.Restoration.Restored)));
            AssertProtocolFits(panel);
            yield return CapturePilot("10-finale");
            TapTarget(action);
            yield return Ready("CityCore");
            yield return Until(() => GameObject.Find("DialogueCard") &&
                GameObject.Find("DialogueCard").GetComponent<CanvasGroup>().alpha == 1, "closing story");
            var card = GameObject.Find("DialogueCard").transform;
            var finalEntry = journal.Entries.Single(e => e.Milestone == "10");
            string closing = NarrativeText.Line(finalEntry.Id, finalEntry.Text);
            Assert.That(card.Find("Message").GetComponent<TMP_Text>().text, Is.EqualTo(closing));
            yield return CapturePilot("10-marcus");
            TapTarget(card.Find("Close"));
            yield return Until(() => !card.gameObject.activeSelf, "close Marcus");
            Assert.IsNull(GameObject.Find("RestorationHud"));
            TapTarget(MessageCenter());
            yield return new WaitForSecondsRealtime(.5f);
            var book = Find<JournalPopup>().Panel;
            var entries = book.Find("Entries");
            AssertProtocolFits(entries.Find("Filter"));
            AssertProtocolFits(entries.Find("Unread"));
            yield return CapturePilot("10-journal");
            AssertJournalHeader(entries, 0);
            Assert.That(entries.Find("Page").GetComponent<TMP_Text>().text, Is.EqualTo("1 / 3"));
            Assert.That(journal.Entries.Count(entry => entry.Milestone != null), Is.EqualTo(10));
            TapTarget(entries.Find("Message0"));
            Assert.That(book.Find("Detail/Text").GetComponent<TMP_Text>().text, Is.EqualTo(closing));
            TapTarget(book.Find("Detail/Back"));
            TapTarget(entries.Find("Next"));
            TapTarget(entries.Find("Next"));
            Assert.That(entries.Find("Message1").gameObject.activeSelf, Is.True);
            Assert.That(entries.Find("Message2").gameObject.activeSelf, Is.True);
            Assert.That(entries.Find("Message3").gameObject.activeSelf, Is.False);
            Assert.That(entries.Find("Next").GetComponent<UnityEngine.UI.Button>().interactable, Is.False);

            var loaded = Reopen("finished");
            Assert.That(loaded.HeadquartersRestored && loaded.RestorationArchiveUnlocked, Is.True);
            Assert.That(loaded.Restoration, Is.Null);
            Assert.That(((IDialogueJournal)loaded).Entries.Count(e => e.Milestone != null), Is.EqualTo(10));
            Assert.That(loaded.GetRestorationDeliveries().Count, Is.EqualTo(5));
            Assert.That(Building(BuildingType.MainBuilding).Level, Is.EqualTo(5));
            m_popups.CloseAllPopups();
            yield return Ready("CityCore");
            OpenMenu(MenuElement.CityOverview);
            yield return Ready("Map");
            yield return EnterCityCore();
            Assert.That(Building(BuildingType.MainBuilding).Level, Is.EqualTo(5));
            Assert.That(m_data.HeadquartersRestored, Is.True);
            Assert.That(m_loader.Load(CityAssets).Restoration.Receipts.Count(r => r.ObjectiveId == "10"), Is.EqualTo(1));
            m_data.ResetProgress();
            yield return null;
            Assert.That(m_data.HeadquartersRestored || m_data.RestorationArchiveUnlocked, Is.False);
        }
    }
}

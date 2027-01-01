using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Common.Enum;
using Data;
using Data.ContentLibrary;
using Data.ContentLibrary.Templates;
using Data.Enum;
using Data.Events;
using Data.Loader;
using Data.Model;
using Data.Processor;
using Data.Narrative;
using Data.Restoration;
using GameEnvironment.Controller;
using GameEnvironment.View;
using MadByteLabs.Tutorial;
using MadByteLabs.Localization;
using Unity.Localization;
using NUnit.Framework;
using SceneLoader;
using Sound;
using TMPro;
using UI;
using UI.Config;
using UI.Controller;
using UI.Enum;
using UI.Popup;
using UI.Popup.Confirmation;
using UI.Popup.Create;
using UI.Popup.Curtains;
using UI.Popup.Info;
using UI.Popup.Locked;
using UI.Popup.Offline;
using UI.Popup.Select;
using UI.Popup.Settings;
using UI.Popup.Upgrade;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class FreshCityRouteTests
    {
        private sealed class Ticks : IProcessor
        {
            public bool IsStarted { get; private set; }
            public event Action OnProcess;
            public int Seconds { get; private set; }
            public int Milliseconds { get; set; }

            public void StartProcess(float tickTime)
            {
                Assert.That(tickTime, Is.EqualTo(1));
                Assert.That(IsStarted, Is.False);
                IsStarted = true;
            }

            public void StopProcess() => IsStarted = false;

            public void ElapseOffline(int seconds)
            {
                Assert.That(IsStarted, Is.False);
                Seconds += seconds;
            }

            public void Step()
            {
                Assert.That(IsStarted, Is.True);
                Seconds++;
                OnProcess.Invoke();
            }
        }

        private ConstructionBalanceTemplate m_balance;
        private ApplicationData m_data;
        private Ticks m_ticks;
        private PopupManager m_popups;
        private string m_folder;
        private UserDataLoader m_loader;
        private int m_start;

        private void CreateSession(bool fastTimers = true, DialogueCatalog dialogue = null,
            RestorationCatalog restoration = null)
        {
            m_folder = Path.Combine(Path.GetTempPath(), "After-" + Guid.NewGuid().ToString("N"));
            var path = Path.Combine(m_folder, "SaveModel.json");
            m_ticks = new Ticks();
            m_start = 0;
            m_loader = new UserDataLoader(path);
            m_balance = UnityEngine.Object.Instantiate(Resources.Load<ConstructionBalanceTemplate>("ConstructionBalance"));
            if (fastTimers)
                JsonUtility.FromJsonOverwrite("{\"m_fastTimers\":true,\"m_crewCount\":3,\"m_queueCapacity\":0}", m_balance);
            m_data = new ApplicationData(m_loader, m_ticks,
                () => 1000000L + m_ticks.Seconds, () => m_ticks.Seconds,
                utcMilliseconds: () => (1000000L + m_ticks.Seconds) * 1000 + m_ticks.Milliseconds, balance: m_balance,
                dialogue: dialogue, restoration: restoration);
        }

        private IEnumerator LoadMap()
        {
            CreateSession();
            yield return StartMap();
            yield return Ready("Map");
        }

        private IEnumerator StartMap()
        {
            var loader = new AppSceneLoader();
            var ui = new UISystem(m_data, new GameEnvironment.Environment(m_data), loader);
            m_data.InitApplicationData(null);

            // SwitchToScene reuses the UI and leaves additive districts loaded. A fresh test city
            // must not inherit the previous session's overlay, camera or event targets.
            if (SceneManager.GetSceneByName(nameof(SceneName.UI)).isLoaded)
                yield return SceneManager.LoadSceneAsync(nameof(SceneName.UI), LoadSceneMode.Single);

            var loading = loader.SwitchToScene(SceneName.UI);
            yield return Until(() => loading.IsCompleted, "load UI");
            var startup = ui.ShowUI(loading.GetAwaiter().GetResult());
            yield return Until(() => startup.IsCompleted, "initialize map");
            startup.GetAwaiter().GetResult();
            m_popups = Find<GameUIController>().PopupManager;
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator DialogueLaunchCopyFitsEveryCardIncludingTheLongestVariants()
        {
            yield return LoadMap();
            var pack = Resources.Load<DialogueCatalog>("Narrative/Dialogue");
            Assert.That(pack, Is.Not.Null);
            var people = pack.Cast.Characters.ToDictionary(c => c.Id);
            var safeArea = Field<RectTransform>(Find<GameUIController>(), "m_safeArea");
            var view = new DialogueCardView(safeArea, Find<MenuController>().transform);
            var message = Field<TMP_Text>(view, "m_message");
            var role = Field<TMP_Text>(view, "m_role");
            var speaker = Field<TMP_Text>(view, "m_name");
            var portrait = Field<Image>(view, "m_portrait");
            int count = 0;
            var stories = RestorationStory.Load();
            Assert.That(pack.Lines.Length, Is.EqualTo(1380));
            Assert.That(stories.Length, Is.EqualTo(10));
            var init = Loc.InitializeAsync();
            yield return Until(() => init.IsCompleted, "initialize localization");
            init.GetAwaiter().GetResult();
            var original = LocalizationSettings.SelectedLocale;
            try
            {
                foreach (string code in new[] { "en", "uk" })
                {
                    LocalizationSettings.SelectedLocale = LocalizationSettings.Instance.GetLocale(code);
                    foreach (var line in pack.Lines.Concat(stories))
                    {
                        var person = people[line.SpeakerId];
                        var card = new DialogueCard(line.Id, null, person.Portrait, person.Id,
                            person.Names.Single(t => t.Locale == "en").Text, person.Roles.Single(t => t.Locale == "en").Text,
                            line.Translations.Single(t => t.Locale == "en").Text);
                        view.Show(card);
                        view.Read(1);
                        string key = "Dialogue." + line.Id;
                        Assert.That(Loc.HasKey(key), Is.True, key);
                        Assert.That(message.text, Is.EqualTo(Loc.Get(key)), key);
                        if (code == "en")
                        {
                            Assert.That(message.text, Is.EqualTo(card.Text), key);
                            Assert.That(speaker.text, Is.EqualTo(card.Speaker), key);
                            Assert.That(role.text, Is.EqualTo(card.Role), key);
                        }
                        else
                        {
                            Assert.That(message.text, Is.Not.EqualTo(card.Text), key);
                            Assert.That(speaker.text, Is.Not.EqualTo(card.Speaker), key);
                            Assert.That(role.text, Is.Not.EqualTo(card.Role), key);
                        }
                        Assert.That(portrait.sprite, Is.SameAs(person.Portrait), line.Id);
                        Assert.That(portrait.preserveAspect, Is.True);
                        foreach (var label in new[] { message, role, speaker })
                        {
                            label.ForceMeshUpdate();
                            Assert.That(label.isTextOverflowing, Is.False, line.Id);
                            Assert.That(label.isTextTruncated, Is.False, line.Id);
                            Assert.That(label.textBounds.size.y, Is.LessThanOrEqualTo(label.rectTransform.rect.height + 1),
                                line.Id);
                        }
                        if (++count % 50 == 0)
                            yield return null;
                    }
                }
            }
            finally
            {
                LocalizationSettings.SelectedLocale = original;
                view.Hide();
            }
            Assert.That(count, Is.EqualTo(2 * (pack.Lines.Length + stories.Length)));
        }

        [UnityTest]
        public IEnumerator DialogueLaunchResumesTheSameCardAndMeasuresSteadyUpdates()
        {
            yield return LoadMap();
            yield return Hint(Find<TutorialController>(), "city.map");
            TapTarget(GameObject.Find("Tutorial Overlay/Instruction/Skip").transform);
            yield return EnterCityCore();
            yield return Until(() => GameObject.Find("DialogueCard") &&
                GameObject.Find("DialogueCard").GetComponent<CanvasGroup>().alpha == 1, "launch introduction");
            yield return null;
            var journal = (IDialogueJournal)m_data;
            var intro = journal.Entries.Single();
            Assert.That(intro.Id, Does.StartWith("dlg.hq.introduce."));
            var card = GameObject.Find("DialogueCard").transform;
            Assert.That(card.Find("Portrait").GetComponent<Image>().sprite.name, Is.EqualTo("Marcus"));
            m_data.SetFocus(false);
            m_data.SetPaused(true);
            m_data.SetFocus(true);
            yield return null;
            Assert.That(m_ticks.IsStarted, Is.False);
            Assert.That(card.gameObject.activeInHierarchy, Is.False);
            m_ticks.ElapseOffline(2);
            m_data.SetPaused(false);
            yield return Until(() => m_popups.IsShowing(PopupType.OfflineReward), "offline report before Marcus");
            Assert.That(card.gameObject.activeInHierarchy, Is.False);
            m_popups.CloseAllPopups();
            yield return Ready("CityCore");
            yield return Until(() => card.gameObject.activeInHierarchy, "resume Marcus after pause");
            Assert.That(journal.Entries.Single().Id, Is.EqualTo(intro.Id));
            Assert.That(card.Find("Message").GetComponent<TMP_Text>().text,
                Is.EqualTo(NarrativeText.Line(intro.Id, intro.Text)));

            // Measure the hot path separately from text layout, disk checkpoints and the rest of the frame.
            var presenter = Field<DialoguePresenter>(Find<GameUIController>(), "m_dialogue");
            const int samples = 240;
            presenter.Tick(false, .001f);
            var timer = System.Diagnostics.Stopwatch.StartNew();
            long start = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < samples; i++)
                presenter.Tick(false, .001f);
            long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
            timer.Stop();
            var pack = Resources.Load<DialogueCatalog>("Narrative/Dialogue");
            var textures = pack.Cast.Characters.Select(c => c.Portrait.texture).Distinct().ToArray();
            long portraits = textures.Sum(t => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t));
            Debug.Log($"NARRATIVE_QA samples={samples} tick_us={timer.Elapsed.TotalMilliseconds * 1000 / samples:F3} " +
                $"allocated_bytes={bytes} portrait_bytes={portraits} textures={textures.Length}");
            Assert.That(textures.Length, Is.EqualTo(9));
            Assert.That(card.gameObject.activeInHierarchy, Is.True);
            Assert.That(journal.UnreadCount, Is.EqualTo(1));
            TapTarget(card.Find("Close"));
            yield return Until(() => !card.gameObject.activeSelf, "close resumed introduction");
            Assert.That(journal.UnreadCount, Is.Zero);
            var saved = m_loader.Load(Resources.Load<AssetLibrary>("AssetLibrary"));
            Assert.That(saved.Dialogue.Read.Single(), Is.EqualTo(intro.Id));
            Assert.That(saved.PreviewDialogue, Is.Null);
        }

        [UnityTest]
        public IEnumerator DialoguePilotInForeground() => PlayPilot(offline: false);

        [UnityTest]
        public IEnumerator DialoguePilotAfterOfflineWork() => PlayPilot(offline: true);

        private IEnumerator PlayPilot(bool offline)
        {
            var pack = DialoguePreview.Pilot;
            CreateSession(dialogue: pack);
            yield return StartMap();
            yield return Ready("Map");
            yield return Hint(Find<TutorialController>(), "city.map");
            TapTarget(GameObject.Find("Tutorial Overlay/Instruction/Skip").transform);
            yield return EnterCityCore();
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            var journal = (IDialogueJournal)m_data;

            IEnumerator ReadCard(string key, string name)
            {
                yield return Until(() => GameObject.Find("DialogueCard") &&
                    GameObject.Find("DialogueCard").GetComponent<CanvasGroup>().alpha == 1, key);
                yield return null;
                var card = GameObject.Find("DialogueCard").transform;
                var entry = journal.Entries.First();
                var line = pack.Lines.Single(l => l.Id == entry.Id);
                Assert.That(line.EventKey, Is.EqualTo(key));
                Assert.That(entry.Speaker, Is.EqualTo(name));
                Assert.That(card.Find("Speaker").GetComponent<TMP_Text>().text,
                    Is.EqualTo(NarrativeText.Name(entry.SpeakerId, name)));
                Assert.That(card.Find("Portrait").GetComponent<Image>().sprite, Is.SameAs(entry.Portrait));
                var body = card.Find("Message").GetComponent<TMP_Text>();
                Assert.That(body.text, Is.EqualTo(line.Translations.Single().Text));
                Assert.That(body.text, Is.EqualTo(entry.Text));
                foreach (var variant in pack.Lines.Where(l => l.EventKey == key))
                {
                    body.text = variant.Translations.Single().Text;
                    body.ForceMeshUpdate();
                    Assert.That(body.isTextOverflowing, Is.False, variant.Id);
                }
                body.text = entry.Text;
                TapTarget(card.Find("Close"));
                yield return Until(() => !card.gameObject.activeSelf, "dismiss " + key);
                Assert.That(journal.UnreadCount, Is.Zero);
            }

            IEnumerator FinishWork(string plot, ConstructionJobKind kind)
            {
                Assert.That(m_data.ActiveJobs.Single().Kind, Is.EqualTo(kind));
                if (offline)
                {
                    m_data.SetPaused(true);
                    m_ticks.ElapseOffline(63);
                    m_data.SetPaused(false);
                    yield return Until(() => m_popups.IsShowing(PopupType.OfflineReward), "offline " + kind);
                    Assert.That(GameObject.Find("DialogueCard"), Is.Null);
                    m_popups.CloseAllPopups();
                    yield return Ready("CityCore");
                }
                else
                    FinishJob(plot, kind);

                var completed = m_data.NarrativeEvents.Last();
                Assert.That(completed.PlotId, Is.EqualTo(plot));
                Assert.That(completed.Source, Is.EqualTo(offline
                    ? NarrativeEventSource.OfflineCompletion : NarrativeEventSource.Player));
            }

            yield return ReadCard(NarrativeEvent.HeadquartersKey, "Marcus");
            // Fund only the test profile. The player build retains the normal economy and timers.
            Building(BuildingType.MainBuilding).SetLevel(4);
            foreach (var type in new[] { BuildingType.EnergyFarm, BuildingType.WaterExtractor })
            {
                string name = type == BuildingType.EnergyFarm ? "Tessa" : "Elias";
                var plot = m_data.UserPlaceHolderData.Values.First(p =>
                    p.DistrictOwner == DistrictName.CityCore && p.Status == PlaceHolderStatus.Unlocked);
                Assert.That(assets.TryGetBuildingTemplateByType(type, out var template), Is.True);
                var costs = m_data.GetCreateBuildingContext(template).Resources;
                if (costs != null)
                    foreach (var cost in costs)
                        m_data.UserResources.SetGameResource(cost.ResourceType, cost.RequireAmount);
                m_data.BuildingProcess(new BuildingProcessEventArgs(plot.Id, template.Id,
                    BuildingActionType.CreateBuildingRequest));
                yield return FinishWork(plot.Id, ConstructionJobKind.Build);
                yield return ReadCard("build." + type, name);

                var building = Building(type);
                foreach (var cost in m_data.GetUpgradeBuildingContext(building).RequirementsModel.Resources)
                    m_data.UserResources.SetGameResource(cost.ResourceType, cost.RequireAmount);
                m_data.BuildingProcess(m_data.GetUpgradeBuildingContext(building).Request);
                yield return FinishWork(plot.Id, ConstructionJobKind.Upgrade);
                yield return ReadCard("upgrade." + type + ".2", name);
                m_data.BuildingProcess(new BuildingProcessEventArgs(plot.Id, template.Id,
                    BuildingActionType.DismantleBuildingRequest));
                yield return ReadCard("dismantle." + type, name);
            }

            var rubble = m_data.UserPlaceHolderData.Values.Single(p =>
                p.DistrictOwner == DistrictName.CityCore && p.HasRubble);
            m_data.UserResources.SetGameResource(GameResourceType.Scrap, 150);
            m_data.UserResources.SetGameResource(GameResourceType.Parts, 10);
            m_data.UserResources.SetGameResource(GameResourceType.Data, 10);
            m_data.UnlockPlaceHolder(new UnlockPlaceholderEventArgs(rubble.Id));
            yield return FinishWork(rubble.Id, ConstructionJobKind.ClearRubble);
            yield return ReadCard("clear.rubble", "Viktor");

            var save = m_loader.Load(assets);
            Assert.That(save.Dialogue.Decisions, Is.Empty);
            var restored = new DialogueProgress(save.PreviewDialogue);
            restored.PrepareJournal(DialogueSelector.Create(pack), new NarrativeEventLog(save.NarrativeEvents),
                save.NarrativeEvents);
            restored.MarkSaved();
            Assert.That(restored.Pending, Is.Empty);
            Assert.That(restored.UnreadCount, Is.Zero);
            Assert.That(restored.Snapshot().Read.Length, Is.EqualTo(8));
            Assert.That(restored.Entries.Single().Kind, Is.EqualTo(NarrativeEventKind.HeadquartersIntroduced));
            CollectionAssert.AreEqual(journal.Entries.Select(e => e.Id), restored.Entries.Select(e => e.Id));
        }

        private IEnumerator PrepareDialogueBurst()
        {
            CreateSession(dialogue: DialoguePreview.Catalog);
            yield return StartMap();
            yield return Ready("Map");
            yield return Hint(Find<TutorialController>(), "city.map");
            TapTarget(GameObject.Find("Tutorial Overlay/Instruction/Skip").transform);
            yield return EnterCityCore();

            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            var plots = m_data.UserPlaceHolderData.Values.Where(p =>
                p.DistrictOwner == DistrictName.CityCore && p.Status == PlaceHolderStatus.Unlocked).ToArray();
            var types = new[] { BuildingType.EnergyFarm, BuildingType.ScrapYard, BuildingType.Warehouse };
            m_data.UserResources.SetGameResource(GameResourceType.Scrap, 100);
            for (int i = 0; i < types.Length; i++)
            {
                Assert.IsTrue(assets.TryGetBuildingTemplateByType(types[i], out var template));
                m_data.BuildingProcess(new BuildingProcessEventArgs(plots[i].Id, template.Id,
                    BuildingActionType.CreateBuildingRequest));
            }
            Assert.That(m_data.ActiveJobs.Count, Is.EqualTo(3));
            Advance(3);
            Assert.That(m_data.ActiveJobs, Is.Empty);
        }

        private static RectTransform MessageCenter()
        {
            Canvas.ForceUpdateCanvases();
            var menu = Find<MenuController>();
            var toggle = (RectTransform)menu.ToggleTarget;
            var button = (RectTransform)menu.transform.Find("Button_MessageCenter");
            Assert.That(menu.IsOpen, Is.False);
            Assert.That(toggle.Find("JournalUnread"), Is.Null);
            Assert.That(button.position.y, Is.EqualTo(toggle.position.y).Within(.01f));
            Assert.That(button.TransformPoint(Vector3.right * button.rect.xMin).x,
                Is.GreaterThan(toggle.TransformPoint(Vector3.right * toggle.rect.xMax).x));
            AssertWorkTarget(toggle);
            AssertWorkTarget(button);
            return button;
        }

        [UnityTest]
        public IEnumerator JournalIsAvailableOnMapBeforeMeetingAnyone()
        {
            yield return LoadMap();
            yield return Hint(Find<TutorialController>(), "city.map");
            TapTarget(GameObject.Find("Tutorial Overlay/Instruction/Skip").transform);
            yield return null;
            var button = MessageCenter();
            Assert.That(button.Find("JournalUnread").gameObject.activeSelf, Is.False);
            TapTarget(button);
            yield return new WaitForSecondsRealtime(.5f);
            var list = Find<JournalPopup>().Panel.Find("Entries");
            Assert.That(list.Find("Empty").gameObject.activeInHierarchy, Is.True);
            Assert.That(list.Find("Message0").gameObject.activeSelf, Is.False);
            AssertJournalHeader(list, 0);
        }

        private static void AssertJournalHeader(Transform list, int expected)
        {
            var unread = list.Find("Unread").GetComponent<TMP_Text>();
            Assert.That(unread.text, Is.EqualTo(Loc.Get(LocKeys.Journal.Unread, expected)));
            Assert.That(unread.raycastTarget, Is.False);
            Assert.That(unread.GetComponent<Button>(), Is.Null);
            Assert.That(list.Find("Archive"), Is.Null);
        }

        [UnityTest]
        public IEnumerator JournalFiltersAndReadsWithoutSuppressingNewCards()
        {
            yield return PrepareDialogueBurst();
            yield return Until(() => GameObject.Find("DialogueCard") &&
                GameObject.Find("DialogueCard").GetComponent<CanvasGroup>().alpha == 1, "HQ introduction");
            yield return null;
            var button = MessageCenter();
            var badge = button.Find("JournalUnread").GetComponent<Image>();
            Assert.That(badge.gameObject.activeSelf, Is.True);
            var menu = Find<MenuController>();
            Assert.That(badge.sprite, Is.SameAs(Field<Sprite>(menu, "m_unreadCircle")));
            Assert.That(badge.sprite, Is.Not.Null);
            Assert.That(badge.rectTransform.rect.width, Is.EqualTo(badge.rectTransform.rect.height));
            Assert.That(badge.raycastTarget, Is.False);
            var count = badge.GetComponentInChildren<TMP_Text>();
            Assert.That(count.text, Is.EqualTo("4"));
            menu.SetUnread(100);
            Assert.That(count.text, Is.EqualTo("99+"));
            menu.SetUnread(4);
            TapTarget(button);
            yield return new WaitForSecondsRealtime(.5f);
            var popup = Find<JournalPopup>();
            Assert.That(popup.IsActive, Is.True);
            var panel = popup.Panel;
            var list = panel.Find("Entries");
            var journal = (IDialogueJournal)m_data;
            Assert.That(journal.UnreadCount, Is.EqualTo(4));
            AssertWorkTarget(list.Find("Message0"));
            AssertWorkTarget(list.Find("Message3"));
            AssertJournalHeader(list, 4);
            TapTarget(list.Find("Filter"));
            yield return null;
            var option = panel.Find("Speakers").GetComponentsInChildren<Button>()
                .Single(b => b.GetComponentInChildren<TMP_Text>().text == Loc.Get(LocKeys.Characters.Speaker.Marcus.Name));
            TapTarget(option.transform);
            Assert.That(list.Find("Message1").gameObject.activeSelf, Is.False);
            AssertJournalHeader(list, 1);
            Assert.That(list.Find("Message0/Unread").GetComponent<Image>().enabled, Is.True);
            TapTarget(list.Find("Message0"));
            yield return null;
            var message = panel.Find("Detail/Text").GetComponent<TMP_Text>();
            Assert.That(message.text, Is.EqualTo(journal.Entries.Single(e => e.Speaker == "Marcus").Text));
            Assert.That(message.isTextOverflowing, Is.False);
            Assert.That(journal.UnreadCount, Is.EqualTo(3));
            yield return null;
            Assert.That(count.text, Is.EqualTo("3"));
            TapTarget(panel.Find("Detail/Back"));
            AssertJournalHeader(list, 0);
            Assert.That(list.Find("Message0").gameObject.activeSelf, Is.True);
            Assert.That(list.Find("Message0/Unread").GetComponent<Image>().enabled, Is.False);
            TapTarget(list.Find("Message0"));
            TapTarget(panel.Find("Detail/Back"));
            Assert.That(journal.UnreadCount, Is.EqualTo(3));
            TapTarget(panel.Find("Close"));
            yield return new WaitForSecondsRealtime(.6f);
            Assert.That(GameObject.Find("DialogueCard"), Is.Null);
            var saved = m_loader.Load(Resources.Load<AssetLibrary>("AssetLibrary"));
            Assert.That(saved.PreviewDialogue.Read.Single(), Is.EqualTo(journal.Entries.Single(e => e.Speaker == "Marcus").Id));
            Assert.That(saved.PreviewDialogue.Decisions.Count, Is.EqualTo(4));
            Assert.That(saved.PreviewDialogue.Inbox, Is.Empty);
            Assert.That(saved.Dialogue.Decisions, Is.Empty);
            foreach (var entry in journal.Entries)
                journal.Read(entry.Id);
            Assert.That(journal.Entries.Single().Kind, Is.EqualTo(NarrativeEventKind.HeadquartersIntroduced));
            yield return null;
            Assert.That(badge.gameObject.activeSelf, Is.False);

            TapTarget(MessageCenter());
            yield return new WaitForSecondsRealtime(.5f);
            Assert.That(list.Find("Next").gameObject.activeSelf, Is.False);
            m_data.UserResources.SetGameResource(GameResourceType.Scrap, 100);
            m_data.BuildingProcess(m_data.GetUpgradeBuildingContext(Building(BuildingType.EnergyFarm)).Request);
            Advance(3);
            yield return null;
            Assert.That(journal.Entries.Count, Is.EqualTo(2));
            Assert.That(journal.UnreadCount, Is.EqualTo(1));
            Assert.That(badge.gameObject.activeSelf, Is.True);
            Assert.That(count.text, Is.EqualTo("1"));
            yield return null;
            AssertJournalHeader(list, 1);
            Assert.That(list.Find("Next").gameObject.activeSelf, Is.False);
            Assert.That(list.Find("Message0/Name").GetComponent<TMP_Text>().text,
                Is.EqualTo(Loc.Get(LocKeys.Characters.Speaker.Tessa.Name)));
            Assert.That(list.Find("Message1/Name").GetComponent<TMP_Text>().text,
                Is.EqualTo(Loc.Get(LocKeys.Characters.Speaker.Marcus.Name)));
            TapTarget(panel.Find("Close"));
            yield return Until(() => GameObject.Find("DialogueCard") &&
                GameObject.Find("DialogueCard").GetComponent<CanvasGroup>().alpha == 1, "automatic upgrade reaction");
            Assert.That(GameObject.Find("DialogueCard/Message").GetComponent<TMP_Text>().text,
                Is.EqualTo(journal.Entries.First().Text));
        }

        [UnityTest]
        public IEnumerator DialogueCardFollowsTutorialAndAllowsGameplayWhileHeld()
        {
            CreateSession(dialogue: DialoguePreview.Catalog);
            yield return StartMap();
            yield return Ready("Map");
            Assert.That(GameObject.Find("DialogueCard"), Is.Null);
            yield return EnterCityCore();
            yield return Hint(Find<TutorialController>(), "power.plot");
            yield return new WaitForSecondsRealtime(.5f);
            Assert.That(GameObject.Find("DialogueCard"), Is.Null);
            TapTarget(GameObject.Find("Tutorial Overlay/Instruction/Skip").transform);
            yield return Until(() => GameObject.Find("DialogueCard") &&
                GameObject.Find("DialogueCard").GetComponent<CanvasGroup>().alpha == 1, "HQ introduction");
            yield return null;
            var root = (RectTransform)GameObject.Find("DialogueCard").transform;
            var message = root.Find("Message").GetComponent<TMP_Text>();
            Assert.That(root.Find("Speaker").GetComponent<TMP_Text>().text, Is.EqualTo("Marcus"));
            Assert.That(root.Find("Portrait").GetComponent<Image>().sprite, Is.Not.Null);
            Assert.That(message.isTextOverflowing, Is.False);
            var safe = ((RectTransform)root.parent).rect;
            Assert.That(root.rect.height * root.localScale.y, Is.LessThanOrEqualTo(safe.height * .25f + .1f));
            Assert.That(root.anchoredPosition.y, Is.Positive);
            AssertWorkTarget(root);
            AssertWorkTarget(root.Find("Close"));
            AssertWorkTarget(GameObject.Find("WorkQueueHud").transform);

            string original = message.text;
            message.text = "I’m Marcus. I coordinate the crews here. Once the lights come on, look up at the windows. You’ll see how many people were waiting.";
            yield return null;
            Assert.That(message.isTextOverflowing, Is.False);
            message.text = original;
            TapTarget(root);
            var bar = root.Find("Time/Remaining");
            float remaining = bar.localScale.x;
            yield return new WaitForSecondsRealtime(.35f);
            Assert.That(bar.localScale.x, Is.EqualTo(remaining).Within(.001f));
            var plot = m_data.UserPlaceHolderData.Values.First(p =>
                p.DistrictOwner == DistrictName.CityCore && p.Status == PlaceHolderStatus.Unlocked);
            SelectPlot(plot.Id);
            yield return null;
            Assert.That(root.gameObject.activeInHierarchy, Is.False);
            m_popups.CloseAllPopups();
            yield return Ready("CityCore");
            yield return Until(() => root.gameObject.activeInHierarchy, "resume held card");
            TapTarget(root.Find("Close"));
            yield return Until(() => !root.gameObject.activeSelf, "dismiss card");

            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            var save = m_loader.Load(assets);
            Assert.That(save.Dialogue.Decisions, Is.Empty);
            Assert.That(save.PreviewDialogue.Presented.Single(), Does.StartWith("preview.intro.MainBuilding"));
            Assert.That(assets.TryGetBuildingTemplateByType(BuildingType.EnergyFarm, out var farm), Is.True);
            m_data.BuildingProcess(new BuildingProcessEventArgs(plot.Id, farm.Id, BuildingActionType.CreateBuildingRequest));
            Advance(3);
            yield return Until(() => root.gameObject.activeSelf && root.GetComponent<CanvasGroup>().alpha == 1,
                "technician after work");
            Assert.That(root.Find("Speaker").GetComponent<TMP_Text>().text, Is.EqualTo("Tessa"));
            double shown = Time.unscaledTimeAsDouble;
            yield return Until(() => !root.gameObject.activeSelf, "automatic dismissal");
            Assert.That(Time.unscaledTimeAsDouble - shown, Is.InRange(8.9d, 10.5d));
        }

        [UnityTest]
        public IEnumerator DialogueInterruptedByScrapHintStaysUnreadWithoutFlashingAgain()
        {
            yield return LoadMap();
            yield return EnterCityCore();
            var guide = Find<TutorialController>();
            yield return Hint(guide, "power.plot");
            yield return Build(BuildingType.EnergyFarm);
            yield return Hint(guide, "yard.plot");

            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            var plot = guide.FindTarget("focus").GetComponent<PlaceHolder>();
            Assert.That(assets.TryGetBuildingTemplateByType(BuildingType.ScrapYard, out var yard), Is.True);
            m_data.BuildingProcess(new BuildingProcessEventArgs(plot.Id, yard.Id,
                BuildingActionType.CreateBuildingRequest));
            yield return Until(() => GameObject.Find("DialogueCard") &&
                GameObject.Find("DialogueCard").GetComponent<CanvasGroup>().alpha == 1, "Marcus during construction");
            var journal = (IDialogueJournal)m_data;
            var feed = (IDialogueFeed)m_data;
            var intro = journal.Entries.Single(e => e.Id.StartsWith("dlg.hq.introduce."));
            // The portrait finishes sliding after the frame itself becomes opaque.
            yield return new WaitForSecondsRealtime(.5f);
            Assert.That(m_loader.Load(assets).Dialogue.Presented, Does.Contain(intro.Id));
            Assert.That(feed.IsCurrent(intro.Id), Is.True);

            Advance(3);
            yield return Hint(guide, "storage.wait");
            yield return null;
            Assert.That(GameObject.Find("DialogueCard"), Is.Null);
            Assert.That(feed.IsCurrent(intro.Id), Is.False);
            yield return Until(() => !GameObject.Find("Tutorial Overlay"), "scrap hint expires");
            yield return Until(() => GameObject.Find("DialogueCard"), "next queued reaction");
            Assert.That(GameObject.Find("DialogueCard/Message").GetComponent<TMP_Text>().text,
                Is.Not.EqualTo(intro.Text));
            Assert.That(journal.Entries.Single(e => e.Id == intro.Id).Unread, Is.True);
            Assert.That(m_loader.Load(assets).Dialogue.Read, Does.Not.Contain(intro.Id));
            journal.Read(intro.Id);
            Assert.That(m_loader.Load(assets).Dialogue.Read, Does.Contain(intro.Id));
        }

        [UnityTest]
        public IEnumerator DialogueBurstStopsAfterThreeAndKeepsOverflowUnread()
        {
            yield return PrepareDialogueBurst();
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");

            double closedAt = 0;
            for (int i = 0; i < 3; i++)
            {
                yield return Until(() => GameObject.Find("DialogueCard"), "card " + i);
                if (i > 0)
                    Assert.That(Time.unscaledTimeAsDouble - closedAt, Is.GreaterThanOrEqualTo(1.4d));
                var card = GameObject.Find("DialogueCard");
                yield return Until(() => card.GetComponent<CanvasGroup>().alpha == 1, "complete entrance");
                yield return null;
                if (i == 0)
                    Assert.That(card.transform.Find("Speaker").GetComponent<TMP_Text>().text,
                        Is.EqualTo(Loc.Get(LocKeys.Characters.Speaker.Marcus.Name)));
                TapTarget(card.transform.Find("Close"));
                yield return Until(() => !card.activeSelf, "close dialogue");
                closedAt = Time.unscaledTimeAsDouble;
            }
            yield return new WaitForSecondsRealtime(2f);
            Assert.That(GameObject.Find("DialogueCard"), Is.Null);
            var snapshot = m_loader.Load(assets);
            Assert.That(snapshot.PreviewDialogue.Presented.Length, Is.EqualTo(3));
            Assert.That(snapshot.PreviewDialogue.Read.Length, Is.EqualTo(3));
            Assert.That(snapshot.PreviewDialogue.Inbox.Length, Is.EqualTo(1));
            Assert.That(snapshot.PreviewDialogue.Inbox.Single(), Does.StartWith("preview.build."));
            Assert.That(new DialogueProgress(snapshot.PreviewDialogue).Pending, Is.Empty);
        }
#endif

        [UnityTest]
        public IEnumerator HeadquartersAmbienceFollowsInfoAndUpgradeUntilCloseOrReplacement()
        {
            yield return LoadMap();
            yield return EnterCityCore();
            yield return CheckBuildingAmbience(BuildingType.MainBuilding);
        }

        [UnityTest]
        public IEnumerator EveryConstructibleBuildingPlaysItsAmbienceInBothPopups()
        {
            yield return LoadMap();
            yield return EnterCityCore();
            Building(BuildingType.MainBuilding).SetLevel(4);
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            foreach (BuildingType type in Enum.GetValues(typeof(BuildingType)))
            {
                if (type is BuildingType.DestroyedBuilding or BuildingType.MainBuilding)
                    continue;

                // Fund one building at a time in the test save and reuse its plot.
                Assert.That(assets.TryGetBuildingTemplateByType(type, out var template), Is.True);
                var costs = m_data.GetCreateBuildingContext(template).Resources;
                if (costs != null)
                    foreach (var cost in costs)
                        m_data.UserResources.SetGameResource(cost.ResourceType, cost.RequireAmount);
                yield return Build(type);
                yield return CheckBuildingAmbience(type);
                m_data.BuildingProcess(new BuildingProcessEventArgs(Building(type).Id, template.Id,
                    BuildingActionType.DismantleBuildingRequest));
                yield return Ready("CityCore");
            }
        }

        private IEnumerator CheckBuildingAmbience(BuildingType buildingType)
        {
            var building = Building(buildingType);
            var sound = SoundSystem.Instance;
            var template = Resources.Load<SoundTemplate>("SoundTemplate");
            var ambience = template[BuildingDetailPopup.AmbientFor(buildingType).Value];
            Assert.That(ambience, Is.Not.Null);
            var city = template[SoundType.CityCoreAmbient];
            Assert.That(city, Is.Not.Null);
            Assert.That(city, Is.Not.SameAs(ambience));
            var background = sound.GetComponents<AudioSource>().Single(source => source.clip == city);

            IEnumerator ExpectAmbience(AudioClip clip, PopupType type)
            {
                yield return Until(() => background.clip == clip && background.isPlaying &&
                    Mathf.Approximately(background.volume, sound.AmbientVolume), $"finish {clip.name} fade for {type}");
                Assert.That(background.loop, Is.True);
                Assert.That(sound.GetComponents<AudioSource>().Count(source =>
                    source.clip == city || source.clip == ambience), Is.EqualTo(1));
            }

            foreach (var type in new[] { PopupType.BuildingInfo, PopupType.UpgradeBuilding })
            {
                SelectPlot(building.Id);
                Assert.That(m_popups.IsShowing(PopupType.SelectBuilding), Is.True);
                yield return new WaitForSecondsRealtime(0.6f);
                Assert.That(background.clip, Is.SameAs(city));
                Click(Find<SelectBuildingPopup>(), type == PopupType.BuildingInfo ? "m_info" : "m_upgrade");
                Assert.That(m_popups.IsShowing(type), Is.True);
                yield return ExpectAmbience(ambience, type);

                if (type == PopupType.BuildingInfo)
                {
                    TapTarget(Find<BuildingInfoPopup>().Panel.Find("Close"));
                    yield return Ready("CityCore");
                }
                else
                {
                    m_popups.ShowPopup(new UI.Event.Context.ShowBuildingContext(PopupType.SelectBuilding, building));
                    Assert.That(m_popups.IsShowing(PopupType.SelectBuilding), Is.True);
                }

                yield return ExpectAmbience(city, type);
            }
            m_popups.CloseAllPopups();
        }

        [UnityTest]
        public IEnumerator LanguageChangeRefreshesMapMenuAndProtocolInPlace()
        {
            var init = Loc.InitializeAsync();
            yield return Until(() => init.IsCompleted, "initialize localization");
            init.GetAwaiter().GetResult();
            var original = LocalizationSettings.SelectedLocale;
            try
            {
                LocalizationSettings.SelectedLocale = LocalizationSettings.Instance.GetLocale("en");
                yield return LoadMap();
                var menu = Find<MenuController>();
                var map = Find<MapController>();
                var labels = map.GetComponentsInChildren<LocalizedText>(true);
                Assert.That(labels.Length, Is.EqualTo(8));
                var hud = Field<RestorationHud>(Find<GameUIController>(), "m_restoration");
                string task = hud.View.Task;
                LocalizationSettings.SelectedLocale = LocalizationSettings.Instance.GetLocale("uk");
                menu.ToggleTarget.GetComponent<Toggle>().isOn = true;
                yield return Until(() => hud.View.Task != task, "refresh active restoration goal");
                Assert.That(hud.View.Protocol, Does.StartWith("ПРОТОКОЛ"));
                foreach (var label in labels)
                    Assert.That(label.GetComponent<TMP_Text>().text, Is.EqualTo(Loc.Get(label.Key)));
                Assert.That(menu.GetItem(MenuElement.Buildings).GetComponentInChildren<TMP_Text>(true).text,
                    Is.EqualTo("Будівлі"));
                Assert.That(menu.GetItem(MenuElement.Settings).GetComponentInChildren<TMP_Text>(true).text,
                    Is.EqualTo("Налаштування"));
            }
            finally { LocalizationSettings.SelectedLocale = original; }
        }

        [UnityTest]
        public IEnumerator AboutIsLastInBothMenusAndDisplaysTheConfiguredDeveloper()
        {
            yield return LoadMap();
            yield return CheckAboutPopup();
            yield return EnterCityCore();
            yield return CheckAboutPopup();
        }

        private IEnumerator CheckAboutPopup()
        {
            var menu = Find<MenuController>();
            menu.ToggleTarget.GetComponent<Toggle>().isOn = true;
            var last = menu.GetComponentsInChildren<MenuElementController>()
                .OrderBy(item => ((RectTransform)item.transform).anchoredPosition.y).First();
            Assert.That(last.Type, Is.EqualTo(MenuElement.About));
            OpenMenu(MenuElement.About);
            yield return null;

            Assert.That(menu.IsOpen, Is.False);
            Assert.That(m_popups.IsShowing(PopupType.About), Is.True);
            var popup = Find<AboutPopup>();
            var template = Field<AboutTemplate>(popup, "m_template");
            Assert.That(Field<TMP_Text>(popup, "m_title").text, Is.EqualTo(template.Title));
            var icon = Field<RawImage>(popup, "m_companyIcon");
            Assert.That(icon.texture, Is.SameAs(template.CompanyIcon));
            Assert.That(icon.uvRect, Is.EqualTo(template.IconRegion));
            Assert.That(Field<TMP_Text>(popup, "m_developer").text, Is.EqualTo(template.Developer));
            Assert.That(Field<TMP_Text>(popup, "m_developerLabel").text, Is.EqualTo(template.DeveloperLabel));
            Assert.That(Field<TMP_Text>(popup, "m_privacyPolicyLabel").text, Is.EqualTo(template.PrivacyPolicyLabel));
            Assert.That(Field<TMP_Text>(popup, "m_supportLabel").text, Is.EqualTo(template.SupportLabel));
            Assert.That(Field<Button>(popup, "m_privacyPolicy").interactable,
                Is.EqualTo(AboutPopup.IsWebLink(template.PrivacyPolicyUrl)));
            Assert.That(Field<Button>(popup, "m_support").interactable,
                Is.EqualTo(AboutPopup.IsWebLink(template.SupportUrl)));

            TapTarget(popup.Panel.Find("Close"));
            yield return Until(() => !popup.IsActive, "close About");
        }

        private static void TapSurface(RectTransform surface, float x, float y)
        {
            Canvas.ForceUpdateCanvases();
            var point = Rect.NormalizedToPoint(surface.rect, new Vector2(x, y));
            var click = new PointerEventData(EventSystem.current) { position = surface.TransformPoint(point) };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(click, hits);
            Assert.That(hits, Is.Not.Empty, surface.name);
            Assert.That(hits[0].gameObject.transform.IsChildOf(surface), Is.True,
                $"{surface.name} blocked by {hits[0].gameObject.name}");
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, click, ExecuteEvents.pointerClickHandler);
        }

        [UnityTest]
        public IEnumerator ModalBackgroundsDismissWithoutConfirmingOrClosingOnPanelClicks()
        {
            yield return LoadMap();
            var popups = Field<IDictionary<PopupType, BasePopup>>(m_popups, "m_popupMap");
            foreach (var (type, popup) in popups)
            {
                var button = popup.transform.Find("Background").GetComponent<Button>();
                if (type == PopupType.Curtains)
                {
                    Assert.IsNull(button);
                    continue;
                }

                Assert.That(button && button.enabled && button.interactable, Is.True, type.ToString());
                Assert.That(button.targetGraphic.raycastTarget, Is.True, type.ToString());
                Assert.That(popup.Panel.GetComponent<Image>().raycastTarget, Is.True, type.ToString());
                int requests = 0;
                void CountClose() => requests++;
                popup.OnCloseRequest += CountClose;
                button.onClick.Invoke();
                popup.OnCloseRequest -= CountClose;
                Assert.That(requests, Is.EqualTo(1), type.ToString());
            }

            OpenMenu(MenuElement.Settings);
            Click(Find<SettingsPopup>(), "m_resetButton");
            var reset = Find<ConfirmResetProgress>();
            yield return Until(() => reset.IsActive && reset.Panel.anchoredPosition == reset.RestingPosition,
                "open reset confirmation");
            TapSurface(reset.Panel, .5f, .95f);
            Assert.IsTrue(reset.IsActive);
            TapSurface((RectTransform)reset.transform.Find("Background"), .02f, .5f);
            yield return Ready("Map");
            Assert.IsFalse(reset.IsActive);
            Assert.IsFalse(m_popups.IsShowing(PopupType.Curtains));
        }

        [UnityTest]
        public IEnumerator PrefabListsKeepTheirRowsAndVisitConfirmationAcrossReopens()
        {
            yield return LoadMap();
            var buildings = Find<BuildingsPopup>();
            var balance = Find<ResourceBalancePopup>();
            var city = Find<CityInfoPopup>();
            Assert.That(buildings && balance && city, Is.True);
            Assert.That(buildings.IsActive || balance.IsActive || city.IsActive, Is.False);

            OpenMenu(MenuElement.CityInfo);
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(city.IsActive, Is.True);
            var districts = Field<Button[]>(city, "m_districtButtons");
            Assert.That(districts.Length, Is.EqualTo(8));
            Assert.That(districts[0].interactable, Is.True);
            Assert.That(districts[1].interactable, Is.False);
            for (int i = 0; i < districts.Length; i += 2)
            {
                var left = (RectTransform)districts[i].transform;
                var right = (RectTransform)districts[i + 1].transform;
                Assert.That(left.parent, Is.SameAs(right.parent));
                Assert.That(left.rect.width, Is.GreaterThan(0));
                Assert.That(right.rect.width, Is.EqualTo(left.rect.width).Within(1));
                Assert.That(right.anchoredPosition.x - left.anchoredPosition.x, Is.GreaterThanOrEqualTo(left.rect.width));
            }
            m_popups.CloseAllPopups();

            var confirm = buildings.GetComponentInChildren<GoToBuildingPopup>(true);
            Assert.That(confirm.gameObject.activeSelf, Is.False);
            for (int attempt = 0; attempt < 2; attempt++)
            {
                OpenMenu(MenuElement.Buildings);
                Assert.That(buildings.IsActive, Is.True);
                var rows = buildings.GetComponentsInChildren<BuildingListRow>();
                Assert.That(rows.Length, Is.EqualTo(1));
                Click(rows[0], "m_button");
                var expanded = buildings.GetComponentsInChildren<BuildingListRow>();
                Assert.That(expanded.Length, Is.EqualTo(2));
                Assert.That(buildings.GetComponentInChildren<ScrollRect>().content.rect.height, Is.GreaterThan(0));
                Click(expanded[1], "m_button");
                Assert.That(confirm.gameObject.activeInHierarchy, Is.True);
                Assert.That(Field<TMP_Text>(confirm, "m_buildingName").text, Is.EqualTo(UiNames.Building(BuildingType.MainBuilding)));
                Click(confirm, attempt == 0 ? "m_cancel" : "m_close");
                Assert.That(confirm.gameObject.activeSelf, Is.False);
                Assert.That(buildings.IsActive, Is.True);
                m_popups.CloseAllPopups();
            }

            BuildingModel target = null;
            int visits = 0;
            m_popups.ShowPopup(new UI.Event.Context.ShowBuildingListContext(PopupType.Buildings, m_data,
                building => { target = building; visits++; }));
            Click(buildings.GetComponentsInChildren<BuildingListRow>()[0], "m_button");
            Click(buildings.GetComponentsInChildren<BuildingListRow>()[1], "m_button");
            yield return Until(() => buildings.Panel.anchoredPosition == buildings.RestingPosition, "open list");
            TapSurface((RectTransform)confirm.transform.Find("Visit building"), .5f, .95f);
            Assert.IsTrue(confirm.gameObject.activeSelf);
            TapSurface((RectTransform)confirm.transform.Find("Background"), .5f, .9f);
            Assert.IsFalse(confirm.gameObject.activeSelf);
            Assert.IsTrue(buildings.IsActive);
            Click(buildings.GetComponentsInChildren<BuildingListRow>()[1], "m_button");
            var background = (RectTransform)buildings.transform.Find("Background");
            TapSurface(background, .02f, .5f);
            Assert.IsFalse(confirm.gameObject.activeSelf);
            Assert.IsTrue(buildings.IsActive);
            Assert.That(visits, Is.Zero);
            Click(buildings.GetComponentsInChildren<BuildingListRow>()[1], "m_button");
            Click(confirm, "m_go");
            Assert.That(target, Is.SameAs(Building(BuildingType.MainBuilding)));
            Assert.That(visits, Is.EqualTo(1));
            m_popups.CloseAllPopups();
            Assert.That(confirm.gameObject.activeSelf, Is.False);

            OpenMenu(MenuElement.ResourceBalance);
            Assert.That(balance.IsActive, Is.True);
            var totals = Field<BuildingListSection>(balance, "m_balance");
            Assert.That(totals.GetComponentsInChildren<BuildingListRow>().Length, Is.EqualTo(m_data.GetResourceBalance().Count));
            m_ticks.Step();
            yield return null;
            Assert.That(totals.GetComponentsInChildren<BuildingListRow>().Length, Is.EqualTo(m_data.GetResourceBalance().Count));
            Assert.That(balance.GetComponentInChildren<ScrollRect>().content.rect.height, Is.GreaterThan(0));
            m_popups.CloseAllPopups();

            m_data.SetCurrentDistrict(DistrictName.CityCore);
            var plot = m_data.UserPlaceHolderData.Values.First(p =>
                p.DistrictOwner == DistrictName.CityCore && p.Status == PlaceHolderStatus.Unlocked);
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            Assert.That(assets.TryGetBuildingTemplateByType(BuildingType.EnergyFarm, out var farm), Is.True);
            m_data.BuildingProcess(new BuildingProcessEventArgs(plot.Id, farm.Id, BuildingActionType.CreateBuildingRequest));
            Advance(farm.ConstructionSeconds + 1);
            OpenMenu(MenuElement.ResourceBalance);
            var production = Field<BuildingListSection>(balance, "m_production");
            Click(production.GetComponentsInChildren<BuildingListRow>().Single(), "m_button");
            m_ticks.Step();
            yield return null;
            var producers = production.GetComponentsInChildren<BuildingListRow>();
            Assert.That(producers.Length, Is.EqualTo(2));
            Click(producers[1], "m_button");
            var visit = balance.GetComponentInChildren<GoToBuildingPopup>();
            Assert.That(visit, Is.Not.Null);
            Assert.That(Field<TMP_Text>(visit, "m_buildingName").text, Is.EqualTo(UiNames.Building(BuildingType.EnergyFarm)));
            Click(visit, "m_cancel");
            m_popups.CloseAllPopups();
        }

        [UnityTest]
        public IEnumerator OfflineReportIsReadyUnderCurtainsBeforeItAcceptsInput()
        {
            CreateSession();
            new ApplicationData(m_loader, new Ticks(), () => 1000000L - 65, () => 0).InitApplicationData(null);
            yield return StartMap();

            var curtains = Find<CurtainsPopup>();
            var top = Field<RectTransform>(curtains, "m_topPart");
            var report = Find<OfflineRewardPopup>();
            var group = report.GetComponent<CanvasGroup>();
            var panel = (RectTransform)report.transform.Find("Popup");
            var time = Field<TMP_Text>(report, "m_timeLabel");
            var buttons = report.GetComponentsInChildren<Button>();
            var next = buttons.Single(button => button.name == "Continue");
            var click = new PointerEventData(EventSystem.current);

            Assert.That(time.text, Is.EqualTo("00:01:05"));
            Assert.That(group.alpha, Is.EqualTo(1));
            Assert.That(top.anchoredPosition.y, Is.Zero);
            yield return Until(() => top.anchoredPosition.y > 0, "start revealing the report");
            Assert.That(m_popups.IsShowing(PopupType.Curtains), Is.True);
            Assert.That(buttons.Any(b => b.IsInteractable()), Is.False);
            Assert.That(panel.anchoredPosition.y, Is.Zero);
            click.position = RectTransformUtility.WorldToScreenPoint(null, next.transform.position);
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(click, hits);
            Assert.That(hits.First().gameObject.transform.IsChildOf(curtains.transform), Is.True);
            ExecuteEvents.Execute(next.gameObject, click, ExecuteEvents.pointerClickHandler);

            // A second suspension cancels the in-flight reveal and replaces the old report.
            m_data.SetPaused(true);
            Assert.That(group.alpha, Is.Zero);
            m_ticks.ElapseOffline(42);
            m_data.SetPaused(false);
            Assert.That(time.text, Is.EqualTo("00:00:42"));
            yield return Until(() =>
            {
                if (!m_popups.IsShowing(PopupType.Curtains))
                    return true;
                Assert.That(group.alpha, Is.EqualTo(1));
                Assert.That(next.IsInteractable(), Is.False);
                return false;
            }, "finish revealing the report");
            Assert.That(m_popups.IsShowing(PopupType.OfflineReward), Is.True);
            Assert.That(panel.anchoredPosition.y, Is.Zero);
            Assert.That(top.anchoredPosition.y, Is.EqualTo(top.rect.height).Within(1f));
            Assert.That(next.IsInteractable(), Is.True);
            ExecuteEvents.Execute(next.gameObject, click, ExecuteEvents.pointerClickHandler);
            yield return Ready("Map");
            Assert.That(group.alpha, Is.Zero);
        }

        private static void AssertWorkTarget(Transform target)
        {
            var rect = (RectTransform)target;
            var center = rect.TransformPoint(rect.rect.center);
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = center }, hits);
            Assert.That(hits.Count, Is.Positive, target.name);
            Assert.That(hits[0].gameObject.transform.IsChildOf(rect), Is.True, $"{target.name} blocked by {hits[0].gameObject.name}");
        }

        [UnityTest]
        public IEnumerator WorkQueueTracksOrdersAcrossCancellationResumeAndTravel()
        {
            CreateSession();
            JsonUtility.FromJsonOverwrite("{\"m_fastTimers\":false,\"m_crewCount\":1,\"m_queueCapacity\":2}", m_balance);
            yield return StartMap();
            yield return Ready("Map");
            Assert.That(GameObject.Find("WorkQueueHud"), Is.Null, "The initial map must hide the queue.");
            yield return Hint(Find<TutorialController>(), "city.map");
            TapTarget(GameObject.Find("Tutorial Overlay/Instruction/Skip").transform);
            yield return EnterCityCore();

            var hud = GameObject.Find("WorkQueueHud").transform;
            var root = Find<PlaceholderViewController>().transform;
            var camera = Camera.main;
            var plots = m_data.UserPlaceHolderData.Values
                .Where(p => p.DistrictOwner == DistrictName.CityCore && p.Status == PlaceHolderStatus.Unlocked)
                .OrderBy(p => Vector2.Distance(camera.WorldToViewportPoint(p.Transform.position), Vector2.one * .5f))
                .ToArray();
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            void Submit(int index, BuildingType type)
            {
                Assert.That(assets.TryGetBuildingTemplateByType(type, out var template), Is.True);
                m_data.BuildingProcess(new BuildingProcessEventArgs(plots[index].Id, template.Id,
                    BuildingActionType.CreateBuildingRequest));
            }
            Transform Marker(int index) => root.Find("WorkStatus_" + plots[index].Id);
            string TextAt(Transform parent, string path) => parent.Find(path).GetComponent<TMP_Text>().text;
            var popup = Find<WorkQueuePopup>();
            BuildingListRow[] Rows() => popup.GetComponentsInChildren<BuildingListRow>();
            m_data.UserResources.SetGameResource(GameResourceType.Scrap, 50);
            var sound = SoundSystem.Instance;
            var sounds = Resources.Load<SoundTemplate>("SoundTemplate");
            bool Playing(SoundType type) => sound.GetComponents<AudioSource>()
                .Any(s => s.isPlaying && s.clip == sounds[type]);
            Submit(0, BuildingType.EnergyFarm);
            Assert.IsTrue(Playing(SoundType.Build));
            var hit = sound.GetComponents<AudioSource>().Single(s => s.isPlaying &&
                s.clip == sounds[SoundType.ConstructionLoop]);
            Assert.That(hit.loop, Is.False, "Only the first hammer hit plays at the start of long work.");
            var nextPulse = Field<double>(sound, "m_nextPulseTime");
            Assert.That(nextPulse - Time.unscaledTimeAsDouble, Is.InRange(4d, 9d));
            hit.Stop();
            Submit(1, BuildingType.ScrapYard);
            Assert.That(Field<SoundType>(sound, "m_lastEffect"), Is.EqualTo(SoundType.WorkQueued));
            Submit(2, BuildingType.Warehouse);
            yield return null;
            Assert.IsFalse(Playing(SoundType.ConstructionLoop), "Reservations must not start the hammer.");
            Assert.That(Field<double>(sound, "m_nextPulseTime"), Is.EqualTo(nextPulse));
            Assert.That(TextAt(hud, "Busy"), Is.EqualTo("1/1"));
            Assert.That(TextAt(hud, "Waiting"), Is.EqualTo("2/2"));
            Assert.That(TextAt(Marker(0), "Remaining"), Is.EqualTo("00:15"));
            Assert.That(TextAt(Marker(1), "Remaining"), Is.EqualTo("#1"));
            Assert.That(TextAt(Marker(2), "Remaining"), Is.EqualTo("#2"));
            Assert.That(Marker(1).Find("Progress").gameObject.activeSelf, Is.False);
            Assert.That(root.Find("PlotStatus_" + plots[1].Id).gameObject.activeSelf, Is.False);
            AssertWorkTarget(hud);
            AssertWorkTarget(Marker(0));
            TapTarget(Marker(0));
            Assert.That(m_popups.IsShowing(PopupType.WorkQueue), Is.True);
            Assert.That(Rows().Length, Is.EqualTo(3));
            Advance(3);
            yield return null;
            Assert.That(TextAt(Rows()[0].transform, "Value"), Does.Contain("00:12"));
            Assert.That(((RectTransform)Marker(0).Find("Progress/Fill")).anchorMax.x, Is.EqualTo(.2f).Within(.001f));
            yield return new WaitForSecondsRealtime(.4f);
            AssertWorkTarget(Rows()[1].transform);
            Click(Rows()[1], "m_button");
            Assert.That(TextAt(Rows()[1].transform, "Value"), Is.EqualTo("Confirm cancel"));
            Assert.That(m_data.QueuedJobs.Count, Is.EqualTo(2));
            Assert.That(Field<SoundType>(sound, "m_lastEffect"), Is.Not.EqualTo(SoundType.WorkCancelled));
            Click(Rows()[1], "m_button");
            Assert.That(Field<SoundType>(sound, "m_lastEffect"), Is.EqualTo(SoundType.WorkCancelled));
            yield return null;
            Assert.That(m_data.QueuedJobs.Single().PlotId, Is.EqualTo(plots[2].Id));
            Assert.That(TextAt(Marker(2), "Remaining"), Is.EqualTo("#1"));
            Assert.That(root.Find("PlotStatus_" + plots[1].Id).gameObject.activeSelf, Is.True);
            Assert.That(Stock(GameResourceType.Scrap), Is.EqualTo(50));
            m_popups.CloseAllPopups();
            Submit(1, BuildingType.ScrapYard);
            TapTarget(hud);
            Advance(12);
            yield return null;
            Assert.IsTrue(Playing(SoundType.Complete));
            Assert.IsTrue(Playing(SoundType.ConstructionLoop), "A promoted order starts on the same tick as the bell.");
            Assert.That(TextAt(Rows()[0].transform, "Value"), Does.Contain("01:00"));
            Assert.That(TextAt(Marker(2), "Remaining"), Is.EqualTo("01:00"));
            Assert.That(TextAt(hud, "Waiting"), Is.EqualTo("1/2"));
            Assert.That(Stock(GameResourceType.Scrap), Is.EqualTo(25));

            m_data.SetPaused(true);
            m_ticks.ElapseOffline(63);
            m_data.SetPaused(false);
            Assert.IsFalse(Playing(SoundType.Complete) || Playing(SoundType.Build));
            var report = Find<OfflineRewardPopup>();
            var work = report.transform.Find("Popup/City Work");
            var labels = work.GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToArray();
            Assert.That(labels, Does.Contain("Built").And.Contain("Started"));
            Assert.That(m_data.GetOfflineReward().StartedJobs.Single().PlotId, Is.EqualTo(plots[1].Id));
            yield return Until(() => m_popups.IsShowing(PopupType.OfflineReward), "reveal the work report");
            m_popups.CloseAllPopups();
            yield return null;
            Assert.That(TextAt(Marker(1), "Remaining"), Is.EqualTo("00:07"));
            OpenMenu(MenuElement.CityOverview);
            yield return Ready("Map");
            Assert.That(Marker(1), Is.Null);
            Assert.That(hud.gameObject.activeInHierarchy, Is.False);
            yield return EnterCityCore();
            Assert.That(hud.gameObject.activeInHierarchy, Is.True);
            Assert.That(TextAt(hud, "Busy"), Is.EqualTo("1/1"));
            AssertWorkTarget(hud);
            TapTarget(hud);
            Click(Rows().Single(), "m_button");
            yield return Ready("CityCore");
            yield return Until(() => EventSystem.current && EventSystem.current.enabled, "finish the site visit");
            Assert.That(m_popups.IsPopupOpen, Is.False);
            Assert.That(Marker(1).gameObject.activeInHierarchy, Is.True);
            Assert.IsFalse(Playing(SoundType.Build) || Playing(SoundType.ConstructionLoop),
                "Returning to a site must not replay the start.");
            Advance(7);
            yield return null;
            Assert.That(TextAt(hud, "Busy"), Is.EqualTo("0/1"));
            Assert.That(TextAt(hud, "Waiting"), Is.EqualTo("0/2"));
        }

        [UnityTest]
        public IEnumerator BuildingMarkersFollowProductionAndUpgradeWithoutBlockingInput()
        {
            yield return LoadMap();
            yield return EnterCityCore();
            var root = Find<PlaceholderViewController>().transform;
            var config = UIConfig.Instance;
            var hq = Building(BuildingType.MainBuilding);
            var hqMarker = (RectTransform)root.Find("BuildingStatus_" + hq.Id);
            Assert.That(hqMarker.gameObject.activeSelf, Is.True);
            Assert.That(root.Cast<Transform>().Count(t => t.name.StartsWith("BuildingStatus_")), Is.EqualTo(1));

            var camera = Camera.main;
            var core = m_data.UserPlaceHolderData[hq.Id].Transform;
            var coreScreen = camera.WorldToScreenPoint(core.position);
            var lots = m_data.UserPlaceHolderData.Values
                .Where(p => p.DistrictOwner == DistrictName.CityCore && p.Status == PlaceHolderStatus.Unlocked)
                .OrderBy(p => Mathf.Abs(camera.WorldToScreenPoint(p.Transform.position).x - coreScreen.x)).ToArray();
            var above = lots.First(p => camera.WorldToScreenPoint(p.Transform.position).y > coreScreen.y);
            var plot = lots.First(p => camera.WorldToScreenPoint(p.Transform.position).y < coreScreen.y);
            AssertBelowLot(hqMarker, above.Transform, 10f);
            var buildMarker = root.Find("PlotStatus_" + plot.Id);
            Assert.That(buildMarker.gameObject.activeInHierarchy, Is.True);
            Assert.That(buildMarker.GetComponentsInChildren<Image>().All(i => i.sprite && !i.raycastTarget), Is.True);
            var buildIcon = buildMarker.Find("Status").GetComponent<Image>();
            Assert.That(buildIcon.sprite, Is.SameAs(config.BuildAvailable), "Starter buildings are free");
            Assert.That(buildIcon.color, Is.EqualTo(Color.white));
            Assert.That(config.BuildUnavailable, Is.Not.Null);
            Assert.That(config.BuildUnavailable, Is.Not.SameAs(config.BuildAvailable));
            Assert.That(buildMarker.Find("BuildPlus"), Is.Null, "The badge is part of the sprite");
            var paint = Object.FindObjectsByType<SpriteRenderer>()
                .Single(r => r.name == "PlotPaint" &&
                    Vector3.Distance(r.transform.position, plot.Transform.position) < 2f);
            Assert.That(paint.sprite, Is.Not.Null);
            Assert.That(paint.sprite, Is.SameAs(Resources.Load<BuildingEffects>(nameof(BuildingEffects)).PlotPaint));

            // Use the same plot sizes as HybridDistrict.HitTest.
            void AssertBelowLot(RectTransform frame, Transform lot, float halfSize)
            {
                var corners = new Vector3[4];
                frame.GetWorldCorners(corners);
                var up = camera.transform.up;
                var nearest = lot.position - new Vector3(Mathf.Sign(up.x), 0, Mathf.Sign(up.z)) * halfSize;
                Assert.That(corners[1].y, Is.LessThan(camera.WorldToScreenPoint(nearest).y), frame.name);
            }

            var anchor = plot.Transform.GetComponent<PlaceHolder>();
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            Assert.That(assets.TryGetBuildingTemplateByType(BuildingType.ScrapYard, out var yard), Is.True);
            m_data.BuildingProcess(new BuildingProcessEventArgs(plot.Id, yard.Id, BuildingActionType.CreateBuildingRequest));
            yield return null;
            Assert.That(paint.gameObject.activeInHierarchy, Is.False);
            Assert.That(!buildMarker || !buildMarker.gameObject.activeSelf, Is.True);
            var marker = (RectTransform)root.Find("BuildingStatus_" + plot.Id);
            Assert.That(anchor.View.IsUnderConstruction, Is.True);
            Assert.That(marker.gameObject.activeSelf, Is.False);
            Assert.That(marker.GetComponentsInChildren<Image>(true).All(i => !i.raycastTarget && i.sprite), Is.True);
            Advance(3);
            yield return Until(() => marker.gameObject.activeInHierarchy, "show marker after construction");
            Assert.That(WorkDisplay.Clock(3599), Is.EqualTo("59:59"));
            Assert.That(WorkDisplay.Clock(3600), Is.EqualTo("01:00:00"));
            var status = marker.Find("Status").GetComponent<Image>();
            var upgrade = marker.Find("UpgradeAvailable").gameObject;
            Assert.That(status.sprite, Is.SameAs(config.StatusIcon(BuildingStatus.MissingInput)));
            Assert.That(upgrade.activeSelf, Is.False);

            void Stock(float energy, float scrap)
            {
                m_data.UserResources.SetGameResource(GameResourceType.Energy, energy);
                m_data.UserResources.SetGameResource(GameResourceType.Scrap, scrap);
                m_data.UserResources.InvokeUpdateResources();
            }

            Stock(1, 0);
            yield return null;
            Assert.That(status.sprite, Is.SameAs(config.StatusIcon(BuildingStatus.Limited)));
            Stock(2, 0);
            yield return null;
            Assert.That(status.sprite, Is.SameAs(config.StatusIcon(BuildingStatus.Working)));
            Stock(2, ScrapCapacity());
            yield return null;
            Assert.That(status.sprite, Is.SameAs(config.StatusIcon(BuildingStatus.StorageFull)));
            Assert.That(upgrade.activeInHierarchy, Is.True);
            Assert.That(upgrade.GetComponent<Image>().sprite, Is.SameAs(config.UpgradeAvailable));
            Assert.That(marker.GetComponent<Image>().type, Is.EqualTo(Image.Type.Sliced));
            Assert.That(marker.position.y, Is.GreaterThan(camera.WorldToScreenPoint(anchor.transform.position).y));
            AssertBelowLot(marker, core, 15f);
            yield return CheckMarkerAtScreenEdges(camera, marker);

            var building = Building(BuildingType.ScrapYard);
            m_data.BuildingProcess(m_data.GetUpgradeBuildingContext(building).Request);
            yield return null;
            Assert.That(anchor.View.IsUnderConstruction, Is.True);
            Assert.That(marker.gameObject.activeSelf, Is.False);
            var work = root.Find("WorkStatus_" + plot.Id);
            Assert.That(work.Find("Operation").GetComponent<Image>().sprite, Is.SameAs(config.UpgradeAvailable));
            Assert.That(work.Find("Remaining").GetComponent<TMP_Text>().text, Is.EqualTo("00:03"));
            Stock(0, 0);
            Advance(3);
            yield return Until(() => marker.gameObject.activeInHierarchy, "restore status after upgrade");
            Assert.That(status.sprite, Is.SameAs(config.StatusIcon(BuildingStatus.MissingInput)));
            Assert.That(upgrade.activeSelf, Is.False);
            m_data.BuildingProcess(new BuildingProcessEventArgs(plot.Id, yard.Id, BuildingActionType.DismantleBuildingRequest));
            yield return Until(() => !marker, "remove marker after dismantling");
            Assert.That(paint.gameObject.activeInHierarchy, Is.True);
            Assert.That(root.Find("PlotStatus_" + plot.Id).gameObject.activeInHierarchy, Is.True);
            OpenMenu(MenuElement.CityOverview);
            yield return Ready("Map");
            Assert.That(root.Find("BuildingStatus_" + hq.Id), Is.Null);
        }

        private static IEnumerator CheckMarkerAtScreenEdges(Camera camera, RectTransform marker)
        {
            var start = camera.transform.position;
            float initialX = marker.position.x;
            float width = marker.rect.width * marker.lossyScale.x;
            var unitsPerPixel = camera.transform.right * (2f * camera.orthographicSize / camera.pixelHeight);
            var safe = Screen.safeArea;
            foreach (var edge in new[] { safe.xMin, safe.xMax })
            {
                float outward = edge == safe.xMin ? -1 : 1;
                // Leave one quarter visible, then move the entire marker off screen.
                float x = edge + outward * width * 0.25f;
                camera.transform.position = start + unitsPerPixel * (initialX - x);
                yield return null;
                Assert.That(marker.gameObject.activeInHierarchy, Is.True);
                Assert.That(marker.position.x, Is.EqualTo(x).Within(0.5f));
                camera.transform.position = start + unitsPerPixel * (initialX - edge - outward * width);
                yield return null;
                Assert.That(marker.gameObject.activeSelf, Is.False);
            }
            camera.transform.position = start;
            yield return null;
            Assert.That(marker.gameObject.activeInHierarchy, Is.True);
            Assert.That(marker.position.x, Is.EqualTo(initialX).Within(0.5f));
        }

        [UnityTest]
        public IEnumerator BuildingPickerKeepsItsFrameAndScrollsOnlyOverflowingCosts()
        {
            CreateSession();
            yield return StartMap();
            yield return Ready("Map");
            yield return EnterCityCore();
            var plot = m_data.UserPlaceHolderData.Values.First(p =>
                p.DistrictOwner == DistrictName.CityCore && p.Status == PlaceHolderStatus.Unlocked);
            SelectPlot(plot.Id);
            var picker = Find<CreateBuildingPopup>();
            var hint = Field<GameObject>(picker, "m_selectionHint");
            var details = Field<Transform>(picker, "m_details");
            var costs = Field<ScrollRect>(picker, "m_costScroll");
            var build = Field<Button>(picker, "m_createButton");
            var reason = (RectTransform)Field<TMP_Text>(picker, "m_reason").transform.parent;
            var list = Field<ScrollRect>(picker, "m_scrollRect");
            yield return null;
            Assert.That(picker.Selection, Is.Null);
            Assert.That(hint.activeInHierarchy, Is.True);
            Assert.That(details.gameObject.activeInHierarchy, Is.False);
            Assert.That(build.isActiveAndEnabled && !build.interactable, Is.True);
            var frame = picker.Panel.rect;
            var scale = picker.Panel.localScale;
            var action = (RectTransform)build.transform;
            var actionHeight = action.rect.height;
            var actionPosition = action.anchoredPosition;
            var listPosition = list.content.anchoredPosition;

            var tower = picker.GetComponentsInChildren<BuildingElement>()
                .Single(row => row.Template.BuildingContext.BuildingType == BuildingType.RadioTower);
            Click(tower, "m_elementButton");
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(hint.activeInHierarchy, Is.False);
            Assert.That(((RectTransform)details).rect.height, Is.EqualTo(((RectTransform)hint.transform).rect.height).And.Positive);
            Assert.That(costs.content.anchoredPosition.y, Is.Zero.Within(0.01f));
            Assert.That(details.gameObject.activeInHierarchy, Is.True);
            Assert.That(build.gameObject.activeSelf, Is.False);
            Assert.That(reason.gameObject.activeInHierarchy, Is.True);
            Assert.That(reason.rect.height, Is.EqualTo(actionHeight));
            Assert.That(reason.anchoredPosition, Is.EqualTo(actionPosition));
            Assert.That(picker.Panel.rect, Is.EqualTo(frame));
            Assert.That(picker.Panel.localScale, Is.EqualTo(scale));
            Assert.That(costs.content.rect.height, Is.GreaterThan(costs.viewport.rect.height));
            costs.verticalNormalizedPosition = 0;
            Assert.That(costs.content.anchoredPosition.y, Is.Positive);
            Assert.That(list.content.anchoredPosition, Is.EqualTo(listPosition));

            Click(picker.GetAvailableRow(BuildingType.EnergyFarm), "m_elementButton");
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(build.isActiveAndEnabled && build.interactable, Is.True);
            Assert.That(reason.gameObject.activeSelf, Is.False);
            Assert.That(costs.content.rect.height, Is.LessThanOrEqualTo(costs.viewport.rect.height));
            Assert.That(costs.content.anchoredPosition.y, Is.Zero.Within(0.01f));
            Assert.That(picker.Panel.rect, Is.EqualTo(frame));
            Assert.That(picker.Panel.localScale, Is.EqualTo(scale));
            Assert.That(action.anchoredPosition, Is.EqualTo(actionPosition));
            m_popups.CloseAllPopups();
        }

        [UnityTest]
        public IEnumerator WorkDurationFollowsSelectionAndTargetLevelBeforePayment()
        {
            CreateSession(fastTimers: false);
            yield return StartMap();
            yield return Ready("Map");
            yield return EnterCityCore();
            var plot = m_data.UserPlaceHolderData.Values.First(p =>
                p.DistrictOwner == DistrictName.CityCore && p.Status == PlaceHolderStatus.Unlocked);
            SelectPlot(plot.Id);
            var picker = Find<CreateBuildingPopup>();
            var rows = Field<Transform>(picker, "m_costRows");
            foreach (var (type, duration) in new[]
            {
                (BuildingType.EnergyFarm, "00:15"), (BuildingType.Warehouse, "01:00"),
                (BuildingType.RadioTower, "05:00"), (BuildingType.ScrapYard, "00:10")
            })
            {
                var choice = picker.GetComponentsInChildren<BuildingElement>()
                    .Single(item => item.Template.BuildingContext.BuildingType == type);
                Click(choice, "m_elementButton");
                Advance(1);
                yield return null;
                Assert.That(DurationLabel(rows, LocKeys.Construction.BuildTime), Is.EqualTo(duration), type.ToString());
            }

            m_popups.CloseAllPopups();
            var hq = Building(BuildingType.MainBuilding);
            hq.SetLevel(3);
            SelectPlot(hq.Id);
            Click(Find<SelectBuildingPopup>(), "m_upgrade");
            var upgrade = Find<UpgradeBuildingPopup>();
            yield return null;
            Assert.IsFalse(upgrade.UpgradeTarget.gameObject.activeSelf);
            Assert.That(DurationLabel(Field<Transform>(upgrade, "m_requirementRows"), LocKeys.Construction.UpgradeTime),
                Is.EqualTo("01:00:00"));
            Assert.IsEmpty(m_data.ActiveJobs);
            m_popups.CloseAllPopups();
        }

        [UnityTest]
        public IEnumerator DefaultTimersCarryTheTutorialToPaidClearanceWithoutGrants()
        {
            CreateSession(fastTimers: false);
            yield return StartMap();
            yield return Ready("Map");
            Assert.That(m_data.CrewCount, Is.EqualTo(1));
            Assert.That(m_data.QueueCapacity, Is.Zero);
            yield return PlayRoute("default", useDefaultTimers: true);
            Assert.That(m_ticks.Seconds, Is.EqualTo(1560), "First paid clearance, including the collapse deadline.");
            Assert.That(m_data.ActiveJobs, Is.Empty);
            Assert.That(m_data.QueuedJobs, Is.Empty);
        }

        [UnityTest]
        public IEnumerator MapToFirstPaidUnlockOnNewSaveAndAfterReset()
        {
            yield return LoadMap();

            yield return PlayRoute("fresh");
            OpenMenu(MenuElement.Settings);
            Click(Find<SettingsPopup>(), "m_resetButton");
            Click(Find<ConfirmResetProgress>(), "m_buttonReset");
            yield return Ready("CityCore");
            AssertStart();
            OpenMenu(MenuElement.CityOverview);
            yield return Ready("Map");
            yield return PlayRoute("reset");
            Assert.That(m_ticks.Seconds, Is.EqualTo(2 * (1674 + 11 * 3)));
        }

        [UnityTest]
        public IEnumerator LongWorkRestoresAssemblyAndKeepsQueuedSitesStatic()
        {
            // This environment-only test has no UI start cue. Its first live burst needs a
            // fresh audio clock, independent of the last job in a previous test's city.
            if (Object.FindAnyObjectByType<SoundSystem>() is { } previous)
            {
                Object.Destroy(previous.gameObject);
                yield return null;
            }
            CreateSession();
            JsonUtility.FromJsonOverwrite("{\"m_fastTimers\":false,\"m_crewCount\":1,\"m_queueCapacity\":2}", m_balance);
            var environment = new GameEnvironment.Environment(m_data);
            m_data.InitApplicationData(null);
            yield return SceneManager.LoadSceneAsync("CityCore", LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByName("CityCore");
            environment.BindDistrict(scene, DistrictName.CityCore);
            var plots = m_data.UserPlaceHolderData.Values.Where(p =>
                p.DistrictOwner == DistrictName.CityCore && p.Status == PlaceHolderStatus.Unlocked).Take(2).ToArray();
            var first = environment.GetPlaceholderTransform(plots[0].Id).GetComponent<PlaceHolder>();
            var second = environment.GetPlaceholderTransform(plots[1].Id).GetComponent<PlaceHolder>();
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            Assert.That(assets.TryGetBuildingTemplateByType(BuildingType.EnergyFarm, out var farm), Is.True);
            Assert.That(assets.TryGetBuildingTemplateByType(BuildingType.ScrapYard, out var yard), Is.True);
            var request = new BuildingProcessEventArgs(plots[1].Id, yard.Id, BuildingActionType.CreateBuildingRequest);
            m_data.BuildingProcess(new BuildingProcessEventArgs(plots[0].Id, farm.Id, BuildingActionType.CreateBuildingRequest));
            m_data.BuildingProcess(request);
            var barrier = second.transform.Find("QueuedWork");
            Assert.That(barrier.GetComponentsInChildren<MeshRenderer>().Length, Is.EqualTo(3));
            Assert.That(barrier.GetComponentsInChildren<Collider>().All(c => !c.enabled), Is.True);
            Assert.That(barrier.GetComponentInChildren<ParticleSystem>(), Is.Null);
            Assert.That(second.PlotPaint.enabled, Is.False);
            Assert.That(m_data.TryCancelQueuedJob(m_data.QueuedJobs.Single().JobId), Is.True);
            Assert.That(barrier.gameObject.activeSelf, Is.False);
            Assert.That(second.PlotPaint.enabled, Is.True);
            m_data.BuildingProcess(request);

            Transform[] Parts() => first.View.GameObject.transform.Find("View").Cast<Transform>()
                .Where(t => t.gameObject.activeSelf).ToArray();
            Transform Crane() => first.View.GameObject.transform.Find("Construction/SM_Bld_Crane_01(Clone)");
            Advance(1);
            yield return null;
            Assert.That(Crane().localScale.x, Is.EqualTo(.54f).Within(.001f));
            var rotation = Crane().Find("SM_Bld_Crane_Top_01").localRotation;
            // Cross a live burst in a small frame, then skip the next one by seeking.
            var sound = SoundSystem.Instance;
            var hammer = Resources.Load<SoundTemplate>("SoundTemplate")[SoundType.ConstructionLoop];
            bool Hammering() => sound.GetComponents<AudioSource>().Any(s => s.clip == hammer && s.isPlaying);
            Advance(2);
            yield return null;
            Assert.IsFalse(Hammering());
            m_ticks.Milliseconds = 250;
            yield return null;
            Assert.IsTrue(Hammering());
            sound.GetComponents<AudioSource>().Single(s => s.clip == hammer && s.isPlaying).Stop();
            m_ticks.Milliseconds = 0;
            Advance(4);
            yield return null;
            Assert.IsFalse(Hammering());
            Assert.That(Quaternion.Angle(rotation, Crane().Find("SM_Bld_Crane_Top_01").localRotation), Is.GreaterThan(1));
            var scales = Parts().Select(p => p.localScale).ToArray();
            Assert.That(scales.Any(scale => scale == Vector3.one), Is.True);
            Assert.That(scales.Any(scale => scale == Vector3.zero), Is.True);
            environment.BindDistrict(scene, DistrictName.CityCore);
            yield return null;
            Assert.IsFalse(Hammering(), "Rebinding must not replay a hammer hit.");
            Assert.That(Parts().Select(p => p.localScale), Is.EqualTo(scales));
            Assert.That(second.GetComponentsInChildren<PlotWorkView>().Length, Is.EqualTo(1));
            Assert.That(second.PlotPaint.enabled, Is.False);
            Assert.That(first.View.GameObject.transform.Find("Construction").GetComponentsInChildren<ParticleSystem>()
                .All(p => !p.isPlaying), Is.True, "Rebinding must not replay dust or sparks.");

            Advance(8);
            yield return null;
            Assert.That(Parts().All(p => p.localScale == Vector3.one), Is.True);
            Assert.That(second.transform.Find("QueuedWork"), Is.Null);
            Assert.That(second.View.IsUnderConstruction, Is.True);
            m_data.UserResources.SetGameResource(GameResourceType.Scrap, 100);
            m_data.BuildingProcess(m_data.GetUpgradeBuildingContext(Building(BuildingType.EnergyFarm)).Request);
            Assert.That(first.transform.Find("QueuedWork"), Is.Not.Null);
            Assert.That(first.View.IsUnderConstruction, Is.False);

            m_data.SetPaused(true);
            m_ticks.ElapseOffline(12);
            m_data.SetPaused(false);
            yield return null;
            Assert.That(first.transform.Find("QueuedWork"), Is.Null);
            Assert.That(first.View.IsUnderConstruction, Is.True);
            var scaffold = first.View.GameObject.transform.Find("Construction/SM_Prop_Scaffold_01(Clone)");
            Assert.That(scaffold.localScale.x, Is.EqualTo(1.5f).Within(.001f));
            Assert.That(Parts().All(p => p.localScale == Vector3.one), Is.True);
            int Frames() => scaffold.parent.Cast<Transform>().Count(t =>
                t.name == scaffold.name && t.localScale.x > 1f);
            Assert.That(Frames(), Is.EqualTo(2));
            Advance(1);
            yield return null;
            Assert.That(Frames(), Is.EqualTo(4));
            Advance(2);
            yield return null;
            Assert.That(Building(BuildingType.EnergyFarm).Level, Is.EqualTo(2));
            Assert.That(first.View.IsUnderConstruction, Is.False);
            environment.ClearDistrict();
            yield return SceneManager.UnloadSceneAsync(scene);
        }

        [UnityTest]
        public IEnumerator ResumeRestoresOnlyTheCurrentWorkOnQueuedPlots()
        {
            CreateSession();
            JsonUtility.FromJsonOverwrite("{\"m_crewCount\":1,\"m_queueCapacity\":1}", m_balance);
            var environment = new GameEnvironment.Environment(m_data);
            m_data.InitApplicationData(null);
            yield return SceneManager.LoadSceneAsync("CityCore", LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            environment.BindDistrict(scene, DistrictName.CityCore);
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            var slots = m_data.UserPlaceHolderData.Values.Where(p =>
                p.DistrictOwner == DistrictName.CityCore && p.Status == PlaceHolderStatus.Unlocked).Take(2).ToArray();
            var first = environment.GetPlaceholderTransform(slots[0].Id).GetComponent<PlaceHolder>();
            var second = environment.GetPlaceholderTransform(slots[1].Id).GetComponent<PlaceHolder>();
            Assert.That(assets.TryGetBuildingTemplateByType(BuildingType.EnergyFarm, out var farm), Is.True);
            Assert.That(assets.TryGetBuildingTemplateByType(BuildingType.ScrapYard, out var yard), Is.True);
            m_data.BuildingProcess(new BuildingProcessEventArgs(slots[0].Id, farm.Id,
                BuildingActionType.CreateBuildingRequest));
            m_data.BuildingProcess(new BuildingProcessEventArgs(slots[1].Id, yard.Id,
                BuildingActionType.CreateBuildingRequest));
            Assert.That(first.View.IsUnderConstruction, Is.True);
            Assert.That(second.View, Is.Null);

            m_data.SetPaused(true);
            m_ticks.ElapseOffline(4);
            m_data.SetPaused(false);
            yield return null;
            Assert.That(first.View.IsUnderConstruction, Is.False);
            Assert.That(second.View.IsUnderConstruction, Is.True);
            Assert.That(m_data.ActiveJobs.Single().RemainingMs(m_data.UtcMilliseconds), Is.EqualTo(2000));

            m_data.SetPaused(true);
            m_ticks.ElapseOffline(2);
            m_data.SetPaused(false);
            yield return null;
            Assert.That(second.View.IsUnderConstruction, Is.False);
            Assert.That(second.View.GameObject.transform.Find("Construction"), Is.Null);
            environment.ClearDistrict();
            yield return SceneManager.UnloadSceneAsync(scene);
        }

        [UnityTest]
        public IEnumerator DistrictReloadRestoresActiveConstructionAndUpgradeOnly()
        {
            static void AssertShadow(GameObject building, float expected)
            {
                const string opacity = "_BakedShadowOpacity";
                var receivers = building.GetComponentsInChildren<Renderer>(true)
                    .Where(r => r.sharedMaterial && r.sharedMaterial.HasProperty(opacity)).ToArray();
                Assert.That(receivers.OfType<SpriteRenderer>().Any(), Is.True);
                Assert.That(receivers.OfType<MeshRenderer>().Any(), Is.True);
                var properties = new MaterialPropertyBlock();
                foreach (var receiver in receivers)
                {
                    receiver.GetPropertyBlock(properties);
                    float shared = receiver.sharedMaterial.GetFloat(opacity);
                    Assert.That(shared, Is.EqualTo(1f), "Other buildings must keep their own shadows.");
                    float actual = properties.HasFloat(opacity) ? properties.GetFloat(opacity) : shared;
                    Assert.That(actual, Is.EqualTo(expected).Within(.001f), receiver.name);
                }
            }

            CreateSession();
            var environment = new GameEnvironment.Environment(m_data);
            m_data.InitApplicationData(null);
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            Assert.That(assets.TryGetBuildingTemplateByType(BuildingType.EnergyFarm, out var farm), Is.True);

            foreach (var district in new[] { DistrictName.CityCore, DistrictName.Ironworks })
            {
                yield return SceneManager.LoadSceneAsync(district.ToString(), LoadSceneMode.Additive);
                var scene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
                environment.BindDistrict(scene, district);
                var slot = m_data.UserPlaceHolderData.Values.First(p =>
                    p.DistrictOwner == district && p.Status == PlaceHolderStatus.Unlocked);
                var anchor = environment.GetPlaceholderTransform(slot.Id).GetComponent<PlaceHolder>();
                var create = new BuildingProcessEventArgs(slot.Id, farm.Id, BuildingActionType.CreateBuildingRequest);
                m_data.BuildingProcess(create);
                Assert.That(anchor.View, Is.Not.Null);
                var instance = anchor.View.GameObject;
                var art = instance.transform.Find("View");
                var build = instance.transform.Find("Construction");
                AssertShadow(instance, 0f);
                Assert.That(build.Find("SM_Bld_Crane_01(Clone)"), Is.Not.Null);
                AssertWorkEffects(build);
                var sections = art.Cast<Transform>().Where(t => t.gameObject.activeSelf).ToArray();
                Assert.That(sections.Length, Is.GreaterThan(1));
                Assert.That(sections.All(t => t.localScale == Vector3.zero), Is.True);
                Assert.That(build.GetComponentsInChildren<Collider>().All(c => !c.enabled), Is.True);

                var building = Building(BuildingType.EnergyFarm);
                m_data.UserResources.SetGameResource(GameResourceType.Scrap, 100);
                var request = m_data.GetUpgradeBuildingContext(building).Request;
                m_data.BuildingProcess(request);
                Assert.That(building.IsConstructing, Is.True);
                var dust = build.Find("FX_Impact_Dirt_01(Clone)/FX_Impact_Dust_01").GetComponent<ParticleSystem>();
                yield return Until(() => dust.particleCount > 0, "emit foundation dust");
                Advance(1);
                environment.BindDistrict(scene, district);
                instance = anchor.View.GameObject;
                Assert.That(instance.transform.Find("Construction/SM_Bld_Crane_01(Clone)"), Is.Not.Null);
                AssertShadow(instance, 0f);
                // Seek a restored build to the fade boundary and midpoint without waiting on wall time.
                var view = (BuildingView)anchor.View;
                view.PlayConstruction(building, false, () => 1000);
                AssertShadow(instance, 0f);
                view.PlayConstruction(building, false, () => 500);
                AssertShadow(instance, .5f);
                var audio = SoundSystem.Instance;
                var sounds = Resources.Load<SoundTemplate>("SoundTemplate");
                var loop = audio.GetComponents<AudioSource>().Single(s => s.loop && s.clip == sounds[SoundType.ConstructionLoop]);
                view.PlayConstruction(building, false, () => 250);
                Assert.AreEqual(audio.EffectVolume * .5f, loop.volume, .001f);
                Advance(2);
                yield return null;
                Assert.That(anchor.View.IsUnderConstruction, Is.False);
                Assert.IsFalse(loop.isPlaying);
                Assert.AreEqual(0, loop.volume);
                AssertShadow(instance, 1f);
                var finish = instance.transform.Find("FX_LevelUp_01(Clone)").GetComponent<ParticleSystem>();
                Assert.That(finish.IsAlive(), Is.True);
                art = instance.transform.Find("View");
                Assert.That(art.Cast<Transform>().Where(t => t.gameObject.activeSelf)
                    .All(t => t.localScale == Vector3.one), Is.True);

                request = m_data.GetUpgradeBuildingContext(building).Request;
                m_data.BuildingProcess(request);
                Assert.That(anchor.View.GameObject, Is.SameAs(instance));
                AssertShadow(instance, 1f);
                Assert.That(finish.gameObject.activeSelf, Is.False);
                Assert.That(building.Level, Is.EqualTo(1));
                var scaffold = instance.transform.Find("Construction");
                var sparks = scaffold.Find("FX_Sparks_01(Clone)").GetComponent<ParticleSystem>();
                yield return Until(() => sparks.particleCount > 0, "emit scaffold sparks");
                dust = scaffold.Find("FX_Impact_Dirt_01(Clone)/FX_Impact_Dust_01").GetComponent<ParticleSystem>();
                yield return Until(() => dust.particleCount > 0, "emit dust during upgrade");
                Advance(1);
                environment.BindDistrict(scene, district);
                var upgrade = anchor.View.GameObject.transform.Find("Construction");
                AssertShadow(anchor.View.GameObject, 1f);
                Assert.That(upgrade.Find("SM_Prop_Scaffold_01(Clone)"), Is.Not.Null);
                AssertWorkEffects(upgrade);
                Assert.That(upgrade.GetComponentsInChildren<Collider>().All(c => !c.enabled), Is.True);
                m_data.BuildingProcess(request);
                Assert.That(upgrade.gameObject.activeSelf, Is.True, "A stale request restarted the effect.");
                var upgradeLoop = audio.GetComponents<AudioSource>().Single(s => s.loop && s.clip == sounds[SoundType.UpgradeLoop]);
                ((BuildingView)anchor.View).PlayConstruction(building, false, () => 125);
                Assert.AreEqual(audio.EffectVolume * .25f, upgradeLoop.volume, .001f);
                upgrade = anchor.View.GameObject.transform.Find("Construction");
                Advance(2);
                yield return Until(() => !upgrade, "remove construction props");
                Assert.IsFalse(upgradeLoop.isPlaying);
                Assert.AreEqual(0, upgradeLoop.volume);
                Assert.That(building.Level, Is.EqualTo(2));
                Assert.That(anchor.View.GameObject.transform.Find("View").localScale, Is.EqualTo(Vector3.one));
                finish = anchor.View.GameObject.transform.Find("FX_LevelUp_01(Clone)").GetComponent<ParticleSystem>();
                Assert.That(finish.IsAlive(), Is.True);
                yield return Until(() => !finish, "remove the upgrade effect");

                environment.BindDistrict(scene, district);
                Assert.That(anchor.View.GameObject.transform.Find("Construction"), Is.Null);
                Assert.That(anchor.View.GameObject.transform.Find("FX_LevelUp_01(Clone)"), Is.Null);
                var remove = new BuildingProcessEventArgs(slot.Id, farm.Id, BuildingActionType.DismantleBuildingRequest);
                art = anchor.View.GameObject.transform.Find("View");
                var position = art.position;
                m_data.BuildingProcess(remove);
                var outgoing = anchor.transform.Find("Dismantle");
                Assert.That(outgoing.Find("View"), Is.SameAs(art));
                Assert.That(art.position == position, Is.True);
                Assert.That(art.GetComponentsInChildren<MeshRenderer>().Any(r => r.enabled), Is.True);
                Assert.That(anchor.View, Is.Null);
                m_data.BuildingProcess(create);
                Assert.That(outgoing.gameObject.activeSelf, Is.False, "Rebuilding must clear the outgoing effect immediately.");
                var rebuilding = anchor.View.GameObject;
                AssertShadow(rebuilding, 0f);
                m_data.BuildingProcess(remove);
                Assert.That(anchor.View.GameObject, Is.SameAs(rebuilding));
                yield return null;
                Assert.That(anchor.transform.Find("Dismantle"), Is.Null, "Rejected dismantle must not start an effect.");
                Advance(3);
                m_data.BuildingProcess(remove);
                Assert.That(anchor.View, Is.Null);
                Assert.That(rebuilding.activeSelf, Is.False);
                var dismantle = anchor.transform.Find("Dismantle");
                Assert.That(dismantle.GetComponentsInChildren<Collider>(true).All(c => !c.enabled), Is.True);
                Assert.That(dismantle.Find("FX_LevelUp_01(Clone)"), Is.Null);
                var rubble = dismantle.Find("FX_Impact_Stone_01(Clone)").GetComponent<ParticleSystem>();
                yield return null;
                Assert.That(!rebuilding, Is.True);
                yield return Until(() => rubble.particleCount > 0, "emit debris after dismantling");
                yield return Until(() => !dismantle, "clear dismantle visuals");
                environment.BindDistrict(scene, district);
                Assert.That(anchor.View, Is.Null);
                Assert.That(anchor.transform.Find("Dismantle"), Is.Null);
                environment.ClearDistrict();
                yield return SceneManager.UnloadSceneAsync(scene);
            }
        }

        [UnityTest]
        public IEnumerator QueuedClearanceRestoresAfterRestartAndResetRestoresDebris()
        {
            CreateSession();
            JsonUtility.FromJsonOverwrite("{\"m_fastTimers\":false,\"m_crewCount\":1,\"m_queueCapacity\":1}", m_balance);
            var environment = new GameEnvironment.Environment(m_data);
            m_data.InitApplicationData(null);
            yield return SceneManager.LoadSceneAsync("CityCore", LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByName("CityCore");
            environment.BindDistrict(scene, DistrictName.CityCore);
            Building(BuildingType.MainBuilding).SetLevel(2);
            var plots = m_data.UserPlaceHolderData.Values.Where(p => p.DistrictOwner == DistrictName.CityCore);
            var open = plots.First(p => p.Status == PlaceHolderStatus.Unlocked);
            var rubble = plots.Single(p => p.HasRubble);
            var anchor = environment.GetPlaceholderTransform(rubble.Id).GetComponent<PlaceHolder>();
            var pieces = anchor.Rubble.SelectMany(o => o.GetComponentsInChildren<MeshRenderer>())
                .Where(r => r.enabled).ToArray();
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            Assert.That(assets.TryGetBuildingTemplateByType(BuildingType.EnergyFarm, out var farm), Is.True);
            m_data.BuildingProcess(new BuildingProcessEventArgs(open.Id, farm.Id, BuildingActionType.CreateBuildingRequest));
            m_data.UserResources.SetGameResource(GameResourceType.Scrap, 150);
            m_data.UserResources.SetGameResource(GameResourceType.Parts, 10);
            m_data.UnlockPlaceHolder(new UnlockPlaceholderEventArgs(rubble.Id));
            Assert.That(anchor.transform.Find("QueuedWork"), Is.Not.Null);
            Assert.That(anchor.transform.Find("Clearance"), Is.Null);
            Assert.That(pieces.All(r => r.enabled), Is.True);
            m_data.SetPaused(true);
            environment.ClearDistrict();
            m_ticks.ElapseOffline(24);

            // Load the actual checkpoint into a new application, nine seconds into clearance.
            m_data = new ApplicationData(m_loader, m_ticks,
                () => 1000000L + m_ticks.Seconds, () => m_ticks.Seconds, balance: m_balance);
            environment = new GameEnvironment.Environment(m_data);
            m_data.InitApplicationData(null);
            environment.BindDistrict(scene, DistrictName.CityCore);
            yield return null;
            Assert.That(anchor.transform.Find("QueuedWork"), Is.Null);
            Assert.That(anchor.transform.Find("Dismantle"), Is.Null);
            var clearance = anchor.transform.Find("Clearance");
            Assert.That(clearance.GetComponentsInChildren<ParticleSystem>().All(p => !p.isPlaying), Is.True);
            Assert.That(pieces.Count(r => !r.enabled), Is.InRange(1, pieces.Length - 1));
            Assert.That(m_data.ActiveJobs.Single().RemainingMs(m_data.UtcMilliseconds), Is.EqualTo(6000));
            m_data.ResetProgress();
            yield return null;
            Assert.That(anchor.transform.Find("Clearance"), Is.Null);
            Assert.That(pieces.All(r => r.enabled && r.gameObject.activeInHierarchy), Is.True);
            environment.ClearDistrict();
            yield return SceneManager.UnloadSceneAsync(scene);
        }

        [UnityTest]
        public IEnumerator ClearRubblePlaysAtThePaidDeadlineAndThenAllowsBuilding()
        {
            CreateSession();
            var environment = new GameEnvironment.Environment(m_data);
            m_data.InitApplicationData(null);
            m_data.SetCurrentDistrict(DistrictName.CityCore);
            Building(BuildingType.MainBuilding).SetLevel(4);
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            Assert.That(assets.TryGetBuildingTemplateByType(BuildingType.RadioTower, out var tower), Is.True);
            Assert.That(assets.TryGetBuildingTemplateByType(BuildingType.EnergyFarm, out var farm), Is.True);
            var slot = m_data.UserPlaceHolderData.Values.First(p =>
                p.DistrictOwner == DistrictName.CityCore && p.Status == PlaceHolderStatus.Unlocked);
            m_data.UserResources.SetGameResource(GameResourceType.Scrap, 120);
            m_data.UserResources.SetGameResource(GameResourceType.Parts, 30);
            m_data.UserResources.SetGameResource(GameResourceType.Food, 20);
            m_data.BuildingProcess(new BuildingProcessEventArgs(slot.Id, tower.Id, BuildingActionType.CreateBuildingRequest));
            Advance(3);

            foreach (var district in new[] { DistrictName.CityCore, DistrictName.Ironworks })
            {
                yield return SceneManager.LoadSceneAsync(district.ToString(), LoadSceneMode.Additive);
                var scene = SceneManager.GetSceneByName(district.ToString());
                environment.BindDistrict(scene, district);
                var plot = m_data.UserPlaceHolderData.Values.Single(p => p.DistrictOwner == district && p.HasRubble);
                var anchor = environment.GetPlaceholderTransform(plot.Id).GetComponent<PlaceHolder>();
                var originals = anchor.Rubble;
                var request = new UnlockPlaceholderEventArgs(plot.Id);
                m_data.UserResources.SetGameResource(GameResourceType.Scrap, 0);
                m_data.UnlockPlaceHolder(request);
                Assert.That(anchor.transform.Find("Dismantle"), Is.Null);
                Assert.That(originals.All(o => o.activeInHierarchy), Is.True);

                m_data.UserResources.SetGameResource(GameResourceType.Scrap, 150);
                m_data.UserResources.SetGameResource(GameResourceType.Parts, 10);
                m_data.UserResources.SetGameResource(GameResourceType.Data, 10);
                var meshes = originals.SelectMany(o => o.GetComponentsInChildren<MeshRenderer>())
                    .Where(r => r.enabled).ToArray();
                m_data.UnlockPlaceHolder(request);
                var clearance = anchor.transform.Find("Clearance");
                Assert.That(clearance, Is.Not.Null);
                Assert.That(clearance.GetComponentsInChildren<Collider>().All(c => !c.enabled), Is.True);
                Advance(2);
                yield return null;
                int hidden = meshes.Count(r => !r.enabled);
                Assert.That(hidden, Is.InRange(1, meshes.Length - 1));
                environment.BindDistrict(scene, district);
                Assert.That(meshes.Count(r => !r.enabled), Is.EqualTo(hidden));
                Assert.That(clearance.gameObject.activeSelf, Is.False);
                Assert.That(m_data.IsPlotReserved(plot.Id), Is.True);
                Assert.That(anchor.transform.Find("Dismantle"), Is.Null);
                Assert.That(originals.All(o => o.activeInHierarchy), Is.True);
                Advance(1);
                var effect = anchor.transform.Find("Dismantle");
                Assert.That(m_data.UserPlaceHolderData[plot.Id].Status, Is.EqualTo(PlaceHolderStatus.Unlocked));
                Assert.That(originals.All(o => !o.activeSelf), Is.True);
                Assert.That(meshes.All(r => r.enabled), Is.True, "Reset must recover the original obstacles.");
                Assert.That(effect.Find("View").GetComponentInChildren<MeshRenderer>(), Is.Not.Null);
                Assert.That(effect.GetComponentsInChildren<Collider>(true).All(c => !c.enabled), Is.True);
                var debris = effect.Find("FX_Impact_Stone_01(Clone)").GetComponent<ParticleSystem>();
                yield return Until(() => debris.particleCount > 0, "emit stone fragments while clearing rubble");
                m_data.UnlockPlaceHolder(request);
                Assert.That(anchor.transform.Find("Dismantle"), Is.SameAs(effect));

                if (district == DistrictName.Ironworks)
                {
                    m_data.BuildingProcess(new BuildingProcessEventArgs(plot.Id, farm.Id, BuildingActionType.CreateBuildingRequest));
                    Assert.That(anchor.View.IsUnderConstruction, Is.True);
                    Assert.That(effect.gameObject.activeSelf, Is.False);
                }
                yield return Until(() => !effect, "remove rubble visuals");
                environment.BindDistrict(scene, district);
                Assert.That(anchor.transform.Find("Dismantle"), Is.Null);
                Assert.That(originals.All(o => o && !o.activeSelf), Is.True);
                environment.ClearDistrict();
                yield return SceneManager.UnloadSceneAsync(scene);
            }
        }

        private static void AssertWorkEffects(Transform site)
        {
            Assert.That(site.Find("FX_Sparks_01(Clone)"), Is.Not.Null);
            Assert.That(site.Find("FX_Impact_Dirt_01(Clone)"), Is.Not.Null);
            Assert.That(site.Find("FX_Impact_Stone_01(Clone)"), Is.Null);
            var finish = site.Find("FX_LevelUp_01(Clone)").GetComponent<ParticleSystem>();
            Assert.That(finish.isPlaying, Is.False, "The model is still busy.");
            var properties = new MaterialPropertyBlock();
            foreach (var layer in site.GetComponentsInChildren<ParticleSystem>())
            {
                Assert.That(layer.main.loop, Is.False);
                Assert.That(layer.main.useUnscaledTime, Is.True);
                var renderer = layer.GetComponent<ParticleSystemRenderer>();
                Assert.That(renderer.sharedMaterial.HasProperty("_BaseMap"), Is.True, layer.name);
                renderer.GetPropertyBlock(properties);
                Assert.That(properties.GetTexture("_BaseMap"), Is.Not.Null, layer.name);
            }
        }

        [TearDown]
        public void TearDown()
        {
            if (m_balance) Object.DestroyImmediate(m_balance);
            if (m_folder != null && Directory.Exists(m_folder))
            {
                Directory.Delete(m_folder, true);
            }
        }

        [UnityTest]
        public IEnumerator TutorialTargetsTheHighlightedControlsAndPersistsSkipWithTheCity()
        {
            yield return LoadMap();
            var guide = Find<TutorialController>();
            Assert.That(guide, Is.Not.Null);
            yield return Hint(guide, "city.map");
            Transform city = guide.FindTarget("focus");
            Assert.That(city, Is.SameAs(Find<MapController>().GetDistrictTarget(DistrictName.CityCore)));
            TapTarget(city);
            yield return Hint(guide, "city.enter");
            var enter = guide.FindTarget("focus");
            yield return new WaitForSecondsRealtime(7.25f);
            Assert.That(guide.Runner.Status, Is.EqualTo(TutorialStatus.Waiting));
            Assert.That(GameObject.Find("Tutorial Overlay"), Is.Null);
            TapTarget(enter);
            yield return Ready("CityCore");
            yield return Hint(guide, "power.plot");

            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            var entry = m_loader.Load(assets).Tutorial;
            Assert.That(entry.Completed, Does.Contain("city.map").And.Contain("city.enter"));
            Assert.That(entry.Skipped, Is.False);

            yield return ReturnToMapWithoutHint(guide);
            TapTarget(Find<MapController>().GetDistrictTarget(DistrictName.CityCore));
            yield return null;
            Assert.That(guide.Runner.Current, Is.Null);
            Click(Find<DistrictInfoPopup>(), "m_enterButton");
            yield return Ready("CityCore");
            yield return Hint(guide, "power.plot");

            var plot = m_data.UserPlaceHolderData.Values.Single(p => p.Transform == guide.FindTarget("focus"));
            Assert.That(plot.Status, Is.EqualTo(PlaceHolderStatus.Unlocked));
            SelectPlot(plot.Id);
            yield return Hint(guide, "power.choose");
            var card = (RectTransform)GameObject.Find("Tutorial Overlay/Instruction").transform;
            var initialPosition = card.anchoredPosition;
            // Check the slide-in frame by frame, including the settled row position.
            float until = Time.unscaledTime + .4f;
            do
            {
                yield return null;
                Assert.That(Vector2.Distance(card.anchoredPosition, initialPosition), Is.LessThan(1f),
                    $"Tutorial card moved from {initialPosition} to {card.anchoredPosition} during popup entry.");
            } while (Time.unscaledTime < until);
            var popup = Find<CreateBuildingPopup>();
            var farm = popup.GetAvailableRow(BuildingType.EnergyFarm);
            Assert.That(guide.FindTarget("focus"), Is.SameAs(farm.transform));
            Click(farm, "m_elementButton");
            yield return Hint(guide, "power.build");
            Assert.That(Vector2.Distance(card.anchoredPosition, initialPosition), Is.LessThan(1f),
                "Choosing a building must not move the popup hint");
            Assert.That(guide.FindTarget("focus"), Is.SameAs(popup.BuildTarget));
            m_popups.CloseAllPopups();
            yield return Hint(guide, "power.plot");
            Assert.That(guide.Runner.IsComplete("power.build"), Is.False);

            yield return Build(BuildingType.ScrapYard);
            yield return Hint(guide, "power.plot");
            Assert.That(guide.Runner.IsComplete("yard.build"), Is.True);
            yield return Build(BuildingType.EnergyFarm);
            yield return Hint(guide, "storage.wait");
            var checkpoint = m_loader.Load(assets).Tutorial;
            Assert.That(checkpoint.Completed, Does.Contain("power.build").And.Contain("yard.build"));
            Assert.That(checkpoint.Skipped, Is.False);

            OpenMenu(MenuElement.Settings);
            yield return null;
            Assert.That(guide.Runner.Status, Is.EqualTo(TutorialStatus.Paused));
            m_popups.CloseAllPopups();
            yield return Hint(guide, "storage.wait");
            yield return ReturnToMapWithoutHint(guide);
            yield return EnterCityCore();
            yield return Hint(guide, "storage.wait");

            TapTarget(GameObject.Find("Tutorial Overlay/Instruction/Skip").transform);
            Assert.That(guide.Runner.Status, Is.EqualTo(TutorialStatus.Skipped));
            Assert.That(m_loader.Load(assets).Tutorial.Skipped, Is.True);
            Building(BuildingType.MainBuilding).SetLevel(2);
            m_data.UserResources.InvokeUpdateResources();
            yield return null;
            Assert.That(GameObject.Find("Tutorial Overlay"), Is.Null);
            Canvas.ForceUpdateCanvases();
            Assert.IsFalse(GameObject.Find("RestorationHud").transform.Find("Details").gameObject.activeSelf);
            OpenMenu(MenuElement.CityOverview);
            yield return Ready("Map");
            Assert.That(guide.Runner.Status, Is.EqualTo(TutorialStatus.Skipped));
            m_data.ResetProgress();
            yield return Hint(guide, "city.map");
            Assert.That(m_loader.Load(assets).Tutorial, Is.Null);
        }

        private static IEnumerator ExpandDistrictProtocol()
        {
            var hud = (RectTransform)GameObject.Find("RestorationHud").transform;
            Assert.IsFalse(hud.Find("Details").gameObject.activeSelf, "start a session folded");
            TapSurface(hud, .5f, .5f);
            yield return WaitForProtocolExpansion(hud);
            Assert.IsFalse(Find<GameUIController>().PopupManager.IsPopupOpen, "first tap only expands the widget");
        }

        private static IEnumerator WaitForProtocolExpansion(RectTransform hud)
        {
            var details = hud.Find("Details").GetComponent<CanvasGroup>();
            var deadline = Time.unscaledTime + 1;
            while (!details.blocksRaycasts && Time.unscaledTime < deadline)
                yield return null;

            Assert.That(hud.rect.width, Is.EqualTo(652).Within(.01f));
            Assert.That(details.alpha, Is.EqualTo(1));
            Assert.That(details.blocksRaycasts, Is.True);
        }

        private static void AssertProtocolFits(Transform root)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var label in root.GetComponentsInChildren<TMP_Text>())
            {
                label.ForceMeshUpdate();
                Assert.IsFalse(label.isTextOverflowing || label.isTextTruncated, label.name + " / " + label.text);
            }
        }

        [UnityTest]
        public IEnumerator ProtocolAllTenChecklistsFitTheSafeArea()
        {
            yield return LoadMap();
            yield return null;
            TapTarget(GameObject.Find("RestorationHud").transform);
            yield return new WaitForSecondsRealtime(.45f);
            var popup = m_popups.Restoration;
            var panel = popup.Panel;
            yield return Until(() => panel.anchoredPosition == popup.RestingPosition, "protocol panel opened");
            var ui = Find<GameUIController>();
            var setter = typeof(GameUIController).GetMethod("SetSafeArea", BindingFlags.Instance | BindingFlags.NonPublic);
            var safe = Field<RectTransform>(ui, "m_safeArea");
            var catalog = RestorationCatalog.Load();
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            var city = m_loader.Load(assets);
            foreach (var bounds in new[] { new Rect(.04f, .05f, .92f, .88f), new Rect(.08f, .17f, .84f, .68f) })
            {
                setter.Invoke(ui, new object[] { bounds });
                yield return null;
                Canvas.ForceUpdateCanvases();
                foreach (var goal in catalog.Objectives)
                {
                    var status = RestorationStatus.Evaluate(goal, city, assets, m_data.CanEnterDistrict);
                    var preview = new RestorationPreview(catalog, goal, status);
                    var original = LocalizationSettings.SelectedLocale;
                    try
                    {
                        LocalizationSettings.SelectedLocale = LocalizationSettings.Instance.GetLocale("en");
                        var english = new RestorationView(m_data, null, preview);
                        popup.Render(english);
                        AssertProtocolFits(panel);
                        CheckRewardSpacing(panel);
                        Assert.That(panel.Find("Name").GetComponent<TMP_Text>().text, Is.EqualTo(goal.Title));
                        Assert.That(panel.Find("Reward/Value").GetComponent<TMP_Text>().text, Is.Not.Empty);

                        LocalizationSettings.SelectedLocale = LocalizationSettings.Instance.GetLocale("uk");
                        var ukrainian = new RestorationView(m_data, null, preview);
                        popup.Render(ukrainian);
                        AssertProtocolFits(panel);
                        CheckRewardSpacing(panel);
                        Assert.That(panel.Find("Name").GetComponent<TMP_Text>().text, Is.Not.Empty.And.Not.EqualTo(goal.Title));
                        Assert.That(ukrainian.Kind, Is.EqualTo(english.Kind));
                        Assert.That(ukrainian.Target, Is.SameAs(english.Target));
                        Assert.That(ukrainian.Create, Is.EqualTo(english.Create));
                        Assert.That(ukrainian.Fraction, Is.EqualTo(english.Fraction));
                        Assert.That(ukrainian.Reward, Is.Not.Empty.And.Not.EqualTo(english.Reward));
                    }
                    finally { LocalizationSettings.SelectedLocale = original; }
                    var corners = new Vector3[4];
                    panel.GetWorldCorners(corners);
                    foreach (var corner in corners)
                        Assert.IsTrue(safe.rect.Contains(safe.InverseTransformPoint(corner)),
                            $"{goal.Title}, area {bounds}, corner {safe.InverseTransformPoint(corner)}, safe {safe.rect}, scale {panel.localScale}, parent {((RectTransform)panel.parent).rect}, active {popup.IsActive}, pos {panel.anchoredPosition}");
                }
            }
        }

        [UnityTest]
        public IEnumerator RestorationHudStaysVisibleBehindBuildingPopups()
        {
            yield return LoadMap();
            yield return Hint(Find<TutorialController>(), "city.map");
            TapTarget(GameObject.Find("Tutorial Overlay/Instruction/Skip").transform);
            yield return EnterCityCore();
            Canvas.ForceUpdateCanvases();
            var hud = Field<RestorationHud>(Find<GameUIController>(), "m_restoration").Root;
            var position = hud.anchoredPosition;
            AssertWorkTarget(hud);
            yield return ExpandDistrictProtocol();

            SelectPlot(Building(BuildingType.MainBuilding).Id);
            var picker = Find<SelectBuildingPopup>();
            yield return Until(() => picker.Panel.anchoredPosition == picker.RestingPosition, "select building");
            Canvas.ForceUpdateCanvases();
            Assert.That(hud.Find("Details").gameObject.activeInHierarchy, Is.True);
            Assert.That(hud.anchoredPosition, Is.EqualTo(position));
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current)
                { position = hud.TransformPoint(hud.rect.center) }, hits);
            Assert.That(hits, Is.Not.Empty);
            Assert.That(hits[0].gameObject.transform.IsChildOf(picker.transform), Is.True);
            yield return CapturePilot("select-building");

            Click(picker, "m_upgrade");
            yield return Until(() => m_popups.IsShowing(PopupType.UpgradeBuilding), "upgrade building");
            Canvas.ForceUpdateCanvases();
            Assert.That(hud.Find("Details").gameObject.activeInHierarchy, Is.True);
            Assert.That(hud.anchoredPosition, Is.EqualTo(position));
            m_popups.CloseAllPopups();
            yield return Ready("CityCore");
            AssertWorkTarget(hud);
        }

        [UnityTest]
        public IEnumerator ProtocolHudFoldsAndNavigatesFromTheMapToAnEmptySite()
        {
            yield return LoadMap();
            yield return Ready("Map");
            yield return null;
            var hud = GameObject.Find("RestorationHud").transform;
            Assert.IsFalse(hud.Find("Details").gameObject.activeSelf);
            AssertWorkTarget(hud);
            TapTarget(hud);
            var panel = m_popups.Restoration.Panel;
            yield return new WaitForSecondsRealtime(.45f);
            AssertProtocolFits(panel);
            Assert.That(hud.Find("Token").gameObject.activeInHierarchy, Is.True);
            Assert.That(panel.Find("Name").GetComponent<TMP_Text>().text, Is.EqualTo("Emergency Power"));
            AssertWorkTarget(panel.Find("Action"));
            TapTarget(panel.Find("Action"));
            yield return Until(() => m_popups.IsShowing(PopupType.CreateBuilding), "visit construction site");
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("CityCore"));
            var picker = Find<CreateBuildingPopup>();
            Assert.That(picker.Selection.Template.BuildingContext.BuildingType, Is.EqualTo(BuildingType.EnergyFarm));
            Assert.IsEmpty(m_data.ActiveJobs);
            m_popups.CloseAllPopups();
            var guide = Find<TutorialController>();
            yield return Hint(guide, "power.plot");
            var rect = (RectTransform)hud;
            yield return ExpandDistrictProtocol();
            AssertProtocolFits(hud);
            TapSurface(rect, .4f, .5f);
            Assert.IsTrue(m_popups.IsShowing(PopupType.Restoration));
            yield return null;
            m_popups.CloseAllPopups();
            yield return Hint(guide, "power.plot");
            Assert.IsTrue(hud.Find("Details").gameObject.activeSelf, "returning hint preserves expansion");
            TapTarget(GameObject.Find("Tutorial Overlay/Instruction/Skip").transform);
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.IsTrue(hud.Find("Details").gameObject.activeSelf, "skipping preserves expansion");
            OpenMenu(MenuElement.CityOverview);
            yield return Ready("Map");
            Assert.IsFalse(hud.Find("Details").gameObject.activeSelf);
            yield return EnterCityCore();
            Assert.IsTrue(hud.Find("Details").gameObject.activeSelf, "keep expansion after travel");
            var fold = hud.Find("Details/Fold");
            AssertWorkTarget(fold);
            TapSurface((RectTransform)fold, .5f, .5f);
            Assert.IsFalse(m_popups.IsPopupOpen);
            yield return Until(() => !hud.Find("Details").gameObject.activeSelf, "finish manual fold");
            Assert.IsTrue(hud.Find("Token").gameObject.activeSelf);
            OpenMenu(MenuElement.CityOverview);
            yield return Ready("Map");
            yield return EnterCityCore();
            Canvas.ForceUpdateCanvases();
            Assert.IsFalse(hud.Find("Details").gameObject.activeSelf, "keep manual fold after travel");
            Assert.That(Vector2.Distance(rect.rect.size, new Vector2(134, 134)), Is.LessThan(.01f));
            TapTarget(hud);
            yield return WaitForProtocolExpansion(rect);
            Assert.IsTrue(fold.gameObject.activeInHierarchy);
            var crews = (RectTransform)GameObject.Find("WorkQueueHud").transform;
            Assert.Less(rect.TransformPoint(rect.rect.max).x, crews.TransformPoint(crews.rect.min).x);
            AssertWorkTarget(crews);
        }

        [UnityTest]
        public IEnumerator ProtocolDeliveryRequiresReviewAndRechecksLiveStock()
        {
            var catalog = Object.Instantiate(RestorationCatalog.Load());
            try
            {
                var goal = catalog.Objectives.Single(o => o.Id == "6");
                goal.Buildings = Array.Empty<BuildingCondition>();
                goal.Produced = Array.Empty<ResourceAmount>();
                goal.PreviousId = "";
                catalog.Objectives = new[] { goal };
                CreateSession(restoration: catalog);
                yield return StartMap();
                yield return Ready("Map");
                m_data.UserResources.SetGameResource(GameResourceType.Parts, 820);
                m_data.UserResources.SetGameResource(GameResourceType.Food, 930);
                m_data.UserResources.InvokeUpdateResources();
                yield return null;
                TapTarget(GameObject.Find("RestorationHud").transform);
                var panel = m_popups.Restoration.Panel;
                yield return new WaitForSecondsRealtime(.45f);
                var action = panel.Find("Action");
                var caption = action.Find("Label").GetComponent<TMP_Text>();
                Assert.That(caption.text, Is.EqualTo(Loc.Get(LocKeys.Restoration.Delivery.Review)));
                TapTarget(action);
                CheckHeader(panel);
                AssertProtocolFits(panel);
                Assert.That(caption.text, Is.EqualTo(Loc.Get(LocKeys.Restoration.Delivery.Deliver)));
                Assert.That(panel.GetComponentsInChildren<TMP_Text>().Select(label => label.text),
                    Does.Contain("820  →  120").And.Contain("930  →  130"));
                TapTarget(panel.Find("Back"));
                Assert.That(Stock(GameResourceType.Parts), Is.EqualTo(820));
                TapTarget(action);
                m_data.UserResources.SetGameResource(GameResourceType.Parts, 699);
                TapTarget(action);
                Assert.That(Stock(GameResourceType.Food), Is.EqualTo(930));
                Assert.That(m_data.Restoration.ObjectiveId, Is.EqualTo("6"));
                m_data.UserResources.SetGameResource(GameResourceType.Parts, 820);
                m_data.UserResources.InvokeUpdateResources();
                yield return Until(() => caption.text == Loc.Get(LocKeys.Restoration.Delivery.Review), "recover delivery stock");
                TapTarget(action);
                TapTarget(action);
                Assert.That(Stock(GameResourceType.Parts), Is.EqualTo(120));
                Assert.That(Stock(GameResourceType.Food), Is.EqualTo(130));
                Assert.That(m_data.Restoration, Is.Null);
                Assert.That(caption.text, Is.EqualTo(Loc.Get(LocKeys.Common.Continue)));
                TapTarget(action);
                yield return Ready("Map");
                yield return null;
                Assert.IsNull(GameObject.Find("RestorationHud"));
            }
            finally { Object.DestroyImmediate(catalog); }
        }

        [UnityTest]
        public IEnumerator RestorationStoryOfflineReportPrecedesIrisAndSeparateClearanceReaction()
        {
            var catalog = Object.Instantiate(RestorationCatalog.Load());
            try
            {
                var gate = catalog.Objectives.Single(o => o.Id == "5");
                gate.PreviousId = "";
                catalog.Objectives = new[] { gate };
                CreateSession(restoration: catalog);
                yield return StartMap();
                yield return Ready("Map");
                yield return Hint(Find<TutorialController>(), "city.map");
                TapTarget(GameObject.Find("Tutorial Overlay/Instruction/Skip").transform);
                Building(BuildingType.MainBuilding).SetLevel(4);
                TapTarget(Find<MapController>().GetDistrictTarget(DistrictName.Ironworks));
                Click(Find<DistrictInfoPopup>(), "m_enterButton");
                yield return Ready("Ironworks");
                var plot = m_data.UserPlaceHolderData.Values.First(p =>
                    p.DistrictOwner == DistrictName.Ironworks && p.Status == PlaceHolderStatus.Unlocked);
                var tower = m_data.GetAvailableBuilding().Single(t => t.BuildingContext.BuildingType == BuildingType.RadioTower);
                foreach (var cost in m_data.GetCreateBuildingContext(tower).Resources)
                    m_data.UserResources.SetGameResource(cost.ResourceType, cost.RequireAmount);
                m_data.BuildingProcess(new BuildingProcessEventArgs(plot.Id, tower.Id, BuildingActionType.CreateBuildingRequest));
                FinishJob(plot.Id, ConstructionJobKind.Build);
                var journal = (IDialogueJournal)m_data;
                journal.Read(journal.Entries.Single().Id);
                var site = gate.Territory.Single().PlotId;
                foreach (var cost in m_data.PreviewClearance(site).Requirements.Resources)
                    m_data.UserResources.SetGameResource(cost.ResourceType, cost.RequireAmount);
                m_data.UnlockPlaceHolder(new UnlockPlaceholderEventArgs(site));
                Assert.That(m_data.ActiveJobs.Single().Kind, Is.EqualTo(ConstructionJobKind.ClearRubble));
                Assert.That(journal.UnreadCount, Is.Zero);
                m_data.SetPaused(true);
                m_ticks.ElapseOffline(63);
                m_data.SetPaused(false);
                yield return Until(() => m_popups.IsShowing(PopupType.OfflineReward), "report before First Signal");
                Assert.IsNull(GameObject.Find("DialogueCard"));
                Assert.That(m_data.GetOfflineReward().CompletedObjectives.Single(), Is.EqualTo(gate.Id));
                var report = Find<OfflineRewardPopup>();
                var row = report.GetComponentsInChildren<TMP_Text>().Single(t => t.text.Contains(gate.Title));
                row.ForceMeshUpdate();
                Assert.IsFalse(row.isTextOverflowing);
                var signal = journal.Entries.First();
                Assert.That(signal.Milestone, Is.EqualTo("5"));
                Assert.That(signal.Speaker, Is.EqualTo("Iris"));
                Assert.That(signal.Unread, Is.True);
                var reaction = journal.Entries.Single(e => e.Kind == NarrativeEventKind.RubbleCleared);
                Assert.That(reaction.Unread, Is.True);
                Assert.That(journal.UnreadCount, Is.EqualTo(2));
                m_popups.CloseAllPopups();
                yield return Ready("Ironworks");
                yield return Until(() => GameObject.Find("DialogueCard") &&
                    GameObject.Find("DialogueCard").GetComponent<CanvasGroup>().alpha == 1, "Iris");
                var card = GameObject.Find("DialogueCard").transform;
                var body = card.Find("Message").GetComponent<TMP_Text>();
                Assert.That(body.text, Is.EqualTo(signal.Text));
                Assert.That(card.Find("Portrait").GetComponent<Image>().sprite, Is.SameAs(signal.Portrait));
                yield return new WaitForSecondsRealtime(.45f);
                TapTarget(card.Find("Close"));
                yield return Until(() => !card.gameObject.activeSelf, "dismiss Iris");
                Assert.That(journal.UnreadCount, Is.EqualTo(1));
                yield return Until(() => card.gameObject.activeSelf, "ordinary clearance reaction");
                Assert.That(body.text, Is.EqualTo(reaction.Text));
                TapTarget(MessageCenter());
                yield return new WaitForSecondsRealtime(.5f);
                var panel = Find<JournalPopup>().Panel;
                Assert.That(card.gameObject.activeInHierarchy, Is.False);
                TapTarget(panel.Find("Entries/Message0"));
                yield return null;
                Assert.That(panel.Find("Detail/Context").GetComponent<TMP_Text>().text, Is.EqualTo("Restoration 05  /  First Signal"));
                Assert.That(panel.Find("Detail/Text").GetComponent<TMP_Text>().text, Is.EqualTo(signal.Text));
                Assert.That(journal.UnreadCount, Is.EqualTo(1));
                Assert.That(m_loader.Load(Resources.Load<AssetLibrary>("AssetLibrary")).Restoration.Completed.Count,
                    Is.EqualTo(1));
            }
            finally { Object.DestroyImmediate(catalog); }
        }

        [UnityTest]
        public IEnumerator ProtocolGateUsesRealTermsAndTravelsWithoutSpending()
        {
            var catalog = Object.Instantiate(RestorationCatalog.Load());
            try
            {
                var gate = catalog.Objectives.Single(o => o.Id == "5");
                gate.PreviousId = "";
                catalog.Objectives = new[] { gate };
                CreateSession(fastTimers: false, restoration: catalog);
                yield return StartMap();
                yield return Ready("Map");
                m_data.UserBuildings.Single(b => b.Template.BuildingContext.BuildingType == BuildingType.MainBuilding).SetLevel(4);
                m_data.UserResources.SetGameResource(GameResourceType.Scrap, 150);
                m_data.UserResources.SetGameResource(GameResourceType.Parts, 10);
                m_data.UserResources.SetGameResource(GameResourceType.Data, 6);
                yield return null;
                TapTarget(GameObject.Find("RestorationHud").transform);
                var panel = m_popups.Restoration.Panel;
                yield return new WaitForSecondsRealtime(.45f);
                AssertProtocolFits(panel);
                var labels = panel.GetComponentsInChildren<TMP_Text>().Select(label => label.text);
                Assert.That(labels, Does.Contain("6 / 10").And.Contain("CLEARANCE  /  10:00"));
                var action = panel.Find("Action");
                Assert.That(action.Find("Label").GetComponent<TMP_Text>().text, Is.EqualTo("Find a building site"));
                TapTarget(action);
                yield return Until(() => m_popups.IsShowing(PopupType.CreateBuilding), "build missing Radio Tower");
                var picker = Find<CreateBuildingPopup>();
                var tower = picker.Selection.Template;
                Assert.That(tower.BuildingContext.BuildingType, Is.EqualTo(BuildingType.RadioTower));
                foreach (var cost in m_data.GetCreateBuildingContext(tower).Resources)
                    m_data.UserResources.SetGameResource(cost.ResourceType, cost.RequireAmount);
                m_data.UserResources.InvokeUpdateResources();
                Click(picker, "m_createButton");
                FinishJob(m_data.ActiveJobs.Single().PlotId, ConstructionJobKind.Build);
                yield return Ready("CityCore");
                m_data.UserResources.SetGameResource(GameResourceType.Scrap, 150);
                m_data.UserResources.SetGameResource(GameResourceType.Parts, 10);
                m_data.UserResources.SetGameResource(GameResourceType.Energy, 0);
                m_data.UserResources.InvokeUpdateResources();
                yield return null;
                Canvas.ForceUpdateCanvases();
                yield return ExpandDistrictProtocol();
                TapTarget(GameObject.Find("RestorationHud").transform);
                yield return new WaitForSecondsRealtime(.45f);
                var hint = panel.Find("Hint").GetComponent<TMP_Text>();
                Assert.That(hint.text, Does.Contain("Energy").And.Not.Contain("About"));
                m_data.UserResources.SetGameResource(GameResourceType.Energy, 20);
                m_data.UserResources.InvokeUpdateResources();
                yield return null;
                yield return null;
                Assert.That(hint.text, Does.Contain("About"));
                m_data.UserResources.SetGameResource(GameResourceType.Data, 10);
                m_data.UserResources.InvokeUpdateResources();
                yield return null;
                yield return null;
                Assert.That(action.Find("Label").GetComponent<TMP_Text>().text, Is.EqualTo("Go to Ironworks"));
                TapTarget(action);
                yield return Until(() => m_popups.IsShowing(PopupType.LockedPlaceHolder), "gate confirmation");
                Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Ironworks"));
                Assert.That(Stock(GameResourceType.Data), Is.EqualTo(10));
                Assert.IsEmpty(m_data.ActiveJobs);
            }
            finally { Object.DestroyImmediate(catalog); }
        }

        [UnityTest]
        public IEnumerator RestorationDiscountRefreshesOpenBuildQuoteAndMatchesCharge()
        {
            var catalog = Object.Instantiate(RestorationCatalog.Load());
            try
            {
                catalog.Objectives = new[]
                {
                    new RestorationObjective
                    {
                        Id = "7", Reward = catalog.Objectives.Single(o => o.Id == "7").Reward,
                        Delivery = new[] { new ResourceAmount { Resource = GameResourceType.Scrap, Amount = 1 } }
                    }
                };
                CreateSession(restoration: catalog);
                yield return StartMap();
                yield return Ready("Map");
                yield return EnterCityCore();
                var guide = Find<TutorialController>();
                yield return Hint(guide, "power.plot");
                var plot = guide.FindTarget("focus").GetComponent<PlaceHolder>();
                m_data.UserResources.SetGameResource(GameResourceType.Scrap, 22.25f);
                SelectPlot(plot.Id);
                var popup = Find<CreateBuildingPopup>();
                var row = popup.GetComponentsInChildren<BuildingElement>()
                    .Single(item => item.Template?.BuildingContext.BuildingType == BuildingType.Warehouse);
                Assert.IsFalse(row.IsAvailable);
                Assert.That(m_data.ConfirmRestorationDelivery(m_data.GetRestorationQuote()),
                    Is.EqualTo(DeliveryResult.Completed));
                Assert.IsTrue(row.IsAvailable);
                Click(row, "m_elementButton");
                Canvas.ForceUpdateCanvases();
                var cost = Field<Transform>(popup, "m_costRows").GetComponentsInChildren<TMP_Text>()
                    .Single(label => label.text == "21.25 Scrap");
                Assert.IsFalse(cost.isTextTruncated);
                Click(popup, "m_createButton");
                Assert.That(m_data.ActiveJobs.Single().PlotId, Is.EqualTo(plot.Id));
                Assert.That(Stock(GameResourceType.Scrap), Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(catalog);
            }
        }

        [UnityTest]
        public IEnumerator RestorationUnlocksUpdateHudAndOpenQueueHints()
        {
            var catalog = Object.Instantiate(RestorationCatalog.Load());
            try
            {
                // Keep the authored rewards and shorten only the route to them.
                RestorationObjective Goal(string id, string previous) => new()
                {
                    Id = id, PreviousId = previous,
                    Reward = catalog.Objectives.Single(o => o.Id == id).Reward,
                    Delivery = new[] { new ResourceAmount { Resource = GameResourceType.Scrap, Amount = 1 } }
                };
                catalog.Objectives = new[] { Goal("4", null), Goal("5", "4"), Goal("8", "5") };
                CreateSession(fastTimers: false, restoration: catalog);
                yield return StartMap();
                yield return Ready("Map");
                yield return EnterCityCore();
                var guide = Find<TutorialController>();
                yield return Hint(guide, "power.plot");
                var hud = GameObject.Find("WorkQueueHud").transform;
                var busy = hud.Find("Busy").GetComponent<TMP_Text>();
                var waiting = hud.Find("Waiting").GetComponent<TMP_Text>();
                Assert.That(busy.text, Is.EqualTo("0/1"));
                Assert.IsFalse(waiting.enabled);
                m_data.UserResources.SetGameResource(GameResourceType.Scrap, 3);
                void Deliver() => Assert.That(m_data.ConfirmRestorationDelivery(m_data.GetRestorationQuote()),
                    Is.EqualTo(DeliveryResult.Completed));

                Deliver();
                yield return ContextHint(guide, hud, "Second crew", "two jobs");
                Assert.That(busy.text, Is.EqualTo("0/2"));
                TapTarget(hud);
                var panel = Find<WorkQueuePopup>();
                yield return ContextHint(guide, panel.CrewsTarget, "0 slots", "free crew");
                Assert.IsFalse(panel.WaitingTarget.gameObject.activeInHierarchy);

                Deliver();
                yield return ContextHint(guide, panel.WaitingTarget, "Two waiting slots", "share the queue");
                Assert.IsTrue(waiting.enabled);
                Assert.That(waiting.text, Is.EqualTo("0/2"));
                Assert.That(panel.WaitingTarget.GetComponent<TMP_Text>().text, Does.Contain("0/2"));

                Deliver();
                yield return ContextHint(guide, panel.CrewsTarget, "Third crew", "three jobs");
                Assert.That(busy.text, Is.EqualTo("0/3"));
                Assert.That(panel.CrewsTarget.GetComponent<TMP_Text>().text, Does.Contain("0/3"));
                var saved = m_loader.Load(Resources.Load<AssetLibrary>("AssetLibrary")).Tutorial;
                Assert.That(saved.Completed, Does.Contain("work.crew2").And.Contain("work.queue").And.Contain("work.crew3"));
            }
            finally
            {
                Object.DestroyImmediate(catalog);
            }
        }

        private static IEnumerator ContextHint(TutorialController guide, Transform target, string title, string message)
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(guide.FindTarget("focus"), Is.SameAs(target));
            var card = GameObject.Find("Tutorial Overlay/Instruction").transform;
            var heading = card.Find("Title").GetComponent<TMP_Text>();
            var body = card.Find("Message").GetComponent<TMP_Text>();
            Assert.That(heading.text, Does.Contain(title));
            AssertTutorialCardPlacement((RectTransform)card, target, title);
            if (!target.GetComponentInParent<BasePopup>())
            {
                var rect = (RectTransform)card;
                float top = rect.TransformPoint(rect.rect.max).y;
                float gap = Find<GameUIController>().TutorialCardArea(false).yMax - top;
                Assert.That(gap / rect.GetComponentInParent<Canvas>().scaleFactor, Is.EqualTo(14f).Within(1f), title);
            }
            Assert.That(body.text, Does.Contain(message));
            Assert.That(heading.isTextTruncated || body.isTextTruncated, Is.False, heading.text + " / " + body.text);
            Assert.That(card.Find("Icon").GetComponent<Image>().sprite, Is.Not.Null);
            Assert.That(card.parent.Find("Focus").GetComponent<Graphic>().raycastTarget, Is.False);
        }

        [UnityTest]
        public IEnumerator TutorialExplainsTimersWithoutOfferingDisabledQueueSlots()
        {
            CreateSession(fastTimers: false);
            yield return StartMap();
            yield return Ready("Map");
            yield return EnterCityCore();
            var guide = Find<TutorialController>();
            yield return Hint(guide, "power.plot");
            var hud = GameObject.Find("WorkQueueHud").transform;
            var plot = guide.FindTarget("focus").GetComponent<PlaceHolder>();
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            Assert.IsTrue(assets.TryGetBuildingTemplateByType(BuildingType.EnergyFarm, out var farm));
            m_data.BuildingProcess(new BuildingProcessEventArgs(plot.Id, farm.Id,
                BuildingActionType.CreateBuildingRequest));
            yield return ContextHint(guide, hud, "Work timers", "time left");
            var next = GameObject.Find("Tutorial Overlay/Instruction/Skip").transform;
            Assert.That(next.GetComponent<TMP_Text>().text, Is.EqualTo("Next"));
            TapTarget(next);
            yield return ContextHint(guide, hud, "0 slots", "free crew");
            Assert.That(next.GetComponent<TMP_Text>().text, Is.EqualTo("Got it"));
            TapTarget(next);
            yield return null;
            Assert.That(GameObject.Find("Tutorial Overlay"), Is.Null);
            var saved = m_loader.Load(assets).Tutorial;
            Assert.That(saved.Completed, Does.Contain("work.timer").And.Contain("work.noSlots"));
            Assert.IsFalse(saved.Skipped);
            Assert.IsEmpty(m_data.QueuedJobs);
            Advance(15);
            yield return Hint(guide, "yard.plot");
        }

        [UnityTest]
        public IEnumerator TimerHintOpensWaitingSectionAndRespectsTutorialSkip()
        {
            CreateSession(fastTimers: false);
            JsonUtility.FromJsonOverwrite("{\"m_queueCapacity\":1}", m_balance);
            yield return StartMap();
            yield return Ready("Map");
            yield return EnterCityCore();
            var guide = Find<TutorialController>();
            yield return Hint(guide, "power.plot");
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            Assert.IsTrue(assets.TryGetBuildingTemplateByType(BuildingType.EnergyFarm, out var farm));
            var plot = guide.FindTarget("focus").GetComponent<PlaceHolder>();
            m_data.BuildingProcess(new BuildingProcessEventArgs(plot.Id, farm.Id,
                BuildingActionType.CreateBuildingRequest));
            var hud = GameObject.Find("WorkQueueHud").transform;
            yield return ContextHint(guide, hud, "Work timers", "offline");
            TapTarget(hud);
            var panel = Find<WorkQueuePopup>();
            yield return ContextHint(guide, panel.WaitingTarget, "Work queue", "new jobs wait");
            Assert.IsEmpty(m_data.QueuedJobs);
            m_popups.CloseAllPopups();
            yield return Ready("CityCore");
            Advance(15);
            yield return Hint(guide, "yard.plot");
            TapTarget(GameObject.Find("Tutorial Overlay/Instruction/Skip").transform);
            Assert.That(guide.Runner.Status, Is.EqualTo(TutorialStatus.Skipped));
            Assert.That(m_loader.Load(assets).Tutorial.Completed, Does.Contain("work.queue"));
            TapTarget(hud);
            yield return null;
            Assert.That(GameObject.Find("Tutorial Overlay"), Is.Null);
        }

        [UnityTest]
        public IEnumerator TutorialRespectsQueuedPlotsAndWaitsForTheStarterAfterResume()
        {
            CreateSession(fastTimers: false);
            JsonUtility.FromJsonOverwrite("{\"m_queueCapacity\":2}", m_balance);
            yield return StartMap();
            yield return Ready("Map");
            yield return EnterCityCore();
            var guide = Find<TutorialController>();
            yield return Hint(guide, "power.plot");

            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            void Submit(PlaceholderModel plot, BuildingType type)
            {
                Assert.IsTrue(assets.TryGetBuildingTemplateByType(type, out var template));
                m_data.BuildingProcess(new BuildingProcessEventArgs(plot.Id, template.Id,
                    BuildingActionType.CreateBuildingRequest));
            }

            var plots = m_data.UserPlaceHolderData.Values.Where(p =>
                p.DistrictOwner == DistrictName.CityCore && p.Status == PlaceHolderStatus.Unlocked).ToArray();
            var nearest = plots.Single(p => p.Transform == guide.FindTarget("focus"));
            Submit(plots.First(p => p != nearest), BuildingType.ScrapYard);
            var hud = GameObject.Find("WorkQueueHud").transform;
            yield return ContextHint(guide, hud, "Work timers", "time left");
            TapTarget(GameObject.Find("Tutorial Overlay/Instruction/Skip").transform);
            yield return ContextHint(guide, hud, "Work queue", "next ready job");
            // Afford another farm so that only the reservation can suppress a duplicate prompt.
            m_data.UserResources.SetGameResource(GameResourceType.Scrap, 100);
            Submit(nearest, BuildingType.Warehouse);
            yield return ContextHint(guide, hud, "Job queued", "pay when work starts");
            TapTarget(hud);
            var panel = Find<WorkQueuePopup>();
            yield return ContextHint(guide, panel.WaitingTarget, "Waiting jobs", "Cancel");
            Assert.That(m_data.QueuedJobs.Count, Is.EqualTo(1));
            m_popups.CloseAllPopups();
            yield return Ready("CityCore");
            yield return Hint(guide, "power.plot");
            Assert.That(guide.FindTarget("focus"), Is.Not.SameAs(nearest.Transform));
            Assert.IsTrue(m_data.TryCancelQueuedJob(m_data.QueuedJobs.Single().JobId));
            yield return Hint(guide, "power.plot");
            Assert.That(guide.FindTarget("focus"), Is.SameAs(nearest.Transform));

            Submit(nearest, BuildingType.EnergyFarm);
            yield return null;
            Assert.IsNull(guide.Runner.Current, "Do not suggest a second farm while the first is queued.");
            Assert.IsFalse(guide.Runner.IsComplete("power.build"));
            Assert.IsTrue(m_data.TryCancelQueuedJob(m_data.QueuedJobs.Single().JobId));
            yield return Hint(guide, "power.plot");
            Submit(nearest, BuildingType.EnergyFarm);
            m_data.SetPaused(true);
            m_ticks.ElapseOffline(11);
            m_data.SetPaused(false);
            yield return Until(() => m_popups.IsShowing(PopupType.OfflineReward), "show the offline dispatch");
            m_popups.CloseAllPopups();
            yield return Ready("CityCore");
            Assert.That(m_data.ActiveJobs.Single().PlotId, Is.EqualTo(nearest.Id));
            var learned = m_loader.Load(assets).Tutorial.Completed;
            Assert.That(learned, Does.Contain("work.timer").And.Contain("work.queue")
                .And.Contain("work.queued").And.Contain("work.cancel"));
            Assert.That(GameObject.Find("Tutorial Overlay"), Is.Null);
            Advance(13);
            yield return null;
            Assert.IsFalse(guide.Runner.IsComplete("power.build"));
            Assert.IsNull(guide.Runner.Current);
            Advance(1);
            yield return Hint(guide, "storage.plot");
            Assert.IsTrue(guide.Runner.IsComplete("power.build"));
            Assert.IsTrue(guide.Runner.IsComplete("yard.build"));

            // The warehouse finishes with the yard upgrade still waiting for resources.
            Submit(m_data.UserPlaceHolderData.Values.First(p => p.DistrictOwner == DistrictName.CityCore &&
                p.Status == PlaceHolderStatus.Unlocked), BuildingType.Warehouse);
            var yard = Building(BuildingType.ScrapYard);
            m_data.BuildingProcess(m_data.GetUpgradeBuildingContext(yard).Request);
            Advance(59);
            m_data.UserResources.SetGameResource(GameResourceType.Scrap, 0);
            Advance(1);
            yield return null;
            var pending = m_data.QueuedJobs.Single();
            Assert.That(pending.PlotId, Is.EqualTo(yard.Id));
            Assert.IsNull(guide.Runner.Current, "An existing upgrade order owns this target.");
            Assert.IsTrue(m_data.TryCancelQueuedJob(pending.JobId));
            yield return Hint(guide, "production.wait");
        }

        [UnityTest]
        public IEnumerator TutorialUsesGroundOutlineForRubbleAndRestoresEmptyPlot()
        {
            yield return LoadMap();
            yield return EnterCityCore();
            var guide = Find<TutorialController>();
            yield return Hint(guide, "power.plot");
            var vacant = guide.FindTarget("focus");
            Assert.That(GameObject.Find("Tutorial Ground"), Is.Null);
            var blocked = m_data.UserPlaceHolderData.Values.Single(p =>
                p.DistrictOwner == DistrictName.CityCore && p.HasRubble).Transform;
            var camera = Camera.main;
            var start = camera.transform.position;
            camera.transform.position += blocked.position - vacant.position;
            guide.Register("focus", blocked);
            yield return Hint(guide, "power.plot");
            var ground = blocked.Find("Tutorial Ground").GetComponent<SpriteRenderer>();
            Assert.That(ground.enabled && ground.gameObject.activeInHierarchy, Is.True);
            Assert.That(ground.color.a, Is.EqualTo(1f));

            camera.transform.position = start;
            guide.Register("focus", vacant);
            yield return Hint(guide, "power.plot");
            Assert.That(GameObject.Find("Tutorial Ground"), Is.Null);
        }

        private static void AssertBuildingFocus(TutorialController guide)
        {
            var plot = guide.FindTarget("focus").GetComponent<PlaceHolder>();
            var ground = plot.transform.Find("Tutorial Ground").GetComponent<SpriteRenderer>();
            Assert.That(ground.sprite, Is.Not.Null);
            Assert.That(ground.enabled && ground.gameObject.activeInHierarchy, Is.True);
            var shade = GameObject.Find("Tutorial Overlay/Focus").GetComponent<Graphic>().canvasRenderer.GetMesh();
            Assert.That(shade.vertexCount, Is.Positive);
            Assert.That(shade.colors32.All(c => c.r < 100), Is.True,
                "The overlay must not draw any gold fill or rim over the building.");
            Assert.That(ground.GetComponent<Collider>(), Is.Null);
            Assert.That(Vector3.Dot(ground.transform.forward, Vector3.down), Is.GreaterThan(.99f));
            var pointer = (RectTransform)GameObject.Find("Tutorial Overlay/Pointer").transform;
            var arrow = new Vector3[4];
            pointer.GetWorldCorners(arrow);
            var camera = Camera.main;
            var roof = plot.View.GameObject.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled)
                .Max(r =>
                {
                    var box = r.localBounds;
                    var up = r.localToWorldMatrix.transpose.MultiplyVector(camera.transform.up);
                    var high = new Vector3(up.x > 0 ? box.max.x : box.min.x, up.y > 0 ? box.max.y : box.min.y,
                        up.z > 0 ? box.max.z : box.min.z);
                    return camera.WorldToScreenPoint(r.localToWorldMatrix.MultiplyPoint3x4(high)).y;
                });
            Assert.That(arrow.Min(p => p.y), Is.GreaterThan(roof), plot.name);
        }

        [UnityTest]
        public IEnumerator TutorialFollowsProductionAndEndsAfterHeadquartersFinishes()
        {
            yield return LoadMap();
            var guide = Find<TutorialController>();
            var hud = Field<RestorationHud>(Find<GameUIController>(), "m_restoration").Root;
            bool sawCurtain = false;
            float widest = 0;
            void CheckEntry()
            {
                if (SceneManager.GetActiveScene().name != "CityCore") return;
                sawCurtain |= m_popups.IsShowing(PopupType.Curtains);
                widest = Mathf.Max(widest, hud.rect.width);
            }

            Canvas.willRenderCanvases += CheckEntry;
            try
            {
                yield return EnterCityCore();
                yield return Hint(guide, "power.plot");
            }
            finally
            {
                Canvas.willRenderCanvases -= CheckEntry;
            }
            Assert.That(sawCurtain, Is.True);
            Assert.That(widest, Is.EqualTo(134), "stay folded from district entry until the first card");
            yield return Build(BuildingType.EnergyFarm);
            yield return Hint(guide, "yard.plot");
            yield return Build(BuildingType.ScrapYard);
            yield return Hint(guide, "storage.wait");
            Advance(80);
            yield return Hint(guide, "storage.plot");
            yield return Build(BuildingType.Warehouse);
            yield return Hint(guide, "production.wait");
            Advance(44);
            yield return Hint(guide, "production.open");
            AssertBuildingFocus(guide);
            var yard = Building(BuildingType.ScrapYard);
            Assert.That(guide.FindTarget("focus"), Is.SameAs(m_data.UserPlaceHolderData[yard.Id].Transform));
            SelectPlot(yard.Id);
            yield return Hint(guide, "production.review");
            Assert.That(GameObject.Find("Tutorial Ground"), Is.Null);
            TapTarget(guide.FindTarget("focus"));
            yield return Hint(guide, "production.confirm");
            TapTarget(guide.FindTarget("focus"));
            Advance(3);
            yield return Ready("CityCore");
            yield return Hint(guide, "hq.wait");
            Advance(252);
            yield return Hint(guide, "hq.open");
            AssertBuildingFocus(guide);
            var hq = Building(BuildingType.MainBuilding);
            SelectPlot(hq.Id);
            yield return Hint(guide, "hq.review");
            TapTarget(guide.FindTarget("focus"));
            yield return Hint(guide, "hq.confirm");
            TapTarget(guide.FindTarget("focus"));
            yield return Ready("CityCore");
            Assert.That(guide.Runner.Status, Is.Not.EqualTo(TutorialStatus.Completed));
            Canvas.ForceUpdateCanvases();
            Assert.That(GameObject.Find("Tutorial Overlay"), Is.Null);
            Assert.That(hud.Find("Token").gameObject.activeInHierarchy, Is.True, "stay folded during construction");
            Advance(3);
            yield return null;
            Assert.That(hq.Level, Is.EqualTo(2));
            Assert.That(guide.Runner.Status, Is.EqualTo(TutorialStatus.Completed));
            Assert.That(m_loader.Load(Resources.Load<AssetLibrary>("AssetLibrary")).Tutorial.Completed,
                Does.Contain("hq.confirm"));
            yield return ContextHint(guide, hud, "Restoration Protocol", "next goal");
            Assert.IsFalse(hud.Find("Details").gameObject.activeSelf, "completion preserves folded state");
            yield return ExpandDistrictProtocol();
            AssertWorkTarget(hud.Find("Details/Fold"));
            yield return ContextHint(guide, hud.Find("Details/Task"), "Restoration Protocol", "requirements");
            yield return OpenGoalPanel();
            yield return ContextHint(guide, m_popups.Restoration.Panel.Find("Reward"), "Earn city upgrades", "reward");
            m_popups.CloseAllPopups();
            yield return Ready("CityCore");
            Assert.That(hud.Find("Details").gameObject.activeSelf, Is.True);
            yield return OpenGoalPanel();
            Assert.That(GameObject.Find("Tutorial Overlay"), Is.Null, "Reopening does not repeat the reward hint");
            Assert.That(m_loader.Load(CityAssets).Tutorial.Completed,
                Does.Contain("protocol.expand").And.Contain("protocol.open").And.Contain("protocol.reward"));
        }

        [UnityTest]
        public IEnumerator ProtocolGuideRespectsAnExpandedHudAndDismissalAcrossTravel()
        {
            yield return LoadMap();
            yield return EnterCityCore();
            yield return ExpandDistrictProtocol();
            var guide = Find<TutorialController>();
            var hud = GameObject.Find("RestorationHud").transform;
            Building(BuildingType.MainBuilding).SetLevel(2);
            m_data.UserResources.InvokeUpdateResources();
            yield return Until(() => guide.Runner.Status == TutorialStatus.Completed, "complete the intro");
            yield return ContextHint(guide, hud.Find("Details/Task"), "Restoration Protocol", "requirements");
            TapTarget(GameObject.Find("Tutorial Overlay/Instruction/Skip").transform);
            yield return null;
            Assert.That(GameObject.Find("Tutorial Overlay"), Is.Null);
            OpenMenu(MenuElement.CityOverview);
            yield return Ready("Map");
            yield return EnterCityCore();
            Assert.That(hud.Find("Details").gameObject.activeSelf, Is.True);
            Assert.That(GameObject.Find("Tutorial Overlay"), Is.Null);
            Assert.That(m_loader.Load(CityAssets).Tutorial.Completed,
                Does.Contain("protocol.open").And.Not.Contain("protocol.expand"));
        }

        [UnityTest]
        public IEnumerator BuildingsHintWaitsForFinishedIronworksConstructionAndSurvivesTravel()
        {
            yield return LoadMap();
            Building(BuildingType.MainBuilding).SetLevel(3);
            TapTarget(Find<MapController>().GetDistrictTarget(DistrictName.Ironworks));
            Click(Find<DistrictInfoPopup>(), "m_enterButton");
            yield return Ready("Ironworks");
            Assert.That(GameObject.Find("Tutorial Overlay"), Is.Null);

            var plot = m_data.UserPlaceHolderData.Values.First(p =>
                p.DistrictOwner == DistrictName.Ironworks && p.Status == PlaceHolderStatus.Unlocked);
            var farm = m_data.GetAvailableBuilding().Single(t => t.BuildingContext.BuildingType == BuildingType.EnergyFarm);
            m_data.BuildingProcess(new BuildingProcessEventArgs(plot.Id, farm.Id, BuildingActionType.CreateBuildingRequest));
            Assert.That(Building(BuildingType.EnergyFarm).IsConstructing, Is.True);
            yield return null;
            Assert.That(GameObject.Find("Tutorial Overlay"), Is.Null);

            Advance(farm.ConstructionSeconds);
            yield return CheckMenuHint(MenuElement.Buildings, "Buildings", "any district");
            TapTarget(Find<TutorialController>().FindTarget("focus"));
            yield return null;
            Assert.That(m_popups.ActivePopup, Is.InstanceOf<BuildingsPopup>());
            Assert.That(GameObject.Find("Tutorial Overlay"), Is.Null);
            m_popups.CloseAllPopups();

            OpenMenu(MenuElement.CityOverview);
            yield return Ready("Map");
            Assert.That(GameObject.Find("WorkQueueHud"), Is.Null);
            TapTarget(Find<MapController>().GetDistrictTarget(DistrictName.Ironworks));
            Click(Find<DistrictInfoPopup>(), "m_enterButton");
            yield return Ready("Ironworks");
            AssertWorkTarget(GameObject.Find("WorkQueueHud").transform);
            Assert.That(GameObject.Find("Tutorial Overlay"), Is.Null);
            var saved = m_loader.Load(Resources.Load<AssetLibrary>("AssetLibrary")).Tutorial;
            Assert.That(saved.Completed, Does.Contain("menu.buildings").And.Contain("hq.confirm"));
            Assert.That(saved.Skipped, Is.False);
        }

        [UnityTest]
        public IEnumerator BalanceHintCountsActualEnergyUseAndResumesTheIntroAfterDismissal()
        {
            yield return LoadMap();
            yield return EnterCityCore();
            var guide = Find<TutorialController>();
            var yard = m_data.GetAvailableBuilding().Single(t => t.BuildingContext.BuildingType == BuildingType.ScrapYard);
            m_data.UserResources.SetGameResource(GameResourceType.Scrap, 100);
            var plots = m_data.UserPlaceHolderData.Values.Where(p =>
                p.DistrictOwner == DistrictName.CityCore && p.Status == PlaceHolderStatus.Unlocked).Take(2).ToArray();
            foreach (var plot in plots)
                m_data.BuildingProcess(new BuildingProcessEventArgs(plot.Id, yard.Id, BuildingActionType.CreateBuildingRequest));

            Advance(yard.ConstructionSeconds);
            Assert.That(m_data.UserBuildingsData.TryGetBuildingsByUseResourceType(GameResourceType.Energy,
                out var consumers), Is.True);
            Assert.That(consumers.Count, Is.EqualTo(2));
            yield return Hint(guide, "power.plot");

            m_data.UserResources.SetGameResource(GameResourceType.Energy, 2);
            m_data.UserResources.InvokeUpdateResources();
            yield return Hint(guide, "power.plot");

            m_data.UserResources.SetGameResource(GameResourceType.Energy, 4);
            m_data.UserResources.InvokeUpdateResources();
            yield return CheckMenuHint(MenuElement.ResourceBalance, "Balance", "production and consumption");
            Find<MenuController>().HideMenu();
            yield return null;
            TapTarget(GameObject.Find("Tutorial Overlay/Instruction/Skip").transform);
            yield return Hint(guide, "power.plot");

            yield return Build(BuildingType.EnergyFarm);
            var saved = m_loader.Load(Resources.Load<AssetLibrary>("AssetLibrary")).Tutorial;
            Assert.That(saved.Completed, Does.Contain("menu.balance").And.Contain("power.build"));
            Assert.That(saved.Skipped, Is.False);
        }

        private static IEnumerator CheckMenuHint(MenuElement type, string title, string purpose)
        {
            yield return null;
            var menu = Find<MenuController>();
            var guide = Find<TutorialController>();
            Assert.That(guide.FindTarget("focus"), Is.SameAs(menu.ToggleTarget));
            var card = GameObject.Find("Tutorial Overlay/Instruction").transform;
            Assert.That(card.Find("Title").GetComponent<TMP_Text>().text, Does.Contain(title));
            Assert.That(card.Find("Message").GetComponent<TMP_Text>().text, Does.Contain(purpose));
            Assert.That(card.Find("Icon").GetComponent<Image>().sprite, Is.SameAs(menu.GetItem(type).Icon));
            menu.ToggleTarget.GetComponent<Toggle>().isOn = true;
            yield return null;
            Assert.That(guide.FindTarget("focus"), Is.SameAs(menu.GetItem(type).Target));
            Assert.That(card.gameObject.activeInHierarchy, Is.True);
        }

        private IEnumerator ReturnToMapWithoutHint(TutorialController guide)
        {
            OpenMenu(MenuElement.CityOverview);
            yield return Ready("Map");
            yield return null;
            Assert.That(guide.Runner.Status, Is.EqualTo(TutorialStatus.Waiting));
            Assert.That(guide.Runner.Current, Is.Null);
            Assert.That(GameObject.Find("Tutorial Overlay"), Is.Null);
        }

        private static void AssertTutorialCardPlacement(RectTransform card, Transform target, string step)
        {
            var ui = Find<GameUIController>();
            var divider = Field<RectTransform>(ui, "m_mapDivider") ?? Field<RectTransform>(ui, "m_topDivider");
            float bottom = card.TransformPoint(card.rect.min).y;
            float top = card.TransformPoint(card.rect.max).y;
            Assert.That(top, Is.GreaterThan(bottom), step);
            Assert.That(bottom, Is.GreaterThanOrEqualTo(Screen.safeArea.yMin), step);
            Assert.That(top, Is.LessThanOrEqualTo(Screen.safeArea.yMax), step);
            Assert.That(bottom, Is.GreaterThan(Screen.height - divider.TransformPoint(divider.rect.min).y), step);
            if (target.GetComponentInParent<BasePopup>() is { } popup)
            {
                float frameTop = Mathf.Min(Screen.safeArea.yMax, divider.TransformPoint(divider.rect.min).y);
                float gap = (frameTop - top) / card.GetComponentInParent<Canvas>().scaleFactor;
                Assert.That(gap, Is.EqualTo(8f).Within(1f), step);
                // Check the complete panel at its destination, even while the button is sliding in.
                var panel = popup.Panel;
                var offset = panel.parent.TransformVector(popup.RestingPosition - panel.anchoredPosition);
                var panelTop = panel.TransformPoint(panel.rect.max).y + offset.y;
                Assert.That(bottom, Is.GreaterThan(panelTop), $"{step} covers the popup header");
                Assert.That(panel.TransformPoint(panel.rect.min).y + offset.y,
                    Is.GreaterThan(Screen.height - frameTop), $"{step} pushes the popup below the frame");
                return;
            }

            foreach (var name in new[] { "RestorationHud", "WorkQueueHud" })
            {
                var widget = GameObject.Find(name);
                if (!widget) continue;
                var rect = (RectTransform)widget.transform;
                Assert.That(top, Is.LessThan(rect.TransformPoint(rect.rect.min).y), $"{step} overlaps {name}");
            }
        }

        private static IEnumerator Hint(TutorialController guide, string expected)
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(guide.Runner.Current?.Id, Is.EqualTo(expected), guide.Runner.Status.ToString());
            Assert.That(guide.FindTarget("focus") != null, Is.True, expected);
            var card = (RectTransform)GameObject.Find("Tutorial Overlay/Instruction").transform;
            Assert.That(card.rect.width, Is.Positive);
            Assert.That(card.rect.height, Is.Positive);
            AssertTutorialCardPlacement(card, guide.FindTarget("focus"), expected);
            var message = card.Find("Message").GetComponent<TMP_Text>();
            var title = card.Find("Title").GetComponent<TMP_Text>();
            Assert.That(title.text, Does.Not.Contain("{"));
            Assert.That(title.raycastTarget, Is.False);
            Assert.That(card.Find("Icon").GetComponent<Image>().sprite, Is.Not.Null);
            var popup = guide.FindTarget("focus").GetComponentInParent<BasePopup>();
            Assert.That(card.Find("Skip").gameObject.activeSelf, Is.EqualTo(popup == null));
            if (expected.EndsWith(".wait", StringComparison.Ordinal))
            {
                Assert.That(card.parent.Find("Pointer").gameObject.activeSelf, Is.False);
            }

            var focus = card.parent.Find("Focus").GetComponent<Graphic>();
            Assert.That(focus.raycastTarget, Is.False);
            Assert.That(focus.GetComponent<CanvasRenderer>(), Is.Not.Null);
            Assert.That(title.text, Is.Not.Empty);
            Assert.That(message.text, Is.Not.Empty);
            Assert.That(message.text, Does.Not.Contain("{"));
            Assert.That(message.raycastTarget, Is.False);
        }

        private static void TapTarget(Transform target)
        {
            var button = target.GetComponent<Button>();
            Assert.That(button && button.isActiveAndEnabled && button.IsInteractable(), Is.True);
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current),
                ExecuteEvents.pointerClickHandler);
        }

        private IEnumerator EnterCityCore()
        {
            var blocks = Field<Array>(Find<MapController>(), "m_districtBlocks");
            var city = blocks.Cast<object>().Single(item =>
                Field<DistrictName>(item, "DistrictName") == DistrictName.CityCore);
            Click(city, "Button");
            Click(Find<DistrictInfoPopup>(), "m_enterButton");
            yield return Ready("CityCore");
        }

        private IEnumerator PlayRoute(string run, bool useDefaultTimers = false)
        {
            AssertStart();
            m_start = m_ticks.Seconds;
            yield return EnterCityCore();

            var guide = Find<TutorialController>();
            if (useDefaultTimers)
                Assert.That(guide, Is.Not.Null);

            // Keep the original fast route's fixed waits. With the shipped timers, production
            // during work can make the next purchase affordable earlier, even immediately.
            void WaitForBuild(int budget, BuildingType type)
            {
                var template = m_data.GetAvailableBuilding().Single(t => t.BuildingContext.BuildingType == type);
                Advance(budget, useDefaultTimers ? m_data.GetCreateBuildingContext(template).Resources : null);
            }

            void WaitForUpgrade(int budget, BuildingType type) =>
                Advance(budget, useDefaultTimers ? m_data.GetUpgradeBuildingContext(Building(type)).RequirementsModel.Resources : null);

            if (useDefaultTimers)
                yield return Hint(guide, "power.plot");
            yield return Build(BuildingType.EnergyFarm);
            if (useDefaultTimers)
                yield return Hint(guide, "yard.plot");
            yield return Build(BuildingType.ScrapYard);
            if (useDefaultTimers)
                yield return Hint(guide, "storage.wait");
            var freePlot = m_data.UserPlaceHolderData.Values.First(p =>
                p.DistrictOwner == DistrictName.CityCore && p.Status == PlaceHolderStatus.Unlocked);
            var icon = Find<PlaceholderViewController>().transform.Find("PlotStatus_" + freePlot.Id + "/Status")
                .GetComponent<Image>();
            yield return null;
            Assert.That(icon.sprite, Is.SameAs(UIConfig.Instance.BuildUnavailable));
            Assert.That(icon.color, Is.EqualTo(Color.white));
            WaitForBuild(80, BuildingType.Warehouse);
            yield return null;
            Assert.That(icon.sprite, Is.SameAs(UIConfig.Instance.BuildAvailable));
            Assert.That(icon.color, Is.EqualTo(Color.white));
            Assert.That(Stock(GameResourceType.Energy), Is.Positive);
            Assert.That(Stock(GameResourceType.Scrap), Is.GreaterThanOrEqualTo(25));
            if (useDefaultTimers)
                yield return Hint(guide, "storage.plot");
            yield return Build(BuildingType.Warehouse);
            Assert.That(ScrapCapacity(), Is.EqualTo(200));
            if (useDefaultTimers)
                yield return Hint(guide, "production.open");
            WaitForUpgrade(44, BuildingType.ScrapYard);
            yield return Upgrade(BuildingType.ScrapYard);
            if (useDefaultTimers)
                yield return Hint(guide, "hq.wait");
            WaitForUpgrade(252, BuildingType.MainBuilding);
            if (useDefaultTimers)
                yield return Hint(guide, "hq.open");
            yield return Upgrade(BuildingType.MainBuilding);
            Assert.That(Building(BuildingType.MainBuilding).Level, Is.EqualTo(2));
            if (useDefaultTimers)
            {
                Assert.That(m_ticks.Seconds, Is.EqualTo(337), "Tutorial completion at HQ level 2.");
                Assert.That(guide.Runner.Status, Is.EqualTo(TutorialStatus.Completed));
                Assert.That(m_loader.Load(Resources.Load<AssetLibrary>("AssetLibrary")).Tutorial.Completed,
                    Does.Contain("hq.confirm"));
            }
            WaitForBuild(73, BuildingType.WaterExtractor);
            yield return Build(BuildingType.WaterExtractor);
            WaitForBuild(94, BuildingType.Greenhouse);
            yield return Build(BuildingType.Greenhouse);
            WaitForUpgrade(96, BuildingType.Warehouse);
            yield return Upgrade(BuildingType.Warehouse);
            Assert.That(ScrapCapacity(), Is.EqualTo(350));
            WaitForUpgrade(481, BuildingType.MainBuilding);
            yield return Upgrade(BuildingType.MainBuilding);
            WaitForBuild(160, BuildingType.Workshop);
            yield return Build(BuildingType.Workshop);

            var locked = m_data.UserPlaceHolderData.Values.Single(plot =>
                plot.DistrictOwner == DistrictName.CityCore && plot.Status == PlaceHolderStatus.Locked);
            Advance(394, useDefaultTimers ? m_data.GetPlaceHolderRequirements(locked.Id).Resources : null);
            var scrap = Stock(GameResourceType.Scrap);
            var parts = Stock(GameResourceType.Parts);
            SelectPlot(locked.Id);
            Click(Find<LockedPlaceholderPopup>(), "m_unlock");
            var debris = Resources.Load<SoundTemplate>("SoundTemplate")[SoundType.ClearRubble];
            Assert.That(SoundSystem.Instance.GetComponents<AudioSource>().Count(s => s.isPlaying && s.clip == debris),
                Is.EqualTo(1), "Clearance must start with one debris sound.");
            Assert.That(Stock(GameResourceType.Scrap), Is.EqualTo(scrap - 150).Within(0.001));
            Assert.That(Stock(GameResourceType.Parts), Is.EqualTo(parts - 10).Within(0.001));
            Assert.That(m_data.IsPlotReserved(locked.Id), Is.True);
            FinishJob(locked.Id, ConstructionJobKind.ClearRubble);
            Assert.That(m_data.UserPlaceHolderData[locked.Id].Status, Is.EqualTo(PlaceHolderStatus.Unlocked));
            Assert.That(locked.Transform.Find("Dismantle/FX_Impact_Stone_01(Clone)"), Is.Not.Null);
            var saved = m_loader.Load(Resources.Load<AssetLibrary>("AssetLibrary"));
            Assert.That(saved.PlaceHolders.Single(item => item.Id == locked.Id).PlaceHolderStatus,
                Is.EqualTo(PlaceHolderStatus.Unlocked));
            Assert.That(saved.Resources.Single(item => item.ResourceType == GameResourceType.Scrap).Amount,
                Is.EqualTo(Stock(GameResourceType.Scrap)).Within(0.001));
            Assert.That(saved.Resources.Single(item => item.ResourceType == GameResourceType.Parts).Amount,
                Is.EqualTo(Stock(GameResourceType.Parts)).Within(0.001));
            Debug.Log($"CR-051 {run} unlocked at {m_ticks.Seconds - m_start}s, before payment " +
                      $"{scrap} Scrap, {parts} Parts");
            yield return Ready("CityCore");
        }

        private void AssertStart()
        {
            var buildings = m_data.UserBuildings.Where(item =>
                item.Template.BuildingContext.BuildingType != BuildingType.DestroyedBuilding).ToArray();
            Assert.That(buildings.Length, Is.EqualTo(1));
            Assert.That(Building(BuildingType.MainBuilding).Level, Is.EqualTo(1));
            Assert.That(m_data.UserResources.Resources.Values.All(value => value == 0), Is.True);
            Assert.That(ScrapCapacity(), Is.EqualTo(100));
            var saved = m_loader.Load(Resources.Load<AssetLibrary>("AssetLibrary"));
            Assert.That(saved.PlaceHolders.Count(item => item.PlaceHolderStatus == PlaceHolderStatus.Occupied),
                Is.EqualTo(1));
            Assert.That(saved.Resources.All(item => item.Amount == 0), Is.True);
        }

        private void FinishJob(string plotId, ConstructionJobKind kind)
        {
            var job = m_data.ActiveJobs.Single(j => j.PlotId == plotId);
            Assert.That(job.Kind, Is.EqualTo(kind));
            Assert.That(job.StartedAtUtcMs, Is.EqualTo(m_data.UtcMilliseconds));
            Advance((int)(job.DurationMs / 1000) - 1);
            Assert.That(job.State, Is.EqualTo(ConstructionJobState.Active));
            Advance(1);
            Assert.That(job.State, Is.EqualTo(ConstructionJobState.Completed));
        }

        private void Advance(int seconds, IList<ResourceContextModel> stopAt = null)
        {
            var caps = m_data.GetResourceBalance();
            for (var i = 0; i < seconds; i++)
            {
                if (stopAt != null && stopAt.All(cost => Stock(cost.ResourceType) >= cost.RequireAmount))
                    break;
                m_ticks.Step();
                foreach (var resource in caps)
                {
                    var stock = Stock(resource.Type);
                    if (!(stock >= 0 && stock <= resource.Capacity + 0.001f))
                    {
                        Assert.Fail($"{resource.Type} outside capacity at {m_ticks.Seconds}s: {stock}/{resource.Capacity}");
                    }
                }
            }
        }

        private static string DurationLabel(Transform rows, string labelKey)
        {
            Canvas.ForceUpdateCanvases();
            var row = rows.GetComponentsInChildren<InfoElement>().Last();
            Assert.That(Field<TMP_Text>(row, "m_name").text, Is.EqualTo(Loc.Get(labelKey)),
                "Time must follow all requirements and costs.");
            var icon = Field<Image>(row, "m_icon");
            Assert.IsTrue(icon.isActiveAndEnabled);
            Assert.That(icon.sprite.name, Is.EqualTo("BrassStopwatch"));
            Assert.IsFalse(Field<Image>(row, "m_status").gameObject.activeSelf);
            var value = Field<TMP_Text>(row, "m_value");
            Assert.IsFalse(value.isTextTruncated, value.text);
            return value.text;
        }

        private IEnumerator Build(BuildingType type)
        {
            var plot = m_data.UserPlaceHolderData.Values.First(item =>
                item.DistrictOwner == DistrictName.CityCore && item.Status == PlaceHolderStatus.Unlocked);
            SelectPlot(plot.Id);
            var popup = Find<CreateBuildingPopup>();
            var row = popup.GetComponentsInChildren<BuildingElement>()
                .Single(item => item.Template?.BuildingContext.BuildingType == type);
            Assert.That(row.IsAvailable, Is.True, type.ToString());
            Click(row, "m_elementButton");
            var rows = Field<Transform>(popup, "m_costRows");
            string duration = DurationLabel(rows, LocKeys.Construction.BuildTime);
            var labels = rows.GetComponentsInChildren<TMP_Text>()
                .Select(label => label.text).ToArray();
            var costs = m_data.GetCreateBuildingContext(row.Template).Resources;
            if (type is BuildingType.EnergyFarm or BuildingType.ScrapYard)
            {
                Assert.That(labels, Does.Contain(Loc.Get(LocKeys.Construction.Free)));
                Assert.That(costs, Is.Null.Or.Empty);
            }

            if (type == BuildingType.Warehouse)
            {
                Assert.That(labels, Does.Contain(Loc.Get(LocKeys.Common.ResourceAmount, UiFormat.Cost(25),
                    UiNames.Resource(GameResourceType.Scrap))));
                Assert.That(costs.Single().RequireAmount, Is.EqualTo(25));
            }

            Click(popup, "m_createButton");
            Assert.That(Building(type).Id, Is.EqualTo(plot.Id));
            var job = m_data.ActiveJobs.Single(j => j.PlotId == plot.Id);
            Assert.That(duration, Is.EqualTo(WorkDisplay.Clock(job.DurationMs / 1000)));
            if (costs != null)
            {
                foreach (var cost in costs)
                {
                    Assert.That(Stock(cost.ResourceType), Is.EqualTo(cost.Count - cost.RequireAmount).Within(0.001));
                }
            }

            FinishJob(plot.Id, ConstructionJobKind.Build);
            Debug.Log($"CR-051 {m_ticks.Seconds - m_start}s built {type}: {string.Join(", ", labels)}");
            yield return Ready("CityCore");
        }

        private IEnumerator Upgrade(BuildingType type)
        {
            var building = Building(type);
            var level = building.Level;
            var costs = m_data.GetUpgradeBuildingContext(building).RequirementsModel.Resources;
            if (type == BuildingType.MainBuilding)
            {
                Assert.That(costs.Single().ResourceType, Is.EqualTo(GameResourceType.Scrap));
                Assert.That(costs.Single().RequireAmount, Is.EqualTo(level == 1 ? 69 : 115 * level).Within(0.001));
            }
            SelectPlot(building.Id);
            Click(Find<SelectBuildingPopup>(), "m_upgrade");
            var popup = Find<UpgradeBuildingPopup>();
            string duration = DurationLabel(Field<Transform>(popup, "m_requirementRows"), LocKeys.Construction.UpgradeTime);
            Click(popup, "m_upgrade");
            var job = m_data.ActiveJobs.Single(j => j.PlotId == building.Id);
            var hammer = Resources.Load<SoundTemplate>("SoundTemplate")[SoundType.UpgradeLoop];
            var hit = SoundSystem.Instance.GetComponents<AudioSource>().Single(s => s.isPlaying && s.clip == hammer);
            Assert.That(hit.loop, Is.EqualTo(job.DurationMs <= BuildingEffects.ShortWorkSeconds * 1000));
            Assert.That(duration, Is.EqualTo(WorkDisplay.Clock(job.DurationMs / 1000)));
            Assert.That(building.Level, Is.EqualTo(level));
            foreach (var cost in costs)
            {
                Assert.That(Stock(cost.ResourceType), Is.EqualTo(cost.Count - cost.RequireAmount).Within(0.001));
            }

            FinishJob(building.Id, ConstructionJobKind.Upgrade);
            Assert.That(building.Level, Is.EqualTo(level + 1));
            Debug.Log($"CR-051 {m_ticks.Seconds - m_start}s upgraded {type} L{building.Level}, cap {ScrapCapacity()}");
            yield return Ready("CityCore");
        }

        private void SelectPlot(string id)
        {
            var world = SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<IWorldPlotController>()).Single();
            Assert.That(world.InputBlocked(), Is.False);
            world.Node.TriggerEvent(new BuildingRequestEventArgs(id));
        }

        private static void OpenMenu(MenuElement item)
        {
            var menu = Find<MenuController>();
            Field<Toggle>(menu, "m_menuToggle").isOn = true;
            var entry = menu.GetComponentsInChildren<MenuElementController>()
                .Single(element => Field<MenuElement>(element, "m_menuElement") == item);
            Click(entry, "m_elementButton");
        }

        private static void Click(object owner, string field)
        {
            var button = Field<Button>(owner, field);
            Assert.That(button.isActiveAndEnabled && button.IsInteractable(), Is.True, $"{owner}.{field}");
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current),
                ExecuteEvents.pointerClickHandler);
        }

        private float ScrapCapacity() =>
            m_data.GetResourceBalance().Single(item => item.Type == GameResourceType.Scrap).Capacity;

        private float Stock(GameResourceType type) => m_data.UserResources.GetGameResourceValue(type);

        private BuildingModel Building(BuildingType type) =>
            m_data.UserBuildings.Single(item => item.Template.BuildingContext.BuildingType == type);

        private static T Find<T>() where T : Component => Object.FindAnyObjectByType<T>();

        private static T Field<T>(object target, string name) =>
            (T)target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                .GetValue(target);

        private IEnumerator Ready(string scene)
        {
            yield return null;
            yield return Until(() => SceneManager.GetActiveScene().name == scene && !m_popups.IsPopupOpen, scene);
        }

        private static IEnumerator Until(Func<bool> condition, string action)
        {
            var deadline = Time.realtimeSinceStartup + 30;
            while (!condition())
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), action);
                yield return null;
            }
        }
    }
}

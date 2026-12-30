using System;
using System.Collections;
using System.IO;
using System.Linq;
using Data;
using Data.ContentLibrary;
using Data.Enum;
using Data.Events;
using Data.Loader;
using Data.Model;
using Data.Narrative;
using Data.Persistent;
using Data.Restoration;
using NUnit.Framework;
using TMPro;
using UI.Enum;
using UI.Popup.Create;
using UI.Popup.Locked;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using R = Data.Enum.GameResourceType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class FreshCityRouteTests
    {
        private const string Signal = "story.restoration.5";
        private static AssetLibrary CityAssets => Resources.Load<AssetLibrary>("AssetLibrary");
        private static string GateId => RestorationCatalog.Load().Objectives.Single(o => o.Id == "5")
            .Territory.Single().PlotId;

        // Keep all ten authored goals and the actual crew, price and timer configuration.
        // Prior grants and output are fixture history. No producer other than the new tower is needed.
        private void SeedProtocol(bool alreadyOpen = false)
        {
            CreateSession(fastTimers: false);
            var city = UserData.CreateFresh(CityAssets);
            var sequence = Resources.Load<MadByteLabs.Tutorial.TutorialSequence>("CityCoreTutorial");
            city.Tutorial = new TutorialSave(sequence.GetStorageKey("local"), Array.Empty<string>(), true);
            city.TryIntroduceHeadquarters(m_data.UtcMilliseconds);
            var save = city.ToSave(1000000);
            var catalog = RestorationCatalog.Load();
            foreach (var previous in catalog.Objectives.Take(4))
                catalog.Complete(save.Restoration, previous, save.Time * 1000);
            save.Restoration.RecordOutput(R.Parts, 187);
            Assert.That(CityAssets.TryGetBuildingTemplateByType(BuildingType.MainBuilding, out var hq), Is.True);
            save.Buildings.Single(b => b.BuildingTemplateId == hq.Id).SetLevel(4);
            Place(save, BuildingType.Warehouse, 5);
            if (alreadyOpen)
            {
                Place(save, BuildingType.RadioTower, 1);
                var plot = save.PlaceHolders.Single(p => p.Id == GateId);
                save.PlaceHolders[save.PlaceHolders.IndexOf(plot)] = new PlaceHolderSaveModel(
                    plot.DistrictOwner, plot.Id, plot.BuildingTemplateId, plot.PlaceHolderType,
                    PlaceHolderStatus.Unlocked);
            }
            Assert.That(m_loader.Save(save), Is.True);
        }

        private static void Place(SaveModel save, BuildingType type, int level)
        {
            Assert.That(CityAssets.TryGetBuildingTemplateByType(type, out var template), Is.True);
            var plot = save.PlaceHolders.First(p => p.DistrictOwner == DistrictName.CityCore &&
                p.PlaceHolderStatus == PlaceHolderStatus.Unlocked);
            var building = save.Buildings.Single(b => b.Id == plot.Id);
            building.SetBuildingId(template.Id);
            building.SetLevel(level);
            save.PlaceHolders[save.PlaceHolders.IndexOf(plot)] = new PlaceHolderSaveModel(
                plot.DistrictOwner, plot.Id, template.Id, plot.PlaceHolderType, PlaceHolderStatus.Occupied);
        }

        // Boot a fresh application from the actual disk snapshot. Replaying this branch must
        // never advance the profile under the live UI or overwrite its previous checkpoint.
        private ApplicationData Reopen(string boundary, int elapsed = 0)
        {
            var checkpoint = m_loader.Load(CityAssets);
            Assert.That(checkpoint, Is.Not.Null, boundary);
            var loader = new UserDataLoader(Path.Combine(m_folder, boundary, "SaveModel.json"));
            Assert.That(loader.Save(checkpoint), Is.True);
            long time = checkpoint.Time + elapsed;
            var loaded = new ApplicationData(loader, new Ticks(), () => time, () => 0, balance: m_balance);
            loaded.InitApplicationData(null);
            return loaded;
        }

        private static void CheckStage(ApplicationData app, bool completed)
        {
            var view = app.GetRestorationPreview();
            Assert.That(view.Total, Is.EqualTo(10));
            Assert.That(view.Step, Is.EqualTo(completed ? 6 : 5));
            Assert.That(app.CrewCount, Is.EqualTo(2));
            Assert.That(app.QueueCapacity, Is.EqualTo(completed ? 2 : 0));
            var journal = (IDialogueJournal)app;
            Assert.That(journal.Entries.Count(e => e.Id == Signal), Is.EqualTo(completed ? 1 : 0));
            if (!completed) return;
            Assert.That(app.UserPlaceHolderData[GateId].Status, Is.EqualTo(PlaceHolderStatus.Unlocked));
            var produced = view.Status.Produced.Single();
            Assert.That((produced.Resource, produced.Current, produced.Required), Is.EqualTo((R.Parts, 187d, 1200)));
            CollectionAssert.AreEquivalent(new[] { (R.Parts, 700), (R.Food, 800) },
                view.Status.Delivery.Select(d => (d.Resource, d.Remaining)));
            Assert.That(view.Status.Delivery.All(d => d.Contributed == 0), Is.True);
        }

        private static IEnumerator CapturePilot(string name)
        {
            string folder = System.Environment.GetEnvironmentVariable("AFTER_RESTORATION_REVIEW");
            if (string.IsNullOrEmpty(folder)) yield break;
            Directory.CreateDirectory(folder);
            yield return null;
            // Unity's batch Game view does not present a back buffer. Render the active canvas
            // from the district viewpoint for portrait review, then restore the Game view.
            var source = Camera.main;
            var camera = new GameObject("Protocol review camera").AddComponent<Camera>();
            camera.CopyFrom(source);
            camera.enabled = false;
            camera.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            camera.orthographic = true;
            camera.orthographicSize = 1 / Mathf.Abs(source.projectionMatrix.m11);
            // Camera.main draws the backdrop. Include the buildings and the live UI.
            camera.cullingMask |= (1 << 0) | (1 << 5);
            camera.ResetProjectionMatrix();
            var canvas = Find<UI.Controller.GameUIController>().GetComponent<Canvas>().rootCanvas;
            var target = RenderTexture.GetTemporary(540, 1080, 24);
            var frame = new Texture2D(540, 1080, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            var scaler = canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
            bool scaling = scaler.enabled;
            var oldMode = canvas.renderMode;
            var oldCamera = canvas.worldCamera;
            float scale = canvas.scaleFactor, distance = canvas.planeDistance;
            try
            {
                scaler.enabled = false;
                camera.targetTexture = target;
                camera.aspect = .5f;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.scaleFactor = .5f;
                canvas.planeDistance = camera.nearClipPlane + 1;
                yield return null;
                yield return null;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0, 0, 540, 1080), 0, 0);
                frame.Apply();
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), frame.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                camera.targetTexture = null;
                scaler.enabled = scaling;
                canvas.worldCamera = oldCamera;
                canvas.planeDistance = distance;
                canvas.renderMode = oldMode;
                canvas.scaleFactor = scale;
                Canvas.ForceUpdateCanvases();
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(frame);
                UnityEngine.Object.Destroy(camera.gameObject);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator ProtocolPilotForeground() => RunProtocol(false);

        [UnityTest]
        public IEnumerator ProtocolPilotOffline() => RunProtocol(true);

        private IEnumerator RunProtocol(bool away)
        {
            SeedProtocol();
            yield return StartMap();
            yield return Until(() => m_popups.IsShowing(PopupType.OfflineReward), "load prior grants");
            m_popups.CloseAllPopups();
            yield return Ready("Map");
            var journal = (IDialogueJournal)m_data;
            foreach (var old in journal.Entries.ToArray()) journal.Read(old.Id);
            CheckStage(m_data, false);
            var panel = m_popups.Restoration.Panel;
            IEnumerator OpenProtocol()
            {
                TapTarget(GameObject.Find("RestorationHud").transform);
                yield return Until(() => m_popups.Restoration.IsActive &&
                    panel.anchoredPosition == m_popups.Restoration.RestingPosition, "open current goal");
                AssertProtocolFits(panel);
                var title = (RectTransform)panel.Find("Title");
                var close = (RectTransform)panel.Find("Close");
                Assert.That(title.anchoredPosition.x + title.rect.width, Is.LessThan(close.anchoredPosition.x),
                    "Title overlaps the close control");
            }
            void StockForGate(float data, float energy)
            {
                m_data.UserResources.SetGameResource(R.Scrap, 150);
                m_data.UserResources.SetGameResource(R.Parts, 10);
                m_data.UserResources.SetGameResource(R.Data, data);
                m_data.UserResources.SetGameResource(R.Energy, energy);
                m_data.UserResources.InvokeUpdateResources();
            }
            StockForGate(6, 0);
            yield return OpenProtocol();
            var action = panel.Find("Action");
            var caption = action.Find("Label").GetComponent<TMP_Text>();
            var hint = panel.Find("Hint").GetComponent<TMP_Text>();
            Assert.That(caption.text, Is.EqualTo("Find a building site"));
            TapTarget(action);
            yield return Until(() => m_popups.IsShowing(PopupType.CreateBuilding), "tower site");
            var picker = Find<CreateBuildingPopup>();
            var tower = picker.Selection.Template;
            Assert.That(tower.BuildingContext.BuildingType, Is.EqualTo(BuildingType.RadioTower));
            foreach (var cost in m_data.GetCreateBuildingContext(tower).Resources)
                m_data.UserResources.SetGameResource(cost.ResourceType, cost.RequireAmount);
            m_data.UserResources.InvokeUpdateResources();
            Click(picker, "m_createButton");
            FinishJob(m_data.ActiveJobs.Single().PlotId, ConstructionJobKind.Build);
            yield return Ready("CityCore");
            yield return ExpandDistrictProtocol();
            journal.Read(journal.Entries.First().Id);
            StockForGate(6, 0);
            yield return null;
            yield return OpenProtocol();
            Assert.That(hint.text, Does.Contain("Energy").And.Not.Contain("About"));
            StockForGate(6, 100);
            yield return Until(() => hint.text.Contains("About"), "Data production restored");
            Assert.That(caption.text, Does.Contain("Radio Tower"));
            Assert.That(panel.GetComponentsInChildren<TMP_Text>().Select(t => t.text),
                Does.Contain("6 / 10").And.Contain("CLEARANCE  /  10:00"));
            if (!away) yield return CapturePilot("05-data");
            for (int i = 0; i < 600 && Stock(R.Data) < 10; i++) m_ticks.Step();
            Assert.That(Stock(R.Data), Is.GreaterThanOrEqualTo(10), "Radio Tower must produce the missing Data");
            // Producing Data consumes Parts. The player with exactly ten at the start needs more.
            yield return null;
            yield return null;
            Assert.That(Stock(R.Parts), Is.LessThan(10));
            Assert.That(caption.text, Is.Not.EqualTo("Go to Ironworks"));
            var need = m_data.PreviewClearance(GateId).Requirements;
            Assert.That(need.Resources.Single(r => r.Count < r.RequireAmount).ResourceType, Is.EqualTo(R.Parts));
            Assert.That(panel.GetComponentsInChildren<TMP_Text>().Select(t => t.text),
                Does.Contain($"{Math.Floor(Stock(R.Parts))} / 10"));
            Debug.Log($"RESTORATION_PILOT data={Stock(R.Data):F3} parts={Stock(R.Parts):F3} action={caption.text}");
            m_data.UserResources.SetGameResource(R.Parts, 10);
            m_data.UserResources.InvokeUpdateResources();
            yield return null;
            yield return null;
            Assert.That(caption.text, Is.EqualTo("Go to Ironworks"), hint.text);
            float dataBefore = Stock(R.Data);
            TapTarget(action);
            yield return Until(() => m_popups.IsShowing(PopupType.LockedPlaceHolder), "review Ironworks gate");
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Ironworks"));
            Assert.That(Stock(R.Data), Is.EqualTo(dataBefore));
            Assert.That(m_data.ActiveJobs, Is.Empty);

            // Change inventory after opening the confirmation. It must revalidate on click.
            m_data.UserResources.SetGameResource(R.Data, 9);
            Click(Find<LockedPlaceholderPopup>(), "m_unlock");
            yield return Ready("Ironworks");
            Assert.That((Stock(R.Scrap), Stock(R.Parts), Stock(R.Data)), Is.EqualTo((150f, 10f, 9f)));
            Assert.That(m_data.ActiveJobs, Is.Empty);
            Assert.That(m_data.UserPlaceHolderData[GateId].HasRubble, Is.True);
            CheckStage(m_data, false);
            m_data.SaveTutorial(m_data.Tutorial);
            CheckStage(Reopen("rejected"), false);

            // Use an exact balance to check that spending the final Data does not relock 05.
            StockForGate(10, 0);
            m_data.SaveTutorial(m_data.Tutorial);
            var ready = Reopen("before-payment");
            CheckStage(ready, false);
            Assert.That(ready.UserResources.GetGameResourceValue(R.Data), Is.EqualTo(10));
            SelectPlot(GateId);
            Click(Find<LockedPlaceholderPopup>(), "m_unlock");
            var work = m_data.ActiveJobs.Single();
            Assert.That(work.PlotId, Is.EqualTo(GateId));
            Assert.That(work.DurationMs, Is.EqualTo(600000));
            Assert.That((Stock(R.Scrap), Stock(R.Parts), Stock(R.Data)), Is.EqualTo((0f, 0f, 0f)));
            m_data.UnlockPlaceHolder(new UnlockPlaceholderEventArgs(GateId));
            Assert.That(m_data.ActiveJobs.Single().JobId, Is.EqualTo(work.JobId));
            yield return Ready("Ironworks");
            CheckStage(m_data, false);
            var running = Reopen("paid");
            CheckStage(running, false);
            Assert.That(running.ActiveJobs.Single().JobId, Is.EqualTo(work.JobId));
            var lastSecond = Reopen("one-second-left", 599);
            CheckStage(lastSecond, false);
            Assert.That(lastSecond.ActiveJobs.Single().RemainingMs(lastSecond.UtcMilliseconds), Is.EqualTo(1000));

            var cold = Reopen("restart-at-deadline", 600);
            CheckStage(cold, true);
            Assert.That(cold.GetOfflineReward().CompletedJobs.Single().JobId, Is.EqualTo(work.JobId));
            Assert.That(cold.GetOfflineReward().CompletedObjectives.Single(), Is.EqualTo("Communication Network"));
            Assert.That(((IDialogueFeed)cold).Peek(DistrictName.Ironworks).Id, Is.EqualTo(Signal));

            if (away)
            {
                m_data.SetPaused(true);
                m_ticks.ElapseOffline(600);
                m_data.SetPaused(false);
                yield return Until(() => m_popups.IsShowing(PopupType.OfflineReward), "report at deadline");
                Assert.That(m_data.GetOfflineReward().CompletedJobs.Single().JobId, Is.EqualTo(work.JobId));
                Assert.That(m_data.GetOfflineReward().CompletedObjectives.Single(), Is.EqualTo("Communication Network"));
                Assert.IsNull(GameObject.Find("DialogueCard"));
                yield return CapturePilot("05-report");
                m_popups.CloseAllPopups();
                yield return Ready("Ironworks");
            }
            else
            {
                Advance(599);
                yield return null;
                yield return null;
                CheckStage(m_data, false);
                var count = GameObject.Find("RestorationHud").transform.Find("Details/Count");
                Assert.IsTrue(count.gameObject.activeInHierarchy, "Expected expanded protocol during work");
                Assert.That(count.GetComponent<TMP_Text>().text,
                    Is.EqualTo("00:01"));
                yield return CapturePilot("05-work");
                Advance(1);
            }
            CheckStage(m_data, true);
            Assert.That(m_data.ActiveJobs, Is.Empty);
            Assert.That((Stock(R.Scrap), Stock(R.Parts), Stock(R.Data)), Is.EqualTo((0f, 0f, 0f)));
            var atDeadline = Reopen("opened");
            CheckStage(atDeadline, true);
            Assert.That(atDeadline.GetOfflineReward().CompletedObjectives, Is.Empty);
            Assert.That(atDeadline.GetOfflineReward().CompletedJobs, Is.Empty);
            var clearance = m_data.NarrativeEvents.Single(e => e.Kind == NarrativeEventKind.RubbleCleared);
            Assert.That(clearance.PlotId, Is.EqualTo(GateId));
            Assert.That(clearance.Source, Is.EqualTo(away ? NarrativeEventSource.OfflineCompletion : NarrativeEventSource.Player));

            yield return Until(() => GameObject.Find("DialogueCard") &&
                GameObject.Find("DialogueCard").GetComponent<CanvasGroup>().alpha == 1, "Iris after gate");
            yield return new WaitForSecondsRealtime(.45f);
            var card = GameObject.Find("DialogueCard").transform;
            var message = card.Find("Message").GetComponent<TMP_Text>();
            Assert.That(message.text, Is.EqualTo("Hear that? That’s not static. Someone at Ironworks answered our call."));
            Assert.That(journal.Entries.Single(e => e.Id == Signal).Unread, Is.True);
            var interrupted = Reopen("reading");
            Assert.That(((IDialogueJournal)interrupted).Entries.Single(e => e.Id == Signal).Unread, Is.True);
            Assert.That(((IDialogueFeed)interrupted).Peek(DistrictName.Ironworks)?.Id, Is.Not.EqualTo(Signal));
            if (!away) yield return CapturePilot("05-iris");
            TapTarget(card.Find("Close"));
            yield return Until(() => !card.gameObject.activeSelf, "dismiss First Signal");
            yield return OpenProtocol();
            var labels = panel.GetComponentsInChildren<TMP_Text>().Select(t => t.text);
            Assert.That(labels, Does.Contain("Resource Independence").And.Contain("187 / 1,200")
                .And.Contain("0 / 700").And.Contain("0 / 800"));
            if (!away) yield return CapturePilot("06-objective");
            var after = Reopen("dismissed");
            CheckStage(after, true);
            Assert.That(((IDialogueJournal)after).Entries.Single(e => e.Id == Signal).Unread, Is.False);
            var saved = m_loader.Load(CityAssets);
            Assert.That(saved.Restoration.Completed.Count(c => c.ObjectiveId == "5"), Is.EqualTo(1));
            Assert.That(saved.Restoration.Receipts, Is.Empty);
            Assert.That(saved.Dialogue.Decisions.Count(d => d.LineId == Signal), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ProtocolPilotPreviouslyOpenGate()
        {
            SeedProtocol(alreadyOpen: true);
            yield return StartMap();
            yield return Until(() => m_popups.IsShowing(PopupType.OfflineReward), "reconcile open gate");
            CheckStage(m_data, true);
            Assert.That(Stock(R.Data), Is.Zero);
            Assert.That(m_data.NarrativeEvents.Any(e => e.Kind == NarrativeEventKind.RubbleCleared), Is.False);
            Assert.That(m_data.ActiveJobs, Is.Empty);
            var again = Reopen("already-open", 600);
            CheckStage(again, true);
            Assert.That(again.GetOfflineReward().CompletedObjectives, Is.Empty);
            Assert.That(again.ActiveJobs, Is.Empty);
        }
    }
}

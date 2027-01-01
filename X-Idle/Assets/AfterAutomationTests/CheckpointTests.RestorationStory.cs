using System;
using System.IO;
using System.Linq;
using Data;
using Data.Enum;
using Data.Loader;
using Data.Narrative;
using Data.Restoration;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class CheckpointTests
    {
        private ApplicationData StorySession()
        {
            m_ticks = new ManualTicks();
            var app = new ApplicationData(new UserDataLoader(m_path), m_ticks, () => m_now,
                () => m_realtime, m_assets, m_placeholders, balance: m_balance,
                restoration: m_deliveryCatalog);
            app.InitApplicationData(null);
            return app;
        }

        [Test]
        public void RestorationStoryAllTenFollowCompletionOrderAndRespectSpoilers()
        {
            var goals = RestorationCatalog.Load();
            var lines = RestorationStory.Load();
            Assert.That(lines.Length, Is.EqualTo(10));
            Assert.That(lines.All(l => l.Status is Approval.Approved or Approval.Published), Is.True);
            Assert.That(lines.Select(l => l.Translations.Single().Text).Distinct().Count(), Is.EqualTo(10));
            Assert.That(lines.All(l => !string.IsNullOrWhiteSpace(l.SourceUrl)), Is.True);
            var city = new RestorationSave();
            var live = new DialogueProgress();
            var log = new NarrativeEventLog();
            var ledger = live.Snapshot();
            var pack = DialogueCatalog.Load();
            var fifth = lines.Single(l => l.Id == RestorationStory.Id("5"));
            Assert.That(fifth.SpeakerId, Is.EqualTo("speaker.iris"));
            fifth.MinimumStage = RevealStage.Investigation;
            var selector = DialogueSelector.Create(pack, lines.Reverse().ToArray());
            live.Resolve(selector, log.Entries);
            Assert.That(live.Snapshot().Decisions, Is.Empty);
            foreach (var goal in goals.Objectives)
                goals.Complete(city, goal, m_now * 1000);
            RestorationStory.Stage(city, ledger, live, null);
            Assert.That(city.Completed.All(c => c.StoryPending), Is.True);
            RestorationStory.Stage(city, ledger, live, selector);
            Assert.That(ledger.Decisions.Count, Is.EqualTo(4));
            Assert.That(live.Pending, Is.Empty, "Candidate text leaked before acknowledgement");
            Assert.That(city.Completed.Skip(4).All(c => c.StoryPending), Is.True);
            live.AcceptMilestones(ledger);
            live.PrepareJournal(selector, log, log.Entries);
            live.MarkSaved();
            Assert.That(live.UnreadCount, Is.EqualTo(4));
            Assert.That(live.AdvanceStory(selector, RevealStage.Investigation, Array.Empty<string>()), Is.True);
            ledger = live.Snapshot();
            RestorationStory.Stage(city, ledger, live, selector);
            live.AcceptMilestones(ledger);
            live.MarkSaved();
            CollectionAssert.AreEqual(goals.Objectives.Select(g => RestorationStory.Id(g.Id)),
                live.Pending.Select(d => d.LineId));
            Assert.That(live.Entries.All(e => e.Portrait && e.Unread && e.Milestone != null), Is.True);
            Assert.That(live.UnreadCount, Is.EqualTo(10));
            Assert.That(city.Completed.Any(c => c.StoryPending), Is.False);
            Assert.That(live.Snapshot().IsValid(log.Snapshot(), 8), Is.True);
            Assert.That(live.Snapshot().Flags, Is.Empty);
            Assert.That(live.Read(fifth.Id), Is.True);
            Assert.That(live.Read(fifth.Id), Is.False);
            live.MarkSaved();
            Assert.That(live.UnreadCount, Is.EqualTo(9));
            Assert.That(live.Pending.Any(d => d.LineId == fifth.Id), Is.False);
        }

        [Test]
        public void RestorationStoryUntrustedLineCannotBypassFactsOrTheApprovalGate()
        {
            var lines = RestorationStory.Load();
            var pack = DialogueCatalog.Load();
            var live = new DialogueProgress();
            var first = lines[0];
            first.Status = Approval.InReview;
            Assert.That(DialogueSelector.Create(pack, lines).Milestone(first.Id, live), Is.Null);
            first.Status = Approval.Approved;
            first.SourceFactIds = new[] { "fact.iris.role" };
            Assert.That(DialogueSelector.Create(pack, lines).Milestone(first.Id, live), Is.Null);
            first.SourceFactIds = new[] { "fact.tessa.role" };
            first.RequiredDialogueIds = new[] { pack.Lines[0].Id };
            Assert.That(DialogueSelector.Create(pack, lines).Milestone(first.Id, live), Is.Null);
        }

        [Test]
        public void RestorationStoryPendingInPreviewIsRecoveredOnceByTheNormalJournal()
        {
            var saved = Data.Model.UserData.CreateFresh(m_assets).ToSave(m_now);
            var goals = RestorationCatalog.Load();
            goals.Complete(saved.Restoration, goals.Objectives.First(), m_now * 1000);
            Assert.That(new UserDataLoader(m_path).Save(saved), Is.True);
            var preview = CreateSession(DialoguePreview.Pilot);
            preview.InitApplicationData(null);
            Assert.That(((IDialogueJournal)preview).Entries, Is.Empty);
            Assert.That(Read().Restoration.Completed.Single().StoryPending, Is.True);
            var reopened = StorySession();
            Assert.That(((IDialogueJournal)reopened).Entries.Single().Id, Is.EqualTo(RestorationStory.Id("1")));
            Assert.That(Read().Restoration.Completed.Single().StoryPending, Is.False);
            Assert.That(Read().PreviewDialogue.Decisions, Is.Empty);
            Assert.That(Read().Dialogue.Decisions.Count, Is.EqualTo(1));
            Assert.That(reopened.GetOfflineReward().CompletedObjectives, Is.Empty);
        }

        [Test]
        public void RestorationStoryOverflowAndOldPendingMarkersStayInTheJournalOnce()
        {
            m_deliveryCatalog = Object.Instantiate(RestorationCatalog.Load());
            m_deliveryCatalog.Objectives = m_deliveryCatalog.Objectives.Take(4).ToArray();
            // This is an existing city with four grants but no eligible story pack at completion.
            UnityEngine.JsonUtility.FromJsonOverwrite("{\"m_crewCount\":1}", m_balance);
            var saved = Data.Model.UserData.CreateFresh(m_assets).ToSave(m_now);
            foreach (var goal in m_deliveryCatalog.Objectives)
                m_deliveryCatalog.Complete(saved.Restoration, goal, m_now * 1000);
            Assert.That(new UserDataLoader(m_path).Save(saved), Is.True);

            var app = StorySession();
            Assert.That(app.GetOfflineReward().CompletedObjectives, Is.Empty);
            var feed = (IDialogueFeed)app;
            var journal = (IDialogueJournal)app;
            Assert.That(journal.UnreadCount, Is.EqualTo(4));
            for (int i = 1; i <= 3; i++)
            {
                var card = feed.Peek(DistrictName.CityCore);
                Assert.That(card.Id, Is.EqualTo(RestorationStory.Id(i.ToString())));
                Assert.That(feed.Begin(card.Id), Is.True);
                feed.Confirm(card.Id, i == 3 ? DistrictName.CityCore : null);
                feed.Finish(card.Id);
            }
            Assert.That(feed.Peek(DistrictName.CityCore), Is.Null);
            Assert.That(journal.Entries.Single(e => e.Unread).Id, Is.EqualTo(RestorationStory.Id("4")));
            // Even a stale marker must not recreate an entry already in the unread inbox.
            var stale = Read();
            stale.Restoration.Completed.Last().StoryPending = true;
            Assert.That(new UserDataLoader(m_path).Save(stale), Is.True);
            var reopened = StorySession();
            Assert.That(Read().Restoration.Completed.Last().StoryPending, Is.False);
            Assert.That(((IDialogueFeed)reopened).Peek(DistrictName.Ironworks), Is.Null);
            Assert.That(((IDialogueJournal)reopened).Entries.Count, Is.EqualTo(4));
            Assert.That(Read().Restoration.Completed.Count, Is.EqualTo(4));
            Assert.That(Read().Restoration.Receipts, Is.Empty);
            Assert.That(reopened.CrewCount, Is.EqualTo(2));
        }

        [Test]
        public void RestorationStoryFailedDeliveryAndInterruptedCardSurviveRetryWithoutReplay()
        {
            m_deliveryCatalog = Object.Instantiate(RestorationCatalog.Load());
            m_deliveryCatalog.Objectives = m_deliveryCatalog.Objectives.Skip(2).Take(1).ToArray();
            DeliveryGoal.PreviousId = "";
            DeliveryGoal.Buildings = Array.Empty<BuildingCondition>();
            var app = StorySession();
            app.UserResources.SetGameResource(GameResourceType.Food, 50);
            app.UserResources.SetGameResource(GameResourceType.Water, 60);
            var quote = app.GetRestorationQuote();
            var journal = (IDialogueJournal)app;
            var feed = (IDialogueFeed)app;
            Assert.That(journal.Entries, Is.Empty);
            Directory.CreateDirectory(m_path + ".tmp");
            Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.SaveFailed));
            Assert.That(journal.Entries, Is.Empty);
            Assert.That(feed.Peek(DistrictName.CityCore), Is.Null);
            Assert.That(Read().Restoration.Completed, Is.Empty);
            Directory.Delete(m_path + ".tmp");
            Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.Completed));
            Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.StaleQuote));
            var id = RestorationStory.Id("3");
            var saved = Read();
            Assert.That(saved.Dialogue.Decisions.Single().LineId, Is.EqualTo(id));
            Assert.That(saved.PreviewDialogue, Is.Null);
            Assert.That(saved.Restoration.Completed.Single().StoryPending, Is.False, "The receipt and story must commit together");
            Assert.That(journal.Entries.Single().Unread, Is.True);
            Assert.That(feed.Peek(DistrictName.Ironworks).Id, Is.EqualTo(id));
            Directory.CreateDirectory(m_path + ".tmp");
            Assert.That(feed.Begin(id), Is.False);
            Directory.Delete(m_path + ".tmp");
            Assert.That(feed.Begin(id), Is.True);
            feed.Interrupt(id);
            var reopened = StorySession();
            var inbox = (IDialogueJournal)reopened;
            Assert.That(((IDialogueFeed)reopened).Peek(DistrictName.CityCore), Is.Null);
            Assert.That(inbox.Entries.Single().Unread, Is.True);
            Assert.That(inbox.Entries.Single().Text, Is.EqualTo(journal.Entries.Single().Text));
            inbox.Read(id);
            inbox.Read(id);
            Assert.That(((IDialogueJournal)StorySession()).UnreadCount, Is.Zero);
            Assert.That(Read().Dialogue.Read.Single(), Is.EqualTo(id));
            Assert.That(Read().Restoration.Receipts.Single().Id, Is.EqualTo(saved.Restoration.Receipts.Single().Id));
            Assert.That(Read().Restoration.Completed.Count, Is.EqualTo(1));
            reopened.ResetProgress();
            Assert.That(inbox.Entries, Is.Empty);
            Assert.That(Read().Restoration.Completed, Is.Empty);
        }
    }
}

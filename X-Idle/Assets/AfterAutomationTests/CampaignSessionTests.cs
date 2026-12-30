using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Data;
using Data.ContentLibrary;
using Data.Enum;
using Data.Events;
using Data.Loader;
using Data.Model;
using Data.Narrative;
using Data.Processor;
using Data.Restoration;
using NUnit.Framework;
using UnityEngine;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class CampaignSessionTests
    {
        public enum Schedule { Active, Regular, Sparse, MissedEvening }

        private const int Day = 86400;
        private const int Epoch = 8 * 3600;

        private sealed class Clock : IProcessor
        {
            public bool IsStarted { get; private set; }
            public event Action OnProcess;
            public void StartProcess(float tickTime) => IsStarted = true;
            public void StopProcess() => IsStarted = false;
            internal void Tick()
            {
                if (!IsStarted) throw new InvalidOperationException("Production tick during absence");
                OnProcess.Invoke();
            }
        }

        private static IEnumerable<int> Openings(Schedule schedule)
        {
            // A runaway route should fail with a useful diagnostic, not hang the Editor.
            for (int day = 0; day < 60; day++)
            {
                yield return day * Day;
                if (schedule == Schedule.Active) yield break;
                if (schedule == Schedule.Regular) yield return day * Day + 6 * 3600;
                if (schedule != Schedule.MissedEvening || day != 1) yield return day * Day + 13 * 3600;
            }
        }

        [Test]
        public void DayTwoEveningIsSkippedOnlyInTheMissedVisitScenario()
        {
            CollectionAssert.AreEqual(new[] { 0, 6, 13, 24, 30, 37, 48 }, Openings(Schedule.Regular).Take(7).Select(s => s / 3600));
            CollectionAssert.AreEqual(new[] { 0, 13, 24, 37, 48 }, Openings(Schedule.Sparse).Take(5).Select(s => s / 3600));
            CollectionAssert.AreEqual(new[] { 0, 13, 24, 48, 61 }, Openings(Schedule.MissedEvening).Take(5).Select(s => s / 3600));
        }

        [TestCase(Schedule.Regular, true)]
        [TestCase(Schedule.Sparse, true)]
        [TestCase(Schedule.MissedEvening, true)]
        [TestCase(Schedule.Active, true)]
        [TestCase(Schedule.Regular, false)]
        public void ReplayCampaign(Schedule schedule, bool guided)
        {
            var first = new CampaignSessionTests();
            var repeat = new CampaignSessionTests();
            first.Run(schedule, guided);
            repeat.Run(schedule, guided);
            CollectionAssert.AreEqual(first.m_report, repeat.m_report);
            CollectionAssert.AreEqual(first.m_comparison, repeat.m_comparison);
            first.WriteReports();
        }

        private readonly Clock m_clock = new();
        private ApplicationData m_app;
        private AssetLibrary m_assets;
        private UserDataLoader m_loader;
        private RestorationObjective[] m_goals;
        private int m_now, m_stage, m_open, m_close;

        private void Run(Schedule schedule, bool guided, Variant variant = Variant.Standard)
        {
            m_variant = variant;
            m_case = schedule + (guided ? "" : "-Skip") + (variant == Variant.Standard ? "" : "-" + variant);
            string folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            try
            {
                m_assets = Resources.Load<AssetLibrary>("AssetLibrary");
                m_loader = new UserDataLoader(Path.Combine(folder, "SaveModel.json"));
                var catalog = m_trial?.Catalog ?? RestorationCatalog.Load();
                m_goals = catalog.Objectives;
                if (m_trial != null) m_assets = m_trial.Assets;
                m_app = new ApplicationData(m_loader, m_clock, () => Epoch + m_now, () => m_now, m_assets,
                    balance: m_trial?.Timers, restoration: catalog);
                m_app.InitApplicationData(null);
                m_app.SetCurrentDistrict(DistrictName.CityCore);
                Assert.That((m_app.CrewCount, m_app.QueueCapacity), Is.EqualTo((1, 0)));
                Plan(guided);
                StartReport();
                foreach (int opening in Openings(schedule))
                {
                    m_open = opening;
                    m_close = schedule == Schedule.Active ? 4 * Day : opening + (opening == 0 ? 900 : 600);
                    StartVisit();
                    if (opening > 0) ReturnToCity(opening);
                    while (m_now < m_close)
                    {
                        Observe(canPay: true);
                        if (m_trial != null)
                        {
                            m_trial.ObserveOpening(this);
                            int lastGoal = m_region != null ? 9 : m_industry != null ? 7 : 4;
                            if (m_finale == null && m_stage == lastGoal)
                            {
                                EndVisit();
                                if (m_region == null)
                                {
                                    m_industry?.Verify(this);
                                    m_supply?.Verify(this);
                                }
                                return;
                            }
                        }
                        if (m_stage == m_goals.Length) break;

                        string reason;
                        while (Dispatch(m_stage + 1, guided, out reason))
                            Observe(canPay: false);
                        m_industry?.Sample(this);
                        RecordWait(reason);
                        m_now++;
                        m_clock.Tick();
                    }

                    // The production tick at the closing boundary is real. No last-second
                    // command or delivery may slip into the closed interval.
                    if (m_now == m_close) Observe(canPay: false);
                    EndVisit();
                    if (m_stage == m_goals.Length)
                    {
                        if (m_finale == null) FinishReport();
                        else m_finale.CheckFinish(this);
                        m_capture?.Invoke(this, null);
                        // Independent post-finale check outside the measured session.
                        VerifyContinuedPlay();
                        m_rewards?.MeasureOutput(this);
                        return;
                    }
                }
                Assert.Fail($"Route stopped at {m_now}s, objective {m_stage + 1}, last command {m_actions.LastOrDefault()}, {Stocks()}");
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        private void ReturnToCity(int opening)
        {
            m_app.SetPaused(true);
            Assert.That(m_clock.IsStarted, Is.False);
            var before = m_loader.Load(m_assets);
            var orders = before.Jobs.Select(j => j.JobId).ToArray();
            int elapsed = opening - m_now;
            int limit = m_app.UserBuildingsData.Economy.OfflineSeconds;
            m_now = opening;
            m_app.SetPaused(false);
            Assert.That(m_clock.IsStarted, Is.True);
            var reward = m_app.GetOfflineReward();
            Assert.That(reward.Time, Is.EqualTo(Math.Min(elapsed, limit)));
            var after = m_loader.Load(m_assets);
            CollectionAssert.AreEqual(before.Restoration.Receipts.Select(r => r.Id),
                after.Restoration.Receipts.Select(r => r.Id), "Payment while away");
            CollectionAssert.AreEquivalent(orders, after.Jobs.Select(j => j.JobId)
                .Concat(reward.CompletedJobs.Select(j => j.JobId)), "Unexpected work while away");
            m_rewards?.OnReturn(before.Restoration, after.Restoration);
            RecordAbsence(elapsed, reward.Time);
        }

        private void Observe(bool canPay)
        {
            while (m_stage < m_goals.Length)
            {
                var goal = m_goals[m_stage];
                if (m_app.Restoration?.ObjectiveId == goal.Id)
                {
                    if (goal.Delivery.Length == 0) return;
                    var status = m_app.GetRestorationPreview().Status;
                    RecordEligibility(status);
                    m_supply?.ObserveSupply(this, status);
                    m_finale?.Observe(this, status);
                    if (!canPay || !status.IsReady) return;
                    var quote = m_app.GetRestorationQuote();
                    if (quote.ObjectiveId == "3") m_capture?.Invoke(this, quote);
                    if (m_region?.Deplete(this, quote) == true || m_finale?.Deplete(this, quote) == true) return;
                    Assert.That(quote.CompletesObjective, Is.True);
                    Assert.That(m_app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.Completed));
                    m_supply?.CheckDebit(this, quote);
                    m_region?.AfterPayment(this, quote);
                    m_finale?.AfterPayment(this, quote);
                    RecordAction("deliver " + string.Join("+", quote.Payment.Select(p => $"{p.Amount}{p.Resource}")));
                }
                var saved = m_loader.Load(m_assets).Restoration;
                var done = saved.Completed.Single(c => c.ObjectiveId == goal.Id);
                Assert.That(saved.Receipts.Count(r => r.ObjectiveId == goal.Id),
                    Is.EqualTo(goal.Delivery.Length == 0 ? 0 : 1));
                if (goal.Delivery.Length > 0) Assert.That(done.CompletedAtUtcMs, Is.EqualTo(m_app.UtcMilliseconds));
                m_trial?.OnCompletion(this, saved);
                ApplyEconomyControl(saved);
                m_rewards?.OnAward(this, saved);
                RecordCompletion(done);
                m_stage++;
            }
        }

        private void VerifyContinuedPlay()
        {
            Assert.That(m_now, Is.LessThan(m_close), "Final delivery outside a visit");
            Assert.That(m_app.HeadquartersRestored && m_app.RestorationArchiveUnlocked, Is.True);
            Assert.That(((IDialogueJournal)m_app).Entries.Count(e => e.Milestone != null), Is.EqualTo(10));
            var yard = m_app.UserBuildings.First(b => b.Template.BuildingContext.BuildingType == BuildingType.ScrapYard &&
                b.Level == 4);
            m_app.SetCurrentDistrict(yard.DistrictOwner);
            m_app.BuildingProcess(new BuildingProcessEventArgs(m_app.UserPlaceHolderData[yard.Id], yard.Level));
            Assert.That(m_app.IsPlotReserved(yard.Id), Is.True);
            for (int i = 0; i < 300 && yard.Level < 5; i++)
            {
                m_now++;
                m_clock.Tick();
            }
            Assert.That(yard.Level, Is.EqualTo(5));
            Assert.That(m_app.Restoration, Is.Null);
        }
    }
}

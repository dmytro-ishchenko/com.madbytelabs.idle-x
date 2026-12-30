using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Data.Restoration;
using NUnit.Framework;
using UnityEngine;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class CampaignSessionTests
    {
        public enum Variant
        {
            Standard, BaseRates, EightHours, NoQueue, Serial, EarlyClear, ProductionFirst,
            PrepareWarehouse, PrepareWorkshop, PrepareFinale
        }

        private string m_case;
        private Variant m_variant;
        private bool UsesQueue => m_variant != Variant.NoQueue && m_variant != Variant.Serial;

        [TestCase(Schedule.Regular, Variant.BaseRates)]
        [TestCase(Schedule.Regular, Variant.EightHours)]
        [TestCase(Schedule.Sparse, Variant.EightHours)]
        [TestCase(Schedule.Regular, Variant.NoQueue)]
        [TestCase(Schedule.Regular, Variant.Serial)]
        [TestCase(Schedule.Regular, Variant.EarlyClear)]
        [TestCase(Schedule.Regular, Variant.ProductionFirst)]
        [TestCase(Schedule.Regular, Variant.PrepareWarehouse)]
        [TestCase(Schedule.Regular, Variant.PrepareWorkshop)]
        [TestCase(Schedule.Regular, Variant.PrepareFinale)]
        public void CompareCampaign(Schedule schedule, Variant variant)
        {
            var city = new CampaignSessionTests();
            city.Run(schedule, true, variant);
            city.WriteReports();
        }

        private void WriteReports()
        {
            File.WriteAllLines(Path.Combine("Library", $"Campaign-{m_case}.csv"), m_report);
            File.WriteAllLines(Path.Combine("Library", $"Objectives-{m_case}.csv"), m_comparison);
            Debug.Log($"CAMPAIGN_REPLAY {m_case} {m_report.Last()}");
        }

        // Project the rewards from a detached checkpoint onto this test city's economy.
        // The archived grants, unlocks, live catalog and other profiles remain intact.
        private void ApplyEconomyControl(RestorationSave saved)
        {
            if (m_variant != Variant.BaseRates && m_variant != Variant.EightHours) return;
            bool keepHours = m_variant == Variant.BaseRates;
            var snapshot = saved.Snapshot();
            foreach (var completion in snapshot.Completed)
                completion.Modifiers = completion.Modifiers.Where(m =>
                    (m.Kind == ModifierKind.OfflineHoursAdded) == keepHours).ToArray();

            var economy = new RestorationEconomy(snapshot);
            Assert.That(economy.OfflineSeconds,
                Is.EqualTo(keepHours ? m_app.UserBuildingsData.Economy.OfflineSeconds : 8 * 3600));
            m_app.UserBuildingsData.Economy = economy;
        }

        private sealed class Window
        {
            internal int End, Online, Away, Capped, Slots, Deferred, Short, Capacity, Visit;
            internal int? Affordable;
            internal int Busy, Parallel, Effort, AwayBusy;
        }

        private Window m_window = new();
        private readonly List<Window> m_windows = new();
        private RestorationStatus m_status;
        private readonly List<string> m_comparison = new()
        {
            "case,objective,visit,finish_s,elapsed_s,online_s,away_s,capped_s,busy_s,parallel_s,crew_s," +
            "away_idle_s,slots_full_s,deferred_s,short_s,capacity_s,first_affordable_s,orders,queued"
        };

        // Sample once after all decisions, before the next production second. Shortage,
        // storage pressure and busy crews can overlap. No stock is inferred while away.
        private void TrackSecond(string reason)
        {
            m_window.Online++;
            if (reason == "slots") m_window.Slots++;
            if (reason.StartsWith("deferred", StringComparison.Ordinal)) m_window.Deferred++;
            if (m_status == null || m_status.DeliveryAvailable) return;
            m_window.Short++;
            var balances = m_app.GetResourceBalance();
            foreach (var item in m_status.Delivery)
            {
                if (item.Met || balances.First(b => b.Type == item.Resource).Capacity >= item.Remaining + item.Reserve)
                    continue;
                m_window.Capacity++;
                break;
            }
        }

        private void CloseWindow()
        {
            m_window.End = m_now;
            m_window.Visit = m_visits;
            m_windows.Add(m_window);
            m_window = new Window();
            m_status = null;
        }

        // Intersect each constant-crew interval with both calendars. In particular,
        // a queued order may start under a different goal from the one that issued it.
        private void TrackWork(int start, int end, int active)
        {
            int previous = 0;
            foreach (var window in m_windows)
            {
                int left = Math.Max(start, previous);
                int right = Math.Min(end, window.End);
                previous = window.End;
                if (left >= right) continue;
                window.Busy += right - left;
                if (active > 1) window.Parallel += right - left;
                window.Effort += (right - left) * active;
                foreach (var absence in m_absences)
                    window.AwayBusy += Math.Max(0, Math.Min(right, absence.to) - Math.Max(left, absence.from));
            }
        }

        private void CompareObjectives(int busy, int parallel, int effort)
        {
            Assert.That(m_windows.Count, Is.EqualTo(m_goals.Length));
            int from = 0;
            for (int index = 0; index < m_windows.Count; index++)
            {
                var window = m_windows[index];
                int to = window.End;
                Assert.That(window.Online + window.Away, Is.EqualTo(to - from));
                Assert.That(window.Capacity, Is.LessThanOrEqualTo(window.Short));
                int awayIdle = window.Away - window.AwayBusy;
                Assert.That(awayIdle, Is.InRange(0, window.Away));
                if (m_goals[index].Delivery.Length > 0)
                    Assert.That(window.Affordable, Is.InRange(from, to));
                var orders = m_jobs.Where(j => j.QueuedAtUtcMs / 1000 - Epoch >= from &&
                    j.QueuedAtUtcMs / 1000 - Epoch < to).ToArray();
                int queued = orders.Count(j => j.StartedAtUtcMs > j.QueuedAtUtcMs);
                m_comparison.Add($"{m_case},{index + 1:00},{window.Visit},{to},{to - from},{window.Online}," +
                    $"{window.Away},{window.Capped},{window.Busy},{window.Parallel},{window.Effort},{awayIdle},{window.Slots}," +
                    $"{window.Deferred},{window.Short},{window.Capacity},{window.Affordable},{orders.Length},{queued}");
                from = to;
            }
            Assert.That(m_windows.Sum(w => w.Busy), Is.EqualTo(busy));
            Assert.That(m_windows.Sum(w => w.Parallel), Is.EqualTo(parallel));
            Assert.That(m_windows.Sum(w => w.Effort), Is.EqualTo(effort));
        }
    }
}

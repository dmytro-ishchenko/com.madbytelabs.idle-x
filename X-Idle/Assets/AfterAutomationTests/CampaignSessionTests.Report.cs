using System;
using System.Collections.Generic;
using System.Linq;
using Data.Model;
using Data.Restoration;
using NUnit.Framework;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class CampaignSessionTests
    {
        private readonly List<string> m_actions = new();
        private readonly List<string> m_report = new();
        private int m_visits, m_empty, m_online, m_atStart, m_lastObservation, m_startWait;
        private bool m_affordable, m_ready, m_deferred;
        private int m_blocked, m_beforeFirst, m_afterFirst, m_peakQueue;
        private string m_wait;
        private int m_pendingReward;
        private long m_capped;

        private void StartReport() => m_report.Add("event,time_s,objective,detail");

        private void Log(string kind, string details) =>
            m_report.Add($"{kind},{m_now},{Math.Min(m_stage + 1, m_goals.Length):00},{details}");

        private void StartVisit()
        {
            m_visits++;
            m_atStart = m_actions.Count;
            m_deferred = false;
        }

        private void RecordAbsence(int elapsed, long production)
        {
            m_absences.Add((m_now - elapsed, m_now));
            m_capped += elapsed - production;
            m_window.Away += elapsed;
            m_window.Capped += elapsed - (int)production;
            if (m_pendingReward > 0)
            {
                m_report.Add($"visible,{m_now},{m_pendingReward:00},reward");
                m_pendingReward = 0;
            }
            Log("resume", $"away_s={elapsed} production_s={production} {Stocks()}");
        }

        private void EndVisit()
        {
            EndWait();
            int actions = m_actions.Count - m_atStart;
            if (actions == 0 && m_visits > 1 && !m_deferred) m_empty++;
            m_online += m_now - m_open;
            Log("visit", $"open_s={m_open} actions={actions} {Stocks()}");
        }

        private string Stocks() => string.Join(" ", m_app.GetResourceBalance().Select(b =>
            FormattableString.Invariant($"{b.Type}={b.Stored:0.###}/{b.Capacity:0.###}")));

        private void RecordAction(string action)
        {
            Assert.That(m_now, Is.InRange(m_open, m_close - 1));
            EndWait();
            m_blocked = 0;
            m_actions.Add(action);
            m_peakQueue = Math.Max(m_peakQueue, m_app.QueuedJobs.Count);
            Log("command", $"{action} crews={m_app.ActiveJobs.Count}/{m_app.CrewCount} queue={m_app.QueuedJobs.Count}/{m_app.QueueCapacity}");
        }

        private void RecordWait(string reason)
        {
            TrackSecond(reason);
            if (reason.StartsWith("deferred", StringComparison.Ordinal))
            {
                m_deferred = true;
                m_blocked = 0;
            }
            else if (m_now < 900)
            {
                m_blocked++;
                if (m_stage == 0) m_beforeFirst = Math.Max(m_beforeFirst, m_blocked);
                else m_afterFirst = Math.Max(m_afterFirst, m_blocked);
            }
            reason += m_app.ActiveJobs.Count > 0 ? " working" : " idle";
            if (m_wait == reason) return;
            EndWait();
            m_startWait = m_now;
            m_wait = reason;
        }

        private void EndWait()
        {
            if (m_wait != null && m_now > m_startWait)
            {
                bool skipped = m_wait.StartsWith("deferred", StringComparison.Ordinal);
                Log(skipped ? "available" : "wait", $"{m_wait} from_s={m_startWait} duration_s={m_now - m_startWait}");
            }
            m_wait = null;
        }

        // While away the city exposes the result only at reconciliation. Preserve the
        // observation interval instead of assigning the full absence to resource production.
        private void RecordEligibility(RestorationStatus status)
        {
            m_status = status;
            int lower = Math.Min(m_now, m_lastObservation + 1);
            if (m_affordable != status.DeliveryAvailable)
            {
                m_affordable = status.DeliveryAvailable;
                if (m_affordable) m_window.Affordable ??= m_now;
                Log(m_affordable ? "affordable" : "shortfall", $"earliest_s={lower} {Stocks()}");
            }
            if (m_ready != status.IsReady)
            {
                m_ready = status.IsReady;
                Log(m_ready ? "ready" : "blocked", $"earliest_s={lower}");
            }
            m_lastObservation = m_now;
        }

        private void RecordCompletion(RestorationCompletion done)
        {
            EndWait();
            if (m_stage == 0) m_blocked = 0;
            long saved = done.CompletedAtUtcMs / 1000 - Epoch;
            if (m_goals[m_stage].Delivery.Length == 0)
            {
                // 01 is the second starter upgrade, 05 the gate. Both are free objectives.
                var last = m_stage == 0
                    ? m_jobs.Where(j => j.State == ConstructionJobState.Completed).Max(j => j.CompletesAtUtcMs)
                    : m_jobs.Single(j => j.Kind == ConstructionJobKind.ClearRubble && j.PlotId == m_gateId).CompletesAtUtcMs;
                Log("ready", $"work_done_s={last / 1000 - Epoch}");
            }
            Log("completed", $"saved_s={saved} {Stocks()}");
            if (m_now < m_close) Log("visible", "reward");
            else m_pendingReward = m_stage + 1;
            CloseWindow();
            m_lastObservation = m_now;
            m_affordable = m_ready = false;
        }

        private void FinishReport()
        {
            int queued = 0, offlineStarts = 0;
            long hq5 = m_jobs.Single(j => j.PlotId == m_hqId && j.TargetLevel == 5).CompletesAtUtcMs;
            int later = m_jobs.Count(j => j.QueuedAtUtcMs >= hq5);
            var edges = new SortedDictionary<int, int>();
            foreach (var job in m_jobs)
            {
                Assert.That(job.PaymentSettled, Is.True);
                int request = (int)(job.QueuedAtUtcMs / 1000 - Epoch);
                int start = (int)(job.StartedAtUtcMs / 1000 - Epoch);
                int end = (int)(job.CompletesAtUtcMs / 1000 - Epoch);
                Assert.That(start, Is.GreaterThanOrEqualTo(request));
                if (start > request) queued++;
                if (start > request && m_absences.Any(a => start > a.from && start <= a.to)) offlineStarts++;
                edges[start] = edges.GetValueOrDefault(start) + 1;
                edges[end] = edges.GetValueOrDefault(end) - 1;
                m_report.Add($"job,{request},,{job.Kind} {job.PlotId} L{job.TargetLevel} wait_s={start - request} start_s={start} end_s={end}");
            }
            int active = 0, prior = 0, busy = 0, parallel = 0, effort = 0;
            foreach (var (instant, delta) in edges)
            {
                int length = Math.Min(instant, m_now) - prior;
                if (active > 0)
                {
                    busy += length;
                    TrackWork(prior, prior + length, active);
                }
                if (active > 1) parallel += length;
                effort += active * length;
                active += delta;
                prior = instant;
                if (instant >= m_now) break;
            }
            if (UsesQueue && m_absences.Count > 0) Assert.That(offlineStarts, Is.Positive);
            Assert.That(queued > 0, Is.EqualTo(UsesQueue));
            if (m_variant == Variant.Serial)
            {
                Assert.That(parallel, Is.Zero);
                Assert.That(effort, Is.EqualTo(busy));
            }
            else
            {
                Assert.That(parallel, Is.Positive);
                Assert.That(effort, Is.GreaterThan(busy));
            }
            CompareObjectives(busy, parallel, effort);
            Assert.That(busy, Is.LessThanOrEqualTo(m_now));
            Log("summary", $"visits={m_visits} empty={m_empty} online_s={m_online} capped_s={m_capped} " +
                $"jobs={m_jobs.Count} queued={queued} peak_queue={m_peakQueue} offline_starts={offlineStarts} " +
                $"busy_s={busy} parallel_s={parallel} crew_s={effort} hq5_s={hq5 / 1000 - Epoch} jobs_after_hq5={later} " +
                $"longest_before_01_s={m_beforeFirst} longest_after_01_s={m_afterFirst}");
        }

        private readonly List<(int from, int to)> m_absences = new();
    }
}

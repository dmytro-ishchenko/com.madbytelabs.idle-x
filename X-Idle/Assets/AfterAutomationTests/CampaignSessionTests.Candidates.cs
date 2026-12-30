using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Data.Model;
using NUnit.Framework;
using UnityEngine;
using static Data.Enum.BuildingType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class CampaignSessionTests
    {
        public enum Candidate { V1, WaterFirst, WaterFirst69 }
        private enum Policy
        {
            Original, HqFirst, PreparedSupply, ProductionFirst, PrepareFinale, NoQueue,
            EmptyWater, EmptyFood, EmptyFinale
        }

        private const string CandidateHeader =
            "sheet,schedule,policy,hq2_scrap,first03_order_s,pump_order_s,greenhouse_order_s,hq4_order_s," +
            "goal01_s,goal02_s,goal03_s,goal04_s,goal05_s,goal06_s,goal07_s,goal08_s,goal09_s,goal10_s," +
            "visits,empty_visits,online_s,capped_s,longest_before01_s,longest_after01_s,jobs,peak_queue," +
            "recovery_s,post_upgrade_s";

        [TestCase(Candidate.V1)]
        [TestCase(Candidate.WaterFirst)]
        [TestCase(Candidate.WaterFirst69)]
        public void CompareCandidateVisits(Candidate sheet)
        {
            var rows = new List<string> { CandidateHeader };
            foreach (var schedule in new[] { Schedule.Regular, Schedule.Sparse, Schedule.MissedEvening })
            {
                rows.Add(MeasureCandidate(sheet, schedule, Policy.Original));
                if (sheet != Candidate.WaterFirst)
                    rows.Add(MeasureCandidate(sheet, schedule, Policy.HqFirst));
            }
            rows.Add(MeasureCandidate(sheet, Schedule.Regular, Policy.Original, guided: false));
            if (sheet != Candidate.WaterFirst)
                rows.Add(MeasureCandidate(sheet, Schedule.Regular, Policy.HqFirst, guided: false));
            File.WriteAllLines(Path.Combine("Library", $"Candidates-{sheet}.csv"), rows);
        }

        // Keep continuous campaigns separate for the Editor's per-test timeout.
        [TestCase(Candidate.V1, false)]
        [TestCase(Candidate.V1, true)]
        [TestCase(Candidate.WaterFirst, false)]
        [TestCase(Candidate.WaterFirst69, false)]
        [TestCase(Candidate.WaterFirst69, true)]
        public void CompareCandidateActive(Candidate sheet, bool hqFirst)
        {
            var policy = hqFirst ? Policy.HqFirst : Policy.Original;
            string row = MeasureCandidate(sheet, Schedule.Active, policy);
            File.WriteAllLines(Path.Combine("Library", $"Candidates-{sheet}-Active-{policy}.csv"),
                new[] { CandidateHeader, row });
        }

        [TestCase(Candidate.V1)]
        [TestCase(Candidate.WaterFirst69)]
        public void CompareCandidateStress(Candidate sheet)
        {
            var rows = new List<string> { CandidateHeader };
            foreach (var policy in new[] { Policy.PreparedSupply, Policy.ProductionFirst, Policy.PrepareFinale,
                         Policy.NoQueue, Policy.EmptyWater, Policy.EmptyFood, Policy.EmptyFinale })
                rows.Add(MeasureCandidate(sheet, Schedule.Regular, policy));
            File.WriteAllLines(Path.Combine("Library", $"Candidates-{sheet}-Stress.csv"), rows);
        }

        private static string MeasureCandidate(Candidate sheet, Schedule schedule, Policy policy, bool guided = true)
        {
            using var trial = new OpeningTrial();
            var checks = trial.Catalog.Objectives[2].Buildings;
            Assert.That(checks.Select(b => b.Building), Is.EqualTo(new[] { Greenhouse, WaterExtractor }));
            if (sheet != Candidate.V1) Array.Reverse(checks);
            if (sheet == Candidate.WaterFirst69) trial.Configure(Opening.Hq69);
            var prep = policy == Policy.PreparedSupply ? Preparation.Both : Preparation.Normal;
            var region = policy switch
            {
                Policy.EmptyWater => Region.EmptyWater,
                Policy.EmptyFood => Region.EmptyFood,
                _ => Region.StorageFirst
            };
            var city = new CampaignSessionTests
            {
                m_trial = trial,
                m_industry = new IndustryTrial(policy == Policy.Original ? Industry.V1 : Industry.HqFirst),
                m_supply = new SupplyTrial(prep, Supply.Current, trial.Catalog, true),
                m_region = new RegionTrial(region, trial.Catalog),
                m_finale = new FinaleTrial(policy == Policy.EmptyFinale ? Finale.Empty : Finale.Late, trial.Catalog)
            };
            var variant = policy switch
            {
                Policy.PreparedSupply => Variant.EarlyClear,
                Policy.ProductionFirst => Variant.ProductionFirst,
                Policy.PrepareFinale => Variant.PrepareFinale,
                Policy.NoQueue => Variant.NoQueue,
                _ => Variant.Standard
            };
            city.Run(schedule, guided, variant);
            if (schedule == Schedule.MissedEvening)
            {
                string first = city.m_report.SkipWhile(e => !e.StartsWith($"resume,{2 * Day},", StringComparison.Ordinal))
                    .First(e => e.StartsWith("command,", StringComparison.Ordinal));
                Debug.Log($"CANDIDATE_RETURN {sheet} {policy} {first}");
            }
            string row = city.CandidateRow(sheet, guided ? schedule.ToString() : "Regular-Skip", policy);
            Debug.Log("CANDIDATE " + row);
            return row;
        }

        private string CandidateRow(Candidate sheet, string schedule, Policy policy)
        {
            int price = sheet == Candidate.WaterFirst69 ? 69 : 115;
            m_trial.VerifyHeadquarters(price);
            Assert.That(m_windows.Count, Is.EqualTo(10));
            Assert.That(m_windows[0].End, Is.LessThanOrEqualTo(600));
            Assert.That(m_windows[1].End, Is.LessThan(900));
            long Order(ConstructionJob job) => job.QueuedAtUtcMs / 1000 - Epoch;
            long FirstBuild(Data.Enum.BuildingType type) =>
                Order(m_jobs.First(j => j.PlotId == m_targets.First(t => t.Type == type).PlotId));
            long next = Order(m_jobs[m_trial.FirstOrder03]);
            Assert.That(next, Is.InRange((long)m_windows[1].End, 899L));
            long hq4 = Order(m_jobs.Single(j => j.PlotId == m_hqId && j.TargetLevel == 4));
            Assert.That(m_jobs.Single(j => j.PlotId == m_gateId && j.Kind == ConstructionJobKind.ClearRubble)
                .DurationMs, Is.EqualTo(600000));
            int end = m_windows[9].End;
            int? recovery = policy == Policy.EmptyFinale ? end - m_finale.FirstReady : m_region.RecoverySeconds;
            if (policy is Policy.EmptyWater or Policy.EmptyFood or Policy.EmptyFinale)
                Assert.That(recovery, Is.Positive);
            Assert.That(m_now, Is.GreaterThan(end));
            Assert.That(m_peakQueue == 0, Is.EqualTo(policy == Policy.NoQueue));
            return $"{sheet},{schedule},{policy},{price},{next},{FirstBuild(WaterExtractor)},{FirstBuild(Greenhouse)},{hq4}," +
                string.Join(",", m_windows.Select(w => w.End)) +
                $",{m_visits},{m_empty},{m_online},{m_capped},{m_beforeFirst},{m_afterFirst},{m_jobs.Count},{m_peakQueue}," +
                $"{recovery},{m_now - end}";
        }
    }
}

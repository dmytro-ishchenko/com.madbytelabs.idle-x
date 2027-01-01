using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Data.Enum;
using Data.Model;
using Data.Restoration;
using NUnit.Framework;
using UnityEngine;
using R = Data.Enum.GameResourceType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class CampaignSessionTests
    {
        public enum RewardCase
        {
            All, NoEnergy, NoStorage, NoWaterSaving, NoDiscount, NoFinalBoost,
            NoHour06, NoHours09, EightHours, Direct, DirectWithoutSecond, DirectWithoutThird, OneSlot
        }

        private RewardTrial m_rewards;

        [Test]
        public void CompareRewardEconomy() => RewardRuns(Schedule.Regular, "Economy",
            RewardCase.All, RewardCase.NoEnergy, RewardCase.NoStorage, RewardCase.NoWaterSaving,
            RewardCase.NoDiscount, RewardCase.NoFinalBoost);

        [TestCase(Schedule.Regular)]
        [TestCase(Schedule.Sparse)]
        public void CompareRewardWork(Schedule schedule)
        {
            var cases = new List<RewardCase>
            {
                RewardCase.NoHour06, RewardCase.NoHours09, RewardCase.EightHours,
                RewardCase.Direct, RewardCase.DirectWithoutSecond, RewardCase.DirectWithoutThird, RewardCase.OneSlot
            };
            if (schedule == Schedule.Sparse) cases.Insert(0, RewardCase.All);
            RewardRuns(schedule, schedule.ToString(), cases.ToArray());
        }

        [TestCase(RewardCase.All)]
        [TestCase(RewardCase.NoEnergy)]
        [TestCase(RewardCase.NoStorage)]
        [TestCase(RewardCase.NoWaterSaving)]
        public void CompareRewardActive(RewardCase effect) =>
            RewardRuns(Schedule.Active, "Active-" + effect, effect);

        private static void RewardRuns(Schedule schedule, string report, params RewardCase[] cases)
        {
            var rows = new List<string>
            {
                "schedule,trial,goal01_s,goal02_s,goal03_s,goal04_s,goal05_s,goal06_s,goal07_s,goal08_s,goal09_s,goal10_s," +
                "visits,paid_jobs,delayed,offline_starts,peak_waiting,credited_s,capped_s,offline_parts,offline_data," +
                "cap06_h,cap09_h,energy01_min,scrap_cap02,water03_min,water_after08,food_after09,parts_after10,data_after10," +
                "capacity_block_s,stock_short_s,builds_after07,build_scrap,parts60,data60,net_parts60"
            };
            foreach (var effect in cases)
            {
                using var trial = new OpeningTrial();
                trial.ConfigureIndustry(Industry.HqFirst);
                var reward = new RewardTrial(effect);
                var city = new CampaignSessionTests
                {
                    m_trial = trial, m_industry = new IndustryTrial(Industry.HqFirst),
                    m_finale = new FinaleTrial(Finale.Late, trial.Catalog), m_rewards = reward
                };
                city.Run(schedule, true, reward.Direct ? Variant.NoQueue : Variant.Standard);
                string row = reward.Row(city, schedule);
                rows.Add(row);
                Debug.Log("REWARDS " + row);
            }
            File.WriteAllLines(Path.Combine("Library", $"Rewards-{report}.csv"), rows);
        }

        private sealed class RewardTrial
        {
            private readonly RewardCase m_case;
            private int m_hour06, m_hour09, m_builds;
            private float m_energy, m_scrapCap, m_waterRate, m_water, m_food, m_parts, m_data, m_buildScrap;
            private double m_offlineParts, m_offlineData, m_parts60, m_data60, m_netParts60;

            internal RewardTrial(RewardCase effect) => m_case = effect;
            internal bool Direct => m_case is RewardCase.Direct or RewardCase.DirectWithoutSecond or RewardCase.DirectWithoutThird;

            // Compare the crews with immediate orders in both arms. Later grants
            // keep their actual minima, even if an earlier crew went unused.
            internal void LimitOrders(int stage, ref int crews, ref int slots)
            {
                if (m_case == RewardCase.DirectWithoutSecond && stage is >= 5 and <= 8) crews = 1;
                if (m_case == RewardCase.DirectWithoutThird && stage >= 9) crews = 2;
                if (m_case == RewardCase.OneSlot) slots = Math.Min(slots, 1);
            }

            private bool Omit(string id) => m_case switch
            {
                RewardCase.NoEnergy => id == "1",
                RewardCase.NoStorage => id == "2",
                RewardCase.NoWaterSaving => id == "3",
                RewardCase.NoHour06 => id == "6",
                RewardCase.NoDiscount => id == "7",
                RewardCase.NoHours09 => id == "9",
                RewardCase.EightHours => id is "6" or "9",
                _ => false
            };

            // The application rebuilds its economy at each new completion. Use a
            // detached projection and preserve the grants in the save and catalog.
            internal void OnAward(CampaignSessionTests city, RestorationSave saved)
            {
                var app = city.m_app;
                var snapshot = saved.Snapshot();
                foreach (var grant in snapshot.Completed.Where(c => Omit(c.ObjectiveId)))
                    grant.Modifiers = Array.Empty<RestorationModifier>();
                app.UserBuildingsData.Economy = new RestorationEconomy(snapshot);
                int hours = app.UserBuildingsData.Economy.OfflineSeconds / 3600;
                float Stock(R type) => app.UserResources.GetGameResourceValue(type);
                switch (city.m_stage + 1)
                {
                    case 1: m_energy = app.GetResourceBalance().Single(b => b.Type == R.Energy).Output.Target; break;
                    case 2: m_scrapCap = app.GetResourceBalance().Single(b => b.Type == R.Scrap).Capacity; break;
                    case 3: m_waterRate = app.GetResourceBalance().Single(b => b.Type == R.Water).Input.Target; break;
                    case 6:
                        m_hour06 = hours;
                        Assert.That(hours, Is.EqualTo(Omit("6") ? 8 : 9));
                        break;
                    case 8: m_water = Stock(R.Water); break;
                    case 9:
                        m_hour09 = hours;
                        Assert.That(hours, Is.EqualTo(m_hour06 + (Omit("9") ? 0 : 3)));
                        m_food = Stock(R.Food);
                        break;
                    case 10:
                        m_parts = Stock(R.Parts);
                        m_data = Stock(R.Data);
                        break;
                }
            }

            internal void RecordBuild(IList<ResourceContextModel> costs)
            {
                m_builds++;
                m_buildScrap += costs.Single(c => c.ResourceType == R.Scrap).RequireAmount;
            }

            private static double Output(RestorationSave state, R type) =>
                state.Produced.FirstOrDefault(p => p.Resource == type)?.Amount ?? 0;

            internal void OnReturn(RestorationSave before, RestorationSave after)
            {
                m_offlineParts += Output(after, R.Parts) - Output(before, R.Parts);
                m_offlineData += Output(after, R.Data) - Output(before, R.Data);
            }

            // The 60 production ticks are outside the campaign clock and start
            // after the same L5 Scrap Yard upgrade in the paired Regular cities.
            internal void MeasureOutput(CampaignSessionTests city)
            {
                var app = city.m_app;
                app.SetPaused(true);
                var before = city.m_loader.Load(city.m_assets).Restoration;
                if (m_case == RewardCase.NoFinalBoost)
                {
                    var copy = before.Snapshot();
                    copy.Completed.Single(c => c.ObjectiveId == "10").Modifiers = Array.Empty<RestorationModifier>();
                    app.UserBuildingsData.Economy = new RestorationEconomy(copy);
                }
                float parts = app.UserResources.GetGameResourceValue(R.Parts);
                city.m_now += 60;
                app.SetPaused(false);
                Assert.That(app.GetOfflineReward().Time, Is.EqualTo(60));
                var after = city.m_loader.Load(city.m_assets).Restoration;
                m_parts60 = Output(after, R.Parts) - Output(before, R.Parts);
                m_data60 = Output(after, R.Data) - Output(before, R.Data);
                m_netParts60 = app.UserResources.GetGameResourceValue(R.Parts) - parts;
                Assert.That(m_parts60, Is.Positive);
                Assert.That(m_data60, Is.Positive);
                Assert.That(after.Completed.Single(c => c.ObjectiveId == "10").Modifiers.Single().Value, Is.EqualTo(10));
                Assert.That(app.RestorationArchiveUnlocked && app.HeadquartersRestored, Is.True);
                CollectionAssert.AreEqual(before.Receipts.Select(r => r.Id), after.Receipts.Select(r => r.Id));
            }

            internal string Row(CampaignSessionTests city, Schedule schedule)
            {
                var jobs = city.m_jobs.Where(j => j.PaymentSettled).ToArray();
                var delayed = jobs.Where(j => j.StartedAtUtcMs > j.QueuedAtUtcMs).ToArray();
                int away = delayed.Count(j => city.m_absences.Any(g =>
                    j.StartedAtUtcMs / 1000 - Epoch > g.from && j.StartedAtUtcMs / 1000 - Epoch <= g.to));
                if (Direct) Assert.That(city.m_peakQueue, Is.Zero);
                if (m_case == RewardCase.OneSlot) Assert.That(city.m_peakQueue, Is.EqualTo(1));
                var windows = city.m_windows;
                Assert.That(windows.Count, Is.EqualTo(10));
                Assert.That(m_builds, Is.EqualTo(jobs.Count(j => j.Kind == ConstructionJobKind.Build &&
                    j.QueuedAtUtcMs / 1000 - Epoch >= windows[6].End)));
                var goals = string.Join(",", windows.Select(w => w.End));
                return $"{schedule},{m_case},{goals},{city.m_visits},{jobs.Length},{delayed.Length},{away},{city.m_peakQueue}," +
                    FormattableString.Invariant($"{windows.Sum(w => w.Away) - city.m_capped},{city.m_capped},{m_offlineParts:0.###},{m_offlineData:0.###},") +
                    FormattableString.Invariant($"{m_hour06},{m_hour09},{m_energy:0.###},{m_scrapCap},{m_waterRate:0.###},{m_water:0.###},{m_food:0.###},{m_parts:0.###},{m_data:0.###},") +
                    FormattableString.Invariant($"{windows.Sum(w => w.Capacity)},{windows.Sum(w => w.Short)},{m_builds},{m_buildScrap:0.###},{m_parts60:0.###},{m_data60:0.###},{m_netParts60:0.###}");
            }
        }
    }
}

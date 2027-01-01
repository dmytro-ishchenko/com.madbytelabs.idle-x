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
        private enum Supply { Current, Parts1000, Food1000, SplitData, Data420, Data450 }
        private enum Preparation { Normal, Cleared, Storage, Both }
        private SupplyTrial m_supply;

        [TestCase(Schedule.Regular)]
        [TestCase(Schedule.Sparse)]
        [TestCase(Schedule.Active)]
        [TestCase(Schedule.MissedEvening)]
        public void CompareSupply(Schedule schedule) => RunSupply(schedule, false);

        [TestCase(Schedule.Regular)]
        [TestCase(Schedule.Sparse)]
        [TestCase(Schedule.Active)]
        [TestCase(Schedule.MissedEvening)]
        public void CompareGateFirstSupply(Schedule schedule) => RunSupply(schedule, true);

        private static void RunSupply(Schedule schedule, bool gateFirst)
        {
            var rows = new List<string>
            {
                "schedule,preparation,terms,goal05_s,goal06_s,goal07_s,elapsed06_s,elapsed07_s,combined_s," +
                "visit05,visit06,visit07,produced05,parts05,food05,data05,capacity05,stock06_s,produced06," +
                "parts_after06,food_after06,data_after06,stock07_s,data_after07,ring_done_s,capacity_block_s"
            };
            foreach (Preparation prep in Enum.GetValues(typeof(Preparation)))
            foreach (Supply terms in Enum.GetValues(typeof(Supply)))
            {
                if (gateFirst && (prep == Preparation.Normal ||
                    terms is not (Supply.Current or Supply.Data420 or Supply.Data450))) continue;
                using var trial = new OpeningTrial();
                trial.ConfigureIndustry(Industry.HqFirst);
                var supply = new SupplyTrial(prep, terms, trial.Catalog, gateFirst);
                var city = new CampaignSessionTests
                {
                    m_trial = trial, m_industry = new IndustryTrial(Industry.HqFirst), m_supply = supply
                };
                city.Run(schedule, true, supply.PreClear ? Variant.EarlyClear : Variant.Standard);
                string row = supply.Row(city, schedule);
                rows.Add(row);
                Debug.Log("SUPPLY " + row);
            }
            string name = gateFirst ? "GateFirstSupply" : "Supply";
            File.WriteAllLines(Path.Combine("Library", $"{name}-{schedule}.csv"), rows);
        }

        private sealed class SupplyTrial
        {
            private readonly Preparation m_prep;
            private readonly Supply m_terms;
            private string m_at05, m_after06;
            private double m_produced;
            private float m_after07;
            private long m_ringDone;

            internal bool GateFirst { get; }
            internal bool PrepareStorage => m_prep is Preparation.Storage or Preparation.Both;
            internal bool PreClear => m_prep is Preparation.Cleared or Preparation.Both;

            internal SupplyTrial(Preparation prep, Supply terms, RestorationCatalog catalog, bool gateFirst)
            {
                GateFirst = gateFirst;
                m_prep = prep;
                m_terms = terms;
                var six = catalog.Objectives.Single(g => g.Id == "6");
                var seven = catalog.Objectives.Single(g => g.Id == "7");
                var data = seven.Delivery.Single(d => d.Resource == R.Data);
                switch (terms)
                {
                    case Supply.Parts1000:
                        six.Delivery.Single(d => d.Resource == R.Parts).Amount = 1000;
                        break;
                    case Supply.Food1000:
                        six.Delivery.Single(d => d.Resource == R.Food).Amount = 1000;
                        break;
                    case Supply.SplitData:
                        six.Delivery = six.Delivery.Append(new ResourceAmount { Resource = R.Data, Amount = 100 }).ToArray();
                        data.Amount = 200;
                        break;
                    case Supply.Data420: data.Amount = 420; break;
                    case Supply.Data450: data.Amount = 450; break;
                }
            }

            internal void ObserveSupply(CampaignSessionTests city, RestorationStatus status)
            {
                if (status.ObjectiveId != "6") return;
                var produced = status.Produced.Single(p => p.Resource == R.Parts);
                m_produced = produced.Current;
                if (m_at05 != null) return;
                var data = city.m_app.GetResourceBalance().Single(b => b.Type == R.Data);
                float Stock(R type) => city.m_app.UserResources.GetGameResourceValue(type);
                m_at05 = FormattableString.Invariant($"{m_produced:0.###},{Stock(R.Parts):0.###},{Stock(R.Food):0.###},{data.Stored:0.###},{data.Capacity:0.###}");
            }

            internal void CheckDebit(CampaignSessionTests city, RestorationQuote quote)
            {
                if (quote.ObjectiveId != "6" && quote.ObjectiveId != "7") return;
                var app = city.m_app;
                float Stock(R type) => app.UserResources.GetGameResourceValue(type);
                Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.StaleQuote));
                var saved = city.m_loader.Load(city.m_assets).Restoration;
                foreach (var line in quote.Balances)
                {
                    Assert.That(saved.Paid(quote.ObjectiveId, line.Resource), Is.EqualTo(line.Required));
                    Assert.That(Stock(line.Resource), Is.EqualTo(line.Current - line.Required).Within(.001));
                }
                Assert.That(app.UserBuildingsData.Economy.OfflineSeconds, Is.EqualTo(9 * 3600));
                if (quote.ObjectiveId == "6")
                {
                    Assert.That(m_produced, Is.GreaterThanOrEqualTo(1200));
                    m_after06 = FormattableString.Invariant($"{Stock(R.Parts):0.###},{Stock(R.Food):0.###},{Stock(R.Data):0.###}");
                    Assert.That(app.GetRestorationPreview().Step, Is.EqualTo(7));
                    Assert.That(saved.Receipts.Any(r => r.ObjectiveId == "7"), Is.False);
                }
                else
                {
                    m_after07 = Stock(R.Data);
                    Assert.That(app.UserBuildingsData.Economy.BuildCost(100), Is.EqualTo(85));
                }
            }

            internal void Verify(CampaignSessionTests city)
            {
                var ring = city.m_jobs.Single(j => j.Kind == ConstructionJobKind.ClearRubble && j.PlotId != city.m_gateId);
                Assert.That(ring.State, Is.EqualTo(ConstructionJobState.Completed));
                m_ringDone = ring.CompletesAtUtcMs / 1000 - Epoch;
                if (PreClear) Assert.That(m_ringDone, Is.LessThanOrEqualTo(city.m_windows[5].End));
                if (GateFirst)
                {
                    var gate = city.m_jobs.Single(j => j.Kind == ConstructionJobKind.ClearRubble && j.PlotId == city.m_gateId);
                    if (PreClear) Assert.That(ring.QueuedAtUtcMs, Is.GreaterThanOrEqualTo(gate.StartedAtUtcMs));
                    if (PrepareStorage)
                    {
                        var second = city.m_targets.Last(t => t.Type == BuildingType.Warehouse && t.Level == 1);
                        var job = city.m_jobs.Single(j => j.PlotId == second.PlotId && j.TargetLevel == 1);
                        Assert.That(job.QueuedAtUtcMs, Is.GreaterThanOrEqualTo(gate.StartedAtUtcMs));
                    }
                }
                var saved = city.m_loader.Load(city.m_assets).Restoration;
                foreach (string id in new[] { "6", "7" })
                {
                    Assert.That(saved.Completed.Count(c => c.ObjectiveId == id), Is.EqualTo(1));
                    Assert.That(saved.Receipts.Count(r => r.ObjectiveId == id), Is.EqualTo(1));
                }
                Assert.That(saved.CurrentObjectiveId, Is.EqualTo("8"));
            }

            internal string Row(CampaignSessionTests city, Schedule schedule)
            {
                var five = city.m_windows[4];
                var six = city.m_windows[5];
                var seven = city.m_windows[6];
                string prep = GateFirst ? "GateThen" + m_prep : m_prep.ToString();
                return $"{schedule},{prep},{m_terms},{five.End},{six.End},{seven.End}," +
                    $"{six.End - five.End},{seven.End - six.End},{seven.End - five.End}," +
                    $"{five.Visit},{six.Visit},{seven.Visit},{m_at05},{six.Affordable}," +
                    FormattableString.Invariant($"{m_produced:0.###},{m_after06},{seven.Affordable},{m_after07:0.###},") +
                    $"{m_ringDone},{six.Capacity + seven.Capacity}";
            }
        }
    }
}

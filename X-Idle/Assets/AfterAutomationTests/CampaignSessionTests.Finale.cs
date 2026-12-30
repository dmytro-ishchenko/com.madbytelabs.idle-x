using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Data.Enum;
using Data.Restoration;
using NUnit.Framework;
using UnityEngine;
using R = Data.Enum.GameResourceType;
using static Data.Enum.BuildingType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class CampaignSessionTests
    {
        public enum Finale
        {
            V1, V1Early, Late, WarehouseFirst, WorkshopFirst, Early, EarlyTower,
            LateParts, EarlyParts, LateData, EarlyData, Empty
        }

        private FinaleTrial m_finale;

        [TestCase(Schedule.Regular)]
        [TestCase(Schedule.Sparse)]
        [TestCase(Schedule.MissedEvening)]
        public void CompareFinale(Schedule schedule)
        {
            var cases = schedule == Schedule.Regular
                ? (Finale[])Enum.GetValues(typeof(Finale))
                : new[] { Finale.Late, Finale.Early, Finale.LateData, Finale.EarlyData };
            RunFinale(schedule, schedule.ToString(), cases);
        }

        // Separate continuous replays keep each case below the Editor's per-test timeout.
        [TestCase(Finale.Late)]
        [TestCase(Finale.Early)]
        [TestCase(Finale.LateParts)]
        [TestCase(Finale.LateData)]
        [TestCase(Finale.EarlyData)]
        public void CompareFinaleActive(Finale route) =>
            RunFinale(Schedule.Active, $"Active-{route}", new[] { route });

        private static void RunFinale(Schedule schedule, string report, IEnumerable<Finale> cases)
        {
            var rows = new List<string>
            {
                "schedule,route,parts_price,data_price,goal09_s,goal10_s,interval_s,visits,orders10," +
                "parts09,data09,warehouse16_s,workshop15_s,tower5_s,scrap_seen_s,stock_seen_s,first_ready_s," +
                "capacity_block_s,parts_cap,data_cap,parts_left,data_left,scrap_produced,upgrade_s"
            };
            foreach (var route in cases)
            {
                using var trial = new OpeningTrial();
                var industry = route is Finale.V1 or Finale.V1Early ? Industry.V1 : Industry.HqFirst;
                trial.ConfigureIndustry(industry);
                var finale = new FinaleTrial(route, trial.Catalog);
                var city = new CampaignSessionTests
                {
                    m_trial = trial, m_industry = new IndustryTrial(industry), m_finale = finale
                };
                var variant = route switch
                {
                    Finale.V1Early or Finale.Early or Finale.EarlyTower or Finale.EarlyParts or Finale.EarlyData
                        => Variant.PrepareFinale,
                    Finale.WarehouseFirst => Variant.PrepareWarehouse,
                    Finale.WorkshopFirst => Variant.PrepareWorkshop,
                    _ => Variant.Standard
                };
                city.Run(schedule, true, variant);
                var row = finale.Row(city, schedule);
                rows.Add(row);
                Debug.Log("FINALE " + row);
            }
            File.WriteAllLines(Path.Combine("Library", $"Finale-{report}.csv"), rows);
        }

        private sealed class FinaleTrial
        {
            private readonly Finale m_route;
            private readonly int m_partsPrice, m_dataPrice;
            private int? m_scrapSeen, m_ready;
            private double m_produced;
            private float m_startParts, m_startData, m_leftParts, m_leftData, m_partsCap, m_dataCap;
            private bool m_emptied;

            internal int? FirstReady => m_ready;
            internal bool EarlyTower => m_route == Finale.EarlyTower;

            internal FinaleTrial(Finale route, RestorationCatalog catalog)
            {
                m_route = route;
                var goal = catalog.Objectives.Single(o => o.Id == "10");
                Assert.That(goal.AllowPartialDelivery, Is.False);
                var parts = goal.Delivery.Single(d => d.Resource == R.Parts);
                var data = goal.Delivery.Single(d => d.Resource == R.Data);
                Assert.That((parts.Amount, data.Amount), Is.EqualTo((25000, 6000)));
                if (route is Finale.LateParts or Finale.EarlyParts) parts.Amount = 30000;
                if (route is Finale.LateData or Finale.EarlyData) data.Amount = 9000;
                m_partsPrice = parts.Amount;
                m_dataPrice = data.Amount;
            }

            internal void Observe(CampaignSessionTests city, RestorationStatus status)
            {
                if (status.ObjectiveId != "10") return;
                var scrap = status.Produced.Single(p => p.Resource == R.Scrap);
                m_produced = scrap.Current;
                if (scrap.Met) m_scrapSeen ??= city.m_now;
                if (status.IsReady) m_ready ??= city.m_now;
            }

            // Lose both resources after review in one isolated city. A later full
            // payment must use the same production chain without inventory grants.
            internal bool Deplete(CampaignSessionTests city, RestorationQuote quote)
            {
                if (m_route != Finale.Empty || m_emptied || quote.ObjectiveId != "10") return false;
                m_emptied = true;
                var app = city.m_app;
                app.UserResources.SetGameResource(R.Parts, 0);
                app.UserResources.SetGameResource(R.Data, 0);
                Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.InsufficientStock));
                Assert.That(app.HeadquartersRestored || app.RestorationArchiveUnlocked, Is.False);
                Assert.That(city.m_loader.Load(city.m_assets).Restoration.Receipts.Any(r => r.ObjectiveId == "10"), Is.False);
                city.RecordEligibility(app.GetRestorationPreview().Status);
                return true;
            }

            internal void AfterPayment(CampaignSessionTests city, RestorationQuote quote)
            {
                var app = city.m_app;
                float Stock(R type) => app.UserResources.GetGameResourceValue(type);
                if (quote.ObjectiveId == "9")
                {
                    m_startParts = Stock(R.Parts);
                    m_startData = Stock(R.Data);
                }
                if (quote.ObjectiveId != "10") return;
                Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.StaleQuote));
                var saved = city.m_loader.Load(city.m_assets).Restoration;
                Assert.That(saved.Receipts.Count, Is.EqualTo(8));
                Assert.That(saved.Paid("10", R.Parts), Is.EqualTo(m_partsPrice));
                Assert.That(saved.Paid("10", R.Data), Is.EqualTo(m_dataPrice));
                Assert.That(saved.Completed.Count(c => c.ObjectiveId == "10"), Is.EqualTo(1));
                foreach (var line in quote.Balances)
                    Assert.That(Stock(line.Resource), Is.EqualTo(line.Current - line.Required).Within(.002));
                var balances = app.GetResourceBalance();
                m_partsCap = balances.Single(b => b.Type == R.Parts).Capacity;
                m_dataCap = balances.Single(b => b.Type == R.Data).Capacity;
                m_leftParts = Stock(R.Parts);
                m_leftData = Stock(R.Data);
            }

            internal void CheckFinish(CampaignSessionTests city)
            {
                int end = city.m_windows[9].End;
                Assert.That(m_produced, Is.GreaterThanOrEqualTo(120000));
                Assert.That(m_scrapSeen, Is.Not.Null);
                Assert.That(m_ready, Is.Not.Null);
                Assert.That(m_partsCap, Is.GreaterThanOrEqualTo(m_partsPrice));
                Assert.That(m_dataCap, Is.GreaterThanOrEqualTo(m_dataPrice));
                if (m_route == Finale.Empty)
                {
                    Assert.That(m_emptied, Is.True);
                    Assert.That(end, Is.GreaterThan(m_ready.Value));
                }
                Assert.That(city.m_app.UserBuildingsData.Economy.Production(R.Parts, 100), Is.EqualTo(110));
            }

            internal string Row(CampaignSessionTests city, Schedule schedule)
            {
                var nine = city.m_windows[8];
                var ten = city.m_windows[9];
                int Deadline(BuildingType type, int level)
                {
                    string site = city.m_targets.First(t => t.Type == type && t.Level == level).PlotId;
                    var job = city.m_jobs.Single(j => j.PlotId == site && j.TargetLevel == level);
                    int end = (int)(job.CompletesAtUtcMs / 1000 - Epoch);
                    Assert.That(end, Is.InRange(1, ten.End));
                    return end;
                }
                int orders = city.m_jobs.Count(j => j.QueuedAtUtcMs / 1000 - Epoch >= nine.End);
                int upgrade = city.m_now - ten.End;
                Assert.That(upgrade, Is.Positive);
                return $"{schedule},{m_route},{m_partsPrice},{m_dataPrice},{nine.End},{ten.End},{ten.End - nine.End},{ten.Visit},{orders}," +
                    FormattableString.Invariant($"{m_startParts:0.###},{m_startData:0.###},") +
                    $"{Deadline(Warehouse, 16)},{Deadline(Workshop, 15)},{Deadline(RadioTower, 5)},{m_scrapSeen},{ten.Affordable},{m_ready}," +
                    FormattableString.Invariant($"{ten.Capacity},{m_partsCap},{m_dataCap},{m_leftParts:0.###},{m_leftData:0.###},{m_produced:0.###},{upgrade}");
            }
        }
    }
}

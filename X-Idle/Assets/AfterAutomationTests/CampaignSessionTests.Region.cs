using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Data.Enum;
using Data.Restoration;
using NUnit.Framework;
using UnityEngine;
using R = Data.Enum.GameResourceType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class CampaignSessionTests
    {
        private enum Region
        {
            StorageFirst, ProductionFirst, Prepared, TwoDirect, ThreeDirect, PrepareFinale,
            Water6000, Food14000, EmptyWater, EmptyFood
        }

        private RegionTrial m_region;

        [TestCase(Schedule.Regular)]
        [TestCase(Schedule.Sparse)]
        [TestCase(Schedule.MissedEvening)]
        public void CompareRegion(Schedule schedule) => RunRegion(schedule, schedule.ToString());

        // Ten continuous replays exceed the Editor's per-test timeout on this project.
        [TestCase(false)]
        [TestCase(true)]
        public void CompareRegionActive(bool economy) =>
            RunRegion(Schedule.Active, economy ? "Active-Economy" : "Active-Orders", economy);

        private static void RunRegion(Schedule schedule, string report, bool? economy = null)
        {
            var rows = new List<string>
            {
                "schedule,route,goal07_s,hq5_s,goal08_s,goal09_s,visit08,visit09,orders_after_hq5," +
                "orders09,delayed09,third_busy_s,third_away_s,capacity08_s,capacity09_s,stock08_s,stock09_s," +
                "store08,store09,water_after08,parts_after08,food_after09,data_after09,depleted_s,recovery_s"
            };
            foreach (Region route in Enum.GetValues(typeof(Region)))
            {
                bool economicTrial = route is Region.PrepareFinale or Region.Water6000 or Region.Food14000
                    or Region.EmptyWater or Region.EmptyFood;
                if (economy.HasValue && economicTrial != economy.Value) continue;
                if (schedule is Schedule.Sparse or Schedule.MissedEvening &&
                    route is not (Region.StorageFirst or Region.ProductionFirst or Region.TwoDirect or Region.ThreeDirect))
                    continue;

                using var trial = new OpeningTrial();
                trial.ConfigureIndustry(Industry.HqFirst);
                var region = new RegionTrial(route, trial.Catalog);
                var city = new CampaignSessionTests
                {
                    m_trial = trial,
                    m_industry = new IndustryTrial(Industry.HqFirst),
                    m_region = region
                };
                if (route == Region.Prepared)
                    city.m_supply = new SupplyTrial(Preparation.Both, Supply.Current, trial.Catalog, true);
                var variant = route switch
                {
                    Region.ProductionFirst => Variant.ProductionFirst,
                    Region.Prepared => Variant.EarlyClear,
                    Region.PrepareFinale => Variant.PrepareFinale,
                    _ => Variant.Standard
                };
                city.Run(schedule, true, variant);
                var row = region.Measure(city, schedule);
                rows.Add(row);
                Debug.Log("REGION " + row);
            }
            File.WriteAllLines(Path.Combine("Library", $"Region-{report}.csv"), rows);
        }

        private sealed class RegionTrial
        {
            private readonly Region m_route;
            private string m_store08, m_store09;
            private float m_water, m_parts, m_food, m_data;
            private int? m_depleted, m_recovery;
            internal int? RecoverySeconds => m_recovery;

            internal RegionTrial(Region route, RestorationCatalog catalog)
            {
                m_route = route;
                if (route == Region.Water6000)
                    catalog.Objectives[7].Delivery.Single(d => d.Resource == R.Water).Amount = 6000;
                if (route == Region.Food14000)
                    catalog.Objectives[8].Delivery.Single(d => d.Resource == R.Food).Amount = 14000;
            }

            // Limit player submissions only on 09. Never remove the earned crew or slots.
            internal void LimitOrders(ref int crews, ref int slots)
            {
                if (m_route is Region.TwoDirect or Region.ThreeDirect) slots = 0;
                if (m_route == Region.TwoDirect) crews = 2;
            }

            private bool Stress(string id) => (id == "8" && m_route == Region.EmptyWater) ||
                (id == "9" && m_route == Region.EmptyFood);

            // Simulate losing stock after review. Recovery uses normal production and visits.
            internal bool Deplete(CampaignSessionTests city, RestorationQuote quote)
            {
                if (m_depleted.HasValue || !Stress(quote.ObjectiveId)) return false;
                m_depleted = city.m_now;
                var type = m_route == Region.EmptyWater ? R.Water : R.Food;
                var other = quote.Balances.Single(b => b.Resource != type);
                var app = city.m_app;
                app.UserResources.SetGameResource(type, 0);
                Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.InsufficientStock));
                Assert.That(app.UserResources.GetGameResourceValue(other.Resource), Is.EqualTo(other.Current));
                Assert.That(city.m_loader.Load(city.m_assets).Restoration.Receipts.Any(r => r.ObjectiveId == quote.ObjectiveId), Is.False);
                var status = app.GetRestorationPreview().Status;
                Assert.That(status.IsReady, Is.False);
                city.RecordEligibility(status);
                return true;
            }

            internal void AfterPayment(CampaignSessionTests city, RestorationQuote quote)
            {
                if (quote.ObjectiveId == "7")
                {
                    city.m_industry.Verify(city);
                    city.m_supply?.Verify(city);
                }
                if (quote.ObjectiveId != "8" && quote.ObjectiveId != "9") return;
                var app = city.m_app;
                bool eight = quote.ObjectiveId == "8";
                float Stock(R type) => app.UserResources.GetGameResourceValue(type);
                Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.StaleQuote));
                var saved = city.m_loader.Load(city.m_assets).Restoration;
                foreach (var line in quote.Balances)
                {
                    Assert.That(saved.Paid(quote.ObjectiveId, line.Resource), Is.EqualTo(line.Required));
                    Assert.That(Stock(line.Resource), Is.EqualTo(line.Current - line.Required).Within(.002));
                }
                Assert.That(saved.CurrentObjectiveId, Is.EqualTo(eight ? "9" : "10"));
                Assert.That((app.CrewCount, app.QueueCapacity), Is.EqualTo((3, 2)));
                Assert.That(app.UserBuildingsData.Economy.OfflineSeconds, Is.EqualTo((eight ? 9 : 12) * 3600));
                if (Stress(quote.ObjectiveId)) m_recovery = city.m_now - m_depleted;
                var stores = app.UserBuildingsData.BuildingsMap.Values
                    .Where(b => b.Template?.BuildingContext.BuildingType == BuildingType.Warehouse)
                    .Select(b => b.Level).OrderByDescending(l => l).ToArray();
                Assert.That(stores.Length, Is.EqualTo(2));
                if (eight)
                {
                    m_store08 = string.Join("+", stores);
                    m_water = Stock(R.Water);
                    m_parts = Stock(R.Parts);
                }
                else
                {
                    m_store09 = string.Join("+", stores);
                    m_food = Stock(R.Food);
                    m_data = Stock(R.Data);
                }
            }

            internal string Measure(CampaignSessionTests city, Schedule schedule)
            {
                var seven = city.m_windows[6];
                var eight = city.m_windows[7];
                var nine = city.m_windows[8];
                var hq = city.m_jobs.Single(j => j.PlotId == city.m_hqId && j.TargetLevel == 5);
                int Seconds(long ms) => (int)(ms / 1000 - Epoch);
                int hqEnd = Seconds(hq.CompletesAtUtcMs);
                int afterHq = city.m_jobs.Count(j => j.QueuedAtUtcMs >= hq.CompletesAtUtcMs);
                var orders = city.m_jobs.Where(j => Seconds(j.QueuedAtUtcMs) >= eight.End).ToArray();
                int delayed = orders.Count(j => j.PaymentSettled && j.StartedAtUtcMs > j.QueuedAtUtcMs);

                // Clip paid work to 09, including orders that started earlier or finish later.
                var events = new SortedDictionary<int, int>();
                foreach (var job in city.m_jobs.Where(j => j.PaymentSettled))
                {
                    int start = Math.Max(eight.End, Seconds(job.StartedAtUtcMs));
                    int end = Math.Min(nine.End, Seconds(job.CompletesAtUtcMs));
                    if (end <= start) continue;
                    events[start] = events.GetValueOrDefault(start) + 1;
                    events[end] = events.GetValueOrDefault(end) - 1;
                }
                int last = eight.End, busy = 0, triple = 0, away = 0;
                foreach (var (time, change) in events)
                {
                    if (busy == 3)
                    {
                        triple += time - last;
                        foreach (var gap in city.m_absences)
                            away += Math.Max(0, Math.Min(time, gap.to) - Math.Max(last, gap.from));
                    }
                    busy += change;
                    Assert.That(busy, Is.InRange(0, 3));
                    last = time;
                }
                Assert.That(hqEnd, Is.InRange(seven.End, eight.End));
                Assert.That(afterHq, Is.Positive);
                if (m_route is Region.TwoDirect or Region.ThreeDirect) Assert.That(delayed, Is.Zero);
                if (m_route == Region.TwoDirect) Assert.That(triple, Is.Zero);
                if (m_route == Region.StorageFirst) Assert.That(triple, Is.Positive);
                if (m_route is Region.EmptyWater or Region.EmptyFood) Assert.That(m_recovery, Is.Positive);
                return $"{schedule},{m_route},{seven.End},{hqEnd},{eight.End},{nine.End},{eight.Visit},{nine.Visit},{afterHq}," +
                    $"{orders.Length},{delayed},{triple},{away},{eight.Capacity},{nine.Capacity},{eight.Affordable},{nine.Affordable}," +
                    FormattableString.Invariant($"{m_store08},{m_store09},{m_water:0.###},{m_parts:0.###},{m_food:0.###},{m_data:0.###},") +
                    $"{m_depleted},{m_recovery}";
            }
        }
    }
}

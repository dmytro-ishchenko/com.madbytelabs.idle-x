using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Data.Enum;
using Data.Events;
using Data.Model;
using Data.Narrative;
using NUnit.Framework;
using UnityEngine;
using R = Data.Enum.GameResourceType;
using static Data.Enum.BuildingType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class CampaignSessionTests
    {
        private enum Industry
        {
            V1, Approved, WorkshopScrap, WorkshopEnergy, TowerParts, TowerEnergy,
            Gate300, Gate180, HqFirst, FarmBeforeWorkshop, FarmWithHq, PreparePump, NoQueue, OneCrew
        }

        private IndustryTrial m_industry;

        [TestCase(Schedule.Regular)]
        [TestCase(Schedule.Active)]
        [TestCase(Schedule.Sparse)]
        public void CompareIndustry(Schedule schedule)
        {
            var rows = new List<string>
            {
                "schedule,trial,workshop_s,goal04_s,hq4_start_s,tower_start_s,tower_done_s,gate_start_s," +
                "gate_done_s,goal05_s,visit05,parallel05_s,parts_at_gate,data_at_gate,min_energy," +
                "workshop_input_limited_s,tower_input_limited_s,peak_queue,queued_starts,goal06_s,goal07_s,farm5_start_s"
            };
            foreach (Industry scenario in System.Enum.GetValues(typeof(Industry)))
            {
                using var trial = new OpeningTrial();
                trial.ConfigureIndustry(scenario);
                var city = new CampaignSessionTests { m_trial = trial, m_industry = new IndustryTrial(scenario) };
                var policy = scenario switch
                {
                    Industry.OneCrew => Variant.Serial,
                    Industry.NoQueue => Variant.NoQueue,
                    _ => Variant.Standard
                };
                city.Run(schedule, true, policy);
                string row = city.m_industry.Row(city, schedule);
                rows.Add(row);
                Debug.Log("INDUSTRY " + row);
            }
            File.WriteAllLines(Path.Combine("Library", $"Industry-{schedule}.csv"), rows);
        }

        private sealed partial class OpeningTrial
        {
            internal void ConfigureIndustry(Industry scenario)
            {
                if (scenario == Industry.V1) return;
                Configure(Opening.Hq69);
                var third = Catalog.Objectives[2];
                third.Buildings = third.Buildings.OrderByDescending(b => b.Building == WaterExtractor).ToArray();

                void ScaleInput(BuildingType producer, R resource)
                {
                    var inputs = CloneBuilding(producer).BuildingContext.ResourcesUse;
                    var input = inputs.Single(i => i.GameResource.GameResourceType == resource);
                    float amount = input.Amount * .75f;
                    string value = amount.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
                    JsonUtility.FromJsonOverwrite("{\"m_amount\":" + value + "}", input);
                    Assert.That(input.Amount, Is.EqualTo(amount).Within(.000001f));
                }

                switch (scenario)
                {
                    case Industry.WorkshopScrap: ScaleInput(Workshop, R.Scrap); break;
                    case Industry.WorkshopEnergy: ScaleInput(Workshop, R.Energy); break;
                    case Industry.TowerParts: ScaleInput(RadioTower, R.Parts); break;
                    case Industry.TowerEnergy: ScaleInput(RadioTower, R.Energy); break;
                    case Industry.Gate300:
                    case Industry.Gate180:
                        var times = Field<IDictionary<PlaceHolderType, int>>(Timers, "m_clearSeconds");
                        times[PlaceHolderType.IronworksDataGate] = scenario == Industry.Gate300 ? 300 : 180;
                        break;
                }
            }
        }

        private sealed class IndustryTrial
        {
            private readonly Industry m_scenario;
            private int m_shopLimited, m_towerLimited, m_gateCharges;
            private float m_parts, m_data, m_energy = float.PositiveInfinity;

            internal IndustryTrial(Industry scenario) => m_scenario = scenario;
            internal bool PreparePump => m_scenario is Industry.PreparePump or Industry.NoQueue or Industry.OneCrew;
            internal bool HqFirst => m_scenario == Industry.HqFirst || FarmWithHq || PreparePump;
            internal bool FarmWithHq => m_scenario == Industry.FarmWithHq;
            internal bool FarmBeforeWorkshop => m_scenario == Industry.FarmBeforeWorkshop;

            // Forecast the next production tick on a copy of the live stock. Full storage
            // and a missing input have different limits. Offline ticks are not sampled.
            internal void Sample(CampaignSessionTests city)
            {
                if (city.m_stage != 3 && city.m_stage != 4) return;
                foreach (var balance in city.m_app.GetResourceBalance())
                {
                    if (balance.Type == R.Energy) m_energy = Math.Min(m_energy, balance.Stored);
                    if (balance.Type != R.Parts && balance.Type != R.Data) continue;
                    if (!balance.Output.Entries.Any(e => e.Limit == RateLimit.Input)) continue;
                    if (balance.Type == R.Parts) m_shopLimited++;
                    else m_towerLimited++;
                }
            }

            internal void OpenGate(CampaignSessionTests city)
            {
                var app = city.m_app;
                float Stock(R type) => app.UserResources.GetGameResourceValue(type);
                float scrap = Stock(R.Scrap);
                m_parts = Stock(R.Parts);
                m_data = Stock(R.Data);
                app.UnlockPlaceHolder(new UnlockPlaceholderEventArgs(city.m_gateId));
                Assert.That(app.ActiveJobs.Count(j => j.PlotId == city.m_gateId), Is.EqualTo(1));
                Assert.That(scrap - Stock(R.Scrap), Is.EqualTo(150).Within(.001));
                Assert.That(m_parts - Stock(R.Parts), Is.EqualTo(10).Within(.001));
                Assert.That(m_data - Stock(R.Data), Is.EqualTo(10).Within(.001));
                m_gateCharges++;
            }

            internal void Verify(CampaignSessionTests city)
            {
                var saved = city.m_loader.Load(city.m_assets);
                const string signal = "story.restoration.5";
                Assert.That(m_gateCharges, Is.EqualTo(1));
                Assert.That(saved.Restoration.Completed.Count(c => c.ObjectiveId == "5"), Is.EqualTo(1));
                Assert.That(saved.Restoration.Receipts.Any(r => r.ObjectiveId == "5"), Is.False);
                Assert.That(saved.Dialogue.Decisions.Count(d => d.LineId == signal), Is.EqualTo(1));
                Assert.That(((IDialogueJournal)city.m_app).Entries.Count(e => e.Id == signal), Is.EqualTo(1));
                Assert.That((city.m_app.CrewCount, city.m_app.QueueCapacity), Is.EqualTo((2, 2)));
                if (m_scenario == Industry.PreparePump) Assert.That(city.m_peakQueue, Is.EqualTo(2));
                if (!city.UsesQueue) Assert.That(city.m_peakQueue, Is.Zero);
            }

            internal string Row(CampaignSessionTests city, Schedule schedule)
            {
                var jobs = city.m_jobs;
                ConstructionJob Order(BuildingType type, int level)
                {
                    string site = city.m_targets.First(t => t.Type == type).PlotId;
                    return jobs.Single(j => j.PlotId == site && j.TargetLevel == level);
                }
                long Start(ConstructionJob j) => j.StartedAtUtcMs / 1000 - Epoch;
                long End(ConstructionJob j) => j.CompletesAtUtcMs / 1000 - Epoch;
                var tower = Order(RadioTower, 1);
                var gate = jobs.Single(j => j.PlotId == city.m_gateId && j.Kind == ConstructionJobKind.ClearRubble);
                var windows = city.m_windows;
                // Only two crews are unlocked before 06. Intersect paid job intervals
                // with 05 to include simultaneous work during an absence.
                long parallel = 0;
                foreach (var job in jobs.Where(j => j.PaymentSettled))
                foreach (var other in jobs.TakeWhile(j => j != job).Where(j => j.PaymentSettled))
                {
                    long from = Math.Max(windows[3].End, Math.Max(Start(job), Start(other)));
                    long to = Math.Min(windows[4].End, Math.Min(End(job), End(other)));
                    parallel += Math.Max(0, to - from);
                }
                var farmId = city.m_targets.First(t => t.Type == EnergyFarm).PlotId;
                var farm = jobs.SingleOrDefault(j => j.PlotId == farmId && j.TargetLevel == 5 && j.PaymentSettled);
                long? farmStart = farm == null ? null : Start(farm);
                if (FarmBeforeWorkshop) Assert.That(farmStart, Is.LessThan(Start(Order(Workshop, 1))));
                if (FarmWithHq) Assert.That(farmStart, Is.InRange(Start(Order(MainBuilding, 4)), Start(tower)));
                int queued = jobs.Count(j => j.PaymentSettled && j.StartedAtUtcMs > j.QueuedAtUtcMs);
                Assert.That(gate.State, Is.EqualTo(ConstructionJobState.Completed));
                Assert.That(End(gate), Is.LessThanOrEqualTo(windows[4].End));
                return $"{schedule},{m_scenario},{End(Order(Workshop, 1))},{windows[3].End},{Start(Order(MainBuilding, 4))}," +
                    $"{Start(tower)},{End(tower)},{Start(gate)},{End(gate)},{windows[4].End},{windows[4].Visit},{parallel}," +
                    FormattableString.Invariant($"{m_parts:0.###},{m_data:0.###},{m_energy:0.###},") +
                    $"{m_shopLimited},{m_towerLimited},{city.m_peakQueue},{queued},{windows[5].End},{windows[6].End},{farmStart}";
            }
        }
    }
}

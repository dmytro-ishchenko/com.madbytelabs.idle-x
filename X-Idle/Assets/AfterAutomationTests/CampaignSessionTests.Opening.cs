using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Data.ContentLibrary;
using Data.ContentLibrary.Templates;
using Data.ContentLibrary.Templates.GameResources;
using Data.Enum;
using Data.Restoration;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using R = Data.Enum.GameResourceType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class CampaignSessionTests
    {
        public enum Opening
        {
            Standard, Hq92, Hq69, Warehouse15, Hq15Seconds, MoreStorage, Scrap40, Food35, Water40
        }

        private OpeningTrial m_trial;

        [TestCase(Schedule.Regular)]
        [TestCase(Schedule.Active)]
        public void CompareOpening(Schedule schedule)
        {
            var rows = new List<string>
            {
                "schedule,trial,hq2_cost,hq2_wait_s,hq2_done_s,scrap_cap_l1,goal01_s,goal02_s," +
                "scrap_left,first03_order_s,goal03_s,food_left,water_left,food15_seen_s,goal04_s,longest_before01_s,longest_after01_s"
            };
            foreach (Opening variant in System.Enum.GetValues(typeof(Opening)))
            {
                using var trial = new OpeningTrial();
                trial.Configure(variant);
                var city = new CampaignSessionTests { m_trial = trial };
                city.Run(schedule, true);
                string row = trial.Measure(city, schedule, variant);
                rows.Add(row);
                Debug.Log("OPENING " + row);
            }
            File.WriteAllLines(Path.Combine("Library", $"Opening-{schedule}.csv"), rows);
        }

        private sealed partial class OpeningTrial : IDisposable
        {
            internal readonly AssetLibrary Assets = Object.Instantiate(Resources.Load<AssetLibrary>("AssetLibrary"));
            internal readonly ConstructionBalanceTemplate Timers =
                Object.Instantiate(Resources.Load<ConstructionBalanceTemplate>("ConstructionBalance"));
            internal readonly RestorationCatalog Catalog = Object.Instantiate(RestorationCatalog.Load());
            private readonly List<BuildingTemplate> m_buildings = new();
            private GameResourcesTemplate m_scrap;
            private double m_after02, m_food, m_water;
            private float m_cost, m_cap;
            private int m_first03, m_recovery;
            private bool m_checkedHq3;

            internal int FirstOrder03 => m_first03;

            internal void VerifyHeadquarters(int expected)
            {
                Assert.That(m_cost, Is.EqualTo(expected).Within(.001));
                Assert.That(m_checkedHq3, Is.True);
            }

            // Cloning the library alone leaves its template references pointing at the assets.
            private static T Field<T>(Object owner, string name) =>
                (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);

            private BuildingTemplate CloneBuilding(BuildingType type)
            {
                Assert.That(Assets.TryGetBuildingTemplateByType(type, out var original), Is.True);
                var copy = Object.Instantiate(original);
                m_buildings.Add(copy);
                Field<IDictionary<string, BuildingTemplate>>(Assets, "m_buildingsMap")[original.Id] = copy;
                return copy;
            }

            internal void RestoreLegacyOpening(bool keepWaterFirst = false)
            {
                var hq = CloneBuilding(BuildingType.MainBuilding);
                JsonUtility.FromJsonOverwrite("{\"m_levelTwoCost\":0}", hq.BuildingContext.UpgradeCost.CostModels.Single());
                if (keepWaterFirst) return;
                Catalog.ContentVersion = 1;
                Array.Reverse(Catalog.Objectives[2].Buildings);
            }

            internal void Configure(Opening trial)
            {
                // Preserve the 4.4 one-variable comparisons against v1.
                if (trial != Opening.Hq69 && trial != Opening.Hq92) RestoreLegacyOpening();
                switch (trial)
                {
                    case Opening.Standard:
                    case Opening.Hq69:
                        break;
                    case Opening.Hq92:
                        var hq = CloneBuilding(BuildingType.MainBuilding);
                        JsonUtility.FromJsonOverwrite("{\"m_levelTwoCost\":92}", hq.BuildingContext.UpgradeCost.CostModels.Single());
                        break;
                    case Opening.Warehouse15:
                        var warehouse = CloneBuilding(BuildingType.Warehouse);
                        JsonUtility.FromJsonOverwrite("{\"m_cost\":15}", warehouse.BuildingContext.CreateCost.CostModels.Single());
                        break;
                    case Opening.Hq15Seconds:
                        Field<IDictionary<int, int>>(Timers, "m_hqSecondsByTargetLevel")[2] = 15;
                        break;
                    case Opening.MoreStorage:
                        Assert.That(Assets.TryGetGameResource(R.Scrap, out var original), Is.True);
                        m_scrap = Object.Instantiate(original);
                        JsonUtility.FromJsonOverwrite("{\"m_storageFactor\":1.5}", m_scrap);
                        Field<IDictionary<R, GameResourcesTemplate>>(Assets, "m_gameResourcesMap")[R.Scrap] = m_scrap;
                        break;
                    case Opening.Scrap40:
                        Catalog.Objectives[1].Delivery.Single(p => p.Resource == R.Scrap).Amount = 40;
                        break;
                    case Opening.Food35:
                        Catalog.Objectives[2].Delivery.Single(p => p.Resource == R.Food).Amount = 35;
                        break;
                    case Opening.Water40:
                        Catalog.Objectives[2].Delivery.Single(p => p.Resource == R.Water).Amount = 40;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(trial));
                }
            }

            internal void ObserveOpening(CampaignSessionTests city)
            {
                if (m_cost == 0 && city.m_stage == 0)
                {
                    var hq = city.m_app.UserBuildingsData.BuildingsMap[city.m_hqId];
                    m_cost = city.m_app.GetUpgradeBuildingContext(hq).RequirementsModel.Resources.Single().RequireAmount;
                }
                // Skipping the tutorial can complete 01 before ordering HQ2.
                if (!m_checkedHq3)
                {
                    var app = city.m_app;
                    var hq = app.UserBuildingsData.BuildingsMap[city.m_hqId];
                    if (hq.Level == 2 && !hq.IsBusy)
                    {
                        Assert.That(app.GetUpgradeBuildingContext(hq).RequirementsModel.Resources.Single().RequireAmount,
                            Is.EqualTo(230).Within(.001));
                        m_checkedHq3 = true;
                    }
                }
                if (city.m_stage == 3 && m_recovery == 0 && city.m_app.UserResources.GetGameResourceValue(R.Food) >= 15)
                    m_recovery = city.m_now;
            }

            internal void OnCompletion(CampaignSessionTests city, RestorationSave saved)
            {
                var app = city.m_app;
                switch (city.m_stage + 1)
                {
                    case 1:
                        m_cap = app.GetResourceBalance().Single(b => b.Type == R.Scrap).Capacity;
                        break;
                    case 2:
                        m_after02 = app.UserResources.GetGameResourceValue(R.Scrap);
                        m_first03 = city.m_jobs.Count;
                        break;
                    case 3:
                        m_food = app.UserResources.GetGameResourceValue(R.Food);
                        m_water = app.UserResources.GetGameResourceValue(R.Water);
                        break;
                    case 4:
                        Assert.That(saved.Receipts.Count, Is.EqualTo(3));
                        break;
                }
            }

            internal string Measure(CampaignSessionTests city, Schedule schedule, Opening trial)
            {
                var hq = city.m_jobs.Single(j => j.PlotId == city.m_hqId && j.TargetLevel == 2);
                var yard = city.m_jobs.First(j => j.TargetLevel == 2);
                var goals = city.m_windows;
                long first = city.m_jobs[m_first03].QueuedAtUtcMs / 1000 - Epoch;
                VerifyHeadquarters(trial == Opening.Hq69 ? 69 : trial == Opening.Hq92 ? 92 : 115);
                Assert.That(m_cap, Is.EqualTo(trial == Opening.MoreStorage ? 250 : 200));
                Assert.That(hq.DurationMs, Is.EqualTo(trial == Opening.Hq15Seconds ? 15000 : 30000));
                Assert.That(goals[0].End, Is.LessThanOrEqualTo(600));
                Assert.That(goals[1].End, Is.LessThan(900));
                Assert.That(first, Is.InRange((long)goals[1].End, 899L));
                Assert.That(m_recovery, Is.InRange(goals[2].End, goals[3].End));
                long wait = (hq.StartedAtUtcMs - yard.CompletesAtUtcMs) / 1000;
                long done = hq.CompletesAtUtcMs / 1000 - Epoch;
                return FormattableString.Invariant($"{schedule},{trial},{m_cost:0.##},{wait},{done},{m_cap},") +
                    FormattableString.Invariant($"{goals[0].End},{goals[1].End},{m_after02:0.###},{first},{goals[2].End},") +
                    FormattableString.Invariant($"{m_food:0.###},{m_water:0.###},{m_recovery},{goals[3].End},") +
                    $"{city.m_beforeFirst},{city.m_afterFirst}";
            }

            public void Dispose()
            {
                foreach (var building in m_buildings) Object.DestroyImmediate(building);
                if (m_scrap) Object.DestroyImmediate(m_scrap);
                Object.DestroyImmediate(Catalog);
                Object.DestroyImmediate(Assets);
                Object.DestroyImmediate(Timers);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Data;
using Data.ContentLibrary;
using Data.Enum;
using Data.Events;
using Data.Loader;
using Data.Model;
using Data.Narrative;
using Data.Persistent;
using Data.Processor;
using Data.Restoration;
using Data.Utility;
using NUnit.Framework;
using UnityEngine;
using static Data.Enum.BuildingType;
using R = Data.Enum.GameResourceType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class RestorationAuditTests
    {
        private sealed class OfflineClock : IProcessor
        {
            public bool IsStarted { get; private set; }
            public event Action OnProcess { add { } remove { } }
            public void StartProcess(float tickTime) => IsStarted = true;
            public void StopProcess() => IsStarted = false;
        }

        private static readonly R[] ResourcesInReport = { R.Scrap, R.Energy, R.Food, R.Water, R.Parts, R.Data };
        private readonly List<string> m_rows = new();
        private readonly Dictionary<R, decimal> m_cost = new();
        private readonly List<string> m_comparison = new();
        private readonly List<(int stage, string plot, ConstructionJobKind kind, string template, int level, long ms)> m_jobs = new();
        private bool m_control;
        private long m_available;
        private string SavePath => Path.Combine(m_folder, m_control ? "control" : "campaign", "SaveModel.json");
        private ApplicationData m_app;
        private AssetLibrary m_assets;
        private string m_folder;
        private long m_time;
        private long m_work;
        private double m_scrap;
        private double m_parts;

        [SetUp]
        public void SetUp()
        {
            m_folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            m_assets = Resources.Load<AssetLibrary>("AssetLibrary");
            m_comparison.Clear();
        }

        private void StartRoute(bool control)
        {
            m_control = control;
            m_jobs.Clear();
            m_available = 0;
            m_time = 1000;
            m_work = 0;
            m_scrap = m_parts = 0;
            m_rows.Clear();
            m_cost.Clear();
        }

        private void LoadCity()
        {
            m_app = new ApplicationData(new UserDataLoader(SavePath),
                new OfflineClock(), () => m_time, () => m_time, m_assets);
            m_app.InitApplicationData(null);
            m_app.SetCurrentDistrict(DistrictName.CityCore);
            ApplyControl();
        }

        // Both copies keep valid rewards and receipts. Suppress just the economic effects
        // on the control's runtime model after each grant or reload, before any further tick.
        private void ApplyControl()
        {
            if (m_control) m_app.UserBuildingsData.Economy = default;
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(m_folder))
                Directory.Delete(m_folder, true);
        }

        [TestCase(false, TestName = "FreshCityCompletesAllTenObjectivesWithSharedCrews")]
        [TestCase(true, TestName = "MigratedCityCompletesAllTenObjectivesWithSharedCrews")]
        public void CompleteCampaign(bool migrate)
        {
            StartRoute(control: false);
            RunRoute(migrate);
            if (migrate) return;

            var rewardedJobs = m_jobs.ToArray();
            StartRoute(control: true);
            RunRoute(migrate: false);
            CollectionAssert.AreEqual(rewardedJobs, m_jobs, "Different route, plot, level or duration");
            m_comparison.Insert(0, "economy,objective,available_s,completed_s,target_s,jobs,work_s,wait_s,job_costs,delivery," +
                "scrap_left,energy_left,food_left,water_left,parts_left,data_left,scrap_produced,parts_produced,save_bytes");
            File.WriteAllLines(Path.Combine("Library", "RestorationComparisonV2.csv"), m_comparison);
        }

        private void RunRoute(bool migrate)
        {
            LoadCity();
            Assert.That(m_app.CrewCount, Is.EqualTo(1));
            Assert.That(m_app.QueueCapacity, Is.Zero);
            var hq = m_app.UserBuildings.Single(b => b.Template.BuildingContext.BuildingType == MainBuilding);
            Assert.That(hq.Level, Is.EqualTo(1));
            var farm = Build(EnergyFarm);
            var yard = Build(ScrapYard);
            if (migrate)
            {
                // Reopen an actual pre-Protocol city with its starter production already online.
                m_app.SetPaused(true);
                var loader = new UserDataLoader(SavePath);
                var city = loader.Load(m_assets);
                var legacy = new SaveModel(city.Time, city.PlaceHolders, city.Buildings, city.Resources, 6,
                    city.Tutorial, city.Jobs) { Dialogue = city.Dialogue, NarrativeEvents = city.NarrativeEvents };
                Assert.That(loader.Save(legacy), Is.True);
                LoadCity();
                Assert.That(loader.Load(m_assets).SchemaVersion, Is.EqualTo(SaveModel.CurrentSchemaVersion));
                var models = m_app.UserBuildingsData.BuildingsMap;
                hq = models[hq.Id];
                farm = models[farm.Id];
                yard = models[yard.Id];
                m_scrap = m_parts = 0;
            }
            Upgrade(farm, 2);
            Upgrade(yard, 2);
            Checkpoint(1);

            var store = Build(Warehouse);
            Upgrade(store, 2);
            Upgrade(hq, 2);
            Checkpoint(2, (R.Scrap, 60));

            Upgrade(farm, 4);
            Upgrade(yard, 4);
            var pump = Build(WaterExtractor);
            var garden = Build(Greenhouse);
            Upgrade(pump, 3);
            Upgrade(garden, 3);
            Checkpoint(3, (R.Food, 50), (R.Water, 60));

            Assert.That(m_app.CanEnterDistrict(DistrictName.Ironworks), Is.False);
            Upgrade(hq, 3);
            Assert.That(m_app.CanEnterDistrict(DistrictName.Ironworks), Is.True);
            var shop = Build(Workshop);
            Upgrade(shop, 5);
            Checkpoint(4, (R.Parts, 150));

            Upgrade(store, 5);
            Upgrade(hq, 4);
            var radio = Build(RadioTower);
            var gate = Clear(DistrictName.Ironworks, PlaceHolderType.IronworksDataGate, PlaceHolderStatus.Blocked);
            Checkpoint(5);

            var second = Build(Warehouse, gate);
            AssertOpen(gate);
            Upgrade(store, 6);
            Upgrade(farm, 8);
            WaitFor(() => m_parts >= 1200, "1200 Parts produced");
            Checkpoint(6, (R.Parts, 700), (R.Food, 800));

            var ring = Clear(DistrictName.CityCore, PlaceHolderType.InnerRingB, PlaceHolderStatus.Locked);
            Assert.That(m_app.CanEnterDistrict(DistrictName.Ironworks), Is.True);
            AssertOpen(gate);
            AssertOpen(ring);
            Checkpoint(7, (R.Data, 300));

            Upgrade(hq, 5);
            long hq5 = m_time;
            int atHq5 = m_jobs.Count;
            Upgrade(store, 11);
            Upgrade(second, 4);
            Upgrade(shop, 10);
            Upgrade(pump, 8);
            Checkpoint(8, (R.Parts, 4500), (R.Water, 7000));

            Build(ScrapYard, ring);
            Upgrade(farm, 14);
            Upgrade(pump, 10);
            Upgrade(garden, 13);
            Upgrade(second, 13);
            Checkpoint(9, (R.Data, 3000), (R.Food, 16000));

            Upgrade(store, 16);
            Upgrade(shop, 15);
            Upgrade(radio, 5);
            Build(ScrapYard);
            WaitFor(() => m_scrap >= 120000, "120000 Scrap produced");
            Checkpoint(10, (R.Parts, 25000), (R.Data, 6000));

            Debug.Log($"RESTORATION_ROUTE control={m_control} migrated={migrate} hq5_s={hq5 - 1000} " +
                $"remaining_s={m_time - hq5} jobs_after_hq5={m_jobs.Count - atHq5} jobs={m_jobs.Count}");
            Assert.That(m_app.UserPlaceHolderData[gate].Status, Is.EqualTo(PlaceHolderStatus.Occupied));
            Assert.That(m_app.UserPlaceHolderData[ring].Status, Is.EqualTo(PlaceHolderStatus.Occupied));
            var final = ResourcesInReport.Select(Stock).ToArray();
            m_app.SetPaused(true);
            if (migrate)
            {
                // The pause rotated the committed finale into the backup. Lose the primary
                // in this isolated profile and recover the whole city without another payment.
                Assert.That(File.Exists(SavePath + ".bak"), Is.True);
                File.WriteAllText(SavePath, "{");
            }
            LoadCity();
            AssertOpen(gate);
            AssertOpen(ring);
            CollectionAssert.AreEqual(final, ResourcesInReport.Select(Stock));
            Assert.That(m_app.Restoration, Is.Null);
            Assert.That((m_app.CrewCount, m_app.QueueCapacity), Is.EqualTo((3, 2)));
            Assert.That(m_app.ActiveJobs, Is.Empty);
            Assert.That(m_app.HeadquartersRestored && m_app.RestorationArchiveUnlocked, Is.True);
            CollectionAssert.AreEquivalent(new[]
            {
                (R.Scrap, 60L), (R.Food, 16850L), (R.Water, 7060L),
                (R.Parts, 30350L), (R.Data, 9300L)
            }, m_app.GetRestorationDeliveries());
            Assert.That(((IDialogueJournal)m_app).Entries.First(e => e.Milestone != null).Id,
                Is.EqualTo("story.restoration.10"));
            Upgrade(m_app.UserBuildingsData.BuildingsMap[yard.Id], 5);
            Assert.That(m_app.Restoration, Is.Null);
            if (migrate) return;

            m_rows.Insert(0, "objective,elapsed_s,stage_work_s,occupied,free,stage_job_costs,delivery," +
                "cap_scrap,cap_energy,cap_food,cap_water,cap_parts,cap_data,min_scrap_produced,min_parts_produced");
            string file = m_control ? "RestorationAuditV2.csv" : "RestorationEconomyV2.csv";
            var report = Path.Combine("Library", file);
            File.WriteAllLines(report, m_rows);
            // Compare deterministic prices, durations, slots and capacities. Waiting and net output
            // depend on tick precision. The route itself checks the actual stock and output thresholds.
            var reference = File.ReadAllLines(Path.Combine("..", "Docs", file));
            CollectionAssert.AreEqual(reference.Select(StableColumns), m_rows.Select(StableColumns),
                $"Review the changed economy in {report}.");
        }

        private static string StableColumns(string row) =>
            string.Join(",", row.Split(',').Where((_, i) => i != 1 && i < 13));

        [Test]
        public void SecondWorkshopCanCloseTheFinalPartsGap()
        {
            Assert.That(m_assets.TryGetBuildingTemplateByType(Warehouse, out var warehouse), Is.True);
            Assert.That(m_assets.TryGetBuildingTemplateByType(Workshop, out var shop), Is.True);
            Assert.That(shop.BuildingContext.DuplicateModel.CanDuplicate, Is.True);
            Assert.That(shop.BuildingContext.DuplicateModel.MaxDuplicateAmount, Is.EqualTo(2));
            Assert.That(m_assets.TryGetGameResource(R.Parts, out var parts), Is.True);
            var stores = new[]
            {
                new BuildingModel("first", DistrictName.CityCore, warehouse, 16),
                new BuildingModel("second", DistrictName.Ironworks, warehouse, 1)
            };
            var one = DataUtility.GetResourceMaxCapacity(parts, 1, stores);
            Assert.That(one, Is.EqualTo(16920));
            Assert.That(one * 1.2f, Is.EqualTo(20304).Within(0.01));
            Assert.That(DataUtility.GetResourceMaxCapacity(parts, 2, stores), Is.EqualTo(33840));
        }

        // Hold the first warehouse fixed and find the lowest second level for the limiting resource.
        // Compare the original thresholds with the 02 storage reward.
        [TestCase(R.Food, 800, 5, 1, 1)]
        [TestCase(R.Water, 7000, 11, 4, 1)]
        [TestCase(R.Food, 16000, 11, 13, 12)]
        [TestCase(R.Parts, 25000, 16, 12, 9)]
        public void SecondWarehouseThreshold(R type, int delivery, int first, int baseline, int boosted)
        {
            Assert.That(m_assets.TryGetGameResource(type, out var resource), Is.True);
            Assert.That(m_assets.TryGetBuildingTemplateByType(Warehouse, out var warehouse), Is.True);
            Assert.That(warehouse.BuildingContext.DuplicateModel.MaxDuplicateAmount, Is.EqualTo(2));
            int Required(int percent) => Enumerable.Range(1, warehouse.BuildingContext.MaxLevel)
                .First(level => (DataUtility.GetCapacity(resource, first) + DataUtility.GetCapacity(resource, level))
                    * percent >= delivery * 100);
            Assert.That(Required(100), Is.EqualTo(baseline));
            Assert.That(Required(120), Is.EqualTo(boosted));
        }

        private float Stock(R type) => m_app.UserResources.GetGameResourceValue(type);

        private void Elapse(long seconds)
        {
            Assert.That(seconds, Is.InRange(1L, 28800L));
            var scrap = Stock(R.Scrap);
            var parts = Stock(R.Parts);
            m_app.SetPaused(true);
            m_time += seconds;
            m_app.SetPaused(false);
            // Net gains omit any output consumed in the same interval.
            m_scrap += Math.Max(0, (double)Stock(R.Scrap) - scrap);
            m_parts += Math.Max(0, (double)Stock(R.Parts) - parts);
        }

        private void WaitFor(Func<bool> ready, string reason)
        {
            foreach (int seconds in new[] { 30, 120, 600, 1800, 7200, 28800, 28800, 28800, 28800 })
            {
                if (ready())
                    return;
                Elapse(seconds);
            }

            if (!ready())
                Assert.Fail($"Objective {m_rows.Count + 1}, blocked on {reason}. " +
                    string.Join(", ", m_app.GetResourceBalance().Select(b => $"{b.Type} {b.Stored}/{b.Capacity}")));
        }

        private void Checkpoint(int id, params (R Type, float Amount)[] delivery)
        {
            Assert.That(id, Is.EqualTo(m_rows.Count + 1));
            WaitFor(() => delivery.All(item => Stock(item.Type) >= item.Amount), $"delivery {id}");
            var city = new UserDataLoader(SavePath).Load(m_assets);
            var objective = RestorationCatalog.Load().Objectives.Single(o => o.Id == id.ToString());
            var status = RestorationStatus.Evaluate(objective, city, m_assets, m_app.CanEnterDistrict);
            Assert.That(status.IsReady, Is.True, $"Objective {id} incomplete on the audited route");
            if (delivery.Length > 0)
            {
                var quote = m_app.GetRestorationQuote();
                Assert.That(quote.ObjectiveId, Is.EqualTo(objective.Id));
                CollectionAssert.AreEquivalent(delivery.Select(d => (d.Type, (int)d.Amount)), quote.Payment);
                Assert.That(m_app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.Completed));
                Assert.That(m_app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.StaleQuote));
            }
            var saved = new UserDataLoader(SavePath).Load(m_assets).Restoration;
            ApplyControl();
            Assert.That(saved.Completed.Count, Is.EqualTo(id));
            Assert.That(m_app.HeadquartersRestored, Is.EqualTo(id == 10));
            Assert.That(m_app.RestorationArchiveUnlocked, Is.EqualTo(id == 10));
            Assert.That(saved.Completed.Last().RewardId, Is.EqualTo(objective.Reward.Id));
            Assert.That(saved.Completed.Any(c => c.StoryPending), Is.False);
            CollectionAssert.AreEqual(saved.Completed.Select(c => RestorationStory.Id(c.ObjectiveId)),
                ((IDialogueJournal)m_app).Entries.Where(e => e.Milestone != null).Reverse().Select(e => e.Id));
            Assert.That(saved.Receipts.Count(r => r.ObjectiveId == objective.Id), Is.EqualTo(delivery.Length == 0 ? 0 : 1));
            Assert.That(saved.CurrentObjectiveId, Is.EqualTo(id == 10 ? null : (id + 1).ToString()));
            Assert.That(m_app.CrewCount, Is.EqualTo(id >= 8 ? 3 : id >= 4 ? 2 : 1), objective.Title);
            Assert.That(m_app.QueueCapacity, Is.EqualTo(id >= 5 ? 2 : 0), objective.Title);
            var plots = m_app.UserPlaceHolderData.Values.Where(p => m_app.CanEnterDistrict(p.DistrictOwner)).ToList();
            int occupied = plots.Count(p => p.Status == PlaceHolderStatus.Occupied);
            int free = plots.Count(p => p.Status == PlaceHolderStatus.Unlocked);
            var costs = string.Join(" ", ResourcesInReport.Where(r => m_cost.ContainsKey(r))
                .Select(r => m_cost[r].ToString("0.##", CultureInfo.InvariantCulture) + r));
            var paid = string.Join(" ", delivery.Select(d => $"{(int)d.Amount}{d.Type}"));
            var balance = m_app.GetResourceBalance();
            var caps = string.Join(",", ResourcesInReport.Select(r => balance.Single(b => b.Type == r)
                .Capacity.ToString(CultureInfo.InvariantCulture)));
            m_rows.Add($"{id:00},{m_time - 1000},{m_work},{occupied},{free},{costs},{paid},{caps}," +
                $"{(long)m_scrap},{(long)m_parts}");
            long completed = saved.Completed.Last().CompletedAtUtcMs / 1000 - 1000;
            Assert.That(completed, Is.EqualTo(m_time - 1000), $"Unexpected completion timestamp at {id}");
            long wait = completed - m_available - m_work;
            Assert.That(wait, Is.GreaterThanOrEqualTo(0));
            string Format(double amount) => amount.ToString("0.###", CultureInfo.InvariantCulture);
            string Output(R type) => Format(saved.Produced.Where(p => p.Resource == type).Sum(p => p.Amount));
            string stock = string.Join(",", ResourcesInReport.Select(type => Format(Stock(type))));
            string economy = m_control ? "base" : "rewarded";
            int jobs = m_jobs.Count(job => job.stage == id);
            m_comparison.Add($"{economy},{id:00},{m_available},{completed},{objective.TargetSeconds},{jobs}," +
                $"{m_work},{wait},{costs},{paid},{stock},{Output(R.Scrap)},{Output(R.Parts)},{new FileInfo(SavePath).Length}");
            m_available = completed;
            m_cost.Clear();
            m_work = 0;
        }

        private void Complete(string id, ConstructionJobKind kind, int level, Action submit)
        {
            var plot = m_app.UserPlaceHolderData[id];
            m_app.SetCurrentDistrict(plot.DistrictOwner);
            WaitFor(() =>
            {
                var before = ResourcesInReport.ToDictionary(r => r, Stock);
                submit();
                if (m_app.ActiveJobs.Count == 0)
                {
                    CollectionAssert.AreEqual(ResourcesInReport.Select(r => before[r]), ResourcesInReport.Select(Stock));
                    return false;
                }

                foreach (var type in ResourcesInReport)
                {
                    // Prices have up to two decimal places. Drop float noise from the stock delta.
                    var paid = Math.Round((decimal)(before[type] - Stock(type)), 2);
                    Assert.That(paid, Is.GreaterThanOrEqualTo(0m));
                    if (paid != 0)
                        m_cost[type] = m_cost.GetValueOrDefault(type) + paid;
                }
                return true;
            }, $"{kind} {id} L{level}");

            var job = m_app.ActiveJobs.Single();
            Assert.That(job.Kind, Is.EqualTo(kind));
            Assert.That(job.PlotId, Is.EqualTo(id));
            Assert.That(job.TargetLevel, Is.EqualTo(level));
            if (job.Kind == ConstructionJobKind.ClearRubble)
            {
                var city = new UserDataLoader(SavePath).Load(m_assets);
                var goal = RestorationCatalog.Load().Objectives.Single(o => o.Id == (m_rows.Count + 1).ToString());
                var status = RestorationStatus.Evaluate(goal, city, m_assets, m_app.CanEnterDistrict);
                Assert.That(status.Territory.Single(t => t.PlotId == id).Met, Is.False);
            }
            m_jobs.Add((m_rows.Count + 1, job.PlotId, job.Kind, job.BuildingTemplateId, level, job.DurationMs));
            var seconds = (job.DurationMs + 999) / 1000;
            m_work += seconds;
            Elapse(seconds);
            Assert.That(m_app.GetOfflineReward().CompletedJobs.Single().JobId, Is.EqualTo(job.JobId));
            Assert.That(job.State, Is.EqualTo(ConstructionJobState.Completed));
        }

        private BuildingModel Build(BuildingType type, string preferredId = null)
        {
            Assert.That(m_assets.TryGetBuildingTemplateByType(type, out var template), Is.True);
            var plot = m_app.UserPlaceHolderData.Values.Where(p => m_app.CanEnterDistrict(p.DistrictOwner) &&
                p.Status == PlaceHolderStatus.Unlocked && (preferredId == null || p.Id == preferredId))
                .OrderBy(p => p.DistrictOwner)
                .ThenBy(p => p.Id, StringComparer.Ordinal).FirstOrDefault();
            Assert.That(plot, Is.Not.Null, $"No open plot for {type} at objective {m_rows.Count + 1}");
            var args = new BuildingProcessEventArgs(plot.Id, template.Id, BuildingActionType.CreateBuildingRequest);
            Complete(plot.Id, ConstructionJobKind.Build, 1, () => m_app.BuildingProcess(args));
            var model = m_app.UserBuildingsData.BuildingsMap[plot.Id];
            Assert.That(model.Template.Id, Is.EqualTo(template.Id));
            Assert.That(model.Level, Is.EqualTo(1));
            return model;
        }

        private void Upgrade(BuildingModel model, int target)
        {
            for (int next = model.Level + 1; next <= target; next++)
            {
                if (model.Template.BuildingContext.BuildingType == MainBuilding)
                {
                    int price = next switch { 2 => 69, 3 => 230, 4 => 345, 5 => 460, _ => throw new ArgumentOutOfRangeException() };
                    var cost = m_app.GetUpgradeBuildingContext(model).RequirementsModel.Resources.Single();
                    Assert.That(cost.ResourceType, Is.EqualTo(R.Scrap));
                    Assert.That(cost.RequireAmount, Is.EqualTo(price).Within(.001));
                }
                var args = new BuildingProcessEventArgs(m_app.UserPlaceHolderData[model.Id], model.Level);
                Complete(model.Id, ConstructionJobKind.Upgrade, next, () => m_app.BuildingProcess(args));
                Assert.That(model.Level, Is.EqualTo(next));
            }
        }

        private string Clear(DistrictName district, PlaceHolderType type, PlaceHolderStatus status)
        {
            var plot = m_app.UserPlaceHolderData.Values.Single(p => p.DistrictOwner == district && p.PlaceHolderType == type);
            Assert.That(plot.Status, Is.EqualTo(status));
            Assert.That(plot.Id, Is.EqualTo(type == PlaceHolderType.IronworksDataGate
                ? "8df548e0311657061adbf97" : "8de88d4dccca2d89357a0c8"));
            Complete(plot.Id, ConstructionJobKind.ClearRubble, 0,
                () => m_app.UnlockPlaceHolder(new UnlockPlaceholderEventArgs(plot.Id)));
            Assert.That(m_app.UserPlaceHolderData[plot.Id].Status, Is.EqualTo(PlaceHolderStatus.Unlocked));
            return plot.Id;
        }

        private void AssertOpen(string id) =>
            Assert.That(m_app.UserPlaceHolderData[id].Status,
                Is.EqualTo(PlaceHolderStatus.Unlocked).Or.EqualTo(PlaceHolderStatus.Occupied));
    }
}

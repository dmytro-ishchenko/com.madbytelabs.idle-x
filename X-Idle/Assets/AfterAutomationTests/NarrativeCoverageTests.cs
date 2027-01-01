using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using After.Narrative.Editor;
using Data;
using Data.ContentLibrary;
using Data.Enum;
using Data.Events;
using Data.Loader;
using Data.Model;
using Data.Processor;
using NUnit.Framework;
using UnityEngine;
using static Data.Enum.BuildingType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class NarrativeCoverageTests
    {
        // Production and construction both advance through the real offline simulation.
        private sealed class OfflineClock : IProcessor
        {
            public bool IsStarted { get; private set; }
            public event Action OnProcess { add { } remove { } }
            public void StartProcess(float tickTime) => IsStarted = true;
            public void StopProcess() => IsStarted = false;
        }

        private string m_folder;
        private long m_seconds;
        private ApplicationData m_app;
        private AssetLibrary m_assets;
        private readonly List<string> m_rows = new();
        private readonly Dictionary<BuildingType, BuildingModel> m_built = new();

        [SetUp]
        public void CreateCity()
        {
            m_rows.Clear();
            m_built.Clear();
            m_folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            m_seconds = 1000;
            m_assets = Resources.Load<AssetLibrary>("AssetLibrary");
            m_app = new ApplicationData(new UserDataLoader(Path.Combine(m_folder, "SaveModel.json")),
                new OfflineClock(), () => m_seconds, () => m_seconds, m_assets);
            m_app.InitApplicationData(null);
            m_app.SetCurrentDistrict(DistrictName.CityCore);
            m_built.Add(MainBuilding, m_app.UserBuildings.Single(b =>
                b.Template.BuildingContext.BuildingType != DestroyedBuilding));
            Assert.That(m_built[MainBuilding].Template.BuildingContext.BuildingType, Is.EqualTo(MainBuilding));
            Assert.That(m_built[MainBuilding].Level, Is.EqualTo(1));
        }

        [TearDown]
        public void CleanUp()
        {
            if (Directory.Exists(m_folder))
                Directory.Delete(m_folder, true);
        }

        [Test]
        public void FreshCityReachesEveryReportedEvent()
        {
            Assert.That(m_app.CanEnterDistrict(DistrictName.Ironworks), Is.False);
            Assert.That(m_app.GetAvailableBuilding().Any(t =>
                t.BuildingContext.BuildingType is DestroyedBuilding or MainBuilding), Is.False);
            Build(EnergyFarm);
            Build(ScrapYard);
            Build(Warehouse);
            UpgradeTo(Warehouse, 2);
            UpgradeTo(MainBuilding, 2);
            UpgradeTo(EnergyFarm, 4);
            UpgradeTo(ScrapYard, 4);
            Build(WaterExtractor);
            Build(Greenhouse);
            Assert.That(m_app.CanEnterDistrict(DistrictName.Ironworks), Is.False);
            UpgradeTo(MainBuilding, 3);
            Assert.That(m_app.CanEnterDistrict(DistrictName.Ironworks), Is.True);
            Build(Workshop);
            Clear(DistrictName.CityCore, PlaceHolderStatus.Locked, PlaceHolderType.InnerRingB);
            UpgradeTo(Warehouse, 5);
            UpgradeTo(MainBuilding, 4);
            Build(RadioTower);
            Clear(DistrictName.Ironworks, PlaceHolderStatus.Blocked, PlaceHolderType.IronworksDataGate);
            m_rows.Add("clear.rubble,,,");
            UpgradeTo(MainBuilding, 5);

            var catalog = m_assets.Buildings.Select(t => t.BuildingContext)
                .Where(c => c.BuildingType != DestroyedBuilding).OrderBy(c => c.BuildingType).ToList();
            CollectionAssert.AreEquivalent(catalog.Select(c => c.BuildingType), m_built.Keys);
            foreach (var context in catalog)
                UpgradeTo(context.BuildingType, context.MaxLevel);

            var sites = m_app.UserPlaceHolderData.Values.Where(p => m_app.CanEnterDistrict(p.DistrictOwner));
            Assert.That(sites.Any(p => p.Status is PlaceHolderStatus.Locked or PlaceHolderStatus.Blocked), Is.False);
            foreach (var context in catalog)
                Dismantle(context.BuildingType);

            // All catalog keys occur once on this route, except the two sites sharing one rubble key.
            var events = m_app.NarrativeEvents;
            var manifest = NarrativeManifest.Load();
            CollectionAssert.AreEquivalent(manifest.Keys.Append("clear.rubble"),
                events.Select(entry => entry.EventKey));
            Assert.That(events.Select(entry => entry.EventId).Distinct().Count(), Is.EqualTo(events.Count));

            var report = Path.Combine("Library", "NarrativeCoverage.csv");
            m_rows.Sort(StringComparer.Ordinal);
            m_rows.Insert(0, "event_key,template_id,target_level,building_requirements");
            File.WriteAllLines(report, m_rows);
            CollectionAssert.AreEqual(File.ReadAllLines(Path.Combine("..", "Docs", "NarrativeCoverage.csv")),
                m_rows, $"Review the newly generated coverage in {report}.");
        }

        private void Elapse(long seconds)
        {
            m_app.SetPaused(true);
            m_seconds += seconds;
            m_app.SetPaused(false);
        }

        private void Complete(string id, ConstructionJobKind kind, int target, Action submit)
        {
            var plot = m_app.UserPlaceHolderData[id];
            Assert.That(m_app.CanEnterDistrict(plot.DistrictOwner), Is.True);
            m_app.SetCurrentDistrict(plot.DistrictOwner);
            submit();
            if (m_app.ActiveJobs.Count == 0)
            {
                // Allow the city to produce inputs, without injecting stock or bypassing the storage cap.
                Elapse(3600);
                submit();
            }

            Assert.That(m_app.ActiveJobs.Count, Is.EqualTo(1), $"{kind} {id} L{target} was rejected");
            var job = m_app.ActiveJobs.Single();
            Assert.That(job.PlotId, Is.EqualTo(id));
            Assert.That(job.Kind, Is.EqualTo(kind));
            Assert.That(job.TargetLevel, Is.EqualTo(target));
            Assert.That(job.DurationMs, Is.Positive);
            Elapse((job.DurationMs + 999) / 1000);
            Assert.That(m_app.GetOfflineReward().CompletedJobs.Single().JobId, Is.EqualTo(job.JobId));
            Assert.That(job.State, Is.EqualTo(ConstructionJobState.Completed));
            var entry = m_app.NarrativeEvents.Last();
            Assert.That(entry.EventId, Is.EqualTo(job.JobId));
            Assert.That(entry.District, Is.EqualTo(plot.DistrictOwner));
            Assert.That(entry.PlotId, Is.EqualTo(plot.Id));
            Assert.That(entry.PlotType, Is.EqualTo(plot.PlaceHolderType));
            Assert.That(entry.PreviousPlotStatus, Is.EqualTo(plot.Status));
            Assert.That(entry.TemplateId, Is.EqualTo(job.BuildingTemplateId));
            Assert.That(entry.PreviousLevel, Is.EqualTo(job.CurrentLevel));
            Assert.That(entry.TargetLevel, Is.EqualTo(target));
        }

        private void Build(BuildingType type)
        {
            Assert.That(m_assets.TryGetBuildingTemplateByType(type, out var template), Is.True);
            var plot = m_app.UserPlaceHolderData.Values.First(p => p.DistrictOwner == DistrictName.CityCore &&
                p.Status == PlaceHolderStatus.Unlocked);
            var args = new BuildingProcessEventArgs(plot.Id, template.Id, BuildingActionType.CreateBuildingRequest);
            Complete(plot.Id, ConstructionJobKind.Build, 1, () => m_app.BuildingProcess(args));
            var model = m_app.UserBuildingsData.BuildingsMap[plot.Id];
            Assert.That(model.Template.Id, Is.EqualTo(template.Id));
            Assert.That(model.Level, Is.EqualTo(1));
            m_built.Add(type, model);
            var gates = template.BuildingContext.CreateBuildingRequirements
                .Select(r => $"{r.BuildingType}>={r.RequiredLevel}");
            m_rows.Add($"build.{type},{template.Id},1,{string.Join(" & ", gates)}");
        }

        private void UpgradeTo(BuildingType type, int target)
        {
            var model = m_built[type];
            for (int next = model.Level + 1; next <= target; next++)
            {
                var args = new BuildingProcessEventArgs(m_app.UserPlaceHolderData[model.Id], model.Level);
                Complete(model.Id, ConstructionJobKind.Upgrade, next, () => m_app.BuildingProcess(args));
                Assert.That(model.Level, Is.EqualTo(next), $"{type} L{next}");
                var gates = model.Template.BuildingContext.UpgradeBuildingRequirements
                    .Select(r => $"{r.BuildingType}>={(next - 1) / r.LevelMultiplier + 1}");
                m_rows.Add($"upgrade.{type}.{next},{model.Template.Id},{next},{string.Join(" & ", gates)}");
            }
        }

        private void Clear(DistrictName district, PlaceHolderStatus status, PlaceHolderType type)
        {
            var plot = m_app.UserPlaceHolderData.Values.Single(p => p.DistrictOwner == district && p.HasRubble);
            Assert.That(plot.Status, Is.EqualTo(status));
            Assert.That(plot.PlaceHolderType, Is.EqualTo(type));
            Complete(plot.Id, ConstructionJobKind.ClearRubble, 0,
                () => m_app.UnlockPlaceHolder(new UnlockPlaceholderEventArgs(plot.Id)));
            Assert.That(m_app.UserPlaceHolderData[plot.Id].Status, Is.EqualTo(PlaceHolderStatus.Unlocked));
        }

        private void Dismantle(BuildingType type)
        {
            var model = m_built[type];
            var id = model.Id;
            var templateId = model.Template.Id;
            m_app.SetCurrentDistrict(model.DistrictOwner);
            m_app.BuildingProcess(new BuildingProcessEventArgs(id, templateId,
                BuildingActionType.DismantleBuildingRequest));
            var plot = m_app.UserPlaceHolderData[id];
            if (type == MainBuilding)
            {
                Assert.That(plot.Status, Is.EqualTo(PlaceHolderStatus.Occupied));
                Assert.That(plot.TemplateId, Is.EqualTo(templateId));
                return;
            }

            Assert.That(plot.Status, Is.EqualTo(PlaceHolderStatus.Unlocked));
            Assert.That(m_app.UserBuildingsData.BuildingsMap[id].Template.BuildingContext.BuildingType,
                Is.EqualTo(DestroyedBuilding));
            m_rows.Add($"dismantle.{type},{templateId},,");
        }
    }
}

#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using Data.ContentLibrary;
using Data.Enum;
using Data.Events;
using Data.Loader;
using NUnit.Framework;
using UnityEngine;

namespace MadByteLabs.After.Trailer
{
    public sealed class TrailerRouteTests
    {
        private sealed class TestFolder : IDisposable
        {
            private readonly string m_name = "AfterTrailerTest-" + Guid.NewGuid().ToString("N");
            internal string Root => Path.GetFullPath(Path.Combine(Path.GetTempPath(), m_name));

            public void Dispose()
            {
                var root = Root;
                if (Path.GetFileName(root) == m_name && Directory.Exists(root))
                    Directory.Delete(root, true);
            }
        }

        [Test]
        public void ProductionRoutePersistsAllFiveStages()
        {
            using var folder = new TestFolder();
            var route = new TrailerRoute(folder.Root);
            route.Prepare(4);
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            Assert.That(assets.TryGetBuildingTemplateByType(BuildingType.MainBuilding, out var hq), Is.True);
            Assert.That(assets.TryGetBuildingTemplateByType(BuildingType.RadioTower, out var radio), Is.True);
            var snapshots = Directory.GetParent(route.SavePath).Parent.FullName;
            long last = 0;
            for (int stage = 0; stage <= 4; stage++)
            {
                var save = new UserDataLoader(Path.Combine(snapshots, $"E{stage}.json")).Load(assets);
                Assert.That(save, Is.Not.Null, $"E{stage}");
                Assert.That(save.Time, Is.GreaterThan(last));
                last = save.Time;
                Assert.That(save.Buildings.Single(b => b.BuildingTemplateId == hq.Id).Level,
                    Is.EqualTo(Math.Max(1, stage)));
                Assert.That(save.Buildings.Any(b => b.BuildingTemplateId == radio.Id), Is.EqualTo(stage == 4));
                Assert.That(save.PlaceHolders.Count(p => p.PlaceHolderStatus == PlaceHolderStatus.Occupied),
                    Is.EqualTo(new[] { 1, 4, 6, 7, 8 }[stage]));
                if (stage == 4)
                    Assert.That(save.Resources.Single(r => r.ResourceType == GameResourceType.Data).Amount,
                        Is.Positive);
            }
        }

        [Test]
        public void ConstructionFinishesOnFrameNinetyBetweenProductionTicks()
        {
            using var folder = new TestFolder();
            var route = new TrailerRoute(folder.Root);
            route.Prepare(0);
            for (int i = 0; i < 17; i++)
                route.Frame();
            long started = route.Data.UtcMilliseconds;
            var farm = route.Data.GetAvailableBuilding().Single(t =>
                t.BuildingContext.BuildingType == BuildingType.EnergyFarm);
            route.Data.BuildingProcess(new BuildingProcessEventArgs(route.NextPlot().Id, farm.Id,
                BuildingActionType.CreateBuildingRequest));
            var building = route.Building(BuildingType.EnergyFarm);
            Assert.That(building.CompletesAtUtcMs, Is.EqualTo(started + 3000));
            route.Advance(2);
            for (int i = 0; i < 29; i++)
                route.Frame();
            Assert.That(building.IsBusy, Is.True);
            route.Frame();
            Assert.That(route.Data.UtcMilliseconds - started, Is.EqualTo(3000));
            Assert.That(building.IsBusy, Is.False);
            Assert.That(route.Stock(GameResourceType.Energy), Is.Zero);
            route.Step();
            Assert.That(route.Stock(GameResourceType.Energy), Is.Positive);
        }

        [Test]
        public void SessionsNeverReuseAnExistingSaveOrAcceptEscapingLabels()
        {
            using var folder = new TestFolder();
            var first = new TrailerRoute(folder.Root);
            first.Prepare(1);
            var checkpoint = File.ReadAllBytes(first.SavePath);
            var second = new TrailerRoute(folder.Root);
            Assert.That(second.SavePath, Does.StartWith(Path.Combine(folder.Root, "Saves") + Path.DirectorySeparatorChar));
            Assert.That(second.SavePath, Is.Not.EqualTo(first.SavePath));
            second.Prepare(0);
            Assert.Throws<InvalidOperationException>(() => second.Snapshot("../escape"));
            Assert.That(File.ReadAllBytes(first.SavePath), Is.EqualTo(checkpoint));
        }
    }
}
#endif

using System.IO;
using System.Linq;
using Data;
using Data.Enum;
using Data.Events;
using Data.Loader;
using Data.Model;
using Data.Restoration;
using Data.Utility;
using NUnit.Framework;
using UnityEngine;
using R = Data.Enum.GameResourceType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class CheckpointTests
    {
        private ApplicationData CityWithTwoCrews()
        {
            JsonUtility.FromJsonOverwrite("{\"m_crewCount\":1,\"m_queueCapacity\":0,\"m_fastTimers\":false}", m_balance);
            var city = PopulatedCheckpoint();
            city.Restoration.CurrentObjectiveId = "8";
            Assert.IsTrue(new UserDataLoader(m_path).Save(city));

            // Start after the saved 04 and 05 grants. Charge the same resource as clearance
            // so we can test affordability immediately after confirming the third crew.
            m_deliveryCatalog = Object.Instantiate(RestorationCatalog.Load());
            m_deliveryCatalog.Objectives = new[]
            {
                new RestorationObjective
                {
                    Id = "8", PreviousId = "5", Reward = Goal("8").Reward,
                    Delivery = new[] { new ResourceAmount { Resource = R.Scrap, Amount = 1 } }
                }
            };
            var app = ReloadDeliveryCity();
            Assert.That((app.CrewCount, app.QueueCapacity), Is.EqualTo((2, 2)));
            return app;
        }

        private static BuildingModel Headquarters(ApplicationData app) =>
            app.UserBuildings.Single(b => b.Template.BuildingContext.BuildingType == BuildingType.MainBuilding);

        private string OrderBuild(ApplicationData app, DistrictName district, BuildingType type)
        {
            app.SetCurrentDistrict(district);
            var plot = app.UserPlaceHolderData.Values.First(p => p.DistrictOwner == district &&
                p.Status == PlaceHolderStatus.Unlocked && !app.IsPlotReserved(p.Id));
            Assert.IsTrue(m_assets.TryGetBuildingTemplateByType(type, out var template));
            app.BuildingProcess(new BuildingProcessEventArgs(plot.Id, template.Id, BuildingActionType.CreateBuildingRequest));
            return plot.Id;
        }

        [Test]
        public void RestorationSharedSlotsSurviveOfflineDispatchAndResetWithTheCity()
        {
            var app = CityWithTwoCrews();
            Headquarters(app).SetLevel(3);
            app.UserResources.SetGameResource(R.Scrap, 200);
            app.UserResources.SetGameResource(R.Parts, 10);
            Build(app, BuildingType.EnergyFarm);
            var warehouse = OrderBuild(app, DistrictName.Ironworks, BuildingType.Warehouse);
            var yard = OrderBuild(app, DistrictName.CityCore, BuildingType.ScrapYard);
            var rubble = app.UserPlaceHolderData.Values.Single(p => p.DistrictOwner == DistrictName.CityCore && p.HasRubble);
            app.UnlockPlaceHolder(new UnlockPlaceholderEventArgs(rubble.Id));
            var extra = OrderBuild(app, DistrictName.CityCore, BuildingType.EnergyFarm);
            Assert.IsFalse(app.IsPlotReserved(extra));
            Assert.That(app.ActiveJobs.Last().PlotId, Is.EqualTo(warehouse));
            Assert.That(app.QueuedJobs.Select(j => j.PlotId), Is.EqualTo(new[] { yard, rubble.Id }));
            Assert.That(app.UserResources.GetGameResourceValue(R.Scrap), Is.EqualTo(175));

            var firstDeadline = app.ActiveJobs.Min(j => j.CompletesAtUtcMs);
            m_now = firstDeadline / 1000 + 1;
            app = ReloadDeliveryCity();
            Assert.That(app.ActiveJobs.Single(j => j.PlotId == yard).StartedAtUtcMs, Is.EqualTo(firstDeadline));
            Assert.That(app.ActiveJobs.Count, Is.EqualTo(2));
            Assert.That(app.QueuedJobs.Single().PlotId, Is.EqualTo(rubble.Id));
            m_now += 120;
            app = ReloadDeliveryCity();
            Assert.IsEmpty(app.ActiveJobs);
            Assert.IsEmpty(app.QueuedJobs);
            Assert.That(app.UserPlaceHolderData[rubble.Id].Status, Is.EqualTo(PlaceHolderStatus.Unlocked));
            Assert.That(app.UserResources.GetGameResourceValue(R.Parts), Is.Zero);

            app.ResetProgress();
            Assert.That((app.CrewCount, app.QueueCapacity), Is.EqualTo((1, 0)));
            Headquarters(app).SetLevel(5);
            Assert.That((app.CrewCount, app.QueueCapacity), Is.EqualTo((1, 0)));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RestorationThirdCrewRechecksStockAndRequirementsAfterCommit(bool loseRequirement)
        {
            var app = CityWithTwoCrews();
            var hq = Headquarters(app);
            hq.SetLevel(3);
            var farmId = Build(app, BuildingType.EnergyFarm);
            Advance(15);
            var farm = app.UserBuildingsData.BuildingsMap[farmId];
            Assert.IsTrue(DataUtility.TryGetUpgradeCosts(farm, out var upgrade));
            app.UserResources.SetGameResource(R.Scrap, 200);
            OrderBuild(app, DistrictName.Ironworks, BuildingType.Warehouse);
            OrderBuild(app, DistrictName.CityCore, BuildingType.ScrapYard);
            var paid = app.ActiveJobs.Select(j => (j.JobId, j.StartedAtUtcMs, j.CompletesAtUtcMs)).ToArray();
            int scrap = loseRequirement ? 175 : 150;
            app.UserResources.SetGameResource(R.Scrap, scrap);
            app.UserResources.SetGameResource(R.Parts, 10);
            var rubble = app.UserPlaceHolderData.Values.Single(p => p.DistrictOwner == DistrictName.CityCore && p.HasRubble);
            app.UnlockPlaceHolder(new UnlockPlaceholderEventArgs(rubble.Id));
            app.BuildingProcess(app.GetUpgradeBuildingContext(farm).Request);
            Assert.That(app.QueuedJobs.Count, Is.EqualTo(2));
            var blocked = app.QueuedJobs[0];
            var ready = app.QueuedJobs[1];
            if (loseRequirement)
                hq.SetLevel(1);

            var quote = app.GetRestorationQuote();
            Directory.CreateDirectory(m_path + ".tmp");
            Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.SaveFailed));
            Assert.That(app.CrewCount, Is.EqualTo(2));
            Assert.That(app.QueuedJobs.Count, Is.EqualTo(2));
            Assert.That(app.UserResources.GetGameResourceValue(R.Scrap), Is.EqualTo(scrap));
            Directory.Delete(m_path + ".tmp");

            Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.Completed));
            Assert.That(app.CrewCount, Is.EqualTo(3));
            Assert.That(app.QueuedJobs.Single(), Is.SameAs(blocked));
            Assert.IsFalse(blocked.PaymentSettled);
            Assert.That(app.ActiveJobs.Last(), Is.SameAs(ready));
            Assert.That(ready.StartedAtUtcMs, Is.EqualTo(m_now * 1000));
            Assert.That(app.UserResources.GetGameResourceValue(R.Scrap), Is.EqualTo(scrap - 1 - upgrade[R.Scrap]));
            Assert.That(app.UserResources.GetGameResourceValue(R.Parts), Is.EqualTo(10));

            if (!loseRequirement)
            {
                // Recover the instant between committing the reward and saving the dispatched job.
                Assert.That(Read(".bak").Jobs.Single(j => j.JobId == ready.JobId).State,
                    Is.EqualTo(ConstructionJobState.Queued));
                File.Copy(m_path + ".bak", m_path, true);
            }
            app = ReloadDeliveryCity();
            Assert.That((app.CrewCount, app.QueueCapacity), Is.EqualTo((3, 2)));
            Assert.That(app.ActiveJobs.Take(2).Select(j => (j.JobId, j.StartedAtUtcMs, j.CompletesAtUtcMs)), Is.EqualTo(paid));
            Assert.That(app.ActiveJobs.Last().JobId, Is.EqualTo(ready.JobId));
            Assert.That(app.ActiveJobs.Last().CompletesAtUtcMs, Is.EqualTo(ready.CompletesAtUtcMs));
            Assert.That(app.QueuedJobs.Single().JobId, Is.EqualTo(blocked.JobId));
            Assert.That(app.UserResources.GetGameResourceValue(R.Scrap), Is.EqualTo(scrap - 1 - upgrade[R.Scrap]));
            Headquarters(app).SetLevel(3);
            app.UserResources.SetGameResource(R.Scrap, 150);
            Advance(5);
            Assert.That(app.ActiveJobs.Single(j => j.JobId == blocked.JobId).StartedAtUtcMs, Is.EqualTo(ready.CompletesAtUtcMs));
            Assert.IsEmpty(app.QueuedJobs);
            Assert.That(app.UserResources.GetGameResourceValue(R.Parts), Is.Zero);
        }
    }
}

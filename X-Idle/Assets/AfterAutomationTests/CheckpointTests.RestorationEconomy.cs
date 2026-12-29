using System.IO;
using System.Linq;
using Data;
using Data.Enum;
using Data.Events;
using Data.Loader;
using Data.Model;
using Data.Persistent;
using Data.Restoration;
using Data.Utility;
using NUnit.Framework;
using UnityEngine;
using R = Data.Enum.GameResourceType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class CheckpointTests
    {
        // Keep only the requested snapshots and leave the next objective outside the live catalog.
        private ApplicationData EconomicCity(params string[] ids)
        {
            var save = UserData.CreateFresh(m_assets).ToSave(m_now);
            var catalog = RestorationCatalog.Load();
            foreach (string id in ids)
                catalog.Complete(save.Restoration, Goal(id), m_now * 1000);
            save.Restoration.CurrentObjectiveId = "future";
            Assert.IsTrue(new UserDataLoader(m_path).Save(save));
            return StartSession();
        }

        [TestCase(false, false, 1f)]
        [TestCase(true, false, 1.1f)]
        [TestCase(false, true, 1.1f)]
        [TestCase(true, true, 1.21f)]
        public void RestorationProductionMatchesPreviewsAndReload(bool energy, bool global, float factor)
        {
            var ids = new[] { energy ? "1" : null, global ? "10" : null };
            var app = EconomicCity(ids.Where(id => id != null).ToArray());
            var id = Build(app, BuildingType.EnergyFarm);
            Advance(3);
            var farm = app.UserBuildingsData.BuildingsMap[id];
            float rate = 4f * 1.05f * factor;
            var info = app.GetResourceInfoContext(R.Energy);
            Assert.That(info.CurrentProduction, Is.EqualTo(rate * 60).Within(0.0001));
            Assert.That(app.GetResourceBalance().Single(r => r.Type == R.Energy).Production,
                Is.EqualTo(rate * 60).Within(0.0001));
            var text = DataUtility.ValueToString(rate * 60);
            Assert.That(app.GetBuildingInfo(id).Effects.Single().Value, Is.EqualTo("+" + text + " /m"));
            var output = app.GetUpgradeBuildingContext(farm).OutputModel.Resource;
            Assert.That(output.CurrentOutput, Is.EqualTo(text + "/m"));
            Assert.That(output.NextOutput, Is.EqualTo(DataUtility.ValueToString(rate * 1.12f * 60) + "/m"));
            Advance(1);
            Assert.That(app.UserResources.GetGameResourceValue(R.Energy), Is.EqualTo(rate).Within(0.00001));
            app.SetPaused(true);
            m_now += 2;
            app = StartSession();
            Assert.That(app.UserResources.GetGameResourceValue(R.Energy), Is.EqualTo(3 * rate).Within(0.00001));
            Assert.That(Output(Read(), R.Energy), Is.EqualTo(3 * rate).Within(0.00001));
            Assert.That(StartSession().GetResourceInfoContext(R.Energy).CurrentProduction,
                Is.EqualTo(rate * 60).Within(0.0001));
        }

        [Test]
        public void RestorationWaterSavingOnlyAffectsRecipeDemand()
        {
            var app = EconomicCity("3", "10");
            Headquarters(app).SetLevel(2);
            app.UserResources.SetGameResource(R.Scrap, 45);
            app.UserResources.SetGameResource(R.Water, 10);
            var id = Build(app, BuildingType.Greenhouse);
            Assert.That(app.UserResources.GetGameResourceValue(R.Water), Is.Zero);
            Advance(3);
            app.UserResources.SetGameResource(R.Energy, 5);
            app.UserResources.SetGameResource(R.Water, 0.135f);
            Assert.That(app.GetResourceInfoContext(R.Water).CurrentUse, Is.EqualTo(8.1f).Within(0.0001));
            Assert.That(app.GetResourceInfoContext(R.Energy).CurrentUse, Is.EqualTo(30));
            var balance = app.GetResourceBalance();
            Assert.That(balance.Single(r => r.Type == R.Water).Consumption, Is.EqualTo(8.1f).Within(0.0001));
            var use = app.GetUpgradeBuildingContext(app.UserBuildingsData.BuildingsMap[id])
                .UseResourcesModels.Single(u => u.ResourceName == "Water");
            Assert.That(use.CurrentUse, Is.EqualTo("-8/m"));
            Assert.That(use.NextUse, Is.EqualTo("-9/m"));
            Assert.That(app.GetBuildingCondition(id).Efficiency, Is.EqualTo(1).Within(0.00001));
            Advance(1);
            Assert.That(app.UserResources.GetGameResourceValue(R.Water), Is.Zero.Within(0.00001));
            Assert.That(app.UserResources.GetGameResourceValue(R.Energy), Is.EqualTo(4.5f).Within(0.00001));
            Assert.That(app.UserResources.GetGameResourceValue(R.Food), Is.EqualTo(0.18f * 1.1f * 1.1f).Within(0.00001));
        }

        [Test]
        public void RestorationStorageUsesBothWarehousesAndClampsDismantleLoss()
        {
            var app = EconomicCity("2");
            Assert.That(app.GetResourceInfoContext(R.Scrap).StorageCapacity, Is.EqualTo(120));
            app.UserResources.SetGameResource(R.Scrap, 100);
            var yard = Build(app, BuildingType.ScrapYard);
            var first = Build(app, BuildingType.Warehouse);
            Build(app, BuildingType.Warehouse);
            Assert.That(app.GetResourceInfoContext(R.Scrap).StorageCapacity, Is.EqualTo(120));
            Advance(3);
            var store = app.UserBuildingsData.BuildingsMap[first];
            var upgrade = app.GetUpgradeBuildingContext(app.UserBuildingsData.BuildingsMap[yard]);
            Assert.That(upgrade.OutputModel.Storage.CurrentOutput, Is.EqualTo("480"));
            Assert.That(app.GetBuildingInfo(yard).Storage.Value, Is.EqualTo("480"));
            Assert.That(app.GetResourceBalance().Single(r => r.Type == R.Scrap).Capacity, Is.EqualTo(480));
            Assert.That(app.GetUpgradeBuildingContext(store).OutputModel.Storage.NextOutput, Is.EqualTo("300"));
            app.UserResources.SetGameResource(R.Scrap, 460);
            Assert.That(app.GetDismantleLoss(store).Single().Amount, Is.EqualTo(220));
            app.BuildingProcess(new BuildingProcessEventArgs(first, store.Template.Id,
                BuildingActionType.DismantleBuildingRequest));
            Assert.That(app.UserResources.GetGameResourceValue(R.Scrap), Is.EqualTo(240));
            app.ResetProgress();
            Assert.That(app.GetResourceInfoContext(R.Scrap).StorageCapacity, Is.EqualTo(100));
        }

        [Test]
        public void RestorationDiscountOnlyRepricesUnpaidWorkAfterSuccessfulDelivery()
        {
            JsonUtility.FromJsonOverwrite("{\"m_crewCount\":1,\"m_queueCapacity\":1}", m_balance);
            m_deliveryCatalog = Object.Instantiate(RestorationCatalog.Load());
            m_deliveryCatalog.Objectives = new[]
            {
                new RestorationObjective
                {
                    Id = "7", Reward = Goal("7").Reward,
                    Delivery = new[] { new ResourceAmount { Resource = R.Scrap, Amount = 1 } }
                }
            };
            var app = ReloadDeliveryCity();
            app.UserResources.SetGameResource(R.Scrap, 50);
            var first = Build(app, BuildingType.Warehouse);
            OrderBuild(app, DistrictName.CityCore, BuildingType.Warehouse);
            var waiting = app.QueuedJobs.Single();
            Assert.That(app.UserResources.GetGameResourceValue(R.Scrap), Is.EqualTo(25));
            app.UserResources.SetGameResource(R.Scrap, 22.25f);
            Advance(3);
            Assert.IsEmpty(app.ActiveJobs);
            var quote = app.GetRestorationQuote();
            Directory.CreateDirectory(m_path + ".tmp");
            Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.SaveFailed));
            Directory.Delete(m_path + ".tmp");
            Assert.IsFalse(waiting.PaymentSettled);
            Assert.That(app.UserResources.GetGameResourceValue(R.Scrap), Is.EqualTo(22.25f));
            Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.Completed));
            Assert.That(app.ActiveJobs.Single(), Is.SameAs(waiting));
            Assert.That(waiting.StartedAtUtcMs, Is.EqualTo(m_now * 1000));
            Assert.That(app.UserResources.GetGameResourceValue(R.Scrap), Is.Zero);
            app = ReloadDeliveryCity();
            Assert.That(app.UserResources.GetGameResourceValue(R.Scrap), Is.Zero);
            var store = app.UserBuildingsData.BuildingsMap[first];
            Assert.IsTrue(DataUtility.TryGetUpgradeCosts(store, out var upgrade));
            Assert.That(app.GetUpgradeBuildingContext(store).RequirementsModel.Resources.Single().RequireAmount,
                Is.EqualTo(upgrade[R.Scrap]));
            Assert.IsTrue(m_assets.TryGetBuildingTemplateByType(BuildingType.EnergyFarm, out var farm));
            Assert.IsEmpty(DataUtility.GetCreateCosts(app.UserBuildingsData, farm));
            Assert.IsTrue(m_assets.TryGetBuildingTemplateByType(BuildingType.Greenhouse, out var garden));
            var costs = app.GetCreateBuildingContext(garden).Resources.ToDictionary(r => r.ResourceType, r => r.RequireAmount);
            Assert.That(costs[R.Scrap], Is.EqualTo(38.25f));
            Assert.That(costs[R.Water], Is.EqualTo(8.5f));
        }

        [Test]
        public void RestorationStorageActivatesOnlyOnFinalPaymentAndKeepsTheAwardedValue()
        {
            m_deliveryCatalog = Object.Instantiate(RestorationCatalog.Load());
            m_deliveryCatalog.Objectives = new[] { m_deliveryCatalog.Objectives.Single(o => o.Id == "2") };
            DeliveryGoal.PreviousId = "";
            DeliveryGoal.Buildings = System.Array.Empty<BuildingCondition>();
            DeliveryGoal.AllowPartialDelivery = true;
            var app = ReloadDeliveryCity();
            app.UserResources.SetGameResource(R.Scrap, 30);
            Assert.That(app.ConfirmRestorationDelivery(app.GetRestorationQuote()), Is.EqualTo(DeliveryResult.Contributed));
            Assert.That(app.GetResourceInfoContext(R.Scrap).StorageCapacity, Is.EqualTo(100));
            app.UserResources.SetGameResource(R.Scrap, 30);
            Assert.That(app.ConfirmRestorationDelivery(app.GetRestorationQuote()), Is.EqualTo(DeliveryResult.Completed));
            Assert.That(app.GetResourceInfoContext(R.Scrap).StorageCapacity, Is.EqualTo(120));
            DeliveryGoal.Reward.Modifiers.Single().Value = 50;
            app.SaveTutorial(app.Tutorial);
            var restored = ReloadDeliveryCity();
            Assert.That(restored.GetResourceInfoContext(R.Scrap).StorageCapacity, Is.EqualTo(120));
            Assert.That(Read().Restoration.Completed.Single().Modifiers.Single().Value, Is.EqualTo(20));
        }

        [TestCase(8, -1)]
        [TestCase(8, 0)]
        [TestCase(8, 1)]
        [TestCase(9, -1)]
        [TestCase(9, 0)]
        [TestCase(9, 1)]
        [TestCase(12, -1)]
        [TestCase(12, 0)]
        [TestCase(12, 1)]
        public void RestorationOfflineCapOnlyLimitsProduction(int hours, int offset)
        {
            var app = hours == 8 ? EconomicCity() : hours == 9 ? EconomicCity("6") : EconomicCity("6", "9");
            Build(app, BuildingType.EnergyFarm);
            int cap = hours * 3600;
            // Finish just before the cap. One production tick fits before the boundary.
            var save = Read();
            var job = save.Jobs.Single();
            job.CompletesAtUtcMs = job.StartedAtUtcMs + (cap - 1) * 1000L;
            var site = save.Buildings.Single(b => b.Id == job.PlotId);
            save.Buildings[save.Buildings.IndexOf(site)] = new BuildingSaveModel(site.DistrictOwner,
                site.Id, site.BuildingTemplateId, site.Level, site.Construction, job.CompletesAtUtcMs);
            Assert.IsTrue(new UserDataLoader(m_path).Save(save));
            m_now += cap + offset;
            app = StartSession();
            var report = app.GetOfflineReward();
            Assert.That(report.Time, Is.EqualTo(cap + System.Math.Min(0, offset)));
            Assert.That(report.CompletedJobs.Single().CompletesAtUtcMs, Is.EqualTo(job.CompletesAtUtcMs));
            float expected = offset < 0 ? 0 : 4.2f;
            Assert.That(app.UserResources.GetGameResourceValue(R.Energy), Is.EqualTo(expected).Within(0.0001));
            Assert.That(StartSession().GetOfflineReward().Time, Is.Zero);
            Assert.That(Output(Read(), R.Energy), Is.EqualTo(expected).Within(0.0001));
        }
    }
}

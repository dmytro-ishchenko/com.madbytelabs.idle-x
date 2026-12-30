using System;
using System.IO;
using System.Linq;
using Data;
using Data.Enum;
using Data.Events;
using Data.Loader;
using Data.Model;
using Data.Narrative;
using Data.Persistent;
using Data.Restoration;
using NUnit.Framework;
using UnityEngine;
using static Data.Enum.BuildingType;
using R = Data.Enum.GameResourceType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class CampaignSessionTests
    {
        private Action<CampaignSessionTests, RestorationQuote> m_capture;

        // Each reopen uses the same checkpoint and timestamp but a fresh loader, clock and session.
        private sealed class VersionedCity : IDisposable
        {
            private readonly string m_folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            private string PathName => Path.Combine(m_folder, "SaveModel.json");
            private Clock m_ticks;
            private long m_time = Epoch;
            internal ApplicationData App { get; private set; }
            internal BuildingModel Hq => App.UserBuildings.Single(b => b.Template.BuildingContext.BuildingType == MainBuilding);
            internal float Scrap => App.UserResources.GetGameResourceValue(R.Scrap);

            internal void Open(OpeningTrial trial, SaveModel copy = null)
            {
                var loader = new UserDataLoader(PathName);
                if (copy != null)
                {
                    m_time = copy.Time;
                    Assert.That(loader.Save(copy), Is.True);
                }
                m_ticks = new Clock();
                App = new ApplicationData(loader, m_ticks, () => m_time, () => m_time, trial.Assets,
                    balance: trial.Timers, restoration: trial.Catalog);
                App.InitApplicationData(null);
                App.SetCurrentDistrict(DistrictName.CityCore);
            }

            internal void Advance(int seconds)
            {
                for (int i = 0; i < seconds; i++)
                {
                    m_time++;
                    m_ticks.Tick();
                }
            }

            internal void Order(BuildingType type)
            {
                var plot = App.UserPlaceHolderData.Values.First(p => p.DistrictOwner == DistrictName.CityCore &&
                    p.Status == PlaceHolderStatus.Unlocked);
                var template = App.GetAvailableBuilding().Single(t => t.BuildingContext.BuildingType == type);
                App.BuildingProcess(new BuildingProcessEventArgs(plot.Id, template.Id, BuildingActionType.CreateBuildingRequest));
                Assert.That(App.IsPlotReserved(plot.Id), Is.True);
            }

            internal SaveModel Read(OpeningTrial trial) => new UserDataLoader(PathName).Load(trial.Assets);

            internal void LosePrimary()
            {
                App.SetPaused(true);
                Assert.That(File.Exists(PathName + ".bak"), Is.True);
                File.WriteAllText(PathName, "{");
            }

            public void Dispose()
            {
                if (Directory.Exists(m_folder)) Directory.Delete(m_folder, true);
            }
        }

        private static OpeningTrial Terms(int version)
        {
            var trial = new OpeningTrial();
            Assert.That(trial.Catalog.ContentVersion, Is.EqualTo(2));
            if (version != 2)
            {
                trial.RestoreLegacyOpening();
                trial.Catalog.ContentVersion = version;
            }
            return trial;
        }

        [TestCase(1, 2, false)]
        [TestCase(1, 2, true)]
        [TestCase(2, 3, false)]
        [TestCase(2, 3, true)]
        public void CampaignTermsKeepPaidDeadlinesAndRepriceWaitingWork(int from, int to, bool waiting)
        {
            using var old = Terms(from);
            using var next = Terms(to);
            using var city = new VersionedCity();
            // The normal city has no queue at HQ1. Enable a waiting slot on both copies
            // to exercise the scheduler's unpaid order path independently of progression.
            foreach (var trial in new[] { old, next })
                JsonUtility.FromJsonOverwrite("{\"m_queueCapacity\":1}", trial.Timers);
            city.Open(old);
            city.App.UserResources.SetGameResource(R.Scrap, 25);
            city.Order(Warehouse);
            city.Advance(60);
            city.App.UserResources.SetGameResource(R.Scrap, 150);
            if (waiting) city.Order(EnergyFarm);
            var preview = city.App.GetUpgradeBuildingContext(city.Hq);
            int oldPrice = from == 1 ? 115 : 69;
            int newPrice = to == 2 ? 69 : 115;
            Assert.That(preview.RequirementsModel.Resources.Single().RequireAmount, Is.EqualTo(oldPrice).Within(.001));
            city.App.BuildingProcess(preview.Request);
            var order = (waiting ? city.App.QueuedJobs : city.App.ActiveJobs).Single();
            Assert.That(order.PlotId, Is.EqualTo(city.Hq.Id));
            city.Advance(5);
            city.App.SetPaused(true);
            city.Open(next);
            var resumed = (waiting ? city.App.QueuedJobs : city.App.ActiveJobs).Single();
            Assert.That(resumed.JobId, Is.EqualTo(order.JobId));
            Assert.That(resumed.CompletesAtUtcMs, Is.EqualTo(order.CompletesAtUtcMs));
            Assert.That(city.Scrap, Is.EqualTo(waiting ? 150 : 150 - oldPrice).Within(.001));
            if (waiting) city.Advance(10);
            int paid = waiting ? newPrice : oldPrice;
            Assert.That(city.App.ActiveJobs.Single().JobId, Is.EqualTo(order.JobId));
            Assert.That(city.Scrap, Is.EqualTo(150 - paid).Within(.001));
            city.Advance(waiting ? 30 : 25);
            Assert.That(city.Hq.Level, Is.EqualTo(2));
            Assert.That(city.App.GetUpgradeBuildingContext(city.Hq).RequirementsModel.Resources.Single().RequireAmount,
                Is.EqualTo(230).Within(.001));
            city.App.SetPaused(true);
            city.Open(next);
            Assert.That(city.Hq.Level, Is.EqualTo(2));
            Assert.That(city.Scrap, Is.EqualTo(150 - paid).Within(.001));
            Assert.That(city.App.ActiveJobs.Concat(city.App.QueuedJobs), Is.Empty);
        }

        [TestCase(1, 2)]
        [TestCase(2, 3)]
        public void CampaignTermsRequireFreshUpgradeReview(int from, int to)
        {
            using var old = Terms(from);
            using var next = Terms(to);
            using var city = new VersionedCity();
            city.Open(old);
            city.App.UserResources.SetGameResource(R.Scrap, 25);
            city.Order(Warehouse);
            city.Advance(60);
            city.App.UserResources.SetGameResource(R.Scrap, 150);
            var stale = city.App.GetUpgradeBuildingContext(city.Hq).Request;
            Assert.That(next.Assets.TryGetBuildingTemplateByType(MainBuilding, out var replacement), Is.True);
            city.Hq.SetTemplate(replacement);
            city.App.BuildingProcess(stale);
            Assert.That(city.App.ActiveJobs, Is.Empty);
            Assert.That(city.Scrap, Is.EqualTo(150));
            int price = to == 2 ? 69 : 115;
            city.App.UserResources.SetGameResource(R.Scrap, price - 1);
            Assert.That(city.App.GetUpgradeBuildingContext(city.Hq).CanUpgrade, Is.False);
            city.App.UserResources.SetGameResource(R.Scrap, price);
            var review = city.App.GetUpgradeBuildingContext(city.Hq);
            Assert.That(review.CanUpgrade, Is.True);
            city.App.BuildingProcess(review.Request);
            city.App.BuildingProcess(review.Request);
            Assert.That(city.Scrap, Is.Zero.Within(.001));
            Assert.That(city.App.ActiveJobs.Single().DurationMs, Is.EqualTo(30000));
        }

        [TestCase(1, 2)]
        [TestCase(2, 3)]
        public void CampaignTermsPreserveActiveAndCompletedCities(int from, int to)
        {
            using var source = Terms(from);
            using var target = Terms(to);
            int checkedCopies = 0;
            var route = new CampaignSessionTests
            {
                m_trial = source,
                m_industry = new IndustryTrial(Industry.HqFirst),
                m_finale = new FinaleTrial(Finale.Late, source.Catalog),
                m_capture = (city, quote) =>
                {
                    city.m_app.SaveTutorial(city.m_app.Tutorial);
                    var checkpoint = city.m_loader.Load(source.Assets);
                    Assert.That(checkpoint.Restoration.Completed.All(c => c.ContentVersion == from), Is.True);
                    using var copy = new VersionedCity();
                    copy.Open(target, checkpoint);
                    if (quote != null)
                        VerifyCurrentDelivery(copy, checkpoint, target, quote);
                    else
                        VerifyFinishedCity(copy, checkpoint, target);
                    checkedCopies++;
                }
            };
            route.Run(Schedule.Regular, true);
            source.VerifyHeadquarters(from == 1 ? 115 : 69);
            Assert.That(checkedCopies, Is.EqualTo(2));
            Debug.Log($"CAMPAIGN_TERMS {from}->{to} finish={route.m_windows[9].End} visits={route.m_visits}");
        }

        private static void VerifyCurrentDelivery(VersionedCity city, SaveModel before,
            OpeningTrial target, RestorationQuote oldReview)
        {
            var app = city.App;
            int version = target.Catalog.ContentVersion;
            var status = app.GetRestorationPreview().Status;
            Assert.That(status.ObjectiveId, Is.EqualTo("3"));
            Assert.That(status.Buildings.First().Building, Is.EqualTo(version == 2 ? WaterExtractor : Greenhouse));
            Assert.That(status.Buildings.All(b => b.Met), Is.True);
            Assert.That(app.ConfirmRestorationDelivery(oldReview), Is.EqualTo(DeliveryResult.StaleQuote));
            var fresh = app.GetRestorationQuote();
            CollectionAssert.AreEquivalent(oldReview.Payment, fresh.Payment);
            foreach (var balance in oldReview.Balances)
                Assert.That(app.UserResources.GetGameResourceValue(balance.Resource), Is.EqualTo(balance.Current).Within(.001));
            Assert.That(app.ConfirmRestorationDelivery(fresh), Is.EqualTo(DeliveryResult.Completed));
            Assert.That(app.ConfirmRestorationDelivery(fresh), Is.EqualTo(DeliveryResult.StaleQuote));
            city.LosePrimary();
            city.Open(target);
            Assert.That(city.App.Restoration.ObjectiveId, Is.EqualTo("4"));
            city.App.SaveTutorial(city.App.Tutorial);
            var after = city.Read(target).Restoration;
            Assert.That(after.Receipts.Count, Is.EqualTo(2));
            Assert.That(after.Receipts.First().Id, Is.EqualTo(before.Restoration.Receipts.Single().Id));
            Assert.That(after.Receipts.First().ContentVersion, Is.EqualTo(before.Restoration.Receipts.Single().ContentVersion));
            Assert.That(after.Receipts.Last().ContentVersion, Is.EqualTo(version));
            Assert.That(after.Completed.Select(c => c.ContentVersion),
                Is.EqualTo(before.Restoration.Completed.Select(c => c.ContentVersion).Append(version)));
            foreach (var line in fresh.Balances)
            {
                Assert.That(after.Paid("3", line.Resource), Is.EqualTo(line.Required));
                Assert.That(city.App.UserResources.GetGameResourceValue(line.Resource),
                    Is.EqualTo(line.Current - line.Required).Within(.001));
            }
        }

        private static void VerifyFinishedCity(VersionedCity city, SaveModel before, OpeningTrial target)
        {
            var app = city.App;
            Assert.That(app.GetRestorationQuote(), Is.Null);
            Assert.That(app.HeadquartersRestored && app.RestorationArchiveUnlocked, Is.True);
            Assert.That((app.CrewCount, app.QueueCapacity), Is.EqualTo((3, 2)));
            Assert.That(app.UserBuildingsData.Economy.OfflineSeconds, Is.EqualTo(12 * 3600));
            Assert.That(app.UserBuildingsData.Economy.Production(R.Parts, 100), Is.EqualTo(110));
            Assert.That(((IDialogueJournal)app).Entries.Count(e => e.Milestone != null), Is.EqualTo(10));
            app.SaveTutorial(app.Tutorial);
            var after = city.Read(target).Restoration;
            CollectionAssert.AreEqual(before.Restoration.Receipts.Select(r => (r.Id, r.ContentVersion, r.TimeMs)),
                after.Receipts.Select(r => (r.Id, r.ContentVersion, r.TimeMs)));
            CollectionAssert.AreEqual(before.Restoration.Completed.Select(c => (c.RewardId, c.ContentVersion, c.CompletedAtUtcMs)),
                after.Completed.Select(c => (c.RewardId, c.ContentVersion, c.CompletedAtUtcMs)));
            var yard = app.UserBuildings.First(b => b.Template.BuildingContext.BuildingType == ScrapYard && b.Level == 4);
            app.SetCurrentDistrict(yard.DistrictOwner);
            app.BuildingProcess(app.GetUpgradeBuildingContext(yard).Request);
            city.Advance(45);
            Assert.That(yard.Level, Is.EqualTo(5));
            Assert.That(city.Read(target).Restoration.Receipts.Count, Is.EqualTo(8));
        }
    }
}

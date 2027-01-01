using System.Linq;
using Data.Enum;
using Data.Events;
using Data.Model;
using Data.Restoration;
using NUnit.Framework;
using R = Data.Enum.GameResourceType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class CheckpointTests
    {
        [Test]
        public void RestorationInspectingProgressNeverReplacesAQuoteOrCommitsAPayment()
        {
            var app = DeliveryCity();
            var quote = app.GetRestorationQuote();
            var checkpoint = app.Restoration;
            app.UserResources.SetGameResource(R.Water, 70);
            var view = app.GetRestorationPreview();
            Assert.That(view.Status.ObjectiveId, Is.EqualTo(DeliveryGoal.Id));
            Assert.That(view.Status.Delivery.Single(d => d.Resource == R.Water).Current, Is.EqualTo(70));
            Assert.That(app.Restoration, Is.SameAs(checkpoint));
            Assert.That(Read().Restoration.Receipts, Is.Empty);
            Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.Completed));
            Assert.That(app.UserResources.GetGameResourceValue(R.Water), Is.EqualTo(10));
            Assert.That(app.GetRestorationPreview().Status.ObjectiveId, Is.EqualTo("4"));
            Assert.That(app.GetRestorationPreview().Unlocks.Single(), Is.EqualTo((UnlockKind.MinimumCrews, 2)));
        }

        [Test]
        public void RestorationLiveProductionPreviewDoesNotMintOrSaveOutput()
        {
            var app = StartSession();
            Build(app, BuildingType.EnergyFarm);
            Advance(3);
            var view = app.GetRestorationPreview();
            Assert.That((view.Step, view.Total), Is.EqualTo((1, 10)));
            Assert.That(view.Modifiers.Single(), Is.EqualTo((ModifierKind.EnergyProductionPercent, 10)));
            Assert.That(view.Status.Buildings.Single(b => b.Building == BuildingType.EnergyFarm).HighestLevel,
                Is.EqualTo(1));
            var before = app.UserResources.GetGameResourceValue(R.Energy);
            for (int i = 0; i < 10; i++)
                Assert.That(app.GetRestorationPreview().Status.IsReady, Is.False);
            Assert.That(app.UserResources.GetGameResourceValue(R.Energy), Is.EqualTo(before));
            Assert.That(Output(Read(), R.Energy), Is.Zero);
            Assert.That(Read().Restoration.Completed, Is.Empty);
        }

        [Test]
        public void RestorationCrossDistrictInspectionCannotOpenOrPayForTheGate()
        {
            var app = StartSession();
            Headquarters(app).SetLevel(4);
            var gate = Goal("5").Territory.Single().PlotId;
            var (requirements, seconds) = app.PreviewClearance(gate);
            Assert.That(seconds, Is.EqualTo(3), "The test profile uses fast timers.");
            Assert.That(requirements.Resources.Single(r => r.ResourceType == R.Data).RequireAmount, Is.EqualTo(10));
            Assert.That(requirements.Buildings.Select(b => b.BuildingType),
                Is.EquivalentTo(new[] { BuildingType.MainBuilding, BuildingType.RadioTower }));
            foreach (var cost in requirements.Resources)
                app.UserResources.SetGameResource(cost.ResourceType, cost.RequireAmount);
            Assert.IsFalse(app.PreviewClearance(gate).Requirements.CanUpgrade);
            Assert.IsTrue(m_assets.TryGetBuildingTemplateByType(BuildingType.RadioTower, out var tower));
            foreach (var cost in app.GetCreateBuildingContext(tower).Resources)
                app.UserResources.SetGameResource(cost.ResourceType, cost.Count + cost.RequireAmount);
            Build(app, BuildingType.RadioTower);
            Advance(3);
            Assert.IsTrue(app.PreviewClearance(gate).Requirements.CanUpgrade);
            app.UnlockPlaceHolder(new UnlockPlaceholderEventArgs(gate));
            Assert.IsEmpty(app.ActiveJobs);
            Assert.That(app.UserResources.GetGameResourceValue(R.Data), Is.EqualTo(10));
            app.SetCurrentDistrict(DistrictName.Ironworks);
            app.UnlockPlaceHolder(new UnlockPlaceholderEventArgs(gate));
            Assert.That(app.ActiveJobs.Single().Kind, Is.EqualTo(ConstructionJobKind.ClearRubble));
            Assert.That(app.UserResources.GetGameResourceValue(R.Data), Is.Zero);
        }
    }
}

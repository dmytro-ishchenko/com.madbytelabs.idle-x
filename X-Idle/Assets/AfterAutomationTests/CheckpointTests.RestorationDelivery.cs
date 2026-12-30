using System;
using System.IO;
using System.Linq;
using After.Restoration.Editor;
using Data;
using Data.Loader;
using Data.Narrative;
using Data.Persistent;
using Data.Restoration;
using NUnit.Framework;
using Object = UnityEngine.Object;
using R = Data.Enum.GameResourceType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class CheckpointTests
    {
        private RestorationCatalog m_deliveryCatalog;
        private RestorationObjective DeliveryGoal => m_deliveryCatalog.Objectives[0];

        [TearDown]
        public void ReleaseDeliveryCatalog()
        {
            if (m_deliveryCatalog)
                Object.DestroyImmediate(m_deliveryCatalog);
        }

        // A private copy starts at 03 with its buildings already accounted for. Keep its shared
        // Food stock/delivery rule, real prices and the next objective. Never edit the project asset.
        private ApplicationData DeliveryCity(bool partial = false, int water = 60, int reserve = 0)
        {
            m_deliveryCatalog = Object.Instantiate(RestorationCatalog.Load());
            m_deliveryCatalog.Objectives = m_deliveryCatalog.Objectives.Skip(2).Take(2).ToArray();
            DeliveryGoal.PreviousId = "";
            DeliveryGoal.Buildings = Array.Empty<BuildingCondition>();
            DeliveryGoal.AllowPartialDelivery = partial;
            if (reserve > 0)
                DeliveryGoal.ProtectedReserve = new[] { new ResourceAmount { Resource = R.Water, Amount = reserve } };

            var app = ReloadDeliveryCity();
            app.UserResources.SetGameResource(R.Food, 50);
            app.UserResources.SetGameResource(R.Water, water);
            app.SaveTutorial(app.Tutorial);
            return app;
        }

        private ApplicationData ReloadDeliveryCity()
        {
            m_ticks = new ManualTicks();
            var app = new ApplicationData(new UserDataLoader(m_path), m_ticks, () => m_now,
                () => m_realtime, m_assets, m_placeholders, balance: m_balance, restoration: m_deliveryCatalog);
            app.InitApplicationData(null);
            app.SetCurrentDistrict(Data.Enum.DistrictName.CityCore);
            return app;
        }

        private void AssertUnpaid(ApplicationData app, int water)
        {
            Assert.That(app.UserResources.GetGameResourceValue(R.Food), Is.EqualTo(50));
            Assert.That(app.UserResources.GetGameResourceValue(R.Water), Is.EqualTo(water));
            var save = Read();
            Assert.That(save.Restoration.CurrentObjectiveId, Is.EqualTo("3"));
            Assert.That(save.Restoration.Receipts, Is.Empty);
            Assert.That(save.Restoration.Completed, Is.Empty);
        }

        [Test]
        public void RestorationFullDeliveryNeedsOneExplicitConfirmation()
        {
            var app = DeliveryCity(water: 70, reserve: 10);
            var quote = app.GetRestorationQuote();
            Assert.That(quote.Result, Is.EqualTo(DeliveryResult.Ready));
            Assert.That(quote.CompletesObjective, Is.True);
            CollectionAssert.AreEquivalent(new[] { (R.Food, 50), (R.Water, 60) }, quote.Payment);
            AssertUnpaid(app, 70);

            Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.Completed));
            Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.StaleQuote));
            Assert.That(app.UserResources.GetGameResourceValue(R.Food), Is.Zero);
            Assert.That(app.UserResources.GetGameResourceValue(R.Water), Is.EqualTo(10));
            Assert.That(app.Restoration.ObjectiveId, Is.EqualTo("4"));
            var committed = Read();
            var receipt = committed.Restoration.Receipts.Single();
            var completion = committed.Restoration.Completed.Single();
            Assert.That(receipt.ObjectiveId, Is.EqualTo(completion.ObjectiveId));
            Assert.That(receipt.TimeMs, Is.EqualTo(completion.CompletedAtUtcMs));
            Assert.That(completion.StoryPending, Is.False);
            Assert.That(committed.Dialogue.Decisions.Single(d => RestorationStory.IsLine(d.LineId)).LineId,
                Is.EqualTo(RestorationStory.Id(completion.ObjectiveId)));
            Assert.That(completion.Modifiers.Single().Kind, Is.EqualTo(ModifierKind.RecipeWaterSavingPercent));
            Assert.That(committed.Resources.Single(r => r.ResourceType == R.Food).Amount, Is.Zero);
            Assert.That(Read(".bak").Restoration.Receipts, Is.Empty);
            var reopened = ReloadDeliveryCity();
            Assert.That(reopened.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.StaleQuote));
            Assert.That(Read().Restoration.Receipts.Single().Id, Is.EqualTo(receipt.Id));
            Assert.That(Read().Restoration.Completed.Count, Is.EqualTo(1));
        }

        [TestCase(59, 0, DeliveryResult.InsufficientStock)]
        [TestCase(60, 1, DeliveryResult.ProtectedReserve)]
        public void RestorationFullPaymentGuardsEveryResource(int water, int reserve, DeliveryResult blocked)
        {
            var app = DeliveryCity(water: water, reserve: reserve);
            Assert.That(app.Restoration.DeliveryAvailable, Is.False);
            var quote = app.GetRestorationQuote();
            Assert.That(quote.Result, Is.EqualTo(blocked));
            Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(blocked));
            AssertUnpaid(app, water);
        }

        [TestCase(59, DeliveryResult.InsufficientStock)]
        [TestCase(69, DeliveryResult.ProtectedReserve)]
        public void RestorationRechecksLiveBalancesBeforeTakingAnything(int water, DeliveryResult blocked)
        {
            var app = DeliveryCity(water: 70, reserve: 10);
            var quote = app.GetRestorationQuote();
            Assert.That(app.UserResources.TrySpend(new[] { (R.Water, (float)(70 - water)) }), Is.True);
            Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(blocked));
            AssertUnpaid(app, water);
        }

        [Test]
        public void RestorationRechecksTheConditionsEvenForPreviouslyReadyQuotes()
        {
            var app = DeliveryCity();
            var quote = app.GetRestorationQuote();
            app.UserResources.SetGameResource(R.Food, 49);
            Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.RequirementsNotMet));
            Assert.That(app.UserResources.GetGameResourceValue(R.Water), Is.EqualTo(60));
            Assert.That(Read().Restoration.Receipts, Is.Empty);
        }

        [TestCase("amount")]
        [TestCase("reward")]
        [TestCase("version")]
        [TestCase("replacement")]
        [TestCase("reset")]
        public void RestorationRejectsStaleQuotes(string change)
        {
            var app = DeliveryCity();
            var quote = app.GetRestorationQuote();
            switch (change)
            {
                case "amount": DeliveryGoal.Delivery[1].Amount--; break;
                case "reward": DeliveryGoal.Reward.Modifiers[0].Value++; break;
                case "version": m_deliveryCatalog.ContentVersion++; break;
                case "replacement": app.GetRestorationQuote(); break;
                case "reset": app.ResetProgress(); break;
            }
            Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.StaleQuote));
            Assert.That(Read().Restoration.Receipts, Is.Empty);
        }

        [Test]
        public void RestorationOfflineReturnNeverDebitsAnOpenQuote()
        {
            var app = DeliveryCity();
            var quote = app.GetRestorationQuote();
            app.SetPaused(true);
            Assert.That(app.GetRestorationQuote(), Is.Null);
            Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.NotRunning));
            m_now += 3600;
            app.SetPaused(false);
            Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.StaleQuote));
            AssertUnpaid(app, 60);
        }

        [Test]
        public void RestorationFailedWriteCanRetryWithoutAnInvisiblePayment()
        {
            var app = DeliveryCity();
            var quote = app.GetRestorationQuote();
            var previous = File.ReadAllText(m_path);
            Directory.CreateDirectory(m_path + ".tmp");
            Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.SaveFailed));
            Assert.That(File.ReadAllText(m_path), Is.EqualTo(previous));
            AssertUnpaid(app, 60);
            Directory.Delete(m_path + ".tmp");
            Advance(5);
            AssertUnpaid(app, 60);
            Assert.That(app.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.Completed));
            Assert.That(Read().Restoration.Receipts.Count, Is.EqualTo(1));
            Assert.That(Read().Restoration.Completed.Count, Is.EqualTo(1));
        }

        [Test]
        public void RestorationPartialPaymentSurvivesRestartAndKeepsTheSharedStockCredit()
        {
            var app = DeliveryCity(partial: true, water: 30, reserve: 10);
            var first = app.GetRestorationQuote();
            Assert.That(first.CompletesObjective, Is.False);
            CollectionAssert.AreEquivalent(new[] { (R.Food, 50), (R.Water, 20) }, first.Payment);
            app.UserResources.SetGameResource(R.Water, 40);
            Assert.That(app.ConfirmRestorationDelivery(first), Is.EqualTo(DeliveryResult.Contributed));
            Assert.That(Read().Dialogue.Decisions.Any(d => RestorationStory.IsLine(d.LineId)), Is.False);
            Assert.That(app.ConfirmRestorationDelivery(first), Is.EqualTo(DeliveryResult.StaleQuote));
            Assert.That(app.UserResources.GetGameResourceValue(R.Water), Is.EqualTo(20));
            Assert.That(Read().Restoration.Completed, Is.Empty);
            app = ReloadDeliveryCity();
            Assert.That(app.Restoration.ObjectiveId, Is.EqualTo("3"));
            Assert.That(app.Restoration.Stock.Single().Met, Is.True);
            Assert.That(app.Restoration.Stock.Single().Current, Is.Zero);
            Assert.That(app.Restoration.Delivery.Single(d => d.Resource == R.Water).Remaining, Is.EqualTo(40));
            app.UserResources.SetGameResource(R.Water, 50);
            var final = app.GetRestorationQuote();
            Assert.That(final.Payment.Single(), Is.EqualTo((R.Water, 40)));
            Assert.That(app.ConfirmRestorationDelivery(final), Is.EqualTo(DeliveryResult.Completed));
            var progress = Read().Restoration;
            Assert.That(progress.Receipts.Count, Is.EqualTo(2));
            Assert.That(progress.Paid("3", R.Food), Is.EqualTo(50));
            Assert.That(progress.Paid("3", R.Water), Is.EqualTo(60));
            Assert.That(progress.Completed.Count, Is.EqualTo(1));
            Assert.That(app.UserResources.GetGameResourceValue(R.Water), Is.EqualTo(10));
        }

        [Test]
        public void RestorationRejectsDuplicateReceiptsAndRecoversTheEntirePriorCity()
        {
            var app = DeliveryCity();
            app.ConfirmRestorationDelivery(app.GetRestorationQuote());
            var saved = Read();
            saved.Restoration.Receipts.Add(saved.Restoration.Receipts.Single());
            Assert.That(new UserDataLoader(m_path).Save(saved), Is.False);
            File.WriteAllText(m_path, new JsonSerializer().Serialize(saved));
            app = ReloadDeliveryCity();
            AssertUnpaid(app, 60);
            Assert.That(app.ConfirmRestorationDelivery(app.GetRestorationQuote()), Is.EqualTo(DeliveryResult.Completed));
            Assert.That(Read().Restoration.Receipts.Count, Is.EqualTo(1));
        }

        [Test]
        public void RestorationSchemaSevenPreservesHistoryAndStartsWithNoReceipts()
        {
            var checkpoint = PopulatedCheckpoint();
            var old = new SaveModel(checkpoint.Time, checkpoint.PlaceHolders, checkpoint.Buildings,
                checkpoint.Resources, 7, checkpoint.Tutorial, checkpoint.Jobs, checkpoint.Millisecond)
            {
                Restoration = checkpoint.Restoration,
                NarrativeEvents = checkpoint.NarrativeEvents,
                Dialogue = checkpoint.Dialogue
            };
            var oldJson = new JsonSerializer().Serialize(old).Replace(",\"Receipts\":[]", "")
                .Replace(",\"StoryPending\":false", "");
            Assert.That(oldJson, Does.Not.Contain("\"Receipts\""));
            Directory.CreateDirectory(m_folder);
            File.WriteAllText(m_path, oldJson);
            // Inspect the migration backup before entering City Core saves the HQ introduction.
            var app = CreateSession();
            app.InitApplicationData(null);
            var migrated = Read();
            Assert.That(migrated.SchemaVersion, Is.EqualTo(8));
            Assert.That(migrated.Restoration.CurrentObjectiveId, Is.EqualTo("6"));
            Assert.That(migrated.Restoration.Produced.Single().Amount, Is.EqualTo(400.125));
            Assert.That(migrated.Restoration.Completed.Count, Is.EqualTo(2));
            Assert.That(migrated.Restoration.Receipts, Is.Empty);
            Assert.That(Read(".bak").SchemaVersion, Is.EqualTo(7));
            app.SetCurrentDistrict(Data.Enum.DistrictName.CityCore);
            Assert.That(Read(".bak").SchemaVersion, Is.EqualTo(8));
            Assert.That(Read().Restoration.Completed.Count, Is.EqualTo(2));
        }

        [Test]
        public void RestorationMigratedOccupiedGateIsCreditedOnceEvenAfterAWriteFailure()
        {
            m_deliveryCatalog = Object.Instantiate(RestorationCatalog.Load());
            m_deliveryCatalog.Objectives = m_deliveryCatalog.Objectives.Skip(4).Take(2).ToArray();
            DeliveryGoal.PreviousId = "";
            var city = Data.Model.UserData.CreateFresh(m_assets).ToSave(m_now);
            Assert.That(m_assets.TryGetBuildingTemplateByType(Data.Enum.BuildingType.MainBuilding, out var hq), Is.True);
            Assert.That(m_assets.TryGetBuildingTemplateByType(Data.Enum.BuildingType.RadioTower, out var radio), Is.True);
            city.Buildings.Single(b => b.BuildingTemplateId == hq.Id).SetLevel(4);
            string gateId = DeliveryGoal.Territory.Single().PlotId;
            int index = city.PlaceHolders.FindIndex(p => p.Id == gateId);
            var gate = city.PlaceHolders[index];
            city.Buildings.Single(b => b.Id == gateId).SetBuildingId(radio.Id);
            city.PlaceHolders[index] = new PlaceHolderSaveModel(gate.DistrictOwner, gate.Id, radio.Id,
                gate.PlaceHolderType, Data.Enum.PlaceHolderStatus.Occupied);
            var legacy = new SaveModel(city.Time, city.PlaceHolders, city.Buildings, city.Resources, 6,
                city.Tutorial, city.Jobs) { Dialogue = city.Dialogue, NarrativeEvents = city.NarrativeEvents };
            Assert.That(new UserDataLoader(m_path).Save(legacy), Is.True);

            Directory.CreateDirectory(m_path + ".tmp");
            var app = ReloadDeliveryCity();
            Assert.That(Read().SchemaVersion, Is.EqualTo(6));
            Assert.That(app.Restoration, Is.Null);
            Directory.Delete(m_path + ".tmp");
            Advance(5);
            Assert.That(app.Restoration.ObjectiveId, Is.EqualTo("6"));
            Assert.That(app.UserResources.GetGameResourceValue(R.Data), Is.Zero);
            var reopened = ReloadDeliveryCity();
            var firstSignal = ((IDialogueFeed)reopened).Peek(Data.Enum.DistrictName.Ironworks);
            Assert.That(firstSignal.PlotId, Is.EqualTo(gateId));
            Assert.That(firstSignal.Speaker, Is.EqualTo("Iris"));
            var progress = Read().Restoration;
            Assert.That(progress.Receipts, Is.Empty);
            Assert.That(progress.Completed.Single().ObjectiveId, Is.EqualTo("5"));
            Assert.That(progress.Completed.Single().StoryPending, Is.False);
            Assert.That(Read().Dialogue.Decisions.Single(d => RestorationStory.IsLine(d.LineId)).LineId,
                Is.EqualTo(RestorationStory.Id("5")));
            var grant = progress.Completed.Single().Unlocks.Single();
            Assert.That(grant.Kind, Is.EqualTo(UnlockKind.MinimumQueueSlots));
            Assert.That(grant.Value, Is.EqualTo(2));
        }

        [Test]
        public void RestorationValidatorChecksReserveAndCapacityTogether()
        {
            DeliveryCity(reserve: 10);
            Assert.That(RestorationValidator.Check(m_deliveryCatalog), Is.Empty);
            DeliveryGoal.ProtectedReserve[0].Resource = R.Data;
            Assert.That(RestorationValidator.Check(m_deliveryCatalog), Is.Not.Empty);
            DeliveryGoal.ProtectedReserve[0].Resource = R.Water;
            DeliveryGoal.Delivery[1].Amount = int.MaxValue;
            Assert.That(RestorationValidator.Check(m_deliveryCatalog), Is.Not.Empty);
            DeliveryGoal.AllowPartialDelivery = true;
            Assert.That(RestorationValidator.Check(m_deliveryCatalog), Is.Empty);
        }
    }
}

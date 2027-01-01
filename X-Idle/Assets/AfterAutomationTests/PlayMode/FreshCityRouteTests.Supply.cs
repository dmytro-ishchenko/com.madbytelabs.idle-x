using System.Collections;
using System.Linq;
using Data.Enum;
using Data.Events;
using Data.Model;
using Data.Restoration;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using R = Data.Enum.GameResourceType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class FreshCityRouteTests
    {
        private enum SupplyRoute { None, Normal, Prepared420 }

        [UnityTest]
        public IEnumerator SupplyRequiresSeparateConfirmations() =>
            PlayOpening(69, true, 600, SupplyRoute.Normal);

        [UnityTest]
        public IEnumerator SupplyPreparedCityKeepsCreditAndPaysOnce() =>
            PlayOpening(69, true, 600, SupplyRoute.Prepared420);

        private IEnumerator PlaySupply(SupplyRoute route)
        {
            bool prepared = route == SupplyRoute.Prepared420;
            int price = prepared ? 420 : 300;
            var ring = m_data.UserPlaceHolderData.Values.Single(p =>
                p.PlaceHolderType == PlaceHolderType.InnerRingB && p.DistrictOwner == DistrictName.CityCore);
            // Continue the fresh-city route after both queued jobs started in the first absence.
            if (prepared) m_data.UnlockPlaceHolder(new UnlockPlaceholderEventArgs(ring.Id));
            yield return IndustryReturn(6 * 3600);
            Assert.That(m_data.GetOfflineReward().CompletedObjectives, Is.Empty);
            Assert.That(m_data.GetRestorationPreview().Step, Is.EqualTo(6));
            Assert.That(m_data.GetRestorationPreview().Status.IsReady, Is.True);
            Assert.That(m_data.UserPlaceHolderData[ring.Id].HasRubble, Is.EqualTo(!prepared));
            Assert.That(m_data.ActiveJobs, Is.Empty);
            m_popups.CloseAllPopups();
            yield return Ready("CityCore");

            float parts = Stock(R.Parts), food = Stock(R.Food);
            var first = m_data.GetRestorationQuote();
            yield return DeliverOpeningGoal("6", 0);
            Assert.That(m_data.ConfirmRestorationDelivery(first), Is.EqualTo(DeliveryResult.StaleQuote));
            Assert.That(Stock(R.Parts), Is.EqualTo(parts - 700).Within(.001));
            Assert.That(Stock(R.Food), Is.EqualTo(food - 800).Within(.001));
            Assert.That(m_data.UserBuildingsData.Economy.OfflineSeconds, Is.EqualTo(9 * 3600));
            Assert.That(m_data.GetRestorationPreview().Step, Is.EqualTo(7));
            Assert.That(m_data.GetRestorationPreview().Status.IsReady, Is.EqualTo(prepared));
            Assert.That(m_loader.Load(CityAssets).Restoration.Receipts.Any(r => r.ObjectiveId == "7"), Is.False);

            int confirmed = m_ticks.Seconds;
            if (!prepared)
            {
                m_data.UnlockPlaceHolder(new UnlockPlaceholderEventArgs(ring.Id));
                FinishJob(ring.Id, ConstructionJobKind.ClearRubble);
            }
            float data = Stock(R.Data);
            var second = m_data.GetRestorationQuote();
            yield return DeliverOpeningGoal("7", 0);
            Assert.That(m_data.ConfirmRestorationDelivery(second), Is.EqualTo(DeliveryResult.StaleQuote));
            Assert.That(Stock(R.Data), Is.EqualTo(data - price).Within(.001));
            Assert.That(m_ticks.Seconds - confirmed, Is.EqualTo(prepared ? 0 : 15));
            var saved = m_loader.Load(CityAssets).Restoration;
            Assert.That(saved.CurrentObjectiveId, Is.EqualTo("8"));
            Assert.That(saved.Paid("7", R.Data), Is.EqualTo(price));
            Assert.That(saved.Receipts.Count, Is.EqualTo(5));
            Assert.That(m_data.UserBuildingsData.Economy.BuildCost(100), Is.EqualTo(85));
            Debug.Log($"PLAY_SUPPLY {route} gap={m_ticks.Seconds - confirmed} data={price} receipts={saved.Receipts.Count}");
        }
    }
}

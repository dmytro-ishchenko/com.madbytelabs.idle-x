using System;
using System.Collections;
using System.Linq;
using Data.Restoration;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using R = Data.Enum.GameResourceType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class FreshCityRouteTests
    {
        [UnityTest]
        public IEnumerator RewardsEightHourReturn() => RewardReturn(8);

        [UnityTest]
        public IEnumerator RewardsNineHourReturn() => RewardReturn(9);

        [UnityTest]
        public IEnumerator RewardsTwelveHourReturnAndProductionBonus() => RewardReturn(12);

        private IEnumerator RewardReturn(int hours)
        {
            // Use the same empty, productive city in all three cases. Keep historical
            // grants intact and vary only the production window for this absence.
            yield return PrepareFinalDelivery(produceSupplies: true);
            Assert.That((Stock(R.Parts), Stock(R.Data)), Is.EqualTo((0f, 0f)));
            var projection = m_loader.Load(CityAssets).Restoration.Snapshot();
            foreach (var grant in projection.Completed)
                if ((hours < 12 && grant.ObjectiveId == "9") || (hours == 8 && grant.ObjectiveId == "6"))
                    grant.Modifiers = Array.Empty<RestorationModifier>();
            m_data.UserBuildingsData.Economy = new RestorationEconomy(projection);
            yield return IndustryReturn(13 * 3600);
            Assert.That(m_data.GetOfflineReward().Time, Is.EqualTo(hours * 3600));
            Assert.That(m_data.GetOfflineReward().CompletedObjectives, Is.Empty);
            Assert.That(m_data.GetRestorationPreview().Status.IsReady, Is.EqualTo(hours == 12));
            Assert.That(m_loader.Load(CityAssets).Restoration.Receipts.Count, Is.EqualTo(7));
            Debug.Log($"PLAY_REWARDS cap={hours} parts={Stock(R.Parts)} data={Stock(R.Data)}");
            m_popups.CloseAllPopups();
            yield return Ready("CityCore");
            if (hours != 12) yield break;

            yield return DeliverOpeningGoal("10", 0);
            // Fork the committed checkpoint for the rewarded minute. Run the same
            // minute on the live test city without the last production modifier.
            m_data.SetPaused(true);
            var progress = m_loader.Load(CityAssets).Restoration;
            var boosted = Reopen("rewarded-minute", 60);
            float parts = Stock(R.Parts), data = Stock(R.Data);
            var control = progress.Snapshot();
            control.Completed.Single(c => c.ObjectiveId == "10").Modifiers = Array.Empty<RestorationModifier>();
            m_data.UserBuildingsData.Economy = new RestorationEconomy(control);
            m_ticks.ElapseOffline(60);
            m_data.SetPaused(false);
            Assert.That(m_data.GetOfflineReward().Time, Is.EqualTo(60));
            Assert.That(boosted.GetOfflineReward().Time, Is.EqualTo(60));
            float normalData = Stock(R.Data) - data;
            float bonusData = boosted.UserResources.GetGameResourceValue(R.Data) - data;
            float normalParts = Stock(R.Parts) - parts;
            float bonusParts = boosted.UserResources.GetGameResourceValue(R.Parts) - parts;
            Assert.That(normalData, Is.Positive);
            Assert.That(bonusData, Is.EqualTo(normalData * 1.1f).Within(.03f));
            Assert.That(bonusParts, Is.GreaterThan(normalParts));
            Assert.That(boosted.RestorationArchiveUnlocked && m_data.RestorationArchiveUnlocked, Is.True);
            Assert.That(m_loader.Load(CityAssets).Restoration.Receipts.Count, Is.EqualTo(8));
            Debug.Log($"PLAY_REWARDS minute parts={normalParts}/{bonusParts} data={normalData}/{bonusData}");
        }
    }
}

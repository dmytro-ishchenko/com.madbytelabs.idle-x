using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Data.Enum;
using Data.Events;
using Data.Model;
using Data.Narrative;
using NUnit.Framework;
using TMPro;
using UI.Enum;
using UI.Popup.Create;
using UI.Popup.Locked;
using UnityEngine;
using UnityEngine.TestTools;
using R = Data.Enum.GameResourceType;
using static Data.Enum.BuildingType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class FreshCityRouteTests
    {
        [UnityTest]
        public IEnumerator IndustryFromFreshCityToTwoOfflineStarts() => PlayOpening(69, true, gateSeconds: 600);

        [UnityTest]
        public IEnumerator IndustryShortGateInForeground() => PlayOpening(69, true, gateSeconds: 180);

        private IEnumerator PlayIndustry(int gateSeconds)
        {
            // The session owns a clone of the duration table.
            if (gateSeconds == 180)
                Field<IDictionary<PlaceHolderType, int>>(m_balance, "m_clearSeconds")[PlaceHolderType.IronworksDataGate] = 180;

            // Continue the same city, with no inventory grants or pre-completed goals.
            for (int level = 2; level <= 5; level++) yield return AffordableUpgrade(Workshop);
            yield return DeliverOpeningGoal("4", 1800);
            Assert.That((m_data.CrewCount, m_data.QueueCapacity), Is.EqualTo((2, 0)));
            int industry = m_ticks.Seconds;
            var hq = Building(MainBuilding);
            var warehouse = Building(Warehouse);
            m_data.BuildingProcess(m_data.GetUpgradeBuildingContext(hq).Request);
            var longJob = m_data.ActiveJobs.Single();
            Assert.That(longJob.TargetLevel, Is.EqualTo(4));
            for (int level = 3; level <= 5; level++)
            {
                var upgrade = m_data.GetUpgradeBuildingContext(warehouse);
                Advance(900, upgrade.RequirementsModel.Resources);
                m_data.BuildingProcess(m_data.GetUpgradeBuildingContext(warehouse).Request);
                Assert.That(m_data.ActiveJobs.Count, Is.EqualTo(2));
                FinishJob(warehouse.Id, ConstructionJobKind.Upgrade);
                Assert.That(warehouse.Level, Is.EqualTo(level));
            }

            Assert.That(m_data.ActiveJobs.Single(), Is.SameAs(longJob));
            Advance((int)(longJob.RemainingMs(m_data.UtcMilliseconds) / 1000));
            Assert.That(hq.Level, Is.EqualTo(4));
            yield return null;
            // Workshop occupied the last starter site in City Core. Follow the
            // actual protocol shortcut into Ironworks instead of forcing a local plot.
            yield return OpenGoalPanel();
            TapTarget(m_popups.Restoration.Panel.Find("Action"));
            yield return Until(() => m_popups.IsShowing(PopupType.CreateBuilding), "radio tower site");
            var picker = Find<CreateBuildingPopup>();
            Assert.That(picker.Selection.Template.BuildingContext.BuildingType, Is.EqualTo(RadioTower));
            Assert.That(picker.Selection.IsAvailable, Is.True);
            Click(picker, "m_createButton");
            var tower = m_data.ActiveJobs.Single();
            Assert.That(tower.DistrictOwner, Is.EqualTo(DistrictName.Ironworks));
            FinishJob(tower.PlotId, ConstructionJobKind.Build);
            yield return Ready("Ironworks");
            int built = m_ticks.Seconds;
            for (int i = 0; i < 600 && Stock(R.Data) < 10; i++) m_ticks.Step();
            int accumulated = m_ticks.Seconds - built;
            Assert.That(Stock(R.Data), Is.GreaterThanOrEqualTo(10));
            yield return null;
            yield return OpenGoalPanel();
            TapTarget(m_popups.Restoration.Panel.Find("Action"));
            yield return Until(() => m_popups.IsShowing(PopupType.LockedPlaceHolder), "confirm gate in Ironworks");
            float scrap = Stock(R.Scrap), parts = Stock(R.Parts), data = Stock(R.Data);
            Click(Find<LockedPlaceholderPopup>(), "m_unlock");
            var gate = m_data.ActiveJobs.Single();
            Assert.That(gate.PlotId, Is.EqualTo(GateId));
            // A repeated request for the reserved site cannot pay for another clearance.
            m_data.UnlockPlaceHolder(new UnlockPlaceholderEventArgs(GateId));
            Assert.That(Stock(R.Scrap), Is.EqualTo(scrap - 150).Within(.001));
            Assert.That(Stock(R.Parts), Is.EqualTo(parts - 10).Within(.001));
            Assert.That(Stock(R.Data), Is.EqualTo(data - 10).Within(.001));
            yield return Ready("Ironworks");

            Assert.That(gate.DurationMs, Is.EqualTo(gateSeconds * 1000));
            if (gateSeconds == 600)
            {
                yield return IndustryReturn(gateSeconds);
                var report = m_data.GetOfflineReward();
                Assert.That(report.CompletedJobs.Single().JobId, Is.EqualTo(gate.JobId));
                Assert.That(report.CompletedObjectives.Single(), Is.EqualTo("Communication Network"));
                m_popups.CloseAllPopups();
                yield return Ready("Ironworks");
            }
            else
            {
                Advance(gateSeconds - 1);
                Assert.That(m_data.QueueCapacity, Is.Zero);
                Advance(1);
                Assert.That(gate.State, Is.EqualTo(ConstructionJobState.Completed));
                Assert.That(m_ticks.Seconds - built + tower.DurationMs / 1000, Is.EqualTo(564));
                yield return null;
            }
            Assert.That((m_data.CrewCount, m_data.QueueCapacity), Is.EqualTo((2, 2)));
            Assert.That(m_data.UserPlaceHolderData[GateId].HasRubble, Is.False);
            Assert.That(m_data.GetRestorationPreview().Step, Is.EqualTo(6));

            // Both districts share the two crews and both slots. Queue the pump and
            // power upgrades before leaving, then check their original IDs on return.
            Assert.That(CityAssets.TryGetBuildingTemplateByType(Warehouse, out var store), Is.True);
            m_data.BuildingProcess(new BuildingProcessEventArgs(GateId, store.Id, BuildingActionType.CreateBuildingRequest));
            Assert.That(m_data.ActiveJobs.Single().PlotId, Is.EqualTo(GateId));
            OpenMenu(MenuElement.CityOverview);
            yield return Ready("Map");
            yield return EnterCityCore();
            foreach (var building in new[] { warehouse, Building(EnergyFarm), Building(WaterExtractor) })
                m_data.BuildingProcess(m_data.GetUpgradeBuildingContext(building).Request);
            Assert.That(m_data.ActiveJobs.Count, Is.EqualTo(2));
            var queued = m_data.QueuedJobs.Select(j => j.JobId).ToArray();
            Assert.That(queued.Length, Is.EqualTo(2));
            yield return null;
            var hud = GameObject.Find("WorkQueueHud").transform;
            Assert.That(hud.Find("Busy").GetComponent<TMP_Text>().text, Is.EqualTo("2/2"));
            Assert.That(hud.Find("Waiting").GetComponent<TMP_Text>().text, Is.EqualTo("2/2"));
            yield return IndustryReturn(95);
            var second = m_data.GetOfflineReward();
            CollectionAssert.AreEqual(queued, second.StartedJobs.Select(j => j.JobId));
            Assert.That(second.CompletedObjectives, Is.Empty);
            Assert.That(m_data.QueuedJobs, Is.Empty);
            Assert.That(m_data.GetRestorationPreview().Step, Is.EqualTo(6));
            var saved = m_loader.Load(CityAssets);
            Assert.That(saved.Restoration.Completed.Count(c => c.ObjectiveId == "5"), Is.EqualTo(1));
            Assert.That(saved.Restoration.Receipts.Count, Is.EqualTo(3));
            Assert.That(saved.Dialogue.Decisions.Count(d => d.LineId == Signal), Is.EqualTo(1));
            Assert.That(((IDialogueJournal)m_data).Entries.Count(e => e.Id == Signal), Is.EqualTo(1));
            Debug.Log($"PLAY_INDUSTRY goal04={industry} tower={built} dataWait={accumulated} " +
                $"gate={gate.DurationMs / 1000} queuedStarts={second.StartedJobs.Count}");
            m_popups.CloseAllPopups();
            yield return Ready("CityCore");
        }

        private IEnumerator IndustryReturn(int seconds)
        {
            m_data.SetPaused(true);
            m_ticks.ElapseOffline(seconds);
            m_data.SetPaused(false);
            yield return Until(() => m_popups.IsShowing(PopupType.OfflineReward), "offline industry report");
        }
    }
}

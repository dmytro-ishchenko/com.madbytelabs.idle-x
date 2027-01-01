using System;
using System.Collections;
using System.Linq;
using Data.Enum;
using Data.Model;
using Data.Persistent;
using Data.Restoration;
using NUnit.Framework;
using TMPro;
using UI.Enum;
using UnityEngine;
using UnityEngine.TestTools;
using R = Data.Enum.GameResourceType;
using static Data.Enum.BuildingType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class FreshCityRouteTests
    {
        // A focused checkpoint for the UI and the coupled Water/Food recovery test.
        // CompareRegion owns the unassisted route from the tutorial.
        [UnityTest]
        public IEnumerator RegionDeliveriesRecoverAndRetainTheThirdCrew()
        {
            CreateSession(fastTimers: false);
            var city = UserData.CreateFresh(CityAssets);
            var tutorial = Resources.Load<MadByteLabs.Tutorial.TutorialSequence>("CityCoreTutorial");
            city.Tutorial = new TutorialSave(tutorial.GetStorageKey("local"), Array.Empty<string>(), true);
            city.TryIntroduceHeadquarters(m_data.UtcMilliseconds);
            var save = city.ToSave(1000000);
            var catalog = RestorationCatalog.Load();
            foreach (var goal in catalog.Objectives.Take(7))
            {
                if (goal.Delivery.Length > 0)
                    save.Restoration.Receipts.Add(new RestorationReceipt
                    {
                        Id = Guid.NewGuid().ToString("N"), ObjectiveId = goal.Id, ContentVersion = catalog.ContentVersion,
                        TimeMs = save.Time * 1000, Amounts = goal.Delivery
                    });
                catalog.Complete(save.Restoration, goal, save.Time * 1000);
            }
            save.Restoration.RecordOutput(R.Parts, 6000);
            Assert.That(CityAssets.TryGetBuildingTemplateByType(MainBuilding, out var hq), Is.True);
            save.Buildings.Single(b => b.BuildingTemplateId == hq.Id).SetLevel(5);
            Place(save, Warehouse, 11);
            Place(save, Warehouse, 12);
            Place(save, Workshop, 10);
            Place(save, EnergyFarm, 13);
            Place(save, Greenhouse, 12);
            Place(save, WaterExtractor, 10);
            Assert.That(m_loader.Save(save), Is.True);
            yield return StartMap();
            yield return Until(() => m_popups.IsShowing(PopupType.OfflineReward), "load regional checkpoint");
            m_popups.CloseAllPopups();
            yield return Ready("Map");
            yield return EnterCityCore();

            m_data.UserResources.SetGameResource(R.Scrap, 5000);
            m_data.UserResources.SetGameResource(R.Parts, 4500);
            m_data.UserResources.SetGameResource(R.Water, 7000);
            m_data.UserResources.SetGameResource(R.Food, 0);
            m_data.UserResources.SetGameResource(R.Data, 3000);
            m_data.UserResources.InvokeUpdateResources();
            Assert.That((m_data.CrewCount, m_data.QueueCapacity), Is.EqualTo((2, 2)));
            yield return DeliverOpeningGoal("8", 0);
            Assert.That((Stock(R.Water), Stock(R.Food), Stock(R.Parts)), Is.EqualTo((0f, 0f, 0f)));
            Assert.That((m_data.CrewCount, m_data.QueueCapacity), Is.EqualTo((3, 2)));

            var store = m_data.UserBuildings.Single(b => b.Template.BuildingContext.BuildingType == Warehouse && b.Level == 12);
            foreach (var target in new[] { Building(EnergyFarm), Building(Greenhouse), store })
                m_data.BuildingProcess(m_data.GetUpgradeBuildingContext(target).Request);
            var jobs = m_data.ActiveJobs.Select(j => j.JobId).ToArray();
            Assert.That(jobs.Length, Is.EqualTo(3));
            yield return null;
            var hud = GameObject.Find("WorkQueueHud").transform;
            Assert.That(hud.Find("Busy").GetComponent<TMP_Text>().text, Is.EqualTo("3/3"));
            Assert.That(hud.Find("Waiting").GetComponent<TMP_Text>().text, Is.EqualTo("0/2"));

            yield return IndustryReturn(11 * 3600);
            var report = m_data.GetOfflineReward();
            Assert.That(report.Time, Is.EqualTo(9 * 3600));
            CollectionAssert.AreEquivalent(jobs, report.CompletedJobs.Select(j => j.JobId));
            Assert.That(report.CompletedObjectives, Is.Empty);
            Assert.That(m_data.GetRestorationPreview().Step, Is.EqualTo(9));
            Assert.That(m_data.GetRestorationPreview().Status.IsReady, Is.True);
            float water = Stock(R.Water), food = Stock(R.Food);
            Assert.That(water, Is.Positive);
            Assert.That(food, Is.GreaterThanOrEqualTo(16000));
            m_popups.CloseAllPopups();
            yield return Ready("CityCore");
            yield return DeliverOpeningGoal("9", 0);
            Assert.That(Stock(R.Food), Is.EqualTo(food - 16000).Within(.002));
            Assert.That(Stock(R.Data), Is.Zero);

            var restored = Reopen("regional-return", 13 * 3600);
            Assert.That(restored.GetOfflineReward().Time, Is.EqualTo(12 * 3600));
            Assert.That(restored.GetOfflineReward().CompletedJobs, Is.Empty);
            Assert.That(restored.GetRestorationPreview().Step, Is.EqualTo(10));
            Assert.That((restored.CrewCount, restored.QueueCapacity), Is.EqualTo((3, 2)));
            var progress = m_loader.Load(CityAssets).Restoration;
            Assert.That(progress.Receipts.Count, Is.EqualTo(7));
            Assert.That(progress.Paid("8", R.Water), Is.EqualTo(7000));
            Assert.That(progress.Paid("9", R.Food), Is.EqualTo(16000));
            Debug.Log($"PLAY_REGION water={water} food={food} offline={report.Time} receipts={progress.Receipts.Count}");
        }
    }
}

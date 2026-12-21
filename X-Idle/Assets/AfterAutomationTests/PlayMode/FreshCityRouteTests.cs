using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Common.Enum;
using Data;
using Data.ContentLibrary;
using Data.Enum;
using Data.Events;
using Data.Loader;
using Data.Model;
using Data.Processor;
using GameEnvironment.Controller;
using NUnit.Framework;
using SceneLoader;
using TMPro;
using UI;
using UI.Controller;
using UI.Enum;
using UI.Popup;
using UI.Popup.Confirmation;
using UI.Popup.Create;
using UI.Popup.Info;
using UI.Popup.Locked;
using UI.Popup.Select;
using UI.Popup.Settings;
using UI.Popup.Upgrade;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class FreshCityRouteTests
    {
        private sealed class Ticks : IProcessor
        {
            public bool IsStarted { get; private set; }
            public event Action OnProcess;
            public int Seconds { get; private set; }

            public void StartProcess(float tickTime)
            {
                Assert.That(tickTime, Is.EqualTo(1));
                Assert.That(IsStarted, Is.False);
                IsStarted = true;
            }

            public void StopProcess() => IsStarted = false;

            public void Step()
            {
                Assert.That(IsStarted, Is.True);
                Seconds++;
                OnProcess.Invoke();
            }
        }

        private ApplicationData m_data;
        private Ticks m_ticks;
        private PopupManager m_popups;
        private string m_folder;
        private UserDataLoader m_loader;
        private int m_start;

        [UnityTest]
        public IEnumerator MapToFirstPaidUnlockOnNewSaveAndAfterReset()
        {
            m_folder = Path.Combine(Path.GetTempPath(), "After-" + Guid.NewGuid().ToString("N"));
            var path = Path.Combine(m_folder, "SaveModel.json");
            m_ticks = new Ticks();
            m_loader = new UserDataLoader(path);
            m_data = new ApplicationData(m_loader, m_ticks,
                () => 1000000L + m_ticks.Seconds, () => m_ticks.Seconds);
            var loader = new AppSceneLoader();
            var ui = new UISystem(m_data, new GameEnvironment.Environment(m_data), loader);
            m_data.InitApplicationData(null);

            var loading = loader.SwitchToScene(SceneName.UI);
            yield return Until(() => loading.IsCompleted, "load UI");
            var startup = ui.ShowUI(loading.GetAwaiter().GetResult());
            yield return Until(() => startup.IsCompleted, "initialize map");
            startup.GetAwaiter().GetResult();
            m_popups = Find<GameUIController>().PopupManager;
            yield return Ready("Map");

            yield return PlayRoute("fresh");
            OpenMenu(MenuElement.Settings);
            Click(Find<SettingsPopup>(), "m_resetButton");
            Click(Find<ConfirmResetProgress>(), "m_buttonReset");
            yield return Ready("CityCore");
            AssertStart();
            OpenMenu(MenuElement.CityOverview);
            yield return Ready("Map");
            yield return PlayRoute("reset");
            Assert.That(m_ticks.Seconds, Is.EqualTo(2 * 1674));
        }

        [TearDown]
        public void TearDown()
        {
            if (m_folder != null && Directory.Exists(m_folder))
            {
                Directory.Delete(m_folder, true);
            }
        }

        private IEnumerator PlayRoute(string run)
        {
            AssertStart();
            m_start = m_ticks.Seconds;
            var blocks = Field<Array>(Find<MapController>(), "m_districtBlocks");
            var city = blocks.Cast<object>().Single(item =>
                Field<DistrictName>(item, "DistrictName") == DistrictName.CityCore);
            Click(city, "Button");
            Click(Find<DistrictInfoPopup>(), "m_enterButton");
            yield return Ready("CityCore");

            // Same ordered ticks as FreshCityStartsWithOnlyHeadquartersAndCanProgressWithoutGrants.
            yield return Build(BuildingType.EnergyFarm);
            yield return Build(BuildingType.ScrapYard);
            Advance(80);
            Assert.That(Stock(GameResourceType.Energy), Is.Positive);
            Assert.That(Stock(GameResourceType.Scrap), Is.GreaterThanOrEqualTo(25));
            yield return Build(BuildingType.Warehouse);
            Assert.That(ScrapCapacity(), Is.EqualTo(200));
            Advance(44);
            yield return Upgrade(BuildingType.ScrapYard);
            Advance(252);
            yield return Upgrade(BuildingType.MainBuilding);
            Assert.That(Building(BuildingType.MainBuilding).Level, Is.EqualTo(2));
            Advance(73);
            yield return Build(BuildingType.WaterExtractor);
            Advance(94);
            yield return Build(BuildingType.Greenhouse);
            Advance(96);
            yield return Upgrade(BuildingType.Warehouse);
            Assert.That(ScrapCapacity(), Is.EqualTo(350));
            Advance(481);
            yield return Upgrade(BuildingType.MainBuilding);
            Advance(160);
            yield return Build(BuildingType.Workshop);
            Advance(394);

            var locked = m_data.UserPlaceHolderData.Values.Single(plot =>
                plot.DistrictOwner == DistrictName.CityCore && plot.Status == PlaceHolderStatus.Locked);
            var scrap = Stock(GameResourceType.Scrap);
            var parts = Stock(GameResourceType.Parts);
            SelectPlot(locked.Id);
            Click(Find<LockedPlaceholderPopup>(), "m_unlock");
            Assert.That(m_data.UserPlaceHolderData[locked.Id].Status, Is.EqualTo(PlaceHolderStatus.Unlocked));
            Assert.That(Stock(GameResourceType.Scrap), Is.EqualTo(scrap - 150).Within(0.001));
            Assert.That(Stock(GameResourceType.Parts), Is.EqualTo(parts - 10).Within(0.001));
            var saved = m_loader.Load(Resources.Load<AssetLibrary>("AssetLibrary"));
            Assert.That(saved.PlaceHolders.Single(item => item.Id == locked.Id).PlaceHolderStatus,
                Is.EqualTo(PlaceHolderStatus.Unlocked));
            Assert.That(saved.Resources.Single(item => item.ResourceType == GameResourceType.Scrap).Amount,
                Is.EqualTo(Stock(GameResourceType.Scrap)).Within(0.001));
            Assert.That(saved.Resources.Single(item => item.ResourceType == GameResourceType.Parts).Amount,
                Is.EqualTo(Stock(GameResourceType.Parts)).Within(0.001));
            Debug.Log($"CR-051 {run} unlocked at {m_ticks.Seconds - m_start}s, before payment " +
                      $"{scrap} Scrap, {parts} Parts");
            yield return Ready("CityCore");
        }

        private void AssertStart()
        {
            var buildings = m_data.UserBuildings.Where(item =>
                item.Template.BuildingContext.BuildingType != BuildingType.DestroyedBuilding).ToArray();
            Assert.That(buildings.Length, Is.EqualTo(1));
            Assert.That(Building(BuildingType.MainBuilding).Level, Is.EqualTo(1));
            Assert.That(m_data.UserResources.Resources.Values.All(value => value == 0), Is.True);
            Assert.That(ScrapCapacity(), Is.EqualTo(100));
            var saved = m_loader.Load(Resources.Load<AssetLibrary>("AssetLibrary"));
            Assert.That(saved.PlaceHolders.Count(item => item.PlaceHolderStatus == PlaceHolderStatus.Occupied),
                Is.EqualTo(1));
            Assert.That(saved.Resources.All(item => item.Amount == 0), Is.True);
        }

        private void Advance(int seconds)
        {
            var caps = m_data.GetResourceBalance();
            for (var i = 0; i < seconds; i++)
            {
                m_ticks.Step();
                foreach (var resource in caps)
                {
                    var stock = Stock(resource.Type);
                    if (!(stock >= 0 && stock <= resource.Capacity + 0.001f))
                    {
                        Assert.Fail($"{resource.Type} outside capacity at {m_ticks.Seconds}s: {stock}/{resource.Capacity}");
                    }
                }
            }
        }

        private IEnumerator Build(BuildingType type)
        {
            var plot = m_data.UserPlaceHolderData.Values.First(item =>
                item.DistrictOwner == DistrictName.CityCore && item.Status == PlaceHolderStatus.Unlocked);
            SelectPlot(plot.Id);
            var popup = Find<CreateBuildingPopup>();
            var row = popup.GetComponentsInChildren<BuildingElement>()
                .Single(item => item.Template?.BuildingContext.BuildingType == type);
            Assert.That(row.IsAvailable, Is.True, type.ToString());
            Click(row, "m_elementButton");
            var labels = Field<Transform>(popup, "m_costRows").GetComponentsInChildren<TMP_Text>()
                .Select(label => label.text).ToArray();
            var costs = m_data.GetCreateBuildingContext(row.Template).Resources;
            if (type is BuildingType.EnergyFarm or BuildingType.ScrapYard)
            {
                Assert.That(labels, Does.Contain("Free"));
                Assert.That(costs, Is.Null.Or.Empty);
            }

            if (type == BuildingType.Warehouse)
            {
                Assert.That(labels, Does.Contain("25 Scrap"));
                Assert.That(costs.Single().RequireAmount, Is.EqualTo(25));
            }

            Click(popup, "m_createButton");
            Assert.That(Building(type).Id, Is.EqualTo(plot.Id));
            if (costs != null)
            {
                foreach (var cost in costs)
                {
                    Assert.That(Stock(cost.ResourceType), Is.EqualTo(cost.Count - cost.RequireAmount).Within(0.001));
                }
            }

            Debug.Log($"CR-051 {m_ticks.Seconds - m_start}s built {type}: {string.Join(", ", labels)}");
            yield return Ready("CityCore");
        }

        private IEnumerator Upgrade(BuildingType type)
        {
            var building = Building(type);
            var level = building.Level;
            var costs = m_data.GetUpgradeBuildingContext(building).RequirementsModel.Resources;
            if (type == BuildingType.MainBuilding)
            {
                Assert.That(costs.Single().ResourceType, Is.EqualTo(GameResourceType.Scrap));
                Assert.That(costs.Single().RequireAmount, Is.EqualTo(115 * level).Within(0.001));
            }
            SelectPlot(building.Id);
            Click(Find<SelectBuildingPopup>(), "m_upgrade");
            Click(Find<UpgradeBuildingPopup>(), "m_upgrade");
            Assert.That(building.Level, Is.EqualTo(level + 1));
            foreach (var cost in costs)
            {
                Assert.That(Stock(cost.ResourceType), Is.EqualTo(cost.Count - cost.RequireAmount).Within(0.001));
            }

            Debug.Log($"CR-051 {m_ticks.Seconds - m_start}s upgraded {type} L{building.Level}, cap {ScrapCapacity()}");
            yield return Ready("CityCore");
        }

        private void SelectPlot(string id)
        {
            var world = SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<IWorldPlotController>()).Single();
            Assert.That(world.InputBlocked(), Is.False);
            world.Node.TriggerEvent(new BuildingRequestEventArgs(id));
        }

        private static void OpenMenu(MenuElement item)
        {
            var menu = Find<MenuController>();
            Field<Toggle>(menu, "m_menuToggle").isOn = true;
            var entry = menu.GetComponentsInChildren<MenuElementController>()
                .Single(element => Field<MenuElement>(element, "m_menuElement") == item);
            Click(entry, "m_elementButton");
        }

        private static void Click(object owner, string field)
        {
            var button = Field<Button>(owner, field);
            Assert.That(button.isActiveAndEnabled && button.IsInteractable(), Is.True, $"{owner}.{field}");
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current),
                ExecuteEvents.pointerClickHandler);
        }

        private float ScrapCapacity() =>
            m_data.GetResourceBalance().Single(item => item.Type == GameResourceType.Scrap).Capacity;

        private float Stock(GameResourceType type) => m_data.UserResources.GetGameResourceValue(type);

        private BuildingModel Building(BuildingType type) =>
            m_data.UserBuildings.Single(item => item.Template.BuildingContext.BuildingType == type);

        private static T Find<T>() where T : Component => Object.FindAnyObjectByType<T>();

        private static T Field<T>(object target, string name) =>
            (T)target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                .GetValue(target);

        private IEnumerator Ready(string scene)
        {
            yield return null;
            yield return Until(() => SceneManager.GetActiveScene().name == scene && !m_popups.IsPopupOpen, scene);
        }

        private static IEnumerator Until(Func<bool> condition, string action)
        {
            var deadline = Time.realtimeSinceStartup + 30;
            while (!condition())
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), action);
                yield return null;
            }
        }
    }
}

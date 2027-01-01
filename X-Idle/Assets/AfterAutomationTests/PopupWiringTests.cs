using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Data.Enum;
using Data.Model;
using Data.Model.Popup;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class PopupWiringTests
    {
        private const string Prefabs = "Assets/Scripts/UI/Prefabs/";

        [TestCase(100f, 35f, "100 Scrap, 35 Energy")]
        [TestCase(35.7f, 1508.58f, "36 Scrap, 1.5K Energy")]
        [TestCase(999.6f, 1250000f, "1K Scrap, 1.2M Energy")]
        public void DismantleConfirmationShowsResourceLossQuantities(float scrap, float energy, string expected)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "DismantleBuilding.prefab");
            var instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                var popup = instance.GetComponents<MonoBehaviour>().Single(component =>
                    component != null && component.GetType().Name == "ConfirmDismantlePopup");
                var description = new SerializedObject(popup).FindProperty("m_description").objectReferenceValue;
                Assert.That(description, Is.Not.Null);
                var provider = popup.GetType().GetField("m_getDismantleLoss",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var refresh = popup.GetType().GetMethod("RefreshDescription",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                provider.SetValue(popup, new System.Func<IReadOnlyList<ResourceRewardModel>>(() =>
                    new[] { new ResourceRewardModel(null, GameResourceType.Scrap, scrap), new ResourceRewardModel(null, GameResourceType.Energy, energy) }));
                refresh.Invoke(popup, null);
                var value = (string)description.GetType().GetProperty("text").GetValue(description);
                Assert.That(value, Does.EndWith("\n" + expected));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        [TestCase(1440f, 2960f, 0.85f)]
        [TestCase(1080f, 1920f, 0.85f)]
        [TestCase(2054f, 2752f, 0.634f)]
        public void ModalSizingUsesDistrictInfoWidthAndLimitsHeight(float width, float height, float standardWidth)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "OfflineReward.prefab");
            var popup = prefab.GetComponents<MonoBehaviour>().Single(component =>
                component != null && component.GetType().Name == "OfflineRewardPopup");
            var sizing = popup.GetType().BaseType.GetMethod("CalculateResponsiveScale",
                BindingFlags.Static | BindingFlags.NonPublic);
            var viewport = new Vector2(width, height);

            float Scale(Vector2 panel) => (float)sizing.Invoke(null, new object[] { viewport, panel });

            foreach (float originalWidth in new[] { 0.80f, 0.85f, 0.972f })
            {
                var panel = new Vector2(width * originalWidth, height * 0.65f);
                Assert.That(panel.x * Scale(panel) / width, Is.EqualTo(standardWidth).Within(0.002f));
            }

            var tallPanel = new Vector2(width * 0.972f, height * 2f);
            Assert.That(tallPanel.y * Scale(tallPanel) / height, Is.EqualTo(0.85f).Within(0.001f));
        }

        [Test]
        public void CityInfoAndCityMapHaveSeparateMenuEntries()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/UI.unity", OpenSceneMode.Additive);
            try
            {
                var components = scene.GetRootGameObjects().SelectMany(root =>
                    root.GetComponentsInChildren<MonoBehaviour>(true)).Where(component => component != null).ToArray();
                var menu = new SerializedObject(components.Single(component => component.GetType().Name == "MenuController"));
                var items = menu.FindProperty("m_menuElements");
                var destinations = Enumerable.Range(0, items.arraySize).Select(index =>
                    new SerializedObject(items.GetArrayElementAtIndex(index).objectReferenceValue)
                        .FindProperty("m_menuElement").intValue);
                Assert.That(destinations, Is.SupersetOf(new[] { 0, 2 }));
                var cityInfo = new SerializedObject(items.GetArrayElementAtIndex(1).objectReferenceValue);
                var buildingIcon = cityInfo.FindProperty("m_buildingsIcon").objectReferenceValue;
                Assert.That(buildingIcon, Is.Not.Null);
                Assert.That(buildingIcon, Is.Not.EqualTo(cityInfo.FindProperty("m_balanceIcon").objectReferenceValue));
                Assert.That(buildingIcon, Is.Not.EqualTo(((Image)cityInfo.FindProperty("m_itemIcon")
                    .objectReferenceValue).sprite));

                var buttons = Enumerable.Range(0, items.arraySize).Select(index =>
                    (Button)new SerializedObject(items.GetArrayElementAtIndex(index).objectReferenceValue)
                        .FindProperty("m_elementButton").objectReferenceValue).ToArray();
                var menuRows = (RectTransform)buttons[0].transform.parent;
                var bounds = buttons.Select(button =>
                    RectTransformUtility.CalculateRelativeRectTransformBounds(menuRows, button.transform)).ToArray();
                for (int first = 0; first < bounds.Length; first++)
                    for (int second = first + 1; second < bounds.Length; second++)
                        Assert.That(bounds[first].Intersects(bounds[second]), Is.False,
                            $"{buttons[first].name} and {buttons[second].name} overlap.");

                var controller = (MonoBehaviour)menu.targetObject;
                var setMapMode = controller.GetType().GetMethod("SetMapMode");
                var panel = (RectTransform)menu.FindProperty("m_menuPanel").objectReferenceValue;
                Assert.That(destinations, Is.EqualTo(new[] { 0, 2, 1, 5 }));
                setMapMode.Invoke(controller, new object[] { false });
                float districtHeight = panel.rect.height;
                setMapMode.Invoke(controller, new object[] { true });
                Assert.That(buttons[0].gameObject.activeSelf, Is.False);
                Assert.That(buttons[1].gameObject.activeSelf, Is.True);
                Assert.That(buttons[2].gameObject.activeSelf, Is.True);
                Assert.That(buttons[3].gameObject.activeSelf, Is.True);
                Assert.That(panel.rect.height, Is.EqualTo(districtHeight - 116f).Within(0.01f));
                Assert.That(((RectTransform)buttons[1].transform).anchoredPosition.y, Is.EqualTo(-50f));
                setMapMode.Invoke(controller, new object[] { false });
                Assert.That(buttons[0].gameObject.activeSelf, Is.True);
                Assert.That(panel.rect.height, Is.EqualTo(districtHeight).Within(0.01f));

                var manager = new SerializedObject(components.Single(component => component.GetType().Name == "PopupManager"));
                var map = manager.FindProperty("m_popupMap._serializedList");
                var registration = Enumerable.Range(0, map.arraySize).Select(map.GetArrayElementAtIndex)
                    .Single(entry => entry.FindPropertyRelative("Key").intValue == 13);
                var popup = registration.FindPropertyRelative("Value").objectReferenceValue;
                Assert.That(popup, Is.Not.Null);
                Assert.That(new SerializedObject(popup).FindProperty("m_resourceValues").arraySize, Is.EqualTo(6));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [Test]
        public void BuildingListsAndDistrictCardsAreWiredInTheUiScene()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/UI.unity", OpenSceneMode.Additive);
            try
            {
                var manager = scene.GetRootGameObjects().SelectMany(root =>
                        root.GetComponentsInChildren<MonoBehaviour>(true))
                    .Single(component => component != null && component.GetType().Name == "PopupManager");
                var map = new SerializedObject(manager).FindProperty("m_popupMap._serializedList");
                var popups = Enumerable.Range(0, map.arraySize).Select(map.GetArrayElementAtIndex)
                    .ToDictionary(entry => entry.FindPropertyRelative("Key").intValue,
                        entry => (Component)entry.FindPropertyRelative("Value").objectReferenceValue);

                var city = new SerializedObject(popups[13]);
                foreach (var field in new[] { "m_districtButtons", "m_districtStates", "m_districtConditions" })
                {
                    var slots = city.FindProperty(field);
                    Assert.That(slots.arraySize, Is.EqualTo(8));
                    var bindings = Enumerable.Range(0, slots.arraySize)
                        .Select(i => slots.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
                    Assert.That(bindings, Has.None.Null);
                    Assert.That(bindings, Is.Unique);
                }

                foreach (var key in new[] { 14, 15 })
                {
                    var popup = popups[key];
                    var file = key == 14 ? "ResourceBalancePopup.prefab" : "BuildingsPopup.prefab";
                    Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(popup), Is.EqualTo(Prefabs + file));
                    var binding = new SerializedObject(popup);
                    var scroll = (ScrollRect)binding.FindProperty("m_scroll").objectReferenceValue;
                    Assert.That(scroll.content.parent, Is.SameAs(scroll.viewport));
                    Assert.That(scroll.viewport.GetComponent<RectMask2D>(), Is.Not.Null);
                    var confirmation = (Component)binding.FindProperty("m_confirmation").objectReferenceValue;
                    Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(confirmation),
                        Is.EqualTo(Prefabs + "GoToBuildingPopup.prefab"));
                    Assert.That(confirmation.gameObject.activeSelf, Is.False);
                    Assert.That(popup.GetComponent<CanvasGroup>().alpha, Is.Zero);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [Test]
        public void BuildingPickerCanGrowWithTheVerticalList()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "CreateBuildingPopup.prefab");
            var scroll = prefab.GetComponentInChildren<ScrollRect>(true);
            Assert.That(scroll.vertical, Is.True);
            Assert.That(scroll.horizontal, Is.False);
            Assert.That(scroll.content.GetComponent<VerticalLayoutGroup>(), Is.Not.Null);
            var fitter = scroll.content.GetComponent<ContentSizeFitter>();
            Assert.That(fitter, Is.Not.Null);
            Assert.That(fitter.verticalFit, Is.EqualTo(ContentSizeFitter.FitMode.PreferredSize));
        }

        [Test]
        public void CreateBuildingAvailabilityChecksLevelAndCost()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "CreateBuildingPopup.prefab");
            var controller = prefab.GetComponents<MonoBehaviour>().Single(component =>
                component != null && component.GetType().Name == "CreateBuildingPopup");
            var reason = controller.GetType().GetMethod("GetUnavailableReason", BindingFlags.Static | BindingFlags.NonPublic);

            var levels = new List<BuildingContextModel> { new(BuildingType.MainBuilding, 1, 2) };
            var costs = new List<ResourceContextModel> { new(GameResourceType.Scrap, 15, 25) };
            var requirements = new CreateBuildingRequirementsContext(null, levels, costs);
            string GetReason() => (string)reason.Invoke(null, new object[] { requirements });

            Assert.That(requirements.CanBuild, Is.False);
            Assert.That(GetReason(), Is.EqualTo("HQ Lv. 2 required"));
            levels[0] = new BuildingContextModel(BuildingType.MainBuilding, 2, 2);
            Assert.That(requirements.CanBuild, Is.False);
            Assert.That(GetReason(), Is.EqualTo("Need 10 more Scrap"));
            costs[0] = new ResourceContextModel(GameResourceType.Scrap, 25, 25);
            Assert.That(requirements.CanBuild, Is.True);
            Assert.That(GetReason(), Is.Null);
        }

        [Test]
        public void CreateBuildingPickerKeepsCatalogOrderWithinAvailabilityGroups()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "CreateBuildingPopup.prefab");
            var instance = Object.Instantiate(prefab);
            try
            {
                var controller = instance.GetComponents<MonoBehaviour>().Single(component =>
                    component != null && component.GetType().Name == "CreateBuildingPopup");
                var binding = new SerializedObject(controller);
                var template = (Component)binding.FindProperty("m_source").objectReferenceValue;
                var listRoot = (Transform)binding.FindProperty("m_buildingListRoot").objectReferenceValue;
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var rows = (System.Collections.IList)controller.GetType().GetField("m_elements", flags).GetValue(controller);
                var sort = controller.GetType().GetMethod("SortBuildings", flags);
                var setAvailability = template.GetType().GetMethod("SetAvailability");

                void Add(string name, bool available)
                {
                    var row = Object.Instantiate(template, listRoot);
                    row.name = name;
                    setAvailability.Invoke(row, new object[] { available, Color.white });
                    rows.Add(row);
                }

                Add("Energy Farm", true);
                Add("Water Extractor", false);
                Add("Warehouse", true);
                Add("Radio Tower", false);

                void AssertOrder(params string[] expected)
                {
                    sort.Invoke(controller, null);
                    Assert.That(listRoot.Cast<Transform>().Take(rows.Count).Select(row => row.name), Is.EqualTo(expected));
                }

                AssertOrder("Energy Farm", "Warehouse", "Water Extractor", "Radio Tower");
                setAvailability.Invoke(rows[1], new object[] { true, Color.white });
                setAvailability.Invoke(rows[0], new object[] { false, Color.white });
                AssertOrder("Water Extractor", "Warehouse", "Energy Farm", "Radio Tower");
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void UpgradeActionRemainsOutsideTheScrollableRequirements()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "UpgradeBuildingPopup.prefab");
            var scroll = prefab.GetComponentInChildren<ScrollRect>(true);
            Assert.That(scroll, Is.Not.Null);
            Assert.That(scroll.horizontal, Is.False);
            Assert.That(scroll.viewport.GetComponent<RectMask2D>(), Is.Not.Null);
            Assert.That(scroll.content.Find("Required condition"), Is.Not.Null);
            var action = prefab.GetComponentsInChildren<Button>(true).Single(button => button.name == "Button_Upgrade");
            Assert.That(action.transform.IsChildOf(scroll.viewport), Is.False);
        }

        [Test]
        public void OfflineReportHasSeparateTimeRewardsStorageAndActionRows()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "OfflineReward.prefab");
            var controller = prefab.GetComponents<MonoBehaviour>().Single(component =>
                component != null && component.GetType().Name == "OfflineRewardPopup");
            var binding = new SerializedObject(controller);
            var panel = (RectTransform)binding.FindProperty("m_openContext.RectTransform").objectReferenceValue;
            var time = (Component)binding.FindProperty("m_timeLabel").objectReferenceValue;
            var rewards = (GameObject)binding.FindProperty("m_resourcesBlock.Panel").objectReferenceValue;
            var storage = (GameObject)binding.FindProperty("m_storageBlock.Panel").objectReferenceValue;
            var action = (Button)binding.FindProperty("m_closeButtons").GetArrayElementAtIndex(1).objectReferenceValue;
            Assert.That(panel.Find("DescriptionBlock"), Is.Null);
            Assert.That(panel.Find("TimeAway"), Is.EqualTo(time.transform.parent));
            Assert.That(rewards.transform.GetSiblingIndex(), Is.LessThan(storage.transform.GetSiblingIndex()));
            Assert.That(action.transform.GetSiblingIndex(), Is.GreaterThan(storage.transform.GetSiblingIndex()));
        }

        [Test]
        public void BlockedPlotHasItsOwnRadiationIllustration()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "BlockedPlaceholderPopup.prefab");
            var art = prefab.GetComponentsInChildren<Image>(true).Single(i => i.name == "Pictogram");
            Assert.That(art.sprite, Is.Not.Null);
            Assert.That(art.sprite.name, Is.EqualTo("BlockedPlot"));
            Assert.That(art.preserveAspect, Is.True);
            Assert.That(art.raycastTarget, Is.False);
        }

        [Test]
        public void LockedAndRubbleUseDistinctRepresentations()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "LockedPlaceholderPopup.prefab");
            var controller = prefab.GetComponents<MonoBehaviour>().Single(component =>
                component != null && component.GetType().Name == "LockedPlaceholderPopup");
            var binding = new SerializedObject(controller);
            var locked = (GameObject)binding.FindProperty("m_locked").objectReferenceValue;
            var rubble = (GameObject)binding.FindProperty("m_rubble").objectReferenceValue;
            Assert.That(locked, Is.Not.Null);
            Assert.That(rubble, Is.Not.Null);
            Assert.That(locked, Is.Not.SameAs(rubble));
            Assert.That(locked.GetComponentsInChildren<Image>(true).Any(image => image.sprite != null && image.sprite.name == "LockedPlot"), Is.True);
            Assert.That(rubble.GetComponentsInChildren<Image>(true).Any(image => image.sprite != null && image.sprite.name == "RubblePlot"), Is.True);
        }

        [Test]
        public void PlotLockedFitsThreeRequirementsAndScrollsLongerLists()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "LockedPlaceholderPopup.prefab");
            var instance = Object.Instantiate(prefab);
            try
            {
                var controller = instance.GetComponents<MonoBehaviour>().Single(component =>
                    component != null && component.GetType().Name == "LockedPlaceholderPopup");
                var binding = new SerializedObject(controller);
                var scroll = (ScrollRect)binding.FindProperty("m_lockedRequirementsScroll").objectReferenceValue;
                var row = (Component)binding.FindProperty("m_lockedRow").objectReferenceValue;
                var rowBinding = new SerializedObject(row);
                var label = (Component)rowBinding.FindProperty("m_name").objectReferenceValue;
                var value = (Component)rowBinding.FindProperty("m_value").objectReferenceValue;
                Assert.That(label.transform.parent, Is.SameAs(value.transform.parent));
                Assert.That(((RectTransform)label.transform).anchorMin.y, Is.EqualTo(((RectTransform)value.transform).anchorMin.y));
                var fit = controller.GetType().GetMethod("FitLockedRequirements",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var body = scroll.transform.parent.GetComponent<LayoutElement>();
                var viewportSize = scroll.GetComponent<LayoutElement>();

                Assert.That(body.preferredHeight, Is.LessThan(0));
                Assert.That(scroll.horizontal, Is.False);
                Assert.That(scroll.viewport.GetComponent<RectMask2D>(), Is.Not.Null);
                for (int i = 0; i < 3; i++)
                    Object.Instantiate(row, scroll.content).gameObject.SetActive(true);

                fit.Invoke(controller, null);
                Assert.That(viewportSize.preferredHeight, Is.EqualTo(LayoutUtility.GetPreferredHeight(scroll.content)));
                Assert.That(viewportSize.preferredHeight, Is.GreaterThan(body.minHeight));
                Assert.That(scroll.vertical, Is.False);
                Assert.That(scroll.verticalScrollbar.gameObject.activeSelf, Is.False);

                for (int i = 0; i < 5; i++)
                    Object.Instantiate(row, scroll.content).gameObject.SetActive(true);

                fit.Invoke(controller, null);
                Assert.That(viewportSize.preferredHeight, Is.LessThan(LayoutUtility.GetPreferredHeight(scroll.content)));
                Assert.That(scroll.vertical, Is.True);
                Assert.That(scroll.verticalScrollbar.gameObject.activeSelf, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void CurtainStatusMovesWithTheUpperPanel()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Curtains.prefab");
            var curtain = prefab.GetComponents<MonoBehaviour>().Single(component =>
                component != null && component.GetType().Name == "CurtainsPopup");
            var binding = new SerializedObject(curtain);
            var upperPanel = (RectTransform)binding.FindProperty("m_topPart").objectReferenceValue;
            var message = (Component)binding.FindProperty("m_message").objectReferenceValue;
            var progress = (Slider)binding.FindProperty("m_slider").objectReferenceValue;
            Assert.That(upperPanel, Is.Not.Null);
            Assert.That(message, Is.Not.Null);
            Assert.That(progress, Is.Not.Null);
            Assert.That(message.transform.IsChildOf(upperPanel), Is.True);
            Assert.That(progress.transform.IsChildOf(upperPanel), Is.True);
            Assert.That(progress.fillRect.gameObject.activeSelf, Is.True);
        }

        [Test]
        public void CurtainsInitializeWithHiddenStatus()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Curtains.prefab");
            var instance = Object.Instantiate(prefab);
            try
            {
                var curtain = instance.GetComponents<MonoBehaviour>().Single(component =>
                    component != null && component.GetType().Name == "CurtainsPopup");
                var binding = new SerializedObject(curtain);
                var message = (Component)binding.FindProperty("m_message").objectReferenceValue;
                var slider = (Slider)binding.FindProperty("m_slider").objectReferenceValue;

                curtain.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(curtain, null);

                Assert.That(message.GetComponent<CanvasGroup>().alpha, Is.Zero);
                Assert.That(slider.GetComponent<CanvasGroup>().alpha, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}

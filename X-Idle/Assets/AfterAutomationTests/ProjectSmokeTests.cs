using System.Linq;
using System.Reflection;
using Data.ContentLibrary.Templates;
using Data.ContentLibrary.Templates.GameResources;
using Data.Enum;
using GameEnvironment.Controller;
using NUnit.Framework;
using UI.Controller;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class ProjectSmokeTests
    {
        [Test]
        public void BootstrapperIsFirstEnabledScene()
        {
            var firstEnabledScene = EditorBuildSettings.scenes.FirstOrDefault(scene => scene.enabled);

            Assert.That(firstEnabledScene, Is.Not.Null);
            Assert.That(firstEnabledScene.path, Is.EqualTo("Assets/Scenes/Bootstrapper.unity"));
        }

        [Test]
        public void EnabledScenesResolveThroughAssetDatabase()
        {
            var enabledScenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).ToArray();

            Assert.That(enabledScenes, Is.Not.Empty);
            Assert.That(enabledScenes.Select(scene => scene.path), Is.Unique);
            foreach (var scene in enabledScenes)
            {
                Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(scene.path), Is.Not.Null, scene.path);
                Assert.That(AssetDatabase.AssetPathToGUID(scene.path), Is.EqualTo(scene.guid.ToString()), scene.path);
            }
        }

        [Test]
        public void ResourceIconsAreSharedByHudAndPopups()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/UI.unity", OpenSceneMode.Additive);
            try
            {
                var artwork = AssetDatabase.LoadAssetAtPath<ScriptableObject>(
                    "Assets/Source/UI/Popup/Components/PopupArtwork.asset");
                var getResource = artwork.GetType().GetMethod("GetResource");
                var resolve = artwork.GetType().GetMethod("Resolve");
                var hudGroup = scene.GetRootGameObjects().Select(root => root.transform.Find(
                    "Safe Area/UserInfoViewController/Status_Group")).Single(group => group != null);
                var resources = new[] { GameResourceType.Scrap, GameResourceType.Energy, GameResourceType.Food,
                    GameResourceType.Water, GameResourceType.Data, GameResourceType.Parts };

                foreach (var resource in resources)
                {
                    var template = AssetDatabase.LoadAssetAtPath<GameResourcesTemplate>(
                        $"Assets/AssetDataBase/Game Resources/{resource}.asset");
                    var hudIcon = hudGroup.Find($"Status_{resource}/Item").GetComponent<Image>().sprite;
                    Assert.That(template.Icon, Is.Not.Null, resource.ToString());
                    Assert.That(hudIcon, Is.EqualTo(template.Icon), resource.ToString());
                    Assert.That(getResource.Invoke(artwork, new object[] { resource }), Is.EqualTo(template.Icon));
                    Assert.That(resolve.Invoke(artwork, new object[] { template.Icon }), Is.EqualTo(template.Icon));
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [Test]
        public void StrategicMapArtworkAndDistrictButtonsShareTheHorizontalDragViewport()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Map.unity", OpenSceneMode.Additive);
            try
            {
                var scroll = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<MapScrollRect>()).Single();
                Assert.That(scroll.horizontal, Is.True);
                Assert.That(scroll.vertical, Is.False);
                Assert.That(scroll.movementType, Is.EqualTo(ScrollRect.MovementType.Elastic));
                Assert.That(scroll.inertia, Is.True);
                Assert.That(scroll.viewport.GetComponent<RectMask2D>(), Is.Not.Null);

                var artwork = scroll.content.Find("Map Artwork/Map").GetComponent<Image>();
                Assert.That(AssetDatabase.GetAssetPath(artwork.sprite),
                    Is.EqualTo("Assets/Source/UI/Map/2.8.png"));
                Assert.That(artwork.raycastTarget, Is.True);
                Assert.That(ExecuteEvents.GetEventHandler<IDragHandler>(artwork.gameObject),
                    Is.SameAs(scroll.gameObject));

                var buttons = scroll.content.GetComponentsInChildren<Button>();
                Assert.That(buttons, Has.Length.EqualTo(8));
                foreach (var button in buttons)
                {
                    Assert.That(button.interactable, Is.True, button.name);
                    Assert.That(ExecuteEvents.GetEventHandler<IPointerClickHandler>(button.gameObject),
                        Is.SameAs(button.gameObject), button.name);
                    Assert.That(ExecuteEvents.GetEventHandler<IDragHandler>(button.gameObject),
                        Is.SameAs(scroll.gameObject), button.name);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [TestCase(1080, 1920, 120f, 120f)]
        [TestCase(1206, 2622, 120f, 120f, 102f / 2622f, 186f / 2622f)]
        [TestCase(1440, 2960, 120f, 120f)]
        [TestCase(2054, 2752, 120f, 120f)]
        [TestCase(2054, 2752, 70f, 170f)]
        [TestCase(1920, 1920, 70f, 170f)]
        [TestCase(2560, 1440, 120f, 120f)]
        [TestCase(1440, 2960, 120f, 120f, 0.035f, 0.075f, 0.03f)]
        public void StrategicMapCoversViewportDuringAnExtremeSwipe(int width, int height,
            float leftInset, float rightInset, float safeBottom = 0f, float safeTop = 0f, float safeLeft = 0f)
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Map.unity", OpenSceneMode.Additive);
            try
            {
                var scroll = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<MapScrollRect>()).Single();
                var artwork = (RectTransform)scroll.content.Find("Map Artwork/Map");
                var settings = new SerializedObject(scroll);
                settings.FindProperty("m_leftEdgeInset").floatValue = leftInset;
                settings.FindProperty("m_rightEdgeInset").floatValue = rightInset;
                settings.ApplyModifiedPropertiesWithoutUndo();

                var viewport = scroll.viewport;
                var canvas = (RectTransform)viewport.parent;
                var screenSize = new Vector2(width, height);
                EmulateScreenCanvas(canvas.GetComponent<Canvas>(), screenSize);
                Canvas.ForceUpdateCanvases();

                var controller = canvas.GetComponent("MapController");
                var applyViewportLayout = controller.GetType().GetMethod("ApplyViewportLayout",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var safeRect = Rect.MinMaxRect(safeLeft, safeBottom, 1f, 1f - safeTop);
                Assert.That(applyViewportLayout.Invoke(controller, new object[] { safeRect }),
                    Is.True);

                var bottomDivider = (RectTransform)canvas.Find("BottomDivider");
                var topDivider = (RectTransform)canvas.Find("TopDivider");
                var header = (RectTransform)canvas.Find("HeaderBackgroundTexture");
                var footer = (RectTransform)canvas.Find("FooterBackgroundTexture");
                var mapEdges = GetScreenVerticalBounds(viewport);
                var artworkEdges = GetScreenVerticalBounds(artwork);
                var topDividerEdges = GetScreenVerticalBounds(topDivider);
                var bottomDividerEdges = GetScreenVerticalBounds(bottomDivider);
                Assert.That(mapEdges.x, Is.EqualTo(height - mapEdges.y).Within(0.002f));
                Assert.That(mapEdges.x, Is.GreaterThanOrEqualTo(height * Mathf.Max(safeTop, safeBottom)));
                Assert.That(mapEdges.x, Is.EqualTo(bottomDividerEdges.x).Within(0.002f));
                Assert.That(mapEdges.y, Is.EqualTo(topDividerEdges.y).Within(0.002f));
                Assert.That(bottomDividerEdges.y, Is.EqualTo(height - topDividerEdges.x).Within(0.002f));
                Assert.That(GetScreenVerticalBounds(footer).y,
                    Is.EqualTo(height - GetScreenVerticalBounds(header).x).Within(0.002f));
                Assert.That(artworkEdges.x, Is.LessThanOrEqualTo(mapEdges.x + 0.002f));
                Assert.That(artworkEdges.y, Is.GreaterThanOrEqualTo(mapEdges.y - 0.002f));
                const float referenceDividerCoverage = 4f / 1644.6f;
                var mapScreenHeight = mapEdges.y - mapEdges.x;
                Assert.That((topDividerEdges.y - topDividerEdges.x) / mapScreenHeight,
                    Is.EqualTo(referenceDividerCoverage).Within(0.00001f));
                AssertSpansScreenWidth(viewport, width);
                AssertSpansScreenWidth(topDivider, width);
                AssertSpansScreenWidth(bottomDivider, width);
                Assert.That(artwork.parent.localScale.x, Is.EqualTo(artwork.parent.localScale.y).Within(0.002f));
                Assert.That(scroll.vertical, Is.EqualTo(artworkEdges.y - artworkEdges.x > mapScreenHeight + 0.01f));

                VerifyHiddenEdges(scroll, artwork, new Vector2(leftInset, rightInset));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [TestCase(1080, 1920)]
        [TestCase(1206, 2622, 0f, 102f / 2622f, 186f / 2622f, 229.7f)]
        [TestCase(1440, 2960)]
        [TestCase(1440, 2752)]
        [TestCase(2054, 2752)]
        [TestCase(1440, 2960, 0.03f, 0.035f, 0.075f)]
        public void SceneHeadersAndMenusShareScreenLayout(int width, int height,
            float safeLeft = 0f, float safeBottom = 0f, float safeTop = 0f, float expectedInset = 0f)
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Map.unity", OpenSceneMode.Additive);
            var uiScene = EditorSceneManager.OpenScene("Assets/Scenes/UI.unity", OpenSceneMode.Additive);
            try
            {
                var mapCanvas = scene.GetRootGameObjects().Select(root => root.GetComponent<Canvas>())
                    .Single(canvas => canvas != null);
                var uiCanvas = uiScene.GetRootGameObjects().Select(root => root.GetComponent<Canvas>())
                    .Single(canvas => canvas != null);
                var screenSize = new Vector2(width, height);
                EmulateScreenCanvas(mapCanvas, screenSize);
                EmulateScreenCanvas(uiCanvas, screenSize);
                var safeArea = (RectTransform)uiCanvas.transform.Find("Safe Area");
                var safeRect = Rect.MinMaxRect(safeLeft, safeBottom, 1f, 1f - safeTop);
                var ui = uiCanvas.GetComponent("GameUIController");
                var setSafeArea = ui.GetType().GetMethod("SetSafeArea", BindingFlags.Instance | BindingFlags.NonPublic);
                setSafeArea.Invoke(ui, new object[] { safeRect });
                Canvas.ForceUpdateCanvases();

                AssertFullScreenBackground((RectTransform)safeArea.Find("MenuController/ExpandableMenu/Background"),
                    screenSize);
                foreach (RectTransform popup in safeArea.Find("PopupManager"))
                {
                    var background = (RectTransform)popup.Find("Background");
                    Assert.That(background, Is.Not.Null, popup.name);
                    AssertFullScreenBackground(background, screenSize);
                    Assert.That(popup.rect.size, Is.EqualTo(safeArea.rect.size), popup.name);
                }

                var map = mapCanvas.GetComponent("MapController");
                var divider = (RectTransform)mapCanvas.transform.Find("TopDivider");
                var mapHeader = (RectTransform)mapCanvas.transform.Find("HeaderBackgroundTexture");
                var districtHeader = (RectTransform)safeArea.Find("HeaderBackgroundTexture");
                var districtDivider = (RectTransform)safeArea.Find("TopDivider");
                var toggle = (RectTransform)uiCanvas.transform.Find("Safe Area/MenuController/Button_Menu");
                var referenceX = toggle.anchoredPosition.x;
                var menu = ui.GetType().GetField("m_menuController", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(ui);
                var panel = (RectTransform)menu.GetType().GetField("m_menuPanel", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(menu);
                var resources = (RectTransform)safeArea.Find("UserInfoViewController");
                menu.GetType().GetMethod("CreateMessageCenter", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(menu, null);
                var messages = (RectTransform)toggle.parent.Find("Button_MessageCenter");
                var setMapMode = ui.GetType().GetMethod("SetMapMode");
                var updateHeader = ui.GetType().GetMethod("UpdateHeaderLayout", BindingFlags.Instance | BindingFlags.NonPublic);
                var applyLayout = map.GetType().GetMethod("ApplyViewportLayout", BindingFlags.Instance | BindingFlags.NonPublic);

                setMapMode.Invoke(ui, new object[] { divider });
                Assert.That(applyLayout.Invoke(map, new object[] { safeRect }), Is.True);
                updateHeader.Invoke(ui, null);

                var dividerBounds = GetScreenVerticalBounds(divider);
                var frameScale = Mathf.Abs(divider.lossyScale.y);
                if (expectedInset > 0f)
                    Assert.That(height - dividerBounds.y, Is.EqualTo(expectedInset).Within(0.002f));
                var toggleBounds = GetScreenVerticalBounds(toggle);
                Assert.That(GetScreenVerticalBounds(messages), Is.EqualTo(toggleBounds));
                Assert.That(messages.TransformPoint(Vector3.right * messages.rect.xMin).x,
                    Is.GreaterThan(toggle.TransformPoint(Vector3.right * toggle.rect.xMax).x));
                var menuGap = 28f * frameScale;
                Assert.That(toggleBounds.y, Is.EqualTo(dividerBounds.x - menuGap).Within(0.002f));
                Assert.That(toggle.position.x, Is.EqualTo(safeLeft * width + referenceX * frameScale).Within(0.002f));
                Assert.That(toggleBounds.y - toggleBounds.x, Is.EqualTo(toggle.rect.height * frameScale).Within(0.002f));
                Assert.That(toggle.lossyScale.x, Is.EqualTo(frameScale).Within(0.002f));
                Assert.That(panel.lossyScale.x, Is.EqualTo(frameScale).Within(0.002f));
                Assert.That(panel.lossyScale.y, Is.EqualTo(frameScale).Within(0.002f));
                Assert.That(GetScreenVerticalBounds(panel).y, Is.EqualTo(toggleBounds.x - 10f * frameScale).Within(0.002f));
                var leftEdge = toggle.TransformPoint(new Vector3(toggle.rect.xMin, 0f)).x;
                Assert.That(panel.TransformPoint(new Vector3(panel.rect.xMin, 0f)).x, Is.EqualTo(leftEdge).Within(0.002f));

                setMapMode.Invoke(ui, new object[] { null });
                updateHeader.Invoke(ui, null);
                var districtDividerBounds = GetScreenVerticalBounds(districtDivider);
                var mapDividerBounds = GetScreenVerticalBounds(divider);
                var districtHeaderBounds = GetScreenVerticalBounds(districtHeader);
                var mapHeaderBounds = GetScreenVerticalBounds(mapHeader);
                Assert.That(districtDividerBounds.x, Is.EqualTo(mapDividerBounds.x).Within(0.002f));
                Assert.That(districtDividerBounds.y, Is.EqualTo(mapDividerBounds.y).Within(0.002f));
                Assert.That(districtHeaderBounds.x, Is.EqualTo(mapHeaderBounds.x).Within(0.002f));
                Assert.That(districtHeaderBounds.y, Is.EqualTo(mapHeaderBounds.y).Within(0.002f));
                AssertSpansScreenWidth(districtDivider, width);
                AssertSpansScreenWidth(districtHeader, width);
                var districtToggleBounds = GetScreenVerticalBounds(toggle);
                Assert.That(GetScreenVerticalBounds(messages), Is.EqualTo(districtToggleBounds));
                var badge = (RectTransform)messages.Find("JournalUnread");
                Assert.That(badge.TransformPoint(Vector3.right * badge.rect.xMax).x,
                    Is.LessThan(resources.TransformPoint(Vector3.right * resources.rect.xMin).x));
                Assert.That(districtToggleBounds.x, Is.EqualTo(toggleBounds.x).Within(0.002f));
                Assert.That(districtToggleBounds.y, Is.EqualTo(toggleBounds.y).Within(0.002f));
                Assert.That(toggle.position.x, Is.EqualTo(safeLeft * width + referenceX * frameScale).Within(0.002f));
                Assert.That(toggle.lossyScale.x, Is.EqualTo(frameScale).Within(0.002f));
                Assert.That(panel.lossyScale.x, Is.EqualTo(frameScale).Within(0.002f));
                Assert.That(panel.lossyScale.y, Is.EqualTo(frameScale).Within(0.002f));
                Assert.That(GetScreenVerticalBounds(resources).y, Is.EqualTo(districtToggleBounds.y).Within(0.002f));
            }
            finally
            {
                EditorSceneManager.CloseScene(uiScene, removeScene: true);
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [Test]
        public void CurtainsCoverScreenOutsideSafeArea()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/UI.unity", OpenSceneMode.Additive);
            try
            {
                var canvas = scene.GetRootGameObjects().Select(root => root.GetComponent<Canvas>())
                    .Single(c => c != null);
                var screen = new Vector2(1206, 2622);
                EmulateScreenCanvas(canvas, screen);
                var safeArea = (RectTransform)canvas.transform.Find("Safe Area");
                safeArea.anchorMin = new Vector2(0f, 102f / screen.y);
                safeArea.anchorMax = new Vector2(1f, 1f - 186f / screen.y);
                Canvas.ForceUpdateCanvases();

                var curtains = canvas.GetComponentsInChildren<RectTransform>(true).Single(rect => rect.name == "Curtains");
                var top = (RectTransform)curtains.Find("Popup/Part_1");
                var bottom = (RectTransform)curtains.Find("Popup/Part_2");
                var upper = GetScreenVerticalBounds(top);
                var lower = GetScreenVerticalBounds(bottom);
                Assert.That(lower.x, Is.EqualTo(0f).Within(0.002f));
                Assert.That(upper.y, Is.EqualTo(screen.y).Within(0.002f));
                Assert.That(lower.y, Is.EqualTo(upper.x).Within(0.002f));
                AssertSpansScreenWidth(top, screen.x);
                AssertSpansScreenWidth(bottom, screen.x);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        private static void EmulateScreenCanvas(Canvas canvas, Vector2 screenSize)
        {
            var scaler = canvas.GetComponent<CanvasScaler>();
            var scale = Mathf.Pow(screenSize.x / scaler.referenceResolution.x, 1f - scaler.matchWidthOrHeight) *
                        Mathf.Pow(screenSize.y / scaler.referenceResolution.y, scaler.matchWidthOrHeight);
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)canvas.transform;
            rect.localScale = Vector3.one * scale;
            rect.sizeDelta = screenSize / scale;
            rect.position = screenSize * rect.pivot;
        }

        private static Vector2 GetScreenVerticalBounds(RectTransform rect)
        {
            var first = rect.TransformPoint(new Vector3(0f, rect.rect.yMin)).y;
            var second = rect.TransformPoint(new Vector3(0f, rect.rect.yMax)).y;
            return new Vector2(Mathf.Min(first, second), Mathf.Max(first, second));
        }

        private static void AssertFullScreenBackground(RectTransform background, Vector2 screen)
        {
            var name = background.parent.name;
            Assert.That(background.GetComponent<Image>().raycastTarget, Is.True, name);
            AssertSpansScreenWidth(background, screen.x);
            var bounds = GetScreenVerticalBounds(background);
            Assert.That(bounds.x, Is.EqualTo(0f).Within(0.002f), name);
            Assert.That(bounds.y, Is.EqualTo(screen.y).Within(0.002f), name);
        }

        private static void AssertSpansScreenWidth(RectTransform rect, float screenWidth)
        {
            var left = rect.TransformPoint(new Vector3(rect.rect.xMin, 0f)).x;
            var right = rect.TransformPoint(new Vector3(rect.rect.xMax, 0f)).x;
            Assert.That(left, Is.EqualTo(0f).Within(0.002f), rect.name);
            Assert.That(right, Is.EqualTo(screenWidth).Within(0.002f), rect.name);
        }

        private static void VerifyHiddenEdges(MapScrollRect scroll, RectTransform artwork, Vector2 minimumInsets)
        {
            var viewport = scroll.viewport;
            scroll.horizontalNormalizedPosition = 0f;

            Vector2 GetHiddenMargins()
            {
                var left = viewport.InverseTransformPoint(artwork.TransformPoint(new Vector3(artwork.rect.xMin, 0f)));
                var right = viewport.InverseTransformPoint(artwork.TransformPoint(new Vector3(artwork.rect.xMax, 0f)));
                return new Vector2(viewport.rect.xMin - left.x, right.x - viewport.rect.xMax);
            }

            void AssertVerticalCoverage()
            {
                var bottom = viewport.InverseTransformPoint(
                    artwork.TransformPoint(new Vector3(0f, artwork.rect.yMin))).y;
                var top = viewport.InverseTransformPoint(
                    artwork.TransformPoint(new Vector3(0f, artwork.rect.yMax))).y;
                Assert.That(bottom, Is.LessThanOrEqualTo(viewport.rect.yMin + 0.002f));
                Assert.That(top, Is.GreaterThanOrEqualTo(viewport.rect.yMax - 0.002f));
            }

            var leftAtRest = GetHiddenMargins().x;
            var center = RectTransformUtility.WorldToScreenPoint(null, viewport.position);
            var pointer = new PointerEventData(null)
            {
                button = PointerEventData.InputButton.Left,
                position = center
            };
            var initialHeight = scroll.content.anchoredPosition.y;
            scroll.OnInitializePotentialDrag(pointer);
            scroll.OnBeginDrag(pointer);

            Assert.That(leftAtRest, Is.GreaterThan(minimumInsets.x + 0.02f));
            pointer.position = RectTransformUtility.WorldToScreenPoint(null, viewport.TransformPoint(new Vector3(10f, 0f)));
            scroll.OnDrag(pointer);
            Assert.That(GetHiddenMargins().x, Is.InRange(minimumInsets.x + 0.01f, leftAtRest - 0.01f));

            pointer.position = center + new Vector2(10000f, 10000f);
            scroll.OnDrag(pointer);
            Assert.That(GetHiddenMargins().x, Is.EqualTo(minimumInsets.x).Within(0.001f));
            Assert.That(GetHiddenMargins().y, Is.GreaterThanOrEqualTo(minimumInsets.y - 0.001f));
            if (scroll.vertical)
                Assert.That(scroll.content.anchoredPosition.y, Is.GreaterThan(initialHeight));
            else
                Assert.That(scroll.content.anchoredPosition.y, Is.EqualTo(initialHeight).Within(0.001f));
            AssertVerticalCoverage();

            pointer.position = center - new Vector2(10000f, 10000f);
            scroll.OnDrag(pointer);
            scroll.OnEndDrag(pointer);
            Assert.That(GetHiddenMargins().x, Is.GreaterThanOrEqualTo(minimumInsets.x - 0.001f));
            Assert.That(GetHiddenMargins().y, Is.EqualTo(minimumInsets.y).Within(0.001f));
            if (scroll.vertical)
                Assert.That(scroll.content.anchoredPosition.y, Is.LessThan(initialHeight));
            else
                Assert.That(scroll.content.anchoredPosition.y, Is.EqualTo(initialHeight).Within(0.001f));
            AssertVerticalCoverage();
        }

        [Test]
        public void CityCoreWorldPlotsCanChangeIndependently()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/District/CityCore.unity", OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var world = roots.SelectMany(r => r.GetComponents<IWorldPlotController>()).Single();
                var plots = roots.SelectMany(r => r.GetComponentsInChildren<PlaceHolder>(true)).ToArray();
                var cameras = roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).ToArray();
                Assert.That(plots, Has.Length.EqualTo(8));
                Assert.That(cameras, Has.Length.EqualTo(2));
                var main = cameras.Single(c => c.CompareTag("MainCamera"));
                Assert.That(cameras.Single(c => c != main).transform.parent, Is.EqualTo(main.transform));
                var objects = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                Assert.That(objects.Any(t => t.name.Contains("Crossroads") ||
                    t.GetComponent("CityCoreDaylightReview") != null), Is.False);
                var rubble = objects.Single(t => t.name == "Scorched paving 08").gameObject;
                var cleared = objects.Single(t => t.name == "Vacant 08").gameObject;
                var yard = objects.Single(t => t.name.StartsWith("Yard 08 ")).gameObject;
                var eighth = plots.Single(p => p.Type == PlaceHolderType.InnerRingB);
                var empty = plots.First(p => p.Type == PlaceHolderType.InnerRingA);
                void Show(PlaceHolder p, PlaceHolderStatus status) =>
                    world.ShowPlot(new Data.Model.PlaceholderModel(p.Id, DistrictName.CityCore, p.ContentId, status, p.Type));
                Show(empty, PlaceHolderStatus.Unlocked);
                foreach (var status in new[] { PlaceHolderStatus.Locked, PlaceHolderStatus.Unlocked,
                             PlaceHolderStatus.Occupied, PlaceHolderStatus.Unlocked })
                {
                    Show(eighth, status);
                    Assert.That(rubble.activeInHierarchy, Is.EqualTo(status == PlaceHolderStatus.Locked));
                    Assert.That(cleared.activeInHierarchy, Is.EqualTo(status == PlaceHolderStatus.Unlocked));
                    Assert.That(yard.activeInHierarchy, Is.EqualTo(status == PlaceHolderStatus.Occupied));
                    Assert.That(objects.Single(t => t.name.StartsWith("Vacant 02 ")).gameObject.activeInHierarchy, Is.True);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [TestCase(DistrictName.CityCore)]
        [TestCase(DistrictName.Ironworks)]
        public void SliceDistrictSavedPlotsResolveToUniqueScenePads(DistrictName district)
        {
            var asset = AssetDatabase.LoadAssetAtPath<SceneTemplate>(
                $"Assets/AssetDataBase/Resources/Districts/{district}.asset");
            Assert.That(asset, Is.Not.Null);
            var scene = EditorSceneManager.OpenScene($"Assets/Scenes/District/{district}.unity",
                OpenSceneMode.Additive);
            try
            {
                var controllers = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponents<ISceneController>()).ToArray();
                Assert.That(controllers, Has.Length.EqualTo(1));
                var ids = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<PlaceHolder>(true))
                    .Select(plot => plot.Id).ToArray();
                foreach (var plot in asset.SceneBuildings)
                {
                    Assert.That(ids.Count(id => id == plot.Id), Is.EqualTo(1), plot.Id);
                    Assert.That(controllers[0].GetPlaceholderTransform(plot.Id), Is.Not.Null, plot.Id);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

    }
}

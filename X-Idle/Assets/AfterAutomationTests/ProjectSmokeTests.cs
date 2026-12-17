using System.Linq;
using Data.ContentLibrary.Templates;
using Data.Enum;
using GameEnvironment.Controller;
using NUnit.Framework;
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
        public void StrategicMapArtworkAndDistrictButtonsShareTheHorizontalDragViewport()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Map.unity", OpenSceneMode.Additive);
            try
            {
                var scroll = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<ScrollRect>()).Single();
                Assert.That(scroll.horizontal, Is.True);
                Assert.That(scroll.vertical, Is.False);
                Assert.That(scroll.movementType, Is.EqualTo(ScrollRect.MovementType.Clamped));
                Assert.That(scroll.viewport.GetComponent<RectMask2D>(), Is.Not.Null);

                var artwork = scroll.content.Find("Map").GetComponent<Image>();
                Assert.That(AssetDatabase.GetAssetPath(artwork.sprite),
                    Is.EqualTo("Assets/Source/UI/Map/Map 2.2.png"));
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

                VerifyClampedHorizontalDrag(scroll);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        private static void VerifyClampedHorizontalDrag(ScrollRect scroll)
        {
            var viewport = scroll.viewport;
            viewport.anchorMin = viewport.anchorMax = new Vector2(0.5f, 0.5f);
            viewport.sizeDelta = new Vector2(320f, 560f);
            scroll.content.sizeDelta = new Vector2(600f, 600f);
            scroll.content.anchoredPosition = Vector2.zero;
            Canvas.ForceUpdateCanvases();

            var center = RectTransformUtility.WorldToScreenPoint(null, viewport.position);
            var pointer = new PointerEventData(null)
            {
                button = PointerEventData.InputButton.Left,
                position = center
            };
            var initialHeight = scroll.content.anchoredPosition.y;
            scroll.OnInitializePotentialDrag(pointer);
            scroll.OnBeginDrag(pointer);

            pointer.position = center + new Vector2(10000f, 10000f);
            scroll.OnDrag(pointer);
            Assert.That(scroll.horizontalNormalizedPosition, Is.EqualTo(0f).Within(0.001f));
            Assert.That(scroll.content.anchoredPosition.y, Is.EqualTo(initialHeight).Within(0.001f));

            pointer.position = center - new Vector2(10000f, 10000f);
            scroll.OnDrag(pointer);
            scroll.OnEndDrag(pointer);
            Assert.That(scroll.horizontalNormalizedPosition, Is.EqualTo(1f).Within(0.001f));
            Assert.That(scroll.content.anchoredPosition.y, Is.EqualTo(initialHeight).Within(0.001f));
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

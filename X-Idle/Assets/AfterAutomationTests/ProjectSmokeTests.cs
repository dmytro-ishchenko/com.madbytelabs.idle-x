using System.Linq;
using Data.ContentLibrary.Templates;
using Data.Enum;
using GameEnvironment.Controller;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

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

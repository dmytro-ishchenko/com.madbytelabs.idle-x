using System.Linq;
using NUnit.Framework;
using UnityEditor;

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
    }
}
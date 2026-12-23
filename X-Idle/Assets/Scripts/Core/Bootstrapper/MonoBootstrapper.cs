using Common.Enum;
using Data;
using GameEnvironment;
using MadByteLabs.Analytics;
using SceneLoader;
using UI;
using UnityEngine;

namespace Core.Bootstrapper
{
    public class MonoBootstrapper : MonoBehaviour, IBootstrapper
    {
        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            var app = new Application(this);
        }

        public void Bootstrap()
        {
            AnalyticsBootstrap.Initialize(
                new[] { "Scrap", "Energy", "Food", "Water", "Data", "Parts" },
                new[] { "Production", "OfflineProduction", "Build", "Upgrade", "Unlock", "Dismantle" });
            IAppSceneLoader sceneLoader = new AppSceneLoader();
            IApplicationData data = new ApplicationData();
            IEnvironment environment = new Environment(data);
            IUISystem uiSystem = new UISystem(data, environment, sceneLoader);

            data.InitApplicationData(() => _ = LoadUI(sceneLoader, uiSystem));
        }

        private static async System.Threading.Tasks.Task LoadUI(IAppSceneLoader sceneLoader, IUISystem uiSystem)
        {
            try
            {
                var scene = await sceneLoader.SwitchToScene(SceneName.UI);
                if (scene.isLoaded)
                    await uiSystem.ShowUI(scene);
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
            }
        }
    }
}

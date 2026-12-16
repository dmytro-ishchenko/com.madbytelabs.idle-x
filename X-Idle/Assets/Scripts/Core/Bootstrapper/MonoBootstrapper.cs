using Common.Enum;
using Data;
using GameEnvironment;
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
            IAppSceneLoader sceneLoader = new AppSceneLoader();
            IApplicationData data = new ApplicationData();
            IEnvironment environment = new Environment(data);
            IUISystem uiSystem = new UISystem(data, environment, sceneLoader);

            data.InitApplicationData(async () =>
            {
                var scene = await sceneLoader.SwitchToScene(SceneName.UI);
                if (scene.isLoaded)
                    await uiSystem.ShowUI(scene);
            });
        }
    }
}

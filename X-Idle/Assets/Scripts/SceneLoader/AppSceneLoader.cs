using System;
using System.Threading.Tasks;
using Common.Enum;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SceneLoader
{
    internal sealed class AppSceneLoader : SceneTransitions<Scene>, IAppSceneLoader
    {
        protected override Scene Active => SceneManager.GetActiveScene();
        protected override Scene Find(SceneName name) => SceneManager.GetSceneByName(name.ToString());
        protected override bool IsLoaded(Scene scene) => scene.isLoaded;
        protected override bool Activate(Scene scene) => SceneManager.SetActiveScene(scene);

        protected override async Task<Scene> Load(SceneName name, LoadSceneMode mode)
        {
            var sceneName = name.ToString();
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                throw new InvalidOperationException($"Scene {sceneName} is unavailable in the build.");
            }

            var operation = SceneManager.LoadSceneAsync(sceneName, mode)
                ?? throw new InvalidOperationException($"Could not start loading scene {sceneName}.");
            await operation;
            return Find(name);
        }

        protected override async Task Unload(Scene scene)
        {
            var operation = SceneManager.UnloadSceneAsync(scene)
                ?? throw new InvalidOperationException($"Could not start unloading scene {scene.name}.");
            await operation;
        }
    }
}

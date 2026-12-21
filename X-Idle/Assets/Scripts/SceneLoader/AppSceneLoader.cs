using System;
using System.Threading.Tasks;
using Common.Enum;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SceneLoader
{
    internal class AppSceneLoader : IAppSceneLoader
    {
        private bool m_loading;

        public async Task<Scene> SwitchToScene(SceneName sceneName)
        {
            if (m_loading)
                return default;

            m_loading = true;
            try
            {
                return await LoadScene(sceneName, LoadSceneMode.Single);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return default;
            }
            finally
            {
                m_loading = false;
            }
        }

        public async Task<Scene> ReplaceScene(Scene previous, SceneName sceneName, Func<Scene, bool> validate,
            Func<bool> cancelled = null)
        {
            if (m_loading)
                return default;

            m_loading = true;
            Scene next = default;
            try
            {
                next = await LoadScene(sceneName, LoadSceneMode.Additive);
                if (!next.isLoaded)
                    return default;

                // An additive load cannot be stopped. Discard it before switching the active scene.
                if (cancelled?.Invoke() == true)
                {
                    await SceneManager.UnloadSceneAsync(next);
                    return default;
                }

                if (!validate(next) || !SceneManager.SetActiveScene(next))
                    throw new InvalidOperationException($"Could not initialize scene {sceneName}.");

                if (previous.isLoaded)
                    await SceneManager.UnloadSceneAsync(previous);

                return next;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                if (previous.isLoaded)
                    SceneManager.SetActiveScene(previous);
                if (next.isLoaded)
                    await SceneManager.UnloadSceneAsync(next);
                return default;
            }
            finally
            {
                m_loading = false;
            }
        }

        private static async Task<Scene> LoadScene(SceneName name, LoadSceneMode mode)
        {
            var sceneName = name.ToString();
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"Scene {sceneName} is unavailable in the build.");
                return default;
            }

            Scene scene = SceneManager.GetSceneByName(sceneName);
            if (scene.isLoaded)
                return scene;

            await SceneManager.LoadSceneAsync(sceneName, mode);
            return SceneManager.GetSceneByName(sceneName);
        }
    }
}

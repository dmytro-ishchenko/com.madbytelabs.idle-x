using System;
using System.Threading.Tasks;
using Common.Enum;
using UnityEngine.SceneManagement;

namespace SceneLoader
{
    public interface IAppSceneLoader
    {
        Task<Scene> SwitchToScene(SceneName sceneName);
        Task<Scene> ReplaceScene(Scene previous, SceneName sceneName, Func<Scene, bool> validate,
            Func<bool> cancelled = null);
    }
}

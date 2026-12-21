using System;
using System.Threading.Tasks;
using Common.Enum;
using UnityEngine.SceneManagement;

namespace SceneLoader
{
    public interface IAppSceneLoader
    {
        // Await completion on the Unity thread. Failures fault the task, cancellation completes after cleanup.
        Task<Scene> SwitchToScene(SceneName sceneName);
        Task<Scene> ReplaceScene(Scene previous, SceneName sceneName, Func<Scene, bool> validate,
            Func<bool> cancelled = null);
    }
}

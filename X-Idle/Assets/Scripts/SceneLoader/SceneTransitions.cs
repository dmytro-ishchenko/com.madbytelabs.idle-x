using System;
using System.Threading;
using System.Threading.Tasks;
using Common.Enum;
using UnityEngine.SceneManagement;

namespace SceneLoader
{
    internal abstract class SceneTransitions<TScene> where TScene : struct
    {
        private readonly SemaphoreSlim m_transition = new(1, 1);

        protected abstract TScene Active { get; }
        protected abstract TScene Find(SceneName name);
        protected abstract bool IsLoaded(TScene scene);
        protected abstract bool Activate(TScene scene);
        protected abstract Task<TScene> Load(SceneName name, LoadSceneMode mode);
        protected abstract Task Unload(TScene scene);

        public async Task<TScene> SwitchToScene(SceneName sceneName)
        {
            await m_transition.WaitAsync();
            try
            {
                var scene = Find(sceneName);
                if (IsLoaded(scene))
                {
                    if (!scene.Equals(Active) && !Activate(scene))
                    {
                        throw new InvalidOperationException($"Could not activate scene {sceneName}.");
                    }

                    return scene;
                }

                return await LoadChecked(sceneName, LoadSceneMode.Single);
            }
            finally
            {
                m_transition.Release();
            }
        }

        public async Task<TScene> ReplaceScene(TScene previous, SceneName sceneName, Func<TScene, bool> validate,
            Func<bool> cancelled = null)
        {
            var expected = previous.Equals(default(TScene)) ? Active : previous;
            await m_transition.WaitAsync();
            try
            {
                CheckCancellation(cancelled);
                var next = Find(sceneName);
                if (IsLoaded(next) && next.Equals(Active))
                {
                    Validate(next, sceneName, validate);
                    return next;
                }

                // Another request may have committed while this one was waiting.
                if (!Active.Equals(expected) || !IsLoaded(expected))
                {
                    throw new InvalidOperationException($"Stale scene replacement request for {sceneName}.");
                }

                var ownsNext = !IsLoaded(next);
                if (ownsNext)
                {
                    next = await LoadChecked(sceneName, LoadSceneMode.Additive);
                }

                try
                {
                    // Unity cannot interrupt an additive load. Cancel before committing the switch.
                    CheckCancellation(cancelled);
                    Validate(next, sceneName, validate);
                    if (!Activate(next))
                    {
                        throw new InvalidOperationException($"Could not activate scene {sceneName}.");
                    }

                    if (!previous.Equals(default(TScene)))
                    {
                        await UnloadChecked(previous);
                    }

                    return next;
                }
                catch (Exception failure)
                {
                    try
                    {
                        if (Active.Equals(next) && (!IsLoaded(expected) || !Activate(expected)))
                        {
                            throw new InvalidOperationException($"Could not roll back scene {sceneName}.");
                        }

                        if (ownsNext && IsLoaded(next))
                        {
                            await UnloadChecked(next);
                        }
                    }
                    catch (Exception cleanup)
                    {
                        throw new AggregateException(failure, cleanup);
                    }

                    throw;
                }
            }
            finally
            {
                m_transition.Release();
            }
        }

        private async Task<TScene> LoadChecked(SceneName name, LoadSceneMode mode)
        {
            var scene = await Load(name, mode);
            if (!IsLoaded(scene))
            {
                throw new InvalidOperationException($"Scene {name} did not finish loading.");
            }

            return scene;
        }

        private async Task UnloadChecked(TScene scene)
        {
            await Unload(scene);
            if (IsLoaded(scene))
            {
                throw new InvalidOperationException($"Scene {scene} is still loaded after unloading.");
            }
        }

        private static void CheckCancellation(Func<bool> cancelled)
        {
            if (cancelled?.Invoke() == true)
            {
                throw new OperationCanceledException();
            }
        }

        private static void Validate(TScene scene, SceneName name, Func<TScene, bool> validate)
        {
            if (!validate(scene))
            {
                throw new InvalidOperationException($"Could not initialize scene {name}.");
            }
        }
    }
}

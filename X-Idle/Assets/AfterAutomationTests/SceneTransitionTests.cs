using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Common.Enum;
using NUnit.Framework;
using SceneLoader;
using UnityEngine.SceneManagement;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class SceneTransitionTests
    {
        private sealed class Scenes : SceneTransitions<int>
        {
            public readonly HashSet<int> Loaded = new() { Ui, Map };
            public readonly List<int> Loads = new();
            public readonly List<int> Unloads = new();
            public int Current = Map;
            public TaskCompletionSource<bool> Loading;
            public TaskCompletionSource<bool> Unloading;
            public bool RejectActivation;
            public bool MissingScene;
            public bool SkipUnload;

            protected override int Active => Current;
            protected override int Find(SceneName name) => Loaded.Contains(Id(name)) ? Id(name) : 0;
            protected override bool IsLoaded(int scene) => Loaded.Contains(scene);

            protected override bool Activate(int scene)
            {
                if (RejectActivation || !Loaded.Contains(scene))
                {
                    return false;
                }

                Current = scene;
                return true;
            }

            protected override async Task<int> Load(SceneName name, LoadSceneMode mode)
            {
                Loads.Add(Id(name));
                if (Loading != null)
                {
                    await Loading.Task;
                }

                if (MissingScene)
                {
                    return 0;
                }

                if (mode == LoadSceneMode.Single)
                {
                    Loaded.Clear();
                    Current = Id(name);
                }

                Loaded.Add(Id(name));
                return Id(name);
            }

            protected override async Task Unload(int scene)
            {
                Unloads.Add(scene);
                if (Unloading != null)
                {
                    await Unloading.Task;
                }

                if (!SkipUnload)
                {
                    Loaded.Remove(scene);
                }
            }
        }

        private static int Id(SceneName name) => (int)name + 1;
        private static readonly int Ui = Id(SceneName.UI);
        private static readonly int Map = Id(SceneName.Map);
        private static readonly int City = Id(SceneName.CityCore);

        private static async Task ExpectFailure<T>(Task operation) where T : Exception
        {
            try
            {
                await operation;
            }
            catch (T)
            {
                return;
            }

            Assert.Fail($"Expected {typeof(T).Name}.");
        }

        [Test]
        public async Task ExistingInactiveSceneIsActivatedWithoutReloading()
        {
            var scenes = new Scenes();
            Assert.That(await scenes.SwitchToScene(SceneName.UI), Is.EqualTo(Ui));
            Assert.That(scenes.Current, Is.EqualTo(Ui));
            Assert.That(scenes.Loads, Is.Empty);
            Assert.That(scenes.Unloads, Is.Empty);
        }

        [Test]
        public async Task InitialMapKeepsUiAndRepeatedRequestDoesNotUnloadMap()
        {
            var scenes = new Scenes { Current = Ui };
            scenes.Loaded.Remove(Map);
            Assert.That(await scenes.ReplaceScene(default, SceneName.Map, _ => true), Is.EqualTo(Map));
            Assert.That(await scenes.ReplaceScene(Map, SceneName.Map, _ => true), Is.EqualTo(Map));
            Assert.That(scenes.Loads, Is.EqualTo(new[] { Map }));
            Assert.That(scenes.Unloads, Is.Empty);
            Assert.That(scenes.Loaded, Is.EquivalentTo(new[] { Ui, Map }));
        }

        [Test]
        public async Task CancellationIsNotReportedUntilCleanupFinishes()
        {
            var scenes = new Scenes { Unloading = new TaskCompletionSource<bool>() };
            var checks = 0;
            var visit = scenes.ReplaceScene(Map, SceneName.CityCore, _ => true, () => ++checks > 1);
            var queued = scenes.ReplaceScene(Map, SceneName.Map, _ => true);
            Assert.That(scenes.Unloads, Is.EqualTo(new[] { City }));
            Assert.That(visit.IsCompleted || queued.IsCompleted, Is.False);
            scenes.Unloading.SetResult(true);
            await ExpectFailure<OperationCanceledException>(visit);
            Assert.That(await queued, Is.EqualTo(Map));
            Assert.That(scenes.Loaded, Is.EquivalentTo(new[] { Ui, Map }));
        }

        [Test]
        public async Task DuplicateAndStaleRequestsWaitForPreviousUnload()
        {
            var scenes = new Scenes { Unloading = new TaskCompletionSource<bool>() };
            var first = scenes.ReplaceScene(Map, SceneName.CityCore, _ => true);
            var duplicate = scenes.ReplaceScene(Map, SceneName.CityCore, _ => true);
            var stale = scenes.ReplaceScene(Map, SceneName.Ironworks, _ => true);
            Assert.That(first.IsCompleted || duplicate.IsCompleted || stale.IsCompleted, Is.False);
            Assert.That(scenes.Loads, Is.EqualTo(new[] { City }));
            scenes.Unloading.SetResult(true);

            Assert.That(await first, Is.EqualTo(City));
            Assert.That(await duplicate, Is.EqualTo(City));
            await ExpectFailure<InvalidOperationException>(stale);
            Assert.That(scenes.Loads, Is.EqualTo(new[] { City }));
            Assert.That(scenes.Unloads, Is.EqualTo(new[] { Map }));
            Assert.That(scenes.Loaded, Is.EquivalentTo(new[] { Ui, City }));
        }

        [Test]
        public async Task RapidPauseResumeWaitsForCancelledVisitCleanup()
        {
            var scenes = new Scenes { Loading = new TaskCompletionSource<bool>() };
            var pauseVersion = 0;
            var visit = scenes.ReplaceScene(Map, SceneName.CityCore, _ => true, () => pauseVersion != 0);
            pauseVersion++;
            var resume = scenes.ReplaceScene(Map, SceneName.Map, _ => true);
            pauseVersion++;
            var secondResume = scenes.ReplaceScene(Map, SceneName.Map, _ => true);
            Assert.That(resume.IsCompleted || secondResume.IsCompleted, Is.False);
            scenes.Loading.SetResult(true);
            await ExpectFailure<OperationCanceledException>(visit);
            Assert.That(visit.IsCanceled, Is.True);
            Assert.That(await resume, Is.EqualTo(Map));
            Assert.That(await secondResume, Is.EqualTo(Map));
            Assert.That(scenes.Current, Is.EqualTo(Map));
            Assert.That(scenes.Loads, Is.EqualTo(new[] { City }));
            Assert.That(scenes.Unloads, Is.EqualTo(new[] { City }));
        }

        [Test]
        public async Task SingleLoadWaitsForAdditiveUnloadAndDoesNotRepeat()
        {
            var scenes = new Scenes { Unloading = new TaskCompletionSource<bool>() };
            var first = scenes.ReplaceScene(Map, SceneName.CityCore, _ => true);
            var single = scenes.SwitchToScene(SceneName.Ironworks);
            var repeat = scenes.SwitchToScene(SceneName.Ironworks);
            Assert.That(scenes.Loads.Count, Is.EqualTo(1));
            scenes.Unloading.SetResult(true);
            await first;
            Assert.That(await single, Is.EqualTo(Id(SceneName.Ironworks)));
            Assert.That(await repeat, Is.EqualTo(scenes.Current));
            Assert.That(scenes.Loads.Count, Is.EqualTo(2));
        }

        [TestCase("validation")]
        [TestCase("activation")]
        [TestCase("missing")]
        public async Task FailedReplacementKeepsCurrentSceneAndAllowsRetry(string failure)
        {
            var scenes = new Scenes { RejectActivation = failure == "activation", MissingScene = failure == "missing" };
            var attempt = scenes.ReplaceScene(Map, SceneName.CityCore, _ => failure != "validation");
            await ExpectFailure<InvalidOperationException>(attempt);
            Assert.That(attempt.IsFaulted, Is.True);
            Assert.That(scenes.Current, Is.EqualTo(Map));
            Assert.That(scenes.Loaded, Is.EquivalentTo(new[] { Ui, Map }));
            scenes.RejectActivation = false;
            scenes.MissingScene = false;
            Assert.That(await scenes.ReplaceScene(Map, SceneName.CityCore, _ => true), Is.EqualTo(City));
        }

        [Test]
        public async Task FailedSingleLoadIsObservableAndReleasesQueue()
        {
            var scenes = new Scenes { Loading = new TaskCompletionSource<bool>() };
            var load = scenes.SwitchToScene(SceneName.CityCore);
            var queued = scenes.ReplaceScene(Map, SceneName.Map, _ => true);
            scenes.Loading.SetException(new InvalidOperationException("Load failed"));
            await ExpectFailure<InvalidOperationException>(load);
            Assert.That(await queued, Is.EqualTo(Map));
        }

        [Test]
        public async Task UnloadAndCleanupFailuresAreBothReported()
        {
            var scenes = new Scenes { SkipUnload = true };
            var operation = scenes.ReplaceScene(Map, SceneName.CityCore, _ => true);
            await ExpectFailure<AggregateException>(operation);
            var failure = (AggregateException)operation.Exception.InnerException;
            Assert.That(failure.InnerExceptions.Count, Is.EqualTo(2));
            Assert.That(scenes.Current, Is.EqualTo(Map));
            scenes.SkipUnload = false;
            Assert.That(await scenes.ReplaceScene(Map, SceneName.CityCore, _ => true), Is.EqualTo(City));
            Assert.That(scenes.Loads.Count, Is.EqualTo(1));
        }

        [Test]
        public async Task InvalidPreloadedSceneIsNotOwnedByRequest()
        {
            var scenes = new Scenes();
            scenes.Loaded.Add(City);
            await ExpectFailure<InvalidOperationException>(scenes.ReplaceScene(Map, SceneName.CityCore, _ => false));
            Assert.That(scenes.Unloads, Is.Empty);
            Assert.That(scenes.Current, Is.EqualTo(Map));
        }
    }
}

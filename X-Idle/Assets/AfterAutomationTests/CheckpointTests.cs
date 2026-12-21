using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Data;
using Data.ContentLibrary;
using Data.ContentLibrary.Templates.Placeholder;
using Data.Enum;
using Data.Events;
using Data.Loader;
using Data.Persistent;
using Data.Processor;
using NUnit.Framework;
using UnityEngine;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class CheckpointTests
    {
        private sealed class ManualTicks : IProcessor
        {
            public bool IsStarted { get; private set; }
            public int Starts { get; private set; }
            public event Action OnProcess;
            public void StartProcess(float tickTime)
            {
                Assert.That(IsStarted, Is.False);
                Assert.That(tickTime, Is.EqualTo(1));
                Starts++;
                IsStarted = true;
            }

            public void StopProcess() => IsStarted = false;
            public void Tick()
            {
                if (IsStarted) OnProcess?.Invoke();
            }
        }

        private IAssetLibrary m_assets;
        private IPlaceholderMapTemplate m_placeholders;
        private string m_folder;
        private string m_path;
        private long m_now;
        private double m_realtime;
        private ManualTicks m_ticks;

        [SetUp]
        public void SetUp()
        {
            m_assets = Resources.Load<AssetLibrary>("AssetLibrary");
            m_placeholders = Resources.Load<PlaceholderMapTemplate>("PlaceholderMap");
            m_folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            m_path = Path.Combine(m_folder, "SaveModel.json");
            m_now = 1000;
            m_realtime = 0;
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(m_folder)) Directory.Delete(m_folder, true);
        }

        private ApplicationData CreateSession()
        {
            m_ticks = new ManualTicks();
            return new ApplicationData(new UserDataLoader(m_path), m_ticks, () => m_now,
                () => m_realtime, m_assets, m_placeholders);
        }

        private ApplicationData StartSession()
        {
            var app = CreateSession();
            app.InitApplicationData(null);
            app.SetCurrentDistrict(DistrictName.CityCore);
            return app;
        }

        private void Advance(int seconds)
        {
            for (int i = 0; i < seconds; i++)
            {
                m_now++;
                m_realtime++;
                m_ticks.Tick();
            }
        }

        private string Build(ApplicationData app, BuildingType type)
        {
            var slot = app.UserPlaceHolderData.Values.First(p =>
                p.DistrictOwner == DistrictName.CityCore && p.Status == PlaceHolderStatus.Unlocked);
            Assert.That(m_assets.TryGetBuildingTemplateByType(type, out var template), Is.True);
            app.BuildingProcess(new BuildingProcessEventArgs(slot.Id, template.Id,
                BuildingActionType.CreateBuildingRequest));
            Assert.That(app.UserPlaceHolderData[slot.Id].Status, Is.EqualTo(PlaceHolderStatus.Occupied));
            return slot.Id;
        }

        private SaveModel Read(string suffix = "") => new UserDataLoader(m_path + suffix).Load(m_assets);

        [TestCase(AppStatus.None)]
        [TestCase(AppStatus.Initializing)]
        [TestCase(AppStatus.Init)]
        public void EarlyPauseDoesNotStartTicksOrOverwriteTheStartupCheckpoint(AppStatus when)
        {
            var app = CreateSession();
            int completions = 0;
            var states = new List<AppStatus>();
            void Suspend()
            {
                app.SetFocus(false);
                app.SetPaused(true);
                app.SetPaused(true);
            }

            app.OnAppStatusChanged += status =>
            {
                states.Add(status);
                if (status == when) Suspend();
                if (status == AppStatus.Init) Advance(1); // Time between the checkpoint and UI startup.
            };
            if (when == AppStatus.None) Suspend();
            app.InitApplicationData(() =>
            {
                completions++;
                Assert.That(app.AppStatus, Is.EqualTo(AppStatus.Pause));
                Assert.That(m_ticks.IsStarted, Is.False);
                Assert.That(app.UserBuildings, Is.Not.Empty);
            });
            app.InitApplicationData(() => completions++);
            Assert.That(completions, Is.EqualTo(1));
            Assert.That(states, Is.EqualTo(new[] { AppStatus.Initializing, AppStatus.Init, AppStatus.Pause }));
            Assert.That(m_ticks.Starts, Is.Zero);
            Assert.That(File.Exists(m_path + ".bak"), Is.False);
            Advance(3);
            app.SetPaused(false);
            Assert.That(app.AppStatus, Is.EqualTo(AppStatus.Pause));
            Advance(4);
            app.SetFocus(true);
            app.SetFocus(true);
            Assert.That(app.AppStatus, Is.EqualTo(AppStatus.Running));
            Assert.That(m_ticks.Starts, Is.EqualTo(1));
            Assert.That(app.GetOfflineReward().Time, Is.EqualTo(8));
            Assert.That(Read().Time, Is.EqualTo(1008));
        }

        [Test]
        public void FocusRestoredDuringInitDoesNotCreatePhantomOfflineProgress()
        {
            var app = CreateSession();
            app.SetFocus(false);
            app.OnAppStatusChanged += status =>
            {
                if (status == AppStatus.Init) app.SetFocus(true);
            };
            app.InitApplicationData(null);
            Assert.That(app.AppStatus, Is.EqualTo(AppStatus.Running));
            Assert.That(m_ticks.Starts, Is.EqualTo(1));
            Assert.That(app.GetOfflineReward(), Is.Null);
            Assert.That(File.Exists(m_path + ".bak"), Is.False);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SuspendDuringUiLoadPreservesProgressAndAppliesEachIntervalOnce(bool focusFirst)
        {
            var first = StartSession();
            Build(first, BuildingType.EnergyFarm);
            var yard = Build(first, BuildingType.ScrapYard);
            first.OnApplicationQuit();
            var expected = new Data.Model.UserData(m_assets, Read());
            Advance(5);

            var app = CreateSession();
            int completions = 0;
            app.InitApplicationData(() =>
            {
                completions++;
                Assert.That(app.GetOfflineReward().Time, Is.EqualTo(5));
                if (focusFirst) app.SetFocus(false);
                else app.SetPaused(true);
            });
            Assert.That(app.AppStatus, Is.EqualTo(AppStatus.Pause));
            Advance(2);
            app.SetFocus(false);
            app.SetPaused(true);
            Advance(3);
            if (focusFirst) app.SetFocus(true);
            else app.SetPaused(false);
            Assert.That(m_ticks.IsStarted, Is.False);
            Advance(2);
            app.SetPaused(false);
            app.SetFocus(true);
            app.SetPaused(false);
            Assert.That(completions, Is.EqualTo(1));
            Assert.That(m_ticks.Starts, Is.EqualTo(2));
            Assert.That(app.GetOfflineReward().Time, Is.EqualTo(7));
            Assert.That(app.UserPlaceHolderData[yard].Status, Is.EqualTo(PlaceHolderStatus.Occupied));
            var simulation = new UserDataProcessor();
            simulation.Init(m_assets, expected);
            simulation.Advance(12);
            Assert.That(app.UserResources.Resources, Is.EquivalentTo(expected.UserResources.Resources));
            var restarted = StartSession();
            Assert.That(restarted.GetOfflineReward().Time, Is.Zero);
            Assert.That(restarted.UserResources.Resources, Is.EquivalentTo(expected.UserResources.Resources));
        }

        [Test]
        public void RestartWithoutQuitReplaysOnlyTicksSinceLastSuccessfulCheckpoint()
        {
            var app = StartSession();
            Build(app, BuildingType.EnergyFarm);
            var yard = Build(app, BuildingType.ScrapYard);
            Advance(29);
            Assert.That(Read().Time, Is.EqualTo(1000));
            Advance(1);
            Assert.That(Read().Time, Is.EqualTo(1030));
            Advance(29);
            Assert.That(Read().Time, Is.EqualTo(1030));

            // Abandon the old instance without any pause, focus or quit callback.
            var restarted = StartSession();
            Assert.That(restarted.GetOfflineReward().Time, Is.EqualTo(29));
            Assert.That(restarted.UserResources.Resources, Is.EquivalentTo(app.UserResources.Resources));
            Assert.That(restarted.UserPlaceHolderData[yard].Status, Is.EqualTo(PlaceHolderStatus.Occupied));
            Assert.That(Read().Time, Is.EqualTo(1059));
            Assert.That(StartSession().GetOfflineReward().Time, Is.Zero);
        }

        [Test]
        public void RejectedUpgradeDoesNotRotateCheckpoints()
        {
            var app = StartSession();
            var id = Build(app, BuildingType.EnergyFarm);
            var farm = app.UserBuildings.Single(building => building.Id == id);
            app.UserResources.SetGameResource(GameResourceType.Scrap, 100);
            var popup = app.GetUpgradeBuildingContext(farm);
            Assert.That(popup.CanUpgrade, Is.True);
            app.UserResources.SetGameResource(GameResourceType.Scrap, 0);
            var primary = File.ReadAllText(m_path);
            var backup = File.ReadAllText(m_path + ".bak");
            var changes = 0;
            app.OnUserResourcesChanged += _ => changes++;

            app.BuildingProcess(popup.Request);

            Assert.That(changes, Is.Zero);
            Assert.That(farm.Level, Is.EqualTo(1));
            Assert.That(File.ReadAllText(m_path), Is.EqualTo(primary));
            Assert.That(File.ReadAllText(m_path + ".bak"), Is.EqualTo(backup));
        }

        [Test]
        public void TransactionAtDeadlineKeepsThePreviousBackupAndRestartsTimer()
        {
            var app = StartSession();
            m_realtime += 30;
            m_now += 30;
            var slot = Build(app, BuildingType.EnergyFarm);
            Assert.That(Read().Time, Is.EqualTo(1030));
            Assert.That(Read(".bak").Time, Is.EqualTo(1000));
            Assert.That(Read(".bak").PlaceHolders.Single(p => p.Id == slot).PlaceHolderStatus,
                Is.EqualTo(PlaceHolderStatus.Unlocked));
            Assert.That(StartSession().UserPlaceHolderData[slot].Status, Is.EqualTo(PlaceHolderStatus.Occupied));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FocusAndPauseProduceOneCheckpointAndOneOfflineInterval(bool focusFirst)
        {
            var app = StartSession();
            Build(app, BuildingType.EnergyFarm);
            var states = new List<AppStatus>();
            app.OnAppStatusChanged += states.Add;
            Advance(7);
            if (focusFirst) app.SetFocus(false);
            else app.SetPaused(true);
            Assert.That(m_ticks.IsStarted, Is.False);
            Assert.That(Read().Time, Is.EqualTo(1007));
            Advance(2);
            app.SetPaused(true);
            app.SetFocus(false);
            Advance(3);
            if (focusFirst) app.SetPaused(false);
            else app.SetFocus(true);
            Assert.That(app.AppStatus, Is.EqualTo(AppStatus.Pause));
            Assert.That(Read().Time, Is.EqualTo(1007));
            Advance(4);
            app.SetFocus(true);
            app.SetPaused(false);
            Assert.That(app.GetOfflineReward().Time, Is.EqualTo(9));
            Assert.That(states, Is.EqualTo(new[] { AppStatus.Pause, AppStatus.Resuming, AppStatus.Running }));
            Assert.That(m_ticks.IsStarted, Is.True);
            Assert.That(Read().Time, Is.EqualTo(1016));
            Assert.That(Read(".bak").Time, Is.EqualTo(1007));
            Advance(3);
            app.OnApplicationQuit();
            Assert.That(Read().Time, Is.EqualTo(1019));
        }

        [Test]
        public void QuitWhilePausedDoesNotEraseOfflineTime()
        {
            var app = StartSession();
            Advance(3);
            app.SetPaused(true);
            Advance(8);
            app.OnApplicationQuit();
            Assert.That(Read().Time, Is.EqualTo(1003));
            Assert.That(StartSession().GetOfflineReward().Time, Is.EqualTo(8));
        }

        [TestCase("{")]
        [TestCase("this is not JSON")]
        [TestCase("{\"Time\":1000,\"Buildings\":[")]
        public void InvalidPrimaryIsRepairedWithoutReplacingTheValidBackup(string invalid)
        {
            StartSession();
            Advance(30);
            var backup = File.ReadAllText(m_path + ".bak");
            File.WriteAllText(m_path, invalid);
            var loader = new UserDataLoader(m_path);
            var recovered = loader.Load(m_assets);
            Assert.That(recovered.Time, Is.EqualTo(1000));
            Assert.That(loader.Save(recovered), Is.True);
            Assert.That(File.ReadAllText(m_path + ".bak"), Is.EqualTo(backup));
            Assert.That(File.ReadAllText(m_path), Is.EqualTo(backup));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OnlyValidTemporarySaveSurvivesAnotherInterruptedWrite(bool corruptFiles)
        {
            StartSession();
            var original = File.ReadAllText(m_path);
            File.Move(m_path, m_path + ".tmp");
            if (corruptFiles)
            {
                File.WriteAllText(m_path, "{");
                File.WriteAllText(m_path + ".bak", "invalid");
            }

            var loader = new UserDataLoader(m_path);
            var recovered = loader.Load(m_assets);
            Assert.That(recovered.Time, Is.EqualTo(1000));
            Assert.That(loader.Save(new Data.Model.UserData(m_assets, recovered).ToSave(1010)), Is.True);
            Assert.That(Read().Time, Is.EqualTo(1010));
            Assert.That(File.ReadAllText(m_path + ".bak"), Is.EqualTo(original));
            File.WriteAllText(m_path, "{");
            Assert.That(Read().Time, Is.EqualTo(1000));
        }

        [Test]
        public void FailedBackupPromotionLeavesTemporaryCheckpointAvailableForRetry()
        {
            StartSession();
            File.Move(m_path, m_path + ".tmp");
            var loader = new UserDataLoader(m_path);
            var recovered = loader.Load(m_assets);
            var next = new Data.Model.UserData(m_assets, recovered).ToSave(1020);

            Directory.CreateDirectory(m_path + ".bak");
            Assert.That(loader.Save(next), Is.False);
            Assert.That(Read(".tmp").Time, Is.EqualTo(1000));
            Directory.Delete(m_path + ".bak");
            Assert.That(loader.Save(next), Is.True);
            Assert.That(Read().Time, Is.EqualTo(1020));
            Assert.That(Read(".bak").Time, Is.EqualTo(1000));
        }

        [Test]
        public void FirstLaunchFallbackCannotOverwriteAnUnreadableSave()
        {
            StartSession();
            var original = File.ReadAllText(m_path);
            ApplicationData fallback;
            using (File.Open(m_path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                fallback = StartSession();
            }

            Advance(30);
            fallback.OnApplicationQuit();
            Assert.That(File.ReadAllText(m_path), Is.EqualTo(original));
            Assert.That(File.Exists(m_path + ".bak"), Is.False);
        }

        [Test]
        public void UnreadablePrimaryCannotBeOverwrittenByAnOlderBackup()
        {
            StartSession();
            Advance(30);
            var original = File.ReadAllText(m_path);
            var loader = new UserDataLoader(m_path);
            SaveModel recovered;
            using (File.Open(m_path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                recovered = loader.Load(m_assets);
            }

            Assert.That(recovered.Time, Is.EqualTo(1000));
            Assert.That(loader.Save(recovered), Is.False);
            Assert.That(File.ReadAllText(m_path), Is.EqualTo(original));
            Assert.That(loader.Load(m_assets).Time, Is.EqualTo(1030));
            Assert.That(loader.Save(recovered), Is.False);

            var restarted = new UserDataLoader(m_path);
            var latest = restarted.Load(m_assets);
            Assert.That(latest.Time, Is.EqualTo(1030));
            Assert.That(restarted.Save(latest), Is.True);
        }

        [Test]
        public void InterruptedReplacementKeepsCommittedProgressAheadOfTemporaryData()
        {
            StartSession();
            Advance(30);
            File.WriteAllText(m_path + ".tmp", new JsonSerializer().Serialize(
                new Data.Model.UserData(m_assets, Read()).ToSave(1040)));
            Assert.That(Read().Time, Is.EqualTo(1030));
            Assert.That(Read(".bak").Time, Is.EqualTo(1000));
        }

        [Test]
        public void FailedWriteRetriesWithoutReplacingTheLastGoodSave()
        {
            StartSession();
            // A directory at the temporary file path makes the write fail on all platforms.
            Directory.CreateDirectory(m_path + ".tmp");
            Advance(30);
            Assert.That(Read().Time, Is.EqualTo(1000));
            Directory.Delete(m_path + ".tmp");
            Advance(4);
            Assert.That(Read().Time, Is.EqualTo(1000));
            Advance(1);
            Assert.That(Read().Time, Is.EqualTo(1035));
            Assert.That(Read(".bak").Time, Is.EqualTo(1000));
        }
    }
}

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
            public event Action OnProcess;
            public void StartProcess(float tickTime)
            {
                Assert.That(IsStarted, Is.False);
                Assert.That(tickTime, Is.EqualTo(1));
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

        private ApplicationData StartSession()
        {
            m_ticks = new ManualTicks();
            var app = new ApplicationData(new UserDataLoader(m_path), m_ticks, () => m_now,
                () => m_realtime, m_assets, m_placeholders);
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

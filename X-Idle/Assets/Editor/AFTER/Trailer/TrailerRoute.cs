#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Data;
using Data.ContentLibrary;
using Data.Enum;
using Data.Events;
using Data.Interface;
using Data.Loader;
using Data.Model;
using Data.Processor;
using UnityEngine;

namespace MadByteLabs.After.Trailer
{
    // Same injected application clock as FreshCityRouteTests. While filming call Frame once per
    // captured frame. The fast preparation methods are for gaps between takes only.
    internal sealed class TrailerRoute : IProcessor
    {
        private const long Epoch = 1000000;
        private const int MaxWait = 3600;
        private const int Fps = 30;
        private readonly AssetLibrary m_assets;
        private readonly string m_directory;
        private readonly Action m_updateConstruction;
        private int m_subframe;

        internal ApplicationData Data { get; }
        internal string SavePath { get; }
        internal int Seconds { get; private set; }
        public bool IsStarted { get; private set; }
        public event Action OnProcess;

        internal TrailerRoute(string outputFolder)
        {
            m_directory = Path.Combine(Path.GetFullPath(outputFolder), "Saves", Guid.NewGuid().ToString("N"));
            SavePath = Path.Combine(m_directory, "Live", "SaveModel.json");
            m_assets = Resources.Load<AssetLibrary>("AssetLibrary");
            Require(m_assets != null, "Missing AssetLibrary");
            Data = new ApplicationData(new UserDataLoader(SavePath), this, () => Epoch + Seconds,
                () => Seconds + m_subframe / (double)Fps, m_assets,
                utcMilliseconds: () => (Epoch + Seconds) * 1000L + m_subframe * 1000L / Fps);

            // The injected constructor intentionally skips the global LifecycleManager. Bind the
            // same frame handler locally so a build requested between production ticks ends on time.
            var handler = typeof(ApplicationData).GetMethod("UpdateConstruction",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Require(handler != null, "ApplicationData.UpdateConstruction unavailable");
            m_updateConstruction = (Action)handler.CreateDelegate(typeof(Action), Data);
        }

        public void StartProcess(float tickTime)
        {
            Require(!IsStarted && tickTime == 1, "Expected a single one-second processor");
            IsStarted = true;
        }

        public void StopProcess() => IsStarted = false;

        internal void Frame()
        {
            Require(IsStarted, "Cannot tick a suspended or uninitialized session");
            if (++m_subframe == Fps)
            {
                m_subframe = 0;
                Seconds++;
                // OnProductionTick pays for the elapsed second before checking work due at its end.
                OnProcess.Invoke();
            }
            else
            {
                m_updateConstruction();
            }
        }

        internal void Step()
        {
            // Preserve the fractional phase across a cut, including any intervening completion.
            for (int frame = 0; frame < Fps; frame++)
                Frame();
        }

        internal void Advance(int seconds)
        {
            if (seconds < 0)
                throw new ArgumentOutOfRangeException(nameof(seconds));
            for (int i = 0; i < seconds; i++)
                Step();
        }

        internal float Stock(GameResourceType type) => Data.UserResources.GetGameResourceValue(type);
        internal float ScrapCapacity => Data.GetResourceBalance().Single(r => r.Type == GameResourceType.Scrap).Capacity;

        internal BuildingModel Building(BuildingType type) => Data.UserBuildings.Single(b =>
            b.DistrictOwner == DistrictName.CityCore && b.Template.BuildingContext.BuildingType == type);

        internal PlaceholderModel NextPlot() => Data.UserPlaceHolderData.Values.First(p =>
            p.DistrictOwner == DistrictName.CityCore && p.Status == PlaceHolderStatus.Unlocked);

        internal PlaceholderModel LockedPlot() => Data.UserPlaceHolderData.Values.Single(p =>
            p.DistrictOwner == DistrictName.CityCore && p.Status == PlaceHolderStatus.Locked);

        private IBuildingTemplate Template(BuildingType type) =>
            Data.GetAvailableBuilding().Single(t => t.BuildingContext.BuildingType == type);

        private void WaitFor(Func<bool> ready, string action)
        {
            int deadline = Seconds + MaxWait;
            while (!ready())
            {
                if (Seconds >= deadline)
                    throw new InvalidOperationException($"Unable to {action} after {MaxWait} ticks");
                Step();
            }
        }

        internal void WaitForBuild(BuildingType type)
        {
            var terms = Data.GetCreateBuildingContext(Template(type));
            Require(terms.HasValidCost && terms.MeetsRequirements, $"Prerequisites failed for {type}");
            if (terms.Resources != null)
                WaitFor(() => terms.Resources.All(r => Stock(r.ResourceType) >= r.RequireAmount), $"build {type}");
        }

        internal void WaitForUpgrade(BuildingType type)
        {
            string id = Building(type).Id;
            WaitFor(() => Data.CanUpgradeBuilding(id), $"upgrade {type}");
        }

        internal void WaitForUnlock()
        {
            string id = LockedPlot().Id;
            WaitFor(() => Data.GetPlaceHolderRequirements(id).CanUpgrade, $"unlock {id}");
        }

        internal void Build(BuildingType type)
        {
            WaitForBuild(type);
            var plot = NextPlot();
            var template = Template(type);
            var costs = Data.GetCreateBuildingContext(template).Resources;
            Data.BuildingProcess(new BuildingProcessEventArgs(plot.Id, template.Id,
                BuildingActionType.CreateBuildingRequest));
            var building = Building(type);
            Require(building.Id == plot.Id && building.IsConstructing, $"Build rejected for {type}");
            CheckPayment(costs);
            Advance(template.ConstructionSeconds);
            Require(!building.IsBusy && Data.UserPlaceHolderData[plot.Id].Status == PlaceHolderStatus.Occupied,
                $"Incomplete build for {type}");
        }

        internal void Upgrade(BuildingType type)
        {
            WaitForUpgrade(type);
            var building = Building(type);
            var context = Data.GetUpgradeBuildingContext(building);
            Data.BuildingProcess(context.Request);
            Require(building.IsBusy && building.Level == context.Level, $"Upgrade rejected for {type}");
            CheckPayment(context.RequirementsModel.Resources);
            Advance(building.Template.ConstructionSeconds);
            Require(!building.IsBusy && building.Level == context.Level + 1, $"Incomplete upgrade for {type}");
        }

        internal void Unlock()
        {
            WaitForUnlock();
            string id = LockedPlot().Id;
            var costs = Data.GetPlaceHolderRequirements(id).Resources;
            Data.UnlockPlaceHolder(new UnlockPlaceholderEventArgs(id));
            CheckPayment(costs);
            VerifyUnlock(id);
        }

        internal void VerifyUnlock(string id)
        {
            // Read the checkpoint written by the command itself, before another tick can save.
            var saved = new UserDataLoader(SavePath).Load(m_assets);
            Require(Data.UserPlaceHolderData[id].Status == PlaceHolderStatus.Unlocked &&
                    saved != null && saved.PlaceHolders.Single(p => p.Id == id).PlaceHolderStatus ==
                    PlaceHolderStatus.Unlocked, $"Unlock did not persist on {id}");
            foreach (var r in saved.Resources)
                Require(Math.Abs(Stock(r.ResourceType) - r.Amount) < 0.001f, $"Stale {r.ResourceType} after unlock");
        }

        private void CheckPayment(IEnumerable<ResourceContextModel> costs)
        {
            if (costs == null)
                return;
            foreach (var cost in costs)
                Require(Math.Abs(Stock(cost.ResourceType) - (cost.Count - cost.RequireAmount)) < 0.001f,
                    $"Unexpected charge for {cost.ResourceType}");
        }

        // A normal periodic checkpoint may lag a take by 29 seconds. Export the live model via its
        // own serializer without pausing the game, changing tutorial state or forcing a lifecycle event.
        internal string Snapshot(string label)
        {
            Require(!string.IsNullOrWhiteSpace(label) && label.IndexOfAny(Path.GetInvalidFileNameChars()) < 0,
                "Invalid snapshot label");
            var path = Path.Combine(m_directory, label + ".json");
            var state = typeof(ApplicationData).GetField("m_userData", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.GetValue(Data) as UserData;
            Require(state != null, "Live application state unavailable");
            var loader = new UserDataLoader(path);
            Require(loader.Save(state.ToSave(Epoch + Seconds)) && loader.Load(m_assets) != null,
                $"Cannot save or reload {label}");
            foreach (var r in Data.GetResourceBalance())
                Require(r.Stored >= 0 && r.Stored <= r.Capacity + 0.001f, $"Invalid {r.Type} at {Seconds}s");
            return path;
        }

        // Standalone replay for preflight. Recording may substitute UI actions for any command above.
        internal void Prepare(int stage)
        {
            if (stage < 0 || stage > 4)
                throw new ArgumentOutOfRangeException(nameof(stage));
            Data.InitApplicationData(null);
            Data.SetCurrentDistrict(DistrictName.CityCore);
            Require(Building(BuildingType.MainBuilding).Level == 1 && ScrapCapacity == 100 &&
                    Data.UserPlaceHolderData.Values.Count(p => p.Status == PlaceHolderStatus.Occupied) == 1 &&
                    Data.UserResources.Resources.Values.All(value => value == 0), "Expected a fresh HQ1 save");
            Snapshot("E0");
            if (stage == 0)
                return;

            Build(BuildingType.EnergyFarm);
            Build(BuildingType.ScrapYard);
            Build(BuildingType.Warehouse);
            Require(ScrapCapacity == 200, "Expected 200 Scrap capacity at Warehouse L1");
            Snapshot("E1");
            if (stage == 1)
                return;

            Upgrade(BuildingType.ScrapYard);
            Upgrade(BuildingType.MainBuilding);
            Build(BuildingType.WaterExtractor);
            Build(BuildingType.Greenhouse);
            Upgrade(BuildingType.Warehouse);
            Require(ScrapCapacity == 350 && !Data.CanEnterDistrict(DistrictName.Ironworks), "Unexpected HQ2 state");
            Snapshot("E2");
            if (stage == 2)
                return;

            Upgrade(BuildingType.MainBuilding);
            Build(BuildingType.Workshop);
            WaitForUnlock();
            Require(Data.CanEnterDistrict(DistrictName.Ironworks), "Ironworks still locked at HQ3");
            Snapshot("E3");
            if (stage == 3)
                return;

            Unlock();
            Upgrade(BuildingType.MainBuilding);
            Upgrade(BuildingType.EnergyFarm);
            Upgrade(BuildingType.EnergyFarm);
            Build(BuildingType.RadioTower);
            Upgrade(BuildingType.Warehouse);
            Advance(10);
            Require(Stock(GameResourceType.Data) > 0, "No Data output from Radio Tower");
            Snapshot("E4");
        }

        private static void Require(bool valid, string reason)
        {
            if (!valid)
                throw new InvalidOperationException(reason);
        }
    }
}
#endif

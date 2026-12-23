using System;
using System.Collections.Generic;
using System.Linq;
using Common.Lifecycle;
using Data.ContentLibrary;
using Data.ContentLibrary.Templates;
using Data.ContentLibrary.Templates.Placeholder;
using Data.Enum;
using Data.Events;
using Data.Factory;
using Data.Interface;
using Data.Loader;
using Data.Model;
using Data.Model.Popup;
using Data.Persistent;
using Data.Processor;
using Data.Utility;
using UnityEngine;

namespace Data
{
    internal class ApplicationData : IApplicationData, ILifecycleDelegate
    {
        internal const int CheckpointIntervalSeconds = 30;
        internal const int RetryIntervalSeconds = 5;

        public ApplicationData() : this(new UserDataLoader(), new Processor.Processor(),
            () => DateTimeOffset.UtcNow.ToUnixTimeSeconds(), () => Time.realtimeSinceStartupAsDouble,
            utcMilliseconds: () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())
        {
            LifecycleManager.Instance.AddDelegate(this);
            LifecycleManager.Instance.OnFrame += UpdateConstruction;
        }

        internal ApplicationData(UserDataLoader loader, IProcessor ticks, Func<long> utcSeconds,
            Func<double> realtime, IAssetLibrary assets = null, IPlaceholderMapTemplate placeholders = null,
            Func<long> utcMilliseconds = null)
        {
            m_userDataLoader = loader;
            m_ticks = ticks;
            m_ticks.OnProcess += OnProductionTick;
            m_utcSeconds = utcSeconds;
            m_utcMilliseconds = utcMilliseconds ?? (() => utcSeconds() * 1000L);
            m_realtime = realtime;
            m_assetLibrary = assets;
            m_placeholderMapTemplate = placeholders;
        }

        private readonly IProcessor m_ticks;
        private readonly Func<long> m_utcSeconds;
        private readonly Func<long> m_utcMilliseconds;
        public long UtcMilliseconds => Math.Max(m_timeWatermark * 1000L, m_utcMilliseconds());
        private readonly Func<double> m_realtime;
        private IAssetLibrary m_assetLibrary;
        private IPlaceholderMapTemplate m_placeholderMapTemplate;
        private UserData m_userData;
        private IBuildingFactory m_buildingFactory;
        private readonly UserDataProcessor m_userDataProcessor = new();
        private readonly UserDataLoader m_userDataLoader;
        private long m_timeWatermark;
        private long m_suspendedAt;
        private double m_nextCheckpoint;
        private bool m_applicationPaused;
        private bool m_applicationUnfocused;
        private OfflineReward m_offlineReward;
        private AppStatus m_currentStatus;
        private DistrictName m_currentDistrict;
        public IList<BuildingModel> UserBuildings => m_userData.UserBuildingsData.BuildingsMap.Values.ToList();
        public UserResources UserResources => m_userData.UserResources;
        public UserBuildingsData UserBuildingsData => m_userData.UserBuildingsData;

        public IReadOnlyDictionary<string, PlaceholderModel> UserPlaceHolderData =>
            m_userData.UserPlaceHolderData.PlaceHolderDataMap;

        public event Action<BuildingModel> OnBuildingCreated;
        public event Action<BuildingModel> OnBuildingUpgradeStarted;
        public event Action<BuildingModel> OnBuildingDeleted;
        public event Action OnProgressReset;
        public event Action<PlaceholderModel> OnPlaceHolderStatusChanged;
        public event Action<AppStatus> OnAppStatusChanged;
        public event Action<UserResources> OnUserResourcesChanged;

        public void InitApplicationData(Action complete)
        {
            if (m_currentStatus != AppStatus.None)
                return;

            m_currentStatus = AppStatus.Initializing;
            OnAppStatusChanged?.Invoke(m_currentStatus);

            if (m_assetLibrary == null)
                m_assetLibrary = Resources.Load<AssetLibrary>("AssetLibrary");

            if (m_placeholderMapTemplate == null)
                m_placeholderMapTemplate = Resources.Load<PlaceholderMapTemplate>("PlaceholderMap");

            LoadSaveData();

            if (m_userData == null)
            {
                InitializeProgress(UserData.CreateFresh(m_assetLibrary));
                AfterAnalytics.Track("progress:new_game");
            }

            m_buildingFactory = new BuildingFactory(m_assetLibrary, () => UtcMilliseconds);

            m_currentStatus = AppStatus.Init;
            OnAppStatusChanged?.Invoke(m_currentStatus);

            // Loading or creating progress has already checkpointed the initial state.
            // Let UI loading proceed while suspended, without starting a production tick.
            if (ShouldSuspend)
            {
                m_suspendedAt = m_timeWatermark;
                m_currentStatus = AppStatus.Pause;
                OnAppStatusChanged?.Invoke(m_currentStatus);
            }
            else
            {
                StartRunning();
            }
            complete?.Invoke();
        }

        private void LoadSaveData()
        {
            var save = m_userDataLoader.Load(m_assetLibrary);

            if (save != null)
            {
                m_userData = new UserData(m_assetLibrary, save);

                m_userDataProcessor.Init(m_assetLibrary, m_userData);
                m_timeWatermark = save.Time;
                ApplyOfflineProgress(save.Time);
            }
        }

        private void InitializeProgress(UserData userData)
        {
            m_userData = userData;
            m_timeWatermark = 0;
            m_offlineReward = null;
            m_userDataProcessor.Init(m_assetLibrary, m_userData);

            SaveUserData();
        }

        private void UpdateConstruction()
        {
            if (m_currentStatus != AppStatus.Running || !UserBuildingsData.CompleteDue(UtcMilliseconds))
                return;

            SaveUserData();
            m_userData.UserResources.InvokeUpdateResources();
        }

        private void OnProductionTick()
        {
            if (m_currentStatus != AppStatus.Running)
                return;

            m_userDataProcessor.Advance(1);
            if (UserBuildingsData.CompleteDue(UtcMilliseconds) || m_realtime() >= m_nextCheckpoint)
                SaveUserData();
            m_userData.UserResources.InvokeUpdateResources();
        }

        private void OnResourcesChangedHandler(UserResources data) => OnUserResourcesChanged?.Invoke(data);

        private void OnPlaceHolderStatusChangedHandler(PlaceholderModel model)
        {
            OnPlaceHolderStatusChanged?.Invoke(model);
        }

        public void SetCurrentDistrict(DistrictName currentDistrict)
        {
            m_currentDistrict = currentDistrict;
        }

        public bool TryGetDistrict(DistrictName district, out SceneTemplate template) =>
            m_assetLibrary.TryGetDistrict(district, out template);

        public bool CanEnterDistrict(DistrictName district)
        {
            if (district == DistrictName.CityCore)
                return true;

            return district == DistrictName.Ironworks &&
                UserBuildingsData.TryGetBuildingsByType(BuildingType.MainBuilding, out var headquarters) &&
                headquarters.Any(building => building.DistrictOwner == DistrictName.CityCore && building.Level >= 3);
        }

        public IList<IBuildingTemplate> GetAvailableBuilding()
        {
            var userBuildings = m_userData.UserBuildingsData.BuildingsMap.Values.ToList();

            IList<IBuildingTemplate> templates = new List<IBuildingTemplate>();

            foreach (var buildingTemplate in m_assetLibrary.Buildings)
            {
                if (buildingTemplate.BuildingContext.BuildingType == BuildingType.DestroyedBuilding ||
                    buildingTemplate.BuildingContext.BuildingType == BuildingType.MainBuilding)
                    continue;

                var buildings = userBuildings.Where(b =>
                        b.Template.BuildingContext.BuildingType.Equals(buildingTemplate.BuildingContext.BuildingType))
                    .ToList();

                if (buildings.Count > 0)
                {
                    var building = buildings[0];
                    if (building.Template.BuildingContext.DuplicateModel.CanDuplicate && buildings.Count <
                        building.Template.BuildingContext.DuplicateModel.MaxDuplicateAmount)
                        templates.Add(buildingTemplate);
                }
                else
                {
                    templates.Add(buildingTemplate);
                }
            }

            return templates;
        }

        public void BuildingProcess(BuildingProcessEventArgs args)
        {
            var resourcesBefore = AfterAnalytics.CaptureResources(UserResources);
            switch (args.BuildingActionType)
            {
                case BuildingActionType.CreateBuildingRequest:
                    if (m_buildingFactory.TryCreateBuilding(m_currentDistrict, m_userData, args,
                            out BuildingModel newBuildingModel, out var buildRejection))
                    {
                        SaveUserData();
                        AfterAnalytics.TrackTransaction(UserResources, resourcesBefore, "Build",
                            newBuildingModel.Template.BuildingContext.BuildingType.ToString());
                        AfterAnalytics.Building("build_started", newBuildingModel, newBuildingModel.Level);
                        OnBuildingCreated?.Invoke(newBuildingModel);
                    }
                    else
                    {
                        AfterAnalytics.TrackRejectedBuilding("build", buildRejection);
                    }

                    break;
                case BuildingActionType.UpgradeBuildingRequest:
                    if (m_buildingFactory.TryUpgradeBuilding(m_userData, args, out var upgraded, out var upgradeRejection))
                    {
                        SaveUserData();
                        AfterAnalytics.TrackTransaction(UserResources, resourcesBefore, "Upgrade",
                            upgraded.Template.BuildingContext.BuildingType.ToString());
                        AfterAnalytics.Building("upgrade_started", upgraded, upgraded.Level + 1);
                        OnBuildingUpgradeStarted?.Invoke(upgraded);
                    }
                    else
                    {
                        AfterAnalytics.TrackRejectedBuilding("upgrade", upgradeRejection);
                    }

                    break;
                case BuildingActionType.DismantleBuildingRequest:
                    UserBuildingsData.TryGetBuildingModel(args.BuildingId, out var dismantled);
                    var dismantledType = dismantled?.Template.BuildingContext.BuildingType.ToString();
                    if (m_buildingFactory.TryDismantleBuilding(m_assetLibrary, m_userData, args,
                            out BuildingModel defaultBuildingModel))
                    {
                        SaveUserData();
                        AfterAnalytics.TrackTransaction(UserResources, resourcesBefore, "Dismantle", dismantledType);
                        AfterAnalytics.Track($"building:dismantled:{defaultBuildingModel.DistrictOwner}:{dismantledType}");
                        OnBuildingDeleted?.Invoke(defaultBuildingModel);
                    }

                    break;
            }
        }


        public UpgradeBuildingContext GetUpgradeBuildingContext(BuildingModel buildingModel) =>
            DataUtility.GetUpgradeBuildingContext(buildingModel, m_assetLibrary, m_userData);

        public bool CanBuildAny()
        {
            foreach (var template in m_assetLibrary.Buildings)
            {
                if (!DataUtility.CanCreateBuilding(UserBuildingsData, template))
                    continue;

                var costs = DataUtility.GetCreateCosts(UserBuildingsData, template);
                if (costs != null && costs.All(item => UserResources.GetGameResourceValue(item.Type) >= item.Cost))
                    return true;
            }
            return false;
        }

        public bool CanUpgradeBuilding(string id) =>
            UserBuildingsData.TryGetBuildingModel(id, out var building) &&
            DataUtility.CanUpgrade(building, m_userData, out _);

        public PlaceHolderRequirementsModel GetPlaceHolderRequirements(string id)
        {
            return DataUtility.GetPlaceHolderRequirements(id, m_assetLibrary, m_placeholderMapTemplate,
                m_userData, m_currentDistrict);
        }

        public void UnlockPlaceHolder(UnlockPlaceholderEventArgs args)
        {
            var resourcesBefore = AfterAnalytics.CaptureResources(UserResources);
            if (DataUtility.TryUnlockPlaceHolder(args.PlaceHolderId, m_placeholderMapTemplate, m_userData,
                    m_currentDistrict))
            {
                SaveUserData();
                AfterAnalytics.TrackTransaction(UserResources, resourcesBefore, "Unlock", m_currentDistrict.ToString());
                AfterAnalytics.Track($"plot:unlocked:{m_currentDistrict}", Time.realtimeSinceStartup);
            }
            else
            {
                AfterAnalytics.Track("transaction:rejected:unlock");
            }
        }

        public IReadOnlyList<ResourceRewardModel> GetDismantleLoss(BuildingModel building)
        {
            var losses = new List<ResourceRewardModel>();
            foreach (var (type, amount, _) in DataUtility.GetDismantleResourceLoss(m_assetLibrary,
                         m_userData.UserBuildingsData, m_userData.UserResources, building))
            {
                if (m_assetLibrary.TryGetGameResource(type, out var resource))
                    losses.Add(new ResourceRewardModel(resource.Icon, resource.Name, amount));
            }
            return losses;
        }

        public SelectBuildingInfo GetBuildingInfo(string id)
        {
            return BuildingInfoBuilder.GetBuildingInfo(id, m_assetLibrary, m_userData.UserBuildingsData,
                GetBuildingCondition(id));
        }

        public ConditionModel GetBuildingCondition(string id) =>
            m_userData.UserBuildingsData.TryGetBuildingModel(id, out var building)
                ? m_userDataProcessor.GetBuildingCondition(building) : null;

        public CreateBuildingRequirementsContext GetCreateBuildingContext(IBuildingTemplate template)
        {
            return DataUtility.GetCreateBuildingRequirementContext(m_userData.UserResources,
                m_userData.UserBuildingsData, template, m_assetLibrary);
        }

        public OfflineReward GetOfflineReward()
        {
            return m_offlineReward;
        }

        public TutorialSave Tutorial => m_userData.Tutorial;

        public void SaveTutorial(TutorialSave tutorial)
        {
            var previous = m_userData.Tutorial;
            m_userData.Tutorial = tutorial;
            SaveUserData();
            AfterAnalytics.Tutorial(previous, tutorial);
        }

        public void ResetProgress()
        {
            m_userDataProcessor.FlushProductionAnalytics();
            var resetCity = UserData.CreateFresh(m_assetLibrary);
            m_ticks.StopProcess();

            m_userData.UserResources.OnUserResourcesChanged -= OnResourcesChangedHandler;
            m_userData.UserPlaceHolderData.OnPlaceHolderStatusChanged -= OnPlaceHolderStatusChangedHandler;

            InitializeProgress(resetCity);

            m_userData.UserResources.OnUserResourcesChanged += OnResourcesChangedHandler;
            m_userData.UserPlaceHolderData.OnPlaceHolderStatusChanged += OnPlaceHolderStatusChangedHandler;

            m_ticks.StartProcess(1);
            AfterAnalytics.Track("progress:reset");
            OnProgressReset?.Invoke();
        }

        public AppStatus AppStatus => m_currentStatus;

        public IReadOnlyList<ResourceBalance> GetResourceBalance() => m_userDataProcessor.GetResourceBalance();
        public IReadOnlyDictionary<string, BuildingStatus> GetBuildingStatuses() => m_userDataProcessor.GetBuildingStatuses();

        public ResourceInfoContext GetResourceInfoContext(GameResourceType resourceType)
        {
            m_assetLibrary.TryGetGameResource(resourceType, out var gameResource);
            m_assetLibrary.TryGetBuildingTemplateByResourceType(resourceType, out var buildingTemplate);
            UserBuildingsData.TryGetBuildingsByType(BuildingType.Warehouse, out var warehouses);

            var (currentProduction, currentUse) = m_userDataProcessor.GetResourceRates(resourceType);
            UserBuildingsData.TryGetBuildingsByResourceType(gameResource.GameResourceType, out var productionBuildings);

            float capacity =
                DataUtility.GetResourceMaxCapacity(gameResource, productionBuildings?.Count ?? 0, warehouses);

            ResourceInfoContext context = new ResourceInfoContext(gameResource.Name, gameResource.Icon,
                gameResource.Description, buildingTemplate.Name, buildingTemplate.IconSmall,
                currentProduction, UserResources.GetGameResourceValue(resourceType), capacity, currentUse);

            return context;
        }

        private void ApplyOfflineProgress(long since)
        {
            // Persist exactly the interval that was simulated, even across a clock rollback.
            long now = Math.Max(since, m_utcSeconds());
            m_offlineReward = m_userDataProcessor.UpdateAccordingCurrentTime(since, now, UtcMilliseconds);
            SaveUserData(now);
            if (since > 0 && now > since)
            {
                AfterAnalytics.Track("offline:return_seconds", now - since);
                AfterAnalytics.Track("offline:simulated_seconds", m_offlineReward.Time);
            }
        }

        private void SaveUserData() => SaveUserData(Math.Max(m_timeWatermark, m_utcSeconds()));

        private void SaveUserData(long time)
        {
            bool saved = m_userDataLoader.Save(m_userData.ToSave(time));
            // In-memory progress covers this instant even when the disk write needs a retry.
            m_timeWatermark = time;
            m_nextCheckpoint = m_realtime() + (saved ? CheckpointIntervalSeconds : RetryIntervalSeconds);
        }

        public void OnApplicationQuit()
        {
            if (m_userData == null)
                return;

            m_ticks.StopProcess();
            m_userDataProcessor.FlushProductionAnalytics();
            if (m_currentStatus != AppStatus.Pause)
                SaveUserData();
        }

        public void OnApplicationFocus(bool hasFocus)
        {
#if !UNITY_EDITOR
            SetFocus(hasFocus);
#endif
        }

        public void OnApplicationPause(bool pauseStatus)
        {
#if !UNITY_EDITOR
            SetPaused(pauseStatus);
#endif
        }

        internal void SetFocus(bool hasFocus)
        {
            m_applicationUnfocused = !hasFocus;
            ReconcileLifecycle();
        }

        internal void SetPaused(bool paused)
        {
            m_applicationPaused = paused;
            ReconcileLifecycle();
        }

        private bool ShouldSuspend => m_applicationPaused || m_applicationUnfocused;

        private void ReconcileLifecycle()
        {
            // Before Init completes, only remember the latest focus and pause flags.
            if (ShouldSuspend && m_currentStatus == AppStatus.Running)
                PauseGame();
            else if (!ShouldSuspend && m_currentStatus == AppStatus.Pause)
                ResumeGame();
        }

        private void PauseGame()
        {
            m_userData.UserResources.OnUserResourcesChanged -= OnResourcesChangedHandler;
            m_userData.UserPlaceHolderData.OnPlaceHolderStatusChanged -= OnPlaceHolderStatusChangedHandler;
            m_ticks.StopProcess();
            m_userDataProcessor.FlushProductionAnalytics();
            m_suspendedAt = Math.Max(m_timeWatermark, m_utcSeconds());
            SaveUserData(m_suspendedAt);
            m_currentStatus = AppStatus.Pause;
            OnAppStatusChanged?.Invoke(m_currentStatus);
        }

        private void ResumeGame()
        {
            ApplyOfflineProgress(m_suspendedAt);
            m_currentStatus = AppStatus.Resuming;
            OnAppStatusChanged?.Invoke(m_currentStatus);
            StartRunning();
            ReconcileLifecycle();
        }

        private void StartRunning()
        {
            m_userData.UserResources.OnUserResourcesChanged += OnResourcesChangedHandler;
            m_userData.UserPlaceHolderData.OnPlaceHolderStatusChanged += OnPlaceHolderStatusChangedHandler;
            m_ticks.StartProcess(1);
            m_currentStatus = AppStatus.Running;
            OnAppStatusChanged?.Invoke(m_currentStatus);
        }
    }
}

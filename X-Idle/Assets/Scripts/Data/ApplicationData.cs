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
        public ApplicationData()
        {
            LifecycleManager.Instance.AddDelegate(this);
        }

        private IAssetLibrary m_assetLibrary;
        private IPlaceholderMapTemplate m_placeholderMapTemplate;
        private UserData m_userData;
        private IBuildingFactory m_buildingFactory;
        private readonly UserDataProcessor m_userDataProcessor = new();
        private readonly UserDataLoader m_userDataLoader = new();
        private long m_timeWatermark;
        private long m_suspendedAt;
        private double m_lastCheckpoint;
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
            }

            m_buildingFactory = new BuildingFactory(m_assetLibrary);

            m_userData.UserResources.OnUserResourcesChanged += OnResourcesChangedHandler;
            m_userData.UserPlaceHolderData.OnPlaceHolderStatusChanged += OnPlaceHolderStatusChangedHandler;

            m_currentStatus = AppStatus.Init;
            OnAppStatusChanged?.Invoke(m_currentStatus);

            m_userDataProcessor.StartProcessing();

            m_currentStatus = AppStatus.Running;
            OnAppStatusChanged?.Invoke(m_currentStatus);
            complete?.Invoke();
            ReconcileLifecycle();
        }

        private void LoadSaveData()
        {
            var save = m_userDataLoader.Load(m_assetLibrary);

            if (save != null)
            {
                m_userData = new UserData(m_assetLibrary, save);

                m_userDataProcessor.Init(m_assetLibrary, m_userData);
                m_timeWatermark = save.Time;
                m_offlineReward = m_userDataProcessor.UpdateAccordingCurrentTime(save.Time,
                    DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                SaveUserData();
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

        private void OnResourcesChangedHandler(UserResources data)
        {
            if (m_currentStatus == AppStatus.Running && Time.realtimeSinceStartupAsDouble - m_lastCheckpoint >= 30)
                SaveUserData();

            OnUserResourcesChanged?.Invoke(data);
        }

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
            switch (args.BuildingActionType)
            {
                case BuildingActionType.CreateBuildingRequest:
                    if (m_buildingFactory.TryCreateBuilding(m_currentDistrict, m_userData, args,
                            out BuildingModel newBuildingModel))
                    {
                        SaveUserData();
                        OnBuildingCreated?.Invoke(newBuildingModel);
                    }

                    break;
                case BuildingActionType.UpgradeBuildingRequest:

                    if (m_buildingFactory.TryUpgradeBuilding(m_userData, args, out _))
                    {
                        SaveUserData();
                    }

                    break;
                case BuildingActionType.DismantleBuildingRequest:
                    if (m_buildingFactory.TryDismantleBuilding(m_assetLibrary, m_userData, args,
                            out BuildingModel defaultBuildingModel))
                    {
                        SaveUserData();
                        OnBuildingDeleted?.Invoke(defaultBuildingModel);
                    }

                    break;
            }
        }


        public UpgradeBuildingContext GetUpgradeBuildingContext(BuildingModel buildingModel) =>
            DataUtility.GetUpgradeBuildingContext(buildingModel, m_assetLibrary, m_userData.UserResources,
                m_userData.UserBuildingsData);

        public PlaceHolderRequirementsModel GetPlaceHolderRequirements(string id)
        {
            return DataUtility.GetPlaceHolderRequirements(id, m_assetLibrary, m_placeholderMapTemplate,
                m_userData.UserPlaceHolderData, m_userData.UserBuildingsData, m_userData.UserResources);
        }

        public void UnlockPlaceHolder(UnlockPlaceholderEventArgs args)
        {
            if (DataUtility.TryUnlockPlaceHolder(args.PlaceHolderId, m_placeholderMapTemplate, m_userData))
                SaveUserData();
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
            m_userData.UserBuildingsData.TryGetBuildingModel(id, out var building);
            return BuildingInfoBuilder.GetBuildingInfo(id, m_assetLibrary, m_userData.UserBuildingsData,
                m_userDataProcessor.GetBuildingEfficiency(building));
        }

        public CreateBuildingRequirementsContext GetCreateBuildingContext(IBuildingTemplate template)
        {
            return DataUtility.GetCreateBuildingRequirementContext(m_userData.UserResources,
                m_userData.UserBuildingsData, template, m_assetLibrary);
        }

        public OfflineReward GetOfflineReward()
        {
            return m_offlineReward;
        }

        public void ResetProgress()
        {
            var resetCity = UserData.CreateFresh(m_assetLibrary);
            m_userDataProcessor.StopProcessing();

            m_userData.UserResources.OnUserResourcesChanged -= OnResourcesChangedHandler;
            m_userData.UserPlaceHolderData.OnPlaceHolderStatusChanged -= OnPlaceHolderStatusChangedHandler;

            InitializeProgress(resetCity);

            m_userData.UserResources.OnUserResourcesChanged += OnResourcesChangedHandler;
            m_userData.UserPlaceHolderData.OnPlaceHolderStatusChanged += OnPlaceHolderStatusChangedHandler;

            m_userDataProcessor.StartProcessing();
            OnProgressReset?.Invoke();
        }

        public AppStatus AppStatus => m_currentStatus;

        public IReadOnlyList<ResourceBalance> GetResourceBalance() => m_userDataProcessor.GetResourceBalance();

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

        private void SaveUserData()
        {
            var time = Math.Max(m_timeWatermark, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            if (m_userDataLoader.Save(m_userData.ToSave(time)))
                m_timeWatermark = time;
            m_lastCheckpoint = Time.realtimeSinceStartupAsDouble;
        }

        public void OnApplicationQuit()
        {
            if (m_userData == null)
                return;

            m_userDataProcessor.StopProcessing();
            if (m_currentStatus != AppStatus.Pause)
                SaveUserData();
        }

        public void OnApplicationFocus(bool hasFocus)
        {
#if !UNITY_EDITOR
            m_applicationUnfocused = !hasFocus;
            ReconcileLifecycle();
#endif
        }

        public void OnApplicationPause(bool pauseStatus)
        {
#if !UNITY_EDITOR
            m_applicationPaused = pauseStatus;
            ReconcileLifecycle();
#endif
        }

        private void ReconcileLifecycle()
        {
            if (m_applicationPaused || m_applicationUnfocused)
                PauseGame();
            else
                ResumeGame();
        }

        void PauseGame()
        {
            if (m_currentStatus == AppStatus.Running)
            {
                m_userData.UserResources.OnUserResourcesChanged -= OnResourcesChangedHandler;
                m_userData.UserPlaceHolderData.OnPlaceHolderStatusChanged -= OnPlaceHolderStatusChangedHandler;
                m_userDataProcessor.StopProcessing();
                SaveUserData();
                m_suspendedAt = Math.Max(m_timeWatermark, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                m_currentStatus = AppStatus.Pause;
                OnAppStatusChanged?.Invoke(m_currentStatus);
            }
        }

        void ResumeGame()
        {
            if (m_currentStatus == AppStatus.Pause)
            {
                m_offlineReward = m_userDataProcessor.UpdateAccordingCurrentTime(m_suspendedAt,
                    DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                SaveUserData();

                m_userData.UserResources.OnUserResourcesChanged += OnResourcesChangedHandler;
                m_userData.UserPlaceHolderData.OnPlaceHolderStatusChanged += OnPlaceHolderStatusChangedHandler;

                m_userDataProcessor.StartProcessing();

                m_currentStatus = AppStatus.Resuming;
                OnAppStatusChanged?.Invoke(m_currentStatus);

                m_currentStatus = AppStatus.Running;
                OnAppStatusChanged?.Invoke(m_currentStatus);
            }
        }
    }
}

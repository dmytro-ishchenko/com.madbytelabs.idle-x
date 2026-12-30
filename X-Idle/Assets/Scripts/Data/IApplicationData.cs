using System;
using System.Collections.Generic;
using Data.Enum;
using Data.Events;
using Data.Interface;
using Data.Model;
using Data.Model.Popup;
using Data.Persistent;
using Data.Restoration;

namespace Data
{
    public interface IApplicationData
    {
        long UtcMilliseconds { get; }
        void InitApplicationData(Action complete);
        IList<BuildingModel> UserBuildings { get; }
        void SetCurrentDistrict(DistrictName district);
        bool TryGetDistrict(DistrictName district, out ContentLibrary.Templates.SceneTemplate template);
        bool CanEnterDistrict(DistrictName district);
        UserResources UserResources { get; }
        UserBuildingsData UserBuildingsData { get; }
        IReadOnlyDictionary<string, PlaceholderModel> UserPlaceHolderData { get; }
        IList<IBuildingTemplate> GetAvailableBuilding();
        void BuildingProcess(BuildingProcessEventArgs args);
        IReadOnlyList<ConstructionJob> ActiveJobs { get; }
        IReadOnlyList<ConstructionJob> QueuedJobs { get; }
        int CrewCount { get; }
        int QueueCapacity { get; }
        (int Crews, int QueueSlots) WorkUnlocks { get; }
        bool IsPlotReserved(string plotId);
        bool TryCancelQueuedJob(string jobId);
        event Action OnConstructionChanged;
        event Action<ConstructionJob> OnQueueOrderChanged;
        event Action<ConstructionJob> OnConstructionStarted;
        event Action<ConstructionJob> OnConstructionCompleted;
        event Action<UserResources> OnUserResourcesChanged;
        event Action<BuildingModel> OnBuildingCreated;
        event Action<BuildingModel> OnBuildingUpgradeStarted;
        event Action<BuildingModel> OnBuildingDeleted;
        event Action OnProgressReset;
        event Action<PlaceholderModel> OnPlaceHolderStatusChanged;
        event Action<AppStatus> OnAppStatusChanged;
        UpgradeBuildingContext GetUpgradeBuildingContext(BuildingModel buildingModel);
        bool CanBuildAny();
        bool CanUpgradeBuilding(string id);
        PlaceHolderRequirementsModel GetPlaceHolderRequirements(string id);
        void UnlockPlaceHolder(UnlockPlaceholderEventArgs args);
        SelectBuildingInfo GetBuildingInfo(string id);
        ConditionModel GetBuildingCondition(string id);
        IReadOnlyList<ResourceRewardModel> GetDismantleLoss(BuildingModel building);
        CreateBuildingRequirementsContext GetCreateBuildingContext(IBuildingTemplate template);
        OfflineReward GetOfflineReward();
        bool HeadquartersRestored { get; }
        IReadOnlyList<(GameResourceType Resource, long Amount)> GetRestorationDeliveries();
        RestorationStatus Restoration { get; }
        RestorationPreview GetRestorationPreview();
        (PlaceHolderRequirementsModel Requirements, int Seconds) PreviewClearance(string plotId);
        RestorationQuote GetRestorationQuote();
        DeliveryResult ConfirmRestorationDelivery(RestorationQuote quote);
        TutorialSave Tutorial { get; }
        void SaveTutorial(TutorialSave tutorial);
        void ResetProgress();
        AppStatus AppStatus { get; }
        IReadOnlyList<ResourceBalance> GetResourceBalance();
        IReadOnlyDictionary<string, BuildingStatus> GetBuildingStatuses();
        ResourceInfoContext GetResourceInfoContext(GameResourceType resourceType);
    }
}

using Data.ContentLibrary;
using Data.Enum;
using Data.Events;
using Data.Model;

namespace Data.Factory
{
    internal interface IBuildingFactory
    {
        bool TryCreateBuilding(DistrictName districtName, UserData userData, BuildingProcessEventArgs args,
            out BuildingModel buildingModel, out BuildingRejection rejection);

        bool TryUpgradeBuilding(UserData userData, BuildingProcessEventArgs args,
            out BuildingModel buildingModel, out BuildingRejection rejection);

        bool TryDismantleBuilding(IAssetLibrary assetLibrary, UserData userData,
            BuildingProcessEventArgs args, out BuildingModel buildingModel);
    }
}

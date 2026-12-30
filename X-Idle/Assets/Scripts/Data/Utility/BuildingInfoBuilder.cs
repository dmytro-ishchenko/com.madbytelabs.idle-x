using System.Collections.Generic;
using System.Linq;
using Data.ContentLibrary;
using Data.Enum;
using Data.Model;
using Data.Model.Popup;
using Data.Restoration;
using UnityEngine;

namespace Data.Utility
{
    internal static class BuildingInfoBuilder
    {
        public static SelectBuildingInfo GetBuildingInfo(string buildingId, IAssetLibrary assetLibrary,
            UserBuildingsData userBuildingsData, ConditionModel condition)
        {
            userBuildingsData.TryGetBuildingModel(buildingId, out BuildingModel buildingModel);

            var (effects, storage) = GetBuildingInfo(buildingModel, assetLibrary, userBuildingsData, buildingModel.Level);
            return new SelectBuildingInfo(buildingModel.Template.Name, buildingModel.Template.IconWide, buildingModel.Level,
                buildingModel.Template.Description, effects, storage, condition);
        }

        public static (List<InfoElementModel>effects, InfoElementModel storage) GetBuildingInfo(BuildingModel buildingModel, IAssetLibrary assetLibrary, UserBuildingsData userBuildingsData, int level)
        {
            List<InfoElementModel> effects = null;
            InfoElementModel storage = null;
            if (buildingModel.Template.BuildingContext.BuildingProduction?.ResourcesTemplate == null)
                return (new List<InfoElementModel>(), null);

            switch (buildingModel.Template.BuildingContext.BuildingType)
            {
                case BuildingType.MainBuilding:
                    effects = new();
                    effects.Add(new InfoElementModel(
                        buildingModel.Template.BuildingContext.BuildingProduction.ResourcesTemplate.Icon,
                        buildingModel.Template.BuildingContext.BuildingProduction.ResourcesTemplate.GameResourceType,
                        $"{level * buildingModel.Template.BuildingContext.BuildingProduction.LevelMultiplier * 100}%", true));
                    break;
                case BuildingType.Warehouse:
                    effects = new();
                    effects.Add(new InfoElementModel(
                        buildingModel.Template.BuildingContext.BuildingProduction.ResourcesTemplate.Icon,
                        buildingModel.Template.BuildingContext.BuildingProduction.ResourcesTemplate.GameResourceType,
                        $"{DataUtility.ValueToString(userBuildingsData.Economy.Capacity(DataUtility.GetWarehouseBonus(level)))}", true));
                    break;
                default:
                    effects = new();
                    userBuildingsData.TryGetBuildingsByType(BuildingType.MainBuilding, out var mainBuildings);

                    effects.Add(new InfoElementModel(
                        buildingModel.Template.BuildingContext.BuildingProduction.ResourcesTemplate.Icon,
                        buildingModel.Template.BuildingContext.BuildingProduction.ResourcesTemplate.GameResourceType,
                        $"+{DataUtility.ValueToString(DataUtility.GetProductionAmount(mainBuildings.ElementAt(0), buildingModel, userBuildingsData.Economy, level) * 60)}",
                        true));

                    if (buildingModel.Template.BuildingContext.ResourcesUse is { Count: > 0 })
                    {
                        foreach (var resourcesUseModel in buildingModel.Template.BuildingContext.ResourcesUse)
                        {
                            if (resourcesUseModel?.GameResource == null)
                                continue;

                            effects.Add(new InfoElementModel(resourcesUseModel.GameResource.Icon,
                                resourcesUseModel.GameResource.GameResourceType,
                                $"-{DataUtility.ValueToString(DataUtility.GetResourceUse(resourcesUseModel, buildingModel, level, userBuildingsData.Economy) * 60)}",
                                false));
                        }
                    }


                    assetLibrary.TryGetGameResource(GameResourceType.Storage, out var storageResource);
                    var value = DataUtility.GetResourceMaxCapacity(
                        buildingModel.Template.BuildingContext.BuildingProduction.ResourcesTemplate, userBuildingsData);

                    storage = new InfoElementModel(storageResource.Icon, storageResource.GameResourceType,
                        DataUtility.ValueToString(value), true);
                    break;
            }


            return (effects, storage);
        }

        public static OutputInfoModel GetProductionInfoModel(BuildingModel buildingModel, UserBuildingsData userBuildingsData)
        {
            if (buildingModel.Template.BuildingContext.BuildingProduction?.ResourcesTemplate == null)
                return new OutputInfoModel(GameResourceType.None, null, new OutputElement("—", "—"), null, false);

            OutputElement resource = null, storage = null;

            string current = string.Empty, next = string.Empty;
            bool showAsBonus = false;

            var resourceType = buildingModel.Template.BuildingContext.BuildingProduction.ResourcesTemplate.GameResourceType;
            Sprite icon = buildingModel.Template.BuildingContext.BuildingProduction.ResourcesTemplate.Icon;
            switch (buildingModel.Template.BuildingContext.BuildingType)
            {
                case BuildingType.MainBuilding:
                    showAsBonus = true;
                    current =
                        $"{buildingModel.Level * buildingModel.Template.BuildingContext.BuildingProduction.LevelMultiplier * 100}%";
                    next =
                        $"{(buildingModel.Level + 1) * buildingModel.Template.BuildingContext.BuildingProduction.LevelMultiplier * 100}%";
                    resource = new OutputElement(current, next);
                    break;
                case BuildingType.Warehouse:
                    showAsBonus = true;
                    current = $"{DataUtility.ValueToString(userBuildingsData.Economy.Capacity(DataUtility.GetWarehouseBonus(buildingModel.Level)))}";
                    next = $"{DataUtility.ValueToString(userBuildingsData.Economy.Capacity(DataUtility.GetWarehouseBonus(buildingModel.Level + 1)))}";
                    storage = new OutputElement(current, next);
                    break;
                default:

                    userBuildingsData.TryGetBuildingsByType(BuildingType.MainBuilding, out var mainBuildings);
                    var mainBuilding = mainBuildings.ElementAt(0);

                    current = $"{DataUtility.ValueToString(DataUtility.GetProductionAmount(mainBuilding, buildingModel, userBuildingsData.Economy) * 60)}";
                    next = $"{DataUtility.ValueToString(DataUtility.GetProductionAmount(mainBuilding, buildingModel, userBuildingsData.Economy, buildingModel.Level + 1) * 60)}";
                    resource = new OutputElement(current, next);

                    var value = DataUtility.GetResourceMaxCapacity(
                        buildingModel.Template.BuildingContext.BuildingProduction.ResourcesTemplate, userBuildingsData);
                    storage = new OutputElement(DataUtility.ValueToString(value), string.Empty);


                    break;
            }

            return new OutputInfoModel(resourceType, icon, resource, storage, showAsBonus);
        }

        public static IList<UseResourcesModel> GetUseResourcesModels(BuildingModel buildingModel, RestorationEconomy economy = default)
        {
            if (buildingModel.Template.BuildingContext.ResourcesUse is { Count: > 0 })
            {
                IList<UseResourcesModel> models = new List<UseResourcesModel>();
                foreach (var resource in buildingModel.Template.BuildingContext.ResourcesUse)
                {
                    if (resource?.GameResource == null)
                        continue;

                    float currentUse = DataUtility.GetResourceUse(resource, buildingModel, buildingModel.Level, economy) * 60;
                    float nextUse = DataUtility.GetResourceUse(resource, buildingModel, buildingModel.Level + 1, economy) * 60;

                    models.Add(new UseResourcesModel(resource.GameResource.GameResourceType, resource.GameResource.Icon, $"-{DataUtility.ValueToString(currentUse)}",
                        $"-{DataUtility.ValueToString(nextUse)}"));
                }

                return models;
            }

            return null;
        }
    }
}

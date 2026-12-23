using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Data.ContentLibrary;
using Data.ContentLibrary.Templates.GameResources;
using Data.ContentLibrary.Templates.Context.Building;
using Data.ContentLibrary.Templates.Placeholder;
using Data.Enum;
using Data.Interface;
using Data.Model;
using Data.Model.Popup;
using UnityEngine;


namespace Data.Utility
{
    public static class DataUtility
    {
        internal static bool CanCreateBuilding(UserBuildingsData buildingsData, IBuildingTemplate template) =>
            !GetCreateRequirementRejection(buildingsData, template).IsRejected;

        internal static BuildingRejection GetCreateRequirementRejection(UserBuildingsData buildingsData,
            IBuildingTemplate template)
        {
            var context = template.BuildingContext;
            var type = context.BuildingType;
            if (type is BuildingType.MainBuilding or BuildingType.DestroyedBuilding)
                return new BuildingRejection(BuildingRejectionReason.ForbiddenBuildingType, type);

            if (buildingsData.TryGetBuildingsByType(type, out var existing))
            {
                if (context.DuplicateModel is not { CanDuplicate: true })
                    return new BuildingRejection(BuildingRejectionReason.DuplicateNotAllowed, type);
                if (existing.Count >= context.DuplicateModel.MaxDuplicateAmount)
                    return new BuildingRejection(BuildingRejectionReason.BuildingLimitReached, type);
            }

            if (context.CreateBuildingRequirements != null)
                foreach (var requirement in context.CreateBuildingRequirements)
                {
                    if (requirement is not { RequiredLevel: > 0 })
                        return new BuildingRejection(BuildingRejectionReason.InvalidRequirement, type);

                    int missingLevels = requirement.RequiredLevel - HighestLevel(buildingsData, requirement.BuildingType);
                    if (missingLevels > 0)
                        return new BuildingRejection(BuildingRejectionReason.RequiredBuildingLevel, type,
                            requirement.BuildingType, missingLevels);
                }

            return default;
        }

        private static int HighestLevel(UserBuildingsData data, BuildingType type)
        {
            return data.TryGetBuildingsByType(type, out var buildings) ? buildings.Max(building => building.IsConstructing ? 0 : building.Level) : 0;
        }

        private static int RequiredLevel(int level, int multiplier) => level / multiplier + 1;


        internal static BuildingRejection GetUpgradeRequirementRejection(UserBuildingsData data, BuildingModel building)
        {
            var context = building.Template.BuildingContext;
            var type = context.BuildingType;
            if (building.IsBusy)
                return new BuildingRejection(building.IsConstructing ? BuildingRejectionReason.ConstructionInProgress :
                    BuildingRejectionReason.UpgradeInProgress, type);
            if (building.Level <= 0)
                return new BuildingRejection(BuildingRejectionReason.InvalidLevel, type);
            if (building.Level >= context.MaxLevel)
                return new BuildingRejection(BuildingRejectionReason.MaximumLevel, type);
            if (type == BuildingType.DestroyedBuilding)
                return new BuildingRejection(BuildingRejectionReason.ForbiddenBuildingType, type);

            if (context.UpgradeBuildingRequirements != null)
                foreach (var requirement in context.UpgradeBuildingRequirements)
                {
                    if (requirement is not { LevelMultiplier: > 0 })
                        return new BuildingRejection(BuildingRejectionReason.InvalidRequirement, type);

                    int required = RequiredLevel(building.Level, requirement.LevelMultiplier);
                    int missingLevels = required - HighestLevel(data, requirement.BuildingType);
                    if (missingLevels > 0)
                        return new BuildingRejection(BuildingRejectionReason.RequiredBuildingLevel, type,
                            requirement.BuildingType, missingLevels);
                }

            return default;
        }

        internal static bool TryGetUpgradeCosts(BuildingModel building, out Dictionary<GameResourceType, float> costs)
        {
            costs = new Dictionary<GameResourceType, float>();
            var items = building.Template.BuildingContext.UpgradeCost?.CostModels;
            if (items == null)
            {
                return false;
            }

            foreach (var item in items)
            {
                var type = item?.GameResource?.GameResourceType ?? GameResourceType.None;
                if (type == GameResourceType.None || item.Cost < 0 || item.CostGrowth < 0)
                {
                    return false;
                }

                var amount = UpgradeResourceCost(item.Cost, building.Level, item.CostGrowth);
                var total = costs.GetValueOrDefault(type) + amount;
                if (!float.IsFinite(total))
                {
                    return false;
                }

                costs[type] = total;
            }

            return true;
        }

        // An empty list is an explicit starter waiver. Missing or malformed prices cannot authorize a purchase.
        internal static IReadOnlyList<(GameResourceType Type, float Cost)> GetCreateCosts(
            UserBuildingsData data, IBuildingTemplate template)
        {
            var context = template.BuildingContext;
            if (context.FreeIfNoneOwned &&
                (!data.TryGetBuildingsByType(context.BuildingType, out var existing) || existing.Count == 0))
            {
                return Array.Empty<(GameResourceType, float)>();
            }

            if (context.CreateCost?.CostModels is not { Count: > 0 } items)
            {
                return null;
            }

            var totals = new Dictionary<GameResourceType, float>();
            foreach (var item in items)
            {
                var type = item?.GameResource?.GameResourceType ?? GameResourceType.None;
                if (type == GameResourceType.None || item.Cost <= 0)
                {
                    return null;
                }

                var total = totals.GetValueOrDefault(type) + item.Cost;
                if (!float.IsFinite(total))
                {
                    return null;
                }

                totals[type] = total;
            }

            return totals.Select(pair => (pair.Key, pair.Value)).ToArray();
        }

        internal static CreateBuildingRequirementsContext GetCreateBuildingRequirementContext(
            UserResources userResources, UserBuildingsData userBuildingsData, IBuildingTemplate buildingTemplate,
            IAssetLibrary assetLibrary)
        {
            List<BuildingContextModel> buildings = null;
            List<ResourceContextModel> resources = null;
            var context = buildingTemplate.BuildingContext;

            if (context.CreateBuildingRequirements is { Count: > 0 })
            {
                buildings = new List<BuildingContextModel>();
                foreach (var requirement in context.CreateBuildingRequirements)
                {
                    if (requirement == null)
                    {
                        continue;
                    }

                    assetLibrary.TryGetBuildingTemplateByType(requirement.BuildingType, out var requiredTemplate);
                    buildings.Add(new BuildingContextModel(requirement.BuildingType,
                        requiredTemplate?.Name ?? requirement.BuildingType.ToString(),
                        HighestLevel(userBuildingsData, requirement.BuildingType), requirement.RequiredLevel));
                }
            }

            var createCosts = GetCreateCosts(userBuildingsData, buildingTemplate);
            if (createCosts is { Count: > 0 })
            {
                resources = new List<ResourceContextModel>();
                foreach (var (type, cost) in createCosts)
                {
                    assetLibrary.TryGetGameResource(type, out var resource);
                    resources.Add(new ResourceContextModel(type, resource?.Name ?? type.ToString(),
                        userResources.GetGameResourceValue(type), cost));
                }
            }

            var rejection = GetCreateRequirementRejection(userBuildingsData, buildingTemplate);
            bool meetsRequirements = !rejection.IsRejected;
            if (meetsRequirements && createCosts == null)
                rejection = new BuildingRejection(BuildingRejectionReason.InvalidCost, context.BuildingType);
            else if (meetsRequirements && resources != null && resources.Any(cost => cost.Count < cost.RequireAmount))
                rejection = new BuildingRejection(BuildingRejectionReason.InsufficientResources, context.BuildingType);

            return new CreateBuildingRequirementsContext(buildingTemplate.Name, buildingTemplate.Description,
                buildingTemplate.Icon, buildings, resources, createCosts != null, meetsRequirements, rejection);
        }

        internal static bool CanUpgrade(BuildingModel building, UserData user,
            out Dictionary<GameResourceType, float> costs) =>
            !GetUpgradeRejection(building, user, out costs).IsRejected;

        private static BuildingRejection GetUpgradeRejection(BuildingModel building, UserData user,
            out Dictionary<GameResourceType, float> costs)
        {
            var type = building.Template.BuildingContext.BuildingType;
            bool hasValidCost = TryGetUpgradeCosts(building, out costs);
            if (!user.UserPlaceHolderData.PlaceHolderDataMap.TryGetValue(building.Id, out var plot))
                return new BuildingRejection(BuildingRejectionReason.PlotMissing, type);
            if (plot.DistrictOwner != building.DistrictOwner)
                return new BuildingRejection(BuildingRejectionReason.WrongDistrict, type);
            if (plot.Status != PlaceHolderStatus.Occupied)
                return new BuildingRejection(BuildingRejectionReason.PlotNotOccupied, type);

            var rejection = GetUpgradeRequirementRejection(user.UserBuildingsData, building);
            if (rejection.IsRejected)
                return rejection;
            if (!hasValidCost)
                return new BuildingRejection(BuildingRejectionReason.InvalidCost, type);
            if (costs.Any(cost => user.UserResources.GetGameResourceValue(cost.Key) < cost.Value))
                return new BuildingRejection(BuildingRejectionReason.InsufficientResources, type);

            return default;
        }

        internal static UpgradeBuildingContext GetUpgradeBuildingContext(BuildingModel buildingModel,
            IAssetLibrary assetLibrary, UserData user)
        {
            var data = user.UserBuildingsData;
            var plot = user.UserPlaceHolderData.PlaceHolderDataMap[buildingModel.Id];
            var buildings = new List<BuildingContextModel>();
            var resources = new List<ResourceContextModel>();
            var requirements = buildingModel.Template.BuildingContext.UpgradeBuildingRequirements;
            if (requirements != null)
            {
                foreach (var requirement in requirements)
                {
                    if (requirement is not { LevelMultiplier: > 0 })
                    {
                        continue;
                    }

                    var type = requirement.BuildingType;
                    assetLibrary.TryGetBuildingTemplateByType(type, out var template);
                    buildings.Add(new BuildingContextModel(type, template?.Name ?? type.ToString(),
                        HighestLevel(data, type), RequiredLevel(buildingModel.Level, requirement.LevelMultiplier)));
                }
            }

            var rejection = GetUpgradeRejection(buildingModel, user, out var costs);
            foreach (var (type, amount) in costs)
            {
                assetLibrary.TryGetGameResource(type, out var resource);
                resources.Add(new ResourceContextModel(type, resource?.Name ?? type.ToString(),
                    user.UserResources.GetGameResourceValue(type), amount));
            }

            return new UpgradeBuildingContext(buildingModel.Template.Name, buildingModel.Template.Description,
                buildingModel.Level, buildingModel.Template.IconWide, plot,
                BuildingInfoBuilder.GetProductionInfoModel(buildingModel, data),
                BuildingInfoBuilder.GetUseResourcesModels(buildingModel),
                new RequirementsModel(buildings, resources), !rejection.IsRejected, rejection);
        }

        internal static float UpgradeResourceCost(float cost, int buildingLevel, float costGrowth)
        {
            return cost * costGrowth * buildingLevel;
        }

        static float GetMainBuildingBonus(int level, float levelMultiplier)
        {
            return 1 + levelMultiplier * level;
        }

        internal static float GetResourceUse(float baseUse, int buildingLevel, float levelMultiplier)
        {
            return baseUse * Mathf.Pow(levelMultiplier, buildingLevel - 1);
        }

        internal static float GetProductionAmount(BuildingModel mainBuildingModel, BuildingModel buildingModel)
            => GetProductionAmount(mainBuildingModel, buildingModel, buildingModel.Level);

        internal static float GetProductionAmount(BuildingModel mainBuildingModel, BuildingModel buildingModel, int level)
        {
            var production = buildingModel.Template.BuildingContext.BuildingProduction;
            return production.Amount * Mathf.Pow(production.LevelMultiplier, level - 1) *
                   GetMainBuildingBonus(mainBuildingModel.Level,
                       mainBuildingModel.Template.BuildingContext.BuildingProduction.LevelMultiplier);
        }

        internal static float GetNextLevelProductionAmount(BuildingModel mainBuildingModel, BuildingModel buildingModel)
            => GetProductionAmount(mainBuildingModel, buildingModel, buildingModel.Level + 1);

        internal static float GetResourceMaxCapacity(IGameResourcesTemplate resource, int productionBuildingsCount,
            ICollection<BuildingModel> warehouseModels)
        {
            productionBuildingsCount = Math.Max(1, productionBuildingsCount);
            if (warehouseModels != null && warehouseModels.Any(model => !model.IsConstructing))
            {
                float maxCapacity = 0;
                foreach (var warehouseModel in warehouseModels)
                {
                    if (!warehouseModel.IsConstructing)
                        maxCapacity += GetCapacity(resource, warehouseModel.Level);
                }

                return maxCapacity * productionBuildingsCount;
            }
            else
                return resource.BaseCapacity * productionBuildingsCount;
        }

        internal static IEnumerable<(GameResourceType Type, float Amount, float Capacity)> GetDismantleResourceLoss(
            IAssetLibrary assetLibrary, UserBuildingsData buildings, UserResources resources, BuildingModel building)
        {
            buildings.TryGetBuildingsByType(BuildingType.Warehouse, out var warehouses);
            var remainingWarehouses = warehouses?.Where(item => item.Id != building.Id).ToList();
            foreach (var type in new[]
                     { GameResourceType.Scrap, GameResourceType.Energy, GameResourceType.Food,
                         GameResourceType.Water, GameResourceType.Data, GameResourceType.Parts })
            {
                if (!assetLibrary.TryGetGameResource(type, out var resource))
                    continue;

                buildings.TryGetBuildingsByResourceType(type, out var producers);
                var remainingCount = producers?.Count(item => item.Id != building.Id) ?? 0;
                var currentCapacity = GetResourceMaxCapacity(resource, producers?.Count ?? 0, warehouses);
                var nextCapacity = GetResourceMaxCapacity(resource, remainingCount, remainingWarehouses);
                var stock = resources.GetGameResourceValue(type);
                if (nextCapacity < currentCapacity && stock > nextCapacity)
                    yield return (type, stock - nextCapacity, nextCapacity);
            }
        }

        internal static int GetCapacity(IGameResourcesTemplate resource, int warehouseLevel)
        {
            return Mathf.RoundToInt(resource.BaseCapacity + GetWarehouseBonus(warehouseLevel) * resource.StorageFactor);
        }

        internal static int GetWarehouseBonus(int level)
        {
            return level switch
            {
                0 => 0,
                1 => 100,
                2 => 250,
                3 => 500,
                4 => 900,
                5 => 1500,
                6 => 2400,
                7 => 3600,
                8 => 5200,
                9 => 7300,
                10 => 10000,
                _ => 10000 + (level - 10) * 3000
            };
        }

        private static bool TryGetUnlockTerms(string id, IPlaceholderMapTemplate templates, UserData user,
            DistrictName? district, out PlaceholderModel plot, out PlaceholderStatusRequirementModel requirements,
            out Dictionary<GameResourceType, float> costs)
        {
            plot = null;
            requirements = null;
            costs = null;
            if (string.IsNullOrEmpty(id) || templates == null ||
                !user.UserPlaceHolderData.PlaceHolderDataMap.TryGetValue(id, out plot) ||
                (district.HasValue && plot.DistrictOwner != district.Value) ||
                plot.Status is not (PlaceHolderStatus.Locked or PlaceHolderStatus.Blocked) ||
                !user.UserBuildingsData.TryGetBuildingModel(id, out var site) ||
                site.DistrictOwner != plot.DistrictOwner || site.Template.Id != plot.TemplateId ||
                site.Template.BuildingContext.BuildingType != BuildingType.DestroyedBuilding)
            {
                return false;
            }

            if (!templates.TryGetRequirementsByType(plot.PlaceHolderType, out requirements) ||
                requirements == null || requirements.PlaceHolderType != plot.PlaceHolderType ||
                requirements.RequiredBuildings == null || requirements.RequiredResources == null ||
                (requirements.RequiredBuildings.Count == 0 && requirements.RequiredResources.Count == 0) ||
                requirements.RequiredBuildings.Any(item => item == null || item.RequireLevel <= 0 ||
                    item.BuildingType == BuildingType.DestroyedBuilding))
            {
                return false;
            }

            costs = new Dictionary<GameResourceType, float>();
            foreach (var item in requirements.RequiredResources)
            {
                if (item == null || item.ResourceType == GameResourceType.None || item.RequireAmount <= 0)
                {
                    return false;
                }

                costs[item.ResourceType] = costs.GetValueOrDefault(item.ResourceType) + item.RequireAmount;
            }

            return true;
        }

        private static int HighestOccupiedLevel(UserData user, BuildingType type)
        {
            if (!user.UserBuildingsData.TryGetBuildingsByType(type, out var buildings))
            {
                return 0;
            }

            var highest = 0;
            foreach (var building in buildings)
            {
                if (!building.IsConstructing &&
                    user.UserPlaceHolderData.PlaceHolderDataMap.TryGetValue(building.Id, out var plot) &&
                    plot.Status == PlaceHolderStatus.Occupied && plot.TemplateId == building.Template.Id &&
                    plot.DistrictOwner == building.DistrictOwner)
                {
                    highest = Math.Max(highest, building.Level);
                }
            }

            return highest;
        }

        internal static PlaceHolderRequirementsModel GetPlaceHolderRequirements(string id, IAssetLibrary assets,
            IPlaceholderMapTemplate templates, UserData user, DistrictName district)
        {
            if (!TryGetUnlockTerms(id, templates, user, district, out _, out var requirements, out var costs))
            {
                return new PlaceHolderRequirementsModel("", null, null, false);
            }

            var buildings = new List<BuildingContextModel>();
            var resources = new List<ResourceContextModel>();
            foreach (var item in requirements.RequiredBuildings)
            {
                assets.TryGetBuildingTemplateByType(item.BuildingType, out var template);
                buildings.Add(new BuildingContextModel(item.BuildingType,
                    template?.Name ?? item.BuildingType.ToString(), HighestOccupiedLevel(user, item.BuildingType),
                    item.RequireLevel));
            }

            foreach (var (type, cost) in costs)
            {
                assets.TryGetGameResource(type, out var resource);
                resources.Add(new ResourceContextModel(type, resource?.Name ?? type.ToString(),
                    user.UserResources.GetGameResourceValue(type), cost));
            }

            var canUnlock = buildings.All(item => item.Level >= item.RequireLevel) &&
                            resources.All(item => item.Count >= item.RequireAmount);
            return new PlaceHolderRequirementsModel("", buildings, resources, canUnlock);
        }

        internal static bool TryUnlockPlaceHolder(string id, IPlaceholderMapTemplate templates, UserData user,
            DistrictName? district = null)
        {
            if (!TryGetUnlockTerms(id, templates, user, district, out var plot, out var requirements, out var costs) ||
                requirements.RequiredBuildings.Any(item =>
                    HighestOccupiedLevel(user, item.BuildingType) < item.RequireLevel) ||
                !user.UserResources.TrySpend(costs.Select(pair => (pair.Key, pair.Value))))
            {
                return false;
            }

            var unlocked = new PlaceholderModel(id, plot.DistrictOwner, plot.TemplateId,
                PlaceHolderStatus.Unlocked, plot.PlaceHolderType);
            unlocked.SetTransform(plot.Transform);
            user.UserPlaceHolderData.UpdatePlaceHolderStatus(id, unlocked);
            user.UserResources.InvokeUpdateResources();
            return true;
        }

        public static string ValueToString(float value)
        {
            if (!float.IsFinite(value))
                return "—";

            value = (float)Math.Round(value);

            if (value < 1000)
                return value.ToString(CultureInfo.InvariantCulture);


            double shortened = value;
            int suffixIndex = -1;

            while (shortened >= 1000)
            {
                shortened /= 1000;
                suffixIndex++;
            }

            double rounded = shortened < 10 ? Math.Round(shortened, 1) : Math.Round(shortened, 0);

            if (rounded >= 1000)
            {
                rounded /= 1000;
                suffixIndex++;
            }

            string number = rounded < 10 ? rounded.ToString("0.#") : rounded.ToString("0");

            string suffix = string.Empty;
            switch (suffixIndex)
            {
                case 0:
                    suffix = "K";
                    break;
                case 1:
                    suffix = "M";
                    break;
                case 2:
                    suffix = "B";
                    break;
                case 3:
                    suffix = "T";
                    break;
                case 4:
                    suffix = "Q";
                    break;
                case 5:
                    suffix = "G";
                    break;
            }

            return $"{number}{suffix}";
        }

        public static string SecondsToTime(long totalSeconds)
        {
            if (totalSeconds <= 0)
                return "0s";

            long days = totalSeconds / 86400;
            totalSeconds %= 86400;

            long hours = totalSeconds / 3600;
            totalSeconds %= 3600;

            long minutes = totalSeconds / 60;
            long seconds = totalSeconds % 60;

            if (days > 0)
                return $"{days}d {hours}h";

            if (hours > 0)
                return $"{hours}h {minutes}m";

            if (minutes > 0)
                return $"{minutes}m {seconds}s";

            return $"{seconds}s";
        }
    }
}

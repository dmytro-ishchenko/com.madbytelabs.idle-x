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
using Data.Restoration;
using UnityEngine;


namespace Data.Utility
{
    public static class DataUtility
    {
        internal static bool CanCreateBuilding(UserBuildingsData buildingsData, IBuildingTemplate template,
            int reservedCopies = 0)
        {
            var context = template.BuildingContext;
            if (context.BuildingType is BuildingType.MainBuilding or BuildingType.DestroyedBuilding)
                return false;

            if (buildingsData.TryGetBuildingsByType(context.BuildingType, out var existing))
                reservedCopies += existing.Count;
            if (reservedCopies > 0 && (context.DuplicateModel is not { CanDuplicate: true } ||
                                       reservedCopies >= context.DuplicateModel.MaxDuplicateAmount))
                return false;

            return context.CreateBuildingRequirements == null || context.CreateBuildingRequirements.All(
                requirement => requirement is { RequiredLevel: > 0 } &&
                               HighestLevel(buildingsData, requirement.BuildingType) >= requirement.RequiredLevel);
        }

        private static int HighestLevel(UserBuildingsData data, BuildingType type)
        {
            return data.TryGetBuildingsByType(type, out var buildings) ? buildings.Max(building => building.IsConstructing ? 0 : building.Level) : 0;
        }

        private static int RequiredLevel(int level, int multiplier) => level / multiplier + 1;

        internal static bool MeetsUpgradeRequirements(UserBuildingsData data, BuildingModel building)
        {
            var context = building.Template.BuildingContext;
            return !building.IsBusy && building.Level > 0 && building.Level < context.MaxLevel &&
                   context.BuildingType != BuildingType.DestroyedBuilding &&
                   (context.UpgradeBuildingRequirements == null ||
                    context.UpgradeBuildingRequirements.All(requirement => requirement is { LevelMultiplier: > 0 } &&
                        HighestLevel(data, requirement.BuildingType) >=
                        RequiredLevel(building.Level, requirement.LevelMultiplier)));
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
                if (type == GameResourceType.None || item.Cost < 0 || item.CostGrowth < 0 ||
                    !float.IsFinite(item.Cost) || !float.IsFinite(item.CostGrowth) ||
                    !float.IsFinite(item.LevelTwoCost) || item.LevelTwoCost < 0)
                {
                    return false;
                }

                var amount = UpgradeResourceCost(item, building.Level);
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
            UserBuildingsData data, IBuildingTemplate template, int reservedCopies = 0)
        {
            var context = template.BuildingContext;
            if (context.FreeIfNoneOwned && reservedCopies == 0 &&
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

            return totals.Select(pair => (pair.Key, data.Economy.BuildCost(pair.Value))).ToArray();
        }

        internal static CreateBuildingRequirementsContext GetCreateBuildingRequirementContext(
            UserResources userResources, UserBuildingsData userBuildingsData, IBuildingTemplate buildingTemplate,
            IAssetLibrary assetLibrary, bool canSchedule = true, int reservedCopies = 0, int durationSeconds = 0)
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

            var createCosts = GetCreateCosts(userBuildingsData, buildingTemplate, reservedCopies);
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

            return new CreateBuildingRequirementsContext(buildingTemplate.Name, buildingTemplate.Description,
                buildingTemplate.Icon, buildings, resources, createCosts != null,
                canSchedule && CanCreateBuilding(userBuildingsData, buildingTemplate, reservedCopies), durationSeconds);
        }

        internal static bool CanUpgrade(BuildingModel building, UserData user,
            out Dictionary<GameResourceType, float> costs)
        {
            return TryGetUpgradeCosts(building, out costs) &&
                   user.UserPlaceHolderData.PlaceHolderDataMap.TryGetValue(building.Id, out var plot) &&
                   plot.DistrictOwner == building.DistrictOwner && plot.Status == PlaceHolderStatus.Occupied &&
                   MeetsUpgradeRequirements(user.UserBuildingsData, building) &&
                   costs.All(cost => user.UserResources.GetGameResourceValue(cost.Key) >= cost.Value);
        }

        internal static UpgradeBuildingContext GetUpgradeBuildingContext(BuildingModel buildingModel,
            IAssetLibrary assetLibrary, UserData user, bool canSchedule = true, int durationSeconds = 0)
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

            var canUpgrade = CanUpgrade(buildingModel, user, out var costs) && canSchedule;
            foreach (var (type, amount) in costs)
            {
                assetLibrary.TryGetGameResource(type, out var resource);
                resources.Add(new ResourceContextModel(type, resource?.Name ?? type.ToString(),
                    user.UserResources.GetGameResourceValue(type), amount));
            }

            return new UpgradeBuildingContext(buildingModel.Template.Name, buildingModel.Template.Description,
                buildingModel.Level, buildingModel.Template.IconWide, plot,
                BuildingInfoBuilder.GetProductionInfoModel(buildingModel, data),
                BuildingInfoBuilder.GetUseResourcesModels(buildingModel, data.Economy),
                new RequirementsModel(buildings, resources), canUpgrade, durationSeconds);
        }

        internal static float UpgradeResourceCost(ResourceCostModel cost, int buildingLevel)
        {
            return buildingLevel == 1 && cost.LevelTwoCost > 0
                ? cost.LevelTwoCost
                : cost.Cost * cost.CostGrowth * buildingLevel;
        }

        static float GetMainBuildingBonus(int level, float levelMultiplier)
        {
            return 1 + levelMultiplier * level;
        }

        internal static float GetResourceUse(ResourcesUseModel input, BuildingModel building, int level,
            RestorationEconomy economy)
        {
            var multiplier = building.Template.BuildingContext.BuildingProduction.LevelMultiplier;
            return economy.Input(input.GameResource.GameResourceType, input.Amount * Mathf.Pow(multiplier, level - 1));
        }

        internal static float GetProductionAmount(BuildingModel mainBuildingModel, BuildingModel buildingModel,
            RestorationEconomy economy = default, int? level = null)
        {
            var production = buildingModel.Template.BuildingContext.BuildingProduction;
            var amount = production.Amount * Mathf.Pow(production.LevelMultiplier, (level ?? buildingModel.Level) - 1) *
                         GetMainBuildingBonus(mainBuildingModel.Level,
                             mainBuildingModel.Template.BuildingContext.BuildingProduction.LevelMultiplier);
            return economy.Production(production.ResourcesTemplate.GameResourceType, amount);
        }

        internal static float GetResourceMaxCapacity(IGameResourcesTemplate resource, UserBuildingsData buildings)
        {
            buildings.TryGetBuildingsByType(BuildingType.Warehouse, out var warehouses);
            buildings.TryGetBuildingsByResourceType(resource.GameResourceType, out var producers);
            return GetResourceMaxCapacity(resource, producers?.Count ?? 0, warehouses, buildings.Economy);
        }

        internal static float GetResourceMaxCapacity(IGameResourcesTemplate resource, int productionBuildingsCount,
            ICollection<BuildingModel> warehouseModels, RestorationEconomy economy = default)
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

                return economy.Capacity(maxCapacity * productionBuildingsCount);
            }
            else
                return economy.Capacity(resource.BaseCapacity * productionBuildingsCount);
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
                var currentCapacity = GetResourceMaxCapacity(resource, producers?.Count ?? 0, warehouses, buildings.Economy);
                var nextCapacity = GetResourceMaxCapacity(resource, remainingCount, remainingWarehouses, buildings.Economy);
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
            IPlaceholderMapTemplate templates, UserData user, DistrictName district, bool canSchedule = true)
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

            var canUnlock = canSchedule && buildings.All(item => item.Level >= item.RequireLevel) &&
                            resources.All(item => item.Count >= item.RequireAmount);
            return new PlaceHolderRequirementsModel("", buildings, resources, canUnlock);
        }

        internal static bool TryGetUnlockCosts(string id, IPlaceholderMapTemplate templates, UserData user,
            DistrictName? district, out PlaceholderModel plot, out Dictionary<GameResourceType, float> costs)
        {
            return TryGetUnlockTerms(id, templates, user, district, out plot, out var requirements, out costs) &&
                   requirements.RequiredBuildings.All(item =>
                       HighestOccupiedLevel(user, item.BuildingType) >= item.RequireLevel);
        }

        internal static bool TryUnlockPlaceHolder(string id, IPlaceholderMapTemplate templates, UserData user,
            DistrictName? district = null)
        {
            if (!TryGetUnlockCosts(id, templates, user, district, out var plot, out var costs) ||
                !user.UserResources.TrySpend(costs.Select(pair => (pair.Key, pair.Value))))
                return false;

            ApplyUnlock(user, plot);
            user.UserResources.InvokeUpdateResources();
            return true;
        }

        internal static void ApplyUnlock(UserData user, PlaceholderModel plot)
        {
            var unlocked = new PlaceholderModel(plot.Id, plot.DistrictOwner, plot.TemplateId,
                PlaceHolderStatus.Unlocked, plot.PlaceHolderType);
            unlocked.SetTransform(plot.Transform);
            user.UserPlaceHolderData.UpdatePlaceHolderStatus(plot.Id, unlocked);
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

using System;
using System.Collections.Generic;
using System.Linq;
using Data.ContentLibrary;
using Data.Enum;
using Data.Events;
using Data.Model;
using Data.Utility;

namespace Data.Factory
{
    internal class BuildingFactory : IBuildingFactory
    {
        public BuildingFactory(IAssetLibrary assetLibrary, Func<long> utcMilliseconds = null)
        {
            m_assetLibrary = assetLibrary;
            m_utcMilliseconds = utcMilliseconds ?? (() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        }

        private readonly Func<long> m_utcMilliseconds;
        private readonly IAssetLibrary m_assetLibrary;

        public bool TryCreateBuilding(DistrictName districtName, UserData userData, BuildingProcessEventArgs args,
            out BuildingModel buildingModel)
        {
            buildingModel = null;
            var buildings = userData.UserBuildingsData;
            var plots = userData.UserPlaceHolderData;
            if (args?.BuildingActionType != BuildingActionType.CreateBuildingRequest ||
                string.IsNullOrEmpty(args.TemplateId) || string.IsNullOrEmpty(args.BuildingId) ||
                !m_assetLibrary.TryGetBuildingTemplate(args.TemplateId, out var template) ||
                !plots.PlaceHolderDataMap.TryGetValue(args.BuildingId, out var plot) ||
                plot.DistrictOwner != districtName || plot.Status != PlaceHolderStatus.Unlocked ||
                !buildings.TryGetBuildingModel(args.BuildingId, out var building) ||
                building.DistrictOwner != districtName || building.Template.Id != plot.TemplateId ||
                building.Template.BuildingContext.BuildingType != BuildingType.DestroyedBuilding ||
                !DataUtility.CanCreateBuilding(buildings, template))
            {
                return false;
            }

            var costs = DataUtility.GetCreateCosts(buildings, template);
            if (costs == null || !userData.UserResources.TrySpend(costs))
            {
                return false;
            }

            buildings.CreateBuilding(districtName, building.Id, template, m_utcMilliseconds());
            plots.UpdatePlaceHolderStatus(plot.Id, new PlaceholderModel(plot.Id, districtName, template.Id,
                PlaceHolderStatus.Occupied, plot.PlaceHolderType));
            buildingModel = building;
            userData.UserResources.InvokeUpdateResources();
            return true;
        }

        public bool TryUpgradeBuilding(UserData userData, BuildingProcessEventArgs args, out BuildingModel buildingModel)
        {
            buildingModel = null;
            var buildings = userData.UserBuildingsData;
            if (args?.BuildingActionType != BuildingActionType.UpgradeBuildingRequest ||
                string.IsNullOrEmpty(args.BuildingId) ||
                !buildings.TryGetBuildingModel(args.BuildingId, out var building) ||
                args.TemplateId != building.Template.Id || args.ExpectedLevel != building.Level ||
                !userData.UserPlaceHolderData.PlaceHolderDataMap.TryGetValue(building.Id, out var plot) ||
                !ReferenceEquals(plot, args.ExpectedPlot) || plot.DistrictOwner != building.DistrictOwner ||
                plot.Status != PlaceHolderStatus.Occupied || !DataUtility.MeetsUpgradeRequirements(buildings, building))
            {
                return false;
            }

            if (!DataUtility.TryGetUpgradeCosts(building, out var costs) ||
                !userData.UserResources.TrySpend(costs.Select(cost => (cost.Key, cost.Value))))
            {
                return false;
            }

            buildings.StartUpgrade(building, m_utcMilliseconds());
            buildingModel = building;
            userData.UserResources.InvokeUpdateResources();
            return true;
        }

        public bool TryDismantleBuilding(IAssetLibrary assetLibrary, UserData userData,
            BuildingProcessEventArgs args, out BuildingModel buildingModel)
        {
            buildingModel = null;
            var buildings = userData.UserBuildingsData;
            var plots = userData.UserPlaceHolderData;
            if (!assetLibrary.TryGetBuildingTemplateByType(BuildingType.DestroyedBuilding, out var template) ||
                !buildings.TryGetBuildingModel(args.BuildingId, out var building) ||
                building.IsBusy || args.TemplateId != building.Template.Id ||
                building.Template.BuildingContext.BuildingType is BuildingType.MainBuilding or BuildingType.DestroyedBuilding ||
                !plots.PlaceHolderDataMap.TryGetValue(building.Id, out var plot) ||
                plot.Status != PlaceHolderStatus.Occupied)
                return false;

            var refunds = new Dictionary<GameResourceType, float>();
            var costs = building.Template.BuildingContext.UpgradeCost?.CostModels;
            if (costs != null)
            {
                for (var level = 1; level < building.Level; level++)
                foreach (var cost in costs)
                {
                    var type = cost.GameResource.GameResourceType;
                    refunds[type] = refunds.GetValueOrDefault(type) +
                                    DataUtility.UpgradeResourceCost(cost.Cost, level, cost.CostGrowth) * 0.5f;
                }
            }

            var losses = DataUtility.GetDismantleResourceLoss(assetLibrary, buildings,
                userData.UserResources, building).ToArray();
            buildings.DeleteBuilding(building.Id, template);
            foreach (var (type, _, capacity) in losses)
                userData.UserResources.SetGameResource(type, capacity);
            building.SetLevel(1);
            buildings.TryGetBuildingsByType(BuildingType.Warehouse, out var warehouses);
            foreach (var (type, refund) in refunds)
            {
                if (!float.IsFinite(refund) || refund <= 0 || !assetLibrary.TryGetGameResource(type, out var resource))
                    continue;
                buildings.TryGetBuildingsByResourceType(type, out var producers);
                var cap = DataUtility.GetResourceMaxCapacity(resource, producers?.Count ?? 0, warehouses);
                var stock = userData.UserResources.GetGameResourceValue(type);
                userData.UserResources.SetGameResource(type, stock + Math.Min(refund, Math.Max(0, cap - stock)));
            }

            plots.UpdatePlaceHolderStatus(plot.Id, new PlaceholderModel(plot.Id, plot.DistrictOwner, template.Id,
                PlaceHolderStatus.Unlocked, plot.PlaceHolderType));
            buildingModel = building;
            userData.UserResources.InvokeUpdateResources();
            return true;
        }
    }
}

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
            out BuildingModel buildingModel) =>
            TryCreateBuilding(districtName, userData, args, out buildingModel, out _);

        public bool TryCreateBuilding(DistrictName districtName, UserData userData, BuildingProcessEventArgs args,
            out BuildingModel buildingModel, out BuildingRejection rejection)
        {
            buildingModel = null;
            rejection = default;
            var buildings = userData.UserBuildingsData;
            var plots = userData.UserPlaceHolderData;
            if (args?.BuildingActionType != BuildingActionType.CreateBuildingRequest ||
                string.IsNullOrEmpty(args.TemplateId) || string.IsNullOrEmpty(args.BuildingId))
                return Reject(out rejection, BuildingRejectionReason.InvalidRequest);
            if (!m_assetLibrary.TryGetBuildingTemplate(args.TemplateId, out var template))
                return Reject(out rejection, BuildingRejectionReason.UnknownTemplate);

            var type = template.BuildingContext.BuildingType;
            if (!plots.PlaceHolderDataMap.TryGetValue(args.BuildingId, out var plot))
                return Reject(out rejection, BuildingRejectionReason.PlotMissing, type);
            if (plot.DistrictOwner != districtName)
                return Reject(out rejection, BuildingRejectionReason.WrongDistrict, type);
            if (plot.Status != PlaceHolderStatus.Unlocked)
                return Reject(out rejection, plot.Status switch
                {
                    PlaceHolderStatus.Blocked => BuildingRejectionReason.PlotBlocked,
                    PlaceHolderStatus.Locked => BuildingRejectionReason.PlotLocked,
                    PlaceHolderStatus.Occupied => BuildingRejectionReason.PlotOccupied,
                    _ => BuildingRejectionReason.PlotUnavailable
                }, type);
            if (!buildings.TryGetBuildingModel(args.BuildingId, out var building))
                return Reject(out rejection, BuildingRejectionReason.BuildingMissing, type);
            if (building.DistrictOwner != districtName)
                return Reject(out rejection, BuildingRejectionReason.WrongDistrict, type);
            if (building.Template.Id != plot.TemplateId ||
                building.Template.BuildingContext.BuildingType != BuildingType.DestroyedBuilding)
                return Reject(out rejection, BuildingRejectionReason.PlotStateMismatch, type);

            rejection = DataUtility.GetCreateRequirementRejection(buildings, template);
            if (rejection.IsRejected)
                return false;

            var costs = DataUtility.GetCreateCosts(buildings, template);
            if (costs == null)
                return Reject(out rejection, BuildingRejectionReason.InvalidCost, type);
            if (!userData.UserResources.TrySpend(costs))
                return RejectCost(out rejection, type, userData.UserResources, costs);

            buildings.CreateBuilding(districtName, building.Id, template, m_utcMilliseconds());
            plots.UpdatePlaceHolderStatus(plot.Id, new PlaceholderModel(plot.Id, districtName, template.Id,
                PlaceHolderStatus.Occupied, plot.PlaceHolderType));
            buildingModel = building;
            userData.UserResources.InvokeUpdateResources();
            return true;
        }

        public bool TryUpgradeBuilding(UserData userData, BuildingProcessEventArgs args, out BuildingModel buildingModel) =>
            TryUpgradeBuilding(userData, args, out buildingModel, out _);

        public bool TryUpgradeBuilding(UserData userData, BuildingProcessEventArgs args, out BuildingModel buildingModel,
            out BuildingRejection rejection)
        {
            buildingModel = null;
            rejection = default;
            var buildings = userData.UserBuildingsData;
            if (args?.BuildingActionType != BuildingActionType.UpgradeBuildingRequest ||
                string.IsNullOrEmpty(args.BuildingId))
                return Reject(out rejection, BuildingRejectionReason.InvalidRequest);
            if (!buildings.TryGetBuildingModel(args.BuildingId, out var building))
                return Reject(out rejection, BuildingRejectionReason.BuildingMissing);

            var type = building.Template.BuildingContext.BuildingType;
            if (args.TemplateId != building.Template.Id)
                return Reject(out rejection, BuildingRejectionReason.StaleTemplate, type);
            if (args.ExpectedLevel != building.Level)
                return Reject(out rejection, BuildingRejectionReason.StaleLevel, type);
            if (!userData.UserPlaceHolderData.PlaceHolderDataMap.TryGetValue(building.Id, out var plot))
                return Reject(out rejection, BuildingRejectionReason.PlotMissing, type);
            if (!ReferenceEquals(plot, args.ExpectedPlot))
                return Reject(out rejection, BuildingRejectionReason.StaleOccupancy, type);
            if (plot.DistrictOwner != building.DistrictOwner)
                return Reject(out rejection, BuildingRejectionReason.WrongDistrict, type);
            if (plot.Status != PlaceHolderStatus.Occupied)
                return Reject(out rejection, BuildingRejectionReason.PlotNotOccupied, type);

            rejection = DataUtility.GetUpgradeRequirementRejection(buildings, building);
            if (rejection.IsRejected)
                return false;
            if (!DataUtility.TryGetUpgradeCosts(building, out var costs))
                return Reject(out rejection, BuildingRejectionReason.InvalidCost, type);

            var price = costs.Select(cost => (cost.Key, cost.Value));
            if (!userData.UserResources.TrySpend(price))
                return RejectCost(out rejection, type, userData.UserResources, price);

            buildings.StartUpgrade(building, m_utcMilliseconds());
            buildingModel = building;
            userData.UserResources.InvokeUpdateResources();
            return true;
        }

        private static bool Reject(out BuildingRejection rejection, BuildingRejectionReason reason,
            BuildingType? type = null)
        {
            rejection = new BuildingRejection(reason, type);
            return false;
        }

        private static bool RejectCost(out BuildingRejection rejection, BuildingType type, UserResources stocks,
            IEnumerable<(GameResourceType Type, float Amount)> costs)
        {
            // Both price builders return validated costs grouped by resource. TrySpend has made no changes on failure.
            var missing = costs.Select(cost => (cost.Type, Amount: cost.Amount - stocks.GetGameResourceValue(cost.Type)))
                .Where(cost => float.IsFinite(cost.Amount) && cost.Amount > 0).ToArray();
            rejection = missing.Length > 0
                ? new BuildingRejection(BuildingRejectionReason.InsufficientResources, type, missingResources: missing)
                : new BuildingRejection(BuildingRejectionReason.InvalidCost, type);
            return false;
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

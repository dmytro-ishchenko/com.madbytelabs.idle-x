using System;
using System.Collections.Generic;
using System.Linq;
using Data.ContentLibrary;
using Data.ContentLibrary.Templates;
using Data.Enum;
using Data.Events;
using Data.Model;
using Data.Narrative;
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

        internal static bool CanBuildOn(UserData user, PlaceholderModel plot, BuildingTemplate template,
            int reservedCopies = 0)
        {
            return plot.Status == PlaceHolderStatus.Unlocked &&
                   user.UserBuildingsData.TryGetBuildingModel(plot.Id, out var site) && !site.IsBusy &&
                   site.DistrictOwner == plot.DistrictOwner && site.Template.Id == plot.TemplateId &&
                   site.Template.BuildingContext.BuildingType == BuildingType.DestroyedBuilding &&
                   DataUtility.CanCreateBuilding(user.UserBuildingsData, template, reservedCopies);
        }

        internal static void ApplyBuild(UserData user, PlaceholderModel plot, BuildingTemplate template,
            long nowUtcMs, int? durationSeconds = null)
        {
            user.UserBuildingsData.CreateBuilding(plot.DistrictOwner, plot.Id, template, nowUtcMs, durationSeconds);
            user.UserPlaceHolderData.UpdatePlaceHolderStatus(plot.Id, new PlaceholderModel(plot.Id,
                plot.DistrictOwner, template.Id, PlaceHolderStatus.Occupied, plot.PlaceHolderType));
        }

        internal static bool MatchesUpgradeRequest(UserData user, BuildingProcessEventArgs args,
            out BuildingModel building)
        {
            building = null;
            return args?.BuildingActionType == BuildingActionType.UpgradeBuildingRequest &&
                   !string.IsNullOrEmpty(args.BuildingId) &&
                   user.UserBuildingsData.TryGetBuildingModel(args.BuildingId, out building) &&
                   args.TemplateId == building.Template.Id && args.ExpectedLevel == building.Level &&
                   user.UserPlaceHolderData.PlaceHolderDataMap.TryGetValue(building.Id, out var plot) &&
                   ReferenceEquals(plot, args.ExpectedPlot) && plot.DistrictOwner == building.DistrictOwner &&
                   plot.Status == PlaceHolderStatus.Occupied &&
                   DataUtility.MeetsUpgradeRequirements(user.UserBuildingsData, building);
        }

        public bool TryCreateBuilding(DistrictName districtName, UserData userData, BuildingProcessEventArgs args,
            out BuildingModel buildingModel)
        {
            buildingModel = null;
            if (args?.BuildingActionType != BuildingActionType.CreateBuildingRequest ||
                string.IsNullOrEmpty(args.TemplateId) || string.IsNullOrEmpty(args.BuildingId) ||
                !m_assetLibrary.TryGetBuildingTemplate(args.TemplateId, out var template) ||
                !userData.UserPlaceHolderData.PlaceHolderDataMap.TryGetValue(args.BuildingId, out var plot) ||
                plot.DistrictOwner != districtName || !CanBuildOn(userData, plot, template))
                return false;

            var costs = DataUtility.GetCreateCosts(userData.UserBuildingsData, template);
            if (costs == null || !userData.UserResources.TrySpend(costs))
                return false;

            ApplyBuild(userData, plot, template, m_utcMilliseconds());
            buildingModel = userData.UserBuildingsData.BuildingsMap[plot.Id];
            userData.UserResources.InvokeUpdateResources();
            return true;
        }

        public bool TryUpgradeBuilding(UserData userData, BuildingProcessEventArgs args, out BuildingModel buildingModel)
        {
            buildingModel = null;
            if (!MatchesUpgradeRequest(userData, args, out var building) ||
                !DataUtility.TryGetUpgradeCosts(building, out var costs) ||
                !userData.UserResources.TrySpend(costs.Select(cost => (cost.Key, cost.Value))))
                return false;

            userData.UserBuildingsData.StartUpgrade(building, m_utcMilliseconds());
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
            // A reusable request can remove a later rebuild. Allocate the ID for this operation only.
            var removal = NarrativeEvent.Dismantled(plot, building, m_utcMilliseconds());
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
            userData.Narrative.TryRecord(removal);
            buildingModel = building;
            userData.UserResources.InvokeUpdateResources();
            return true;
        }
    }
}

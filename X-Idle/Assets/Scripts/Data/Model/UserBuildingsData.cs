using System;
using System.Collections.Generic;
using System.Linq;
using Data.ContentLibrary.Templates;
using Data.Enum;
using Data.Restoration;

namespace Data.Model
{
    public class UserBuildingsData
    {
        internal RestorationEconomy Economy { get; set; }
        private long m_nextCompletionUtcMs = long.MaxValue;
        internal long NextCompletionUtcMs => m_nextCompletionUtcMs;
        private readonly Dictionary<string, BuildingModel> m_buildingsMap = new();
        private readonly Dictionary<BuildingType, List<BuildingModel>> m_buildingsMapByType = new();
        private readonly Dictionary<GameResourceType, List<BuildingModel>> m_buildingsMapByResourcesType = new();
        private readonly Dictionary<GameResourceType, List<BuildingModel>> m_buildingsMapByUseResourcesType = new();
        public IReadOnlyDictionary<string, BuildingModel> BuildingsMap => m_buildingsMap;


        public bool TryGetBuildingModel(string id, out BuildingModel buildingModel)
        {
            return m_buildingsMap.TryGetValue(id, out buildingModel);
        }

        public void AddStartBuildingModel(string id, BuildingModel buildingModel)
        {
            if (m_buildingsMap.TryAdd(id, buildingModel))
            {
                AddBuildingToHelpMaps(buildingModel);
            }
        }

        internal void StartUpgrade(BuildingModel building, long nowUtcMs, int? durationSeconds = null) =>
            StartWork(building, ConstructionStatus.Upgrading, nowUtcMs, durationSeconds);

        internal void StartWork(BuildingModel building, ConstructionStatus status, long nowUtcMs, int? durationSeconds)
        {
            building.StartConstruction(status, nowUtcMs, durationSeconds);
            m_nextCompletionUtcMs = Math.Min(m_nextCompletionUtcMs, building.CompletesAtUtcMs);
        }

        internal bool CompleteDue(long nowUtcMs)
        {
            if (nowUtcMs < m_nextCompletionUtcMs)
                return false;

            m_nextCompletionUtcMs = long.MaxValue;
            bool changed = false;
            foreach (var building in m_buildingsMap.Values)
            {
                if (!building.IsBusy)
                    continue;
                if (building.CompletesAtUtcMs > nowUtcMs)
                {
                    m_nextCompletionUtcMs = Math.Min(m_nextCompletionUtcMs, building.CompletesAtUtcMs);
                    continue;
                }

                if (building.IsConstructing)
                    AddProduction(building);
                building.CompleteConstruction();
                changed = true;
            }
            return changed;
        }

        public void CreateBuilding(DistrictName districtName, string id, BuildingTemplate buildingTemplate, long nowUtcMs,
            int? durationSeconds = null)
        {
            if (m_buildingsMap.TryGetValue(id, out var buildingModel))
            {
                RemoveBuildingFromHelpMaps(buildingModel);

                buildingModel.SerDistrict(districtName);
                buildingModel.SetTemplate(buildingTemplate);
                buildingModel.StartConstruction(ConstructionStatus.Building, nowUtcMs, durationSeconds);

                AddBuildingToHelpMaps(buildingModel);
            }
        }

        public void DeleteBuilding(string id, BuildingTemplate buildingTemplate)
        {
            if (m_buildingsMap.TryGetValue(id, out var buildingModel))
            {
                RemoveBuildingFromHelpMaps(buildingModel);

                buildingModel.SetTemplate(buildingTemplate);

                AddBuildingToHelpMaps(buildingModel);
            }
        }

        void AddBuildingToHelpMaps(BuildingModel buildingModel)
        {
            if (!m_buildingsMapByType.TryGetValue(buildingModel.Template.BuildingContext.BuildingType,
                    out List<BuildingModel> buildingModels))
            {
                buildingModels = new List<BuildingModel>();
                m_buildingsMapByType.Add(buildingModel.Template.BuildingContext.BuildingType, buildingModels);
            }

            buildingModels.Add(buildingModel);
            if (buildingModel.IsBusy)
                m_nextCompletionUtcMs = Math.Min(m_nextCompletionUtcMs, buildingModel.CompletesAtUtcMs);

            if (buildingModel.IsConstructing)
                return;

            AddProduction(buildingModel);
        }

        private void AddProduction(BuildingModel buildingModel)
        {
            if (buildingModel.Template.BuildingContext.BuildingProduction is { ResourcesTemplate: not null })
            {
                if (!m_buildingsMapByResourcesType.TryGetValue(
                        buildingModel.Template.BuildingContext.BuildingProduction.ResourcesTemplate.GameResourceType,
                        out List<BuildingModel> byResourceModels))
                {
                    byResourceModels = new List<BuildingModel>();
                    m_buildingsMapByResourcesType.Add(
                        buildingModel.Template.BuildingContext.BuildingProduction.ResourcesTemplate.GameResourceType,
                        byResourceModels);
                }

                byResourceModels.Add(buildingModel);
            }

            if (buildingModel.Template.BuildingContext.ResourcesUse != null)
            {
                foreach (var resourcesUseModel in buildingModel.Template.BuildingContext.ResourcesUse)
                {
                    if (resourcesUseModel?.GameResource == null)
                        continue;

                    if (!m_buildingsMapByUseResourcesType.TryGetValue(resourcesUseModel.GameResource.GameResourceType,
                            out List<BuildingModel> byUseResourceModels))
                    {
                        byUseResourceModels = new List<BuildingModel>();
                        m_buildingsMapByUseResourcesType.Add(resourcesUseModel.GameResource.GameResourceType,
                            byUseResourceModels);
                    }

                    byUseResourceModels.Add(buildingModel);
                }
            }
        }

        void RemoveBuildingFromHelpMaps(BuildingModel buildingModel)
        {
            if (m_buildingsMapByType.TryGetValue(buildingModel.Template.BuildingContext.BuildingType, out var list))
            {
                int index = list.FindIndex(e => e.Id.Equals(buildingModel.Id));
                if (index >= 0)
                {
                    list.RemoveAt(index);
                }

                if (list.Count == 0)
                    m_buildingsMapByType.Remove(buildingModel.Template.BuildingContext.BuildingType);
            }

            if (buildingModel.Template.BuildingContext.BuildingProduction is { ResourcesTemplate: not null })
            {
                if (m_buildingsMapByResourcesType.TryGetValue(
                        buildingModel.Template.BuildingContext.BuildingProduction.ResourcesTemplate.GameResourceType,
                        out list))
                {
                    int index = list.FindIndex(e => e.Id.Equals(buildingModel.Id));
                    if (index >= 0)
                    {
                        list.RemoveAt(index);
                    }

                    if (list.Count == 0)
                        m_buildingsMapByResourcesType.Remove(buildingModel.Template.BuildingContext.BuildingProduction
                            .ResourcesTemplate.GameResourceType);
                }
            }

            if (buildingModel.Template.BuildingContext.ResourcesUse != null)
            {
                foreach (var resourcesUseModel in buildingModel.Template.BuildingContext.ResourcesUse)
                {
                    if (resourcesUseModel?.GameResource == null)
                        continue;

                    if (m_buildingsMapByUseResourcesType.TryGetValue(resourcesUseModel.GameResource.GameResourceType,
                            out list))
                    {
                        int index = list.FindIndex(e => e.Id.Equals(buildingModel.Id));
                        if (index >= 0)
                        {
                            list.RemoveAt(index);
                        }

                        if (list.Count == 0)
                            m_buildingsMapByUseResourcesType.Remove(resourcesUseModel.GameResource.GameResourceType);
                    }
                }
            }
        }

        public IGrouping<BuildingType, BuildingModel>[] GetBuiltGroups(
            IReadOnlyDictionary<string, PlaceholderModel> plots)
        {
            return m_buildingsMap.Values.Where(building =>
                    !building.IsConstructing && building.Template.BuildingContext.BuildingType != BuildingType.DestroyedBuilding &&
                    plots.TryGetValue(building.Id, out var plot) && plot.Status == PlaceHolderStatus.Occupied)
                .OrderBy(building => building.DistrictOwner)
                .ThenByDescending(building => building.Level)
                .ThenBy(building => building.Id, StringComparer.Ordinal)
                .GroupBy(building => building.Template.BuildingContext.BuildingType)
                .OrderBy(group => group.Key)
                .ToArray();
        }

        public bool TryGetBuildingsByType(BuildingType type, out ICollection<BuildingModel> buildings)
        {
            if (m_buildingsMapByType.TryGetValue(type, out var list))
            {
                buildings = list;
                return true;
            }

            buildings = null;
            return false;
        }

        public bool TryGetBuildingsByResourceType(GameResourceType type, out ICollection<BuildingModel> buildings)
        {
            if (m_buildingsMapByResourcesType.TryGetValue(type, out var list))
            {
                buildings = list;
                return true;
            }

            buildings = null;
            return false;
        }


        public List<GameResourceType> GetUsingResources()
        {
            return m_buildingsMapByUseResourcesType.Keys.ToList();
        }

        public List<GameResourceType> GetProductionResources()
        {
            return m_buildingsMapByResourcesType.Keys.ToList();
        }

        public bool TryGetBuildingsByUseResourceType(GameResourceType type, out ICollection<BuildingModel> buildings)
        {
            if (m_buildingsMapByUseResourcesType.TryGetValue(type, out var list))
            {
                buildings = list;
                return true;
            }

            buildings = null;
            return false;
        }
    }
}

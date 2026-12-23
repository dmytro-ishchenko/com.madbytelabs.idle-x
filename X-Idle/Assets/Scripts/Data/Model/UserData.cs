using System;
using System.Collections.Generic;
using Data.ContentLibrary;
using Data.Enum;
using Data.Persistent;

namespace Data.Model
{
    internal class UserData
    {
        internal static UserData CreateFresh(IAssetLibrary assets)
        {
            if (!assets.TryGetBuildingTemplateByType(BuildingType.DestroyedBuilding, out var emptyPlot))
                throw new InvalidOperationException("Missing empty plot template.");

            var buildings = new List<BuildingModel>();
            var plots = new UserPlaceHolderData();
            foreach (var district in assets.Districts)
            foreach (var plot in district.SceneBuildings)
            {
                if (!assets.TryGetBuildingTemplate(plot.BuildingTemplateId, out var template))
                    throw new InvalidOperationException($"Missing building template {plot.BuildingTemplateId}.");

                var status = plot.PlaceHolderStatus;
                bool isCityHeadquarters = district.DistrictName == DistrictName.CityCore &&
                    template.BuildingContext.BuildingType == BuildingType.MainBuilding;
                if (!isCityHeadquarters)
                {
                    template = emptyPlot;
                    if (status == PlaceHolderStatus.Occupied)
                        status = PlaceHolderStatus.Unlocked;
                }

                buildings.Add(new BuildingModel(plot.Id, district.DistrictName, template, 1));
                plots.AddPlaceHolder(plot.Id, new PlaceholderModel(plot.Id, district.DistrictName,
                    template.Id, status, plot.PlaceHolderType));
            }

            return new UserData(plots, buildings);
        }

        public UserData(UserPlaceHolderData placeHolderData, List<BuildingModel> buildings)
        {
            UserPlaceHolderData = placeHolderData;

            if (buildings is { Count: > 0 })
            {
                foreach (var building in buildings)
                {
                    UserBuildingsData.AddStartBuildingModel(building.Id, building);
                }
            }
        }

        public UserData(IAssetLibrary assetLibrary, SaveModel saveModel)
        {
            Tutorial = saveModel.Tutorial;
            foreach (var resource in saveModel.Resources)
            {
                UserResources.SetGameResource(resource.ResourceType, resource.Amount);
            }

            foreach (var building in saveModel.Buildings)
            {
                assetLibrary.TryGetBuildingTemplate(building.BuildingTemplateId, out var buildingTemplate);
                UserBuildingsData.AddStartBuildingModel(building.Id,
                    new BuildingModel(building.Id, building.DistrictOwner, buildingTemplate, building.Level,
                        building.Construction, building.CompletesAtUtcMs));
            }

            foreach (var placeholder in saveModel.PlaceHolders)
            {
                var placeholderType = placeholder.PlaceHolderType;
                if (assetLibrary.TryGetDistrict(placeholder.DistrictOwner, out var district))
                {
                    var configured = district.SceneBuildings.Find(plot => plot.Id == placeholder.Id);
                    if (configured != null && placeholder.PlaceHolderStatus is PlaceHolderStatus.Locked or PlaceHolderStatus.Blocked)
                        placeholderType = configured.PlaceHolderType;
                }
                UserPlaceHolderData.AddPlaceHolder(placeholder.Id,
                    new PlaceholderModel(placeholder.Id, placeholder.DistrictOwner,
                        UserBuildingsData.BuildingsMap[placeholder.Id].Template.Id,
                        placeholder.PlaceHolderStatus, placeholderType));
            }
        }

        public TutorialSave Tutorial { get; set; }
        public UserBuildingsData UserBuildingsData { get; } = new();
        public UserResources UserResources { get; } = new();
        public UserPlaceHolderData UserPlaceHolderData { get; } = new();

        public SaveModel ToSave(long time)
        {
            List<PlaceHolderSaveModel> placeholders = new();

            foreach (var buildingContext in UserPlaceHolderData.PlaceHolderDataMap.Values)
            {
                placeholders.Add(new PlaceHolderSaveModel(buildingContext.DistrictOwner, buildingContext.Id, buildingContext.TemplateId,
                    buildingContext.PlaceHolderType,
                    buildingContext.Status));
            }


            List<BuildingSaveModel> buildings = new();

            foreach (var building in UserBuildingsData.BuildingsMap.Values)
            {
                buildings.Add(new BuildingSaveModel(building.DistrictOwner, building.Id, building.Template.Id,
                    building.Level, building.Construction, building.CompletesAtUtcMs));
            }

            List<ResourceSaveModel> resources = new();

            foreach (var resource in UserResources.Resources)
            {
                resources.Add(new ResourceSaveModel(resource.Key, resource.Value));
            }

            return new SaveModel(time, placeholders, buildings, resources, SaveModel.CurrentSchemaVersion, Tutorial);
        }
    }
}

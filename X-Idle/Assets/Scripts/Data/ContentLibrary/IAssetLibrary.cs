using System.Collections.Generic;
using Data.ContentLibrary.Templates;
using Data.ContentLibrary.Templates.GameResources;
using Data.Enum;

namespace Data.ContentLibrary
{
    public interface IAssetLibrary
    {
        IList<SceneTemplate> Districts { get; }
        IList<BuildingTemplate> Buildings { get; }

        bool TryGetDistrict(DistrictName districtName, out SceneTemplate scene);
        bool TryGetBuildingTemplate(string id, out BuildingTemplate buildingTemplate);
        bool TryGetBuildingTemplateByType(BuildingType type, out BuildingTemplate buildingTemplate);
        bool TryGetBuildingTemplateByResourceType(GameResourceType type, out BuildingTemplate buildingTemplate);
        bool TryGetGameResource(GameResourceType type, out GameResourcesTemplate gameResource);
    }
}

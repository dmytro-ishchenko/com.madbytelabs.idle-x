using Data.ContentLibrary.Templates.Context.Building;
using UnityEngine;

namespace Data.Interface
{
    public interface IBuildingTemplate : ITemplate
    {
        int ConstructionSeconds { get; }
        GameObject View { get; }
        Sprite Icon { get; }
        Sprite IconWide { get; }
        Sprite IconSmall { get; }
        BuildingContext BuildingContext { get; }
        string ShortDescription { get; }
    }
}

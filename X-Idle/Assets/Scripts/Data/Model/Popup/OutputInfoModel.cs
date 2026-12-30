using Data.Enum;
using UnityEngine;

namespace Data.Model.Popup
{
    public struct OutputInfoModel
    {
        public OutputInfoModel(GameResourceType resourceType, Sprite icon, OutputElement resource, OutputElement storage, bool showAsBonus)
        {
            ResourceType = resourceType;
            Icon = icon;
            Resource = resource;
            Storage = storage;
            ShowAsBonus = showAsBonus;
        }


        public GameResourceType ResourceType { get; }
        public Sprite Icon { get; }
        public OutputElement Resource { get; }
        public OutputElement Storage { get; }
        public bool ShowAsBonus { get; }
    }
}
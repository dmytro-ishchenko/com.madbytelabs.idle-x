using Data.Enum;
using UnityEngine;

namespace Data.Model.Popup
{
    public struct UseResourcesModel
    {
        public UseResourcesModel(GameResourceType resourceType, Sprite icon, string currentUse, string nextUse)
        {
            ResourceType = resourceType;
            Icon = icon;
            CurrentUse = currentUse;
            NextUse = nextUse;
        }

        public GameResourceType ResourceType { get; }
        public Sprite Icon { get; }
        public string CurrentUse { get; }
        public string NextUse { get; }
    }
}
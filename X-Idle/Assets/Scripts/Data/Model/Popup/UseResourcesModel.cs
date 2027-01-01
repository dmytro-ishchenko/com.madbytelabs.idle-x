using Data.Enum;
using UnityEngine;

namespace Data.Model.Popup
{
    public struct UseResourcesModel
    {
        public UseResourcesModel(GameResourceType resourceType, Sprite icon, float currentUse, float nextUse)
        {
            ResourceType = resourceType;
            Icon = icon;
            CurrentUse = currentUse;
            NextUse = nextUse;
        }

        public GameResourceType ResourceType { get; }
        public Sprite Icon { get; }
        public float CurrentUse { get; }
        public float NextUse { get; }
    }
}
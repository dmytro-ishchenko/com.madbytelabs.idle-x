using Data.Enum;
using UnityEngine;

namespace Data.Model.Popup
{
    public struct ResourceInfoContext : IPopupContext
    {
        public ResourceInfoContext(GameResourceType resourceType, Sprite resourceIcon, string resourceDescription, BuildingType producer, Sprite productionBuildingIcon, float currentProduction, float currentAmount, float storageCapacity, float currentUse)
        {
            ResourceType = resourceType;
            ResourceIcon = resourceIcon;
            ResourceDescription = resourceDescription;
            Producer = producer;
            ProductionBuildingIcon = productionBuildingIcon;
            CurrentProduction = currentProduction;
            StorageCapacity = storageCapacity;
            CurrentUse = currentUse;
            CurrentAmount = currentAmount;
        }

        public GameResourceType ResourceType { get; }
        public Sprite ResourceIcon { get; }
        public string ResourceDescription { get; }
        public BuildingType Producer { get; }
        public Sprite ProductionBuildingIcon { get; }
        public float CurrentProduction { get; }
        public float CurrentUse { get; }
        public float StorageCapacity { get; }
        public float CurrentAmount { get; }
    }
}
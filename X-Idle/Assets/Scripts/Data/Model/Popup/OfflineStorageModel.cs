using Data.Enum;
using UnityEngine;

namespace Data.Model.Popup
{
    public readonly struct OfflineStorageModel
    {
        public OfflineStorageModel(Sprite icon, GameResourceType resourceType, float amount, float capacity)
        {
            Icon = icon;
            ResourceType = resourceType;
            Amount = amount;
            Capacity = capacity;
        }

        public Sprite Icon { get; }
        public GameResourceType ResourceType { get; }
        public float Amount { get; }
        public float Capacity { get; }
    }
}

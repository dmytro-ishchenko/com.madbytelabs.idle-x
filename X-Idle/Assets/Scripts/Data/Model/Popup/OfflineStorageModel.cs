using UnityEngine;

namespace Data.Model.Popup
{
    public readonly struct OfflineStorageModel
    {
        public OfflineStorageModel(Sprite icon, string resourceName, float amount, float capacity)
        {
            Icon = icon;
            ResourceName = resourceName;
            Amount = amount;
            Capacity = capacity;
        }

        public Sprite Icon { get; }
        public string ResourceName { get; }
        public float Amount { get; }
        public float Capacity { get; }
    }
}

using Data.Enum;
using UnityEngine;

namespace Data.Model.Popup
{
    public struct ResourceRewardModel
    {
        public ResourceRewardModel(Sprite icon, GameResourceType resourceType, float amount)
        {
            Icon = icon;
            ResourceType = resourceType;
            Amount = amount;
          
        }

        public Sprite Icon { get; }
        public GameResourceType ResourceType { get; }
        public float Amount { get; }
  
    }
}
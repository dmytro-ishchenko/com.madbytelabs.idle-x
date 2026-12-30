using Data.Enum;
using UnityEngine;

namespace Data.Model.Popup
{
    public class InfoElementModel
    {
        public InfoElementModel(Sprite icon, GameResourceType resourceType, float value, bool isPositive)
        {
            Icon = icon;
            ResourceType = resourceType;
            Value = value;
            IsPositive = isPositive;
        }

        public Sprite Icon { get; }
        public GameResourceType ResourceType { get; }
        public float Value { get; }
        public bool IsPositive { get; }
    }
}
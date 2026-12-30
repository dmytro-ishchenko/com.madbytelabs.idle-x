using Data.Enum;
using UnityEngine;

namespace Data.Model.Popup
{
    public class InfoElementModel
    {
        public InfoElementModel(Sprite icon, GameResourceType resourceType, string value, bool isPositive)
        {
            Icon = icon;
            ResourceType = resourceType;
            Value = value;
            IsPositive = isPositive;
        }

        public Sprite Icon { get; }
        public GameResourceType ResourceType { get; }
        public string Value { get; }
        public bool IsPositive { get; }
    }
}
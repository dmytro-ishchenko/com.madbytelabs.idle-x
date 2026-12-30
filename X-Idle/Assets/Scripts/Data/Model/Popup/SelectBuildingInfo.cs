using System.Collections.Generic;
using UnityEngine;

namespace Data.Model.Popup
{
    public class SelectBuildingInfo : IPopupContext
    {
        public SelectBuildingInfo(Sprite icon, int level, List<InfoElementModel> effects, InfoElementModel storage, ConditionModel condition)
        {
            Level = level;
            Effects = effects;
            Storage = storage;
            Condition = condition;
            Icon = icon;
        }

        public Sprite Icon { get; }
        public int Level { get; }
        public List<InfoElementModel> Effects { get; }
        public InfoElementModel Storage { get; }
        public ConditionModel Condition { get; }
    }
}
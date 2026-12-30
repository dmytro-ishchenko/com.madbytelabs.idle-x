using System.Collections.Generic;
using Data.Events;
using UnityEngine;

namespace Data.Model.Popup
{
    public struct UpgradeBuildingContext : IPopupContext
    {
        internal UpgradeBuildingContext(string name, string description, int level, Sprite icon,
            PlaceholderModel plot, OutputInfoModel outputModel, IList<UseResourcesModel> useResourcesModels,
            RequirementsModel requirementsModel, bool canUpgrade, int durationSeconds)
        {
            Name = name;
            Description = description;
            Level = level;
            Icon = icon;
            Request = new BuildingProcessEventArgs(plot, level, requirementsModel.Resources);

            DurationSeconds = durationSeconds;
            CanUpgrade = canUpgrade;
            RequirementsModel = requirementsModel;
            OutputModel = outputModel;
            UseResourcesModels = useResourcesModels;
        }

        public string Name { get; }
        public string Description { get; }
        public int Level { get; }
        public Sprite Icon { get; }
        public BuildingProcessEventArgs Request { get; }
        public OutputInfoModel OutputModel { get; }
        public IList<UseResourcesModel> UseResourcesModels { get; }

        public RequirementsModel RequirementsModel { get; }
        public int DurationSeconds { get; }
        public bool CanUpgrade { get; }
    }
}

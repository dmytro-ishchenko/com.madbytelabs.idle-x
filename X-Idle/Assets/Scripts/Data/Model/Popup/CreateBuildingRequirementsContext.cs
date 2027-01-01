using System.Collections.Generic;
using UnityEngine;

namespace Data.Model.Popup
{
    public struct CreateBuildingRequirementsContext : IPopupContext
    {
        public CreateBuildingRequirementsContext(Sprite icon,
            List<BuildingContextModel> buildings, List<ResourceContextModel> resources,
            bool hasValidCost = true, bool meetsRequirements = true, int durationSeconds = 0)
        {
            DurationSeconds = durationSeconds;
            HasValidCost = hasValidCost;
            MeetsRequirements = meetsRequirements;
            Icon = icon;
            Buildings = buildings;
            Resources = resources;
        }

        public BuildingContextModel MissingBuilding => Buildings?.Find(item => item.Level < item.RequireLevel);
        public ResourceContextModel MissingResource => Resources?.Find(item => item.Count < item.RequireAmount);
        public bool CanBuild => HasValidCost && MeetsRequirements && MissingBuilding == null && MissingResource == null;

        public int DurationSeconds { get; }
        public bool HasValidCost { get; }
        public bool MeetsRequirements { get; }
        public Sprite Icon { get; }

        public List<BuildingContextModel> Buildings { get; }
        public List<ResourceContextModel> Resources { get; }
    }
}

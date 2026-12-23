using System.Collections.Generic;
using UnityEngine;

namespace Data.Model.Popup
{
    public struct CreateBuildingRequirementsContext : IPopupContext
    {
        public CreateBuildingRequirementsContext(string name, string description, Sprite icon,
            List<BuildingContextModel> buildings, List<ResourceContextModel> resources,
            bool hasValidCost = true, bool meetsRequirements = true, BuildingRejection rejection = default)
        {
            Rejection = rejection;
            HasValidCost = hasValidCost;
            MeetsRequirements = meetsRequirements;
            Name = name;
            Icon = icon;
            Buildings = buildings;
            Resources = resources;
            Description = description;
        }

        public BuildingRejection Rejection { get; }
        public bool HasValidCost { get; }
        public bool MeetsRequirements { get; }
        public string Name { get; }
        public string Description { get; }
        public Sprite Icon { get; }

        public List<BuildingContextModel> Buildings { get; }
        public List<ResourceContextModel> Resources { get; }
    }
}
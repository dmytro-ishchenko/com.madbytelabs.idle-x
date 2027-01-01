using System.Collections.Generic;

namespace Data.Model.Popup
{
    public class PlaceHolderRequirementsModel
    {
        public PlaceHolderRequirementsModel(IList<BuildingContextModel> buildings, IList<ResourceContextModel> resources, bool canUpgrade)
        {
            Buildings = buildings;
            Resources = resources;
            CanUpgrade = canUpgrade;
        }

        public IList<BuildingContextModel> Buildings { get; }
        public IList<ResourceContextModel> Resources { get; }
        public bool CanUpgrade { get; }
    }
}
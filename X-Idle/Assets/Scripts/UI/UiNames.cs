using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys;
using Data.Enum;

namespace UI
{
    internal static class UiNames
    {
        internal static string District(DistrictName id) => Loc.Get(id switch
        {
            DistrictName.CityCore => K.Districts.CityCore.Name,
            DistrictName.Northpoint => K.Districts.Northpoint.Name,
            DistrictName.Ironworks => K.Districts.Ironworks.Name,
            DistrictName.OldTown => K.Districts.OldTown.Name,
            DistrictName.Crossroads => K.Districts.Crossroads.Name,
            DistrictName.Westgate => K.Districts.Westgate.Name,
            DistrictName.Riverside => K.Districts.Riverside.Name,
            DistrictName.Ashfield => K.Districts.Ashfield.Name,
            _ => K.Districts.Status.Unavailable
        });

        internal static string Building(BuildingType id) => Loc.Get(id switch
        {
            BuildingType.DestroyedBuilding => K.Buildings.DestroyedBuilding.Name,
            BuildingType.MainBuilding => K.Buildings.MainBuilding.Name,
            BuildingType.Warehouse => K.Buildings.Warehouse.Name,
            BuildingType.EnergyFarm => K.Buildings.EnergyFarm.Name,
            BuildingType.Greenhouse => K.Buildings.Greenhouse.Name,
            BuildingType.ScrapYard => K.Buildings.ScrapYard.Name,
            BuildingType.Workshop => K.Buildings.Workshop.Name,
            BuildingType.RadioTower => K.Buildings.RadioTower.Name,
            BuildingType.WaterExtractor => K.Buildings.WaterExtractor.Name,
            _ => K.Common.Building
        });

        internal static string Resource(GameResourceType id) => Loc.Get(id switch
        {
            GameResourceType.Scrap => K.Resources.Scrap.Name,
            GameResourceType.Energy => K.Resources.Energy.Name,
            GameResourceType.Food => K.Resources.Food.Name,
            GameResourceType.Water => K.Resources.Water.Name,
            GameResourceType.Data => K.Resources.Data.Name,
            GameResourceType.StorageBonus => K.Common.StorageBonus,
            GameResourceType.Parts => K.Resources.Parts.Name,
            GameResourceType.ProductionBonus => K.Common.ProductionBonus,
            GameResourceType.Storage => K.Common.Storage,
            _ => K.Common.Resource
        });

        internal static string DistrictDescription(DistrictName id) => id switch
        {
            DistrictName.CityCore => Loc.Get(K.Districts.CityCore.Description),
            DistrictName.Northpoint => Loc.Get(K.Districts.Northpoint.Description),
            DistrictName.Ironworks => Loc.Get(K.Districts.Ironworks.Description),
            DistrictName.OldTown => Loc.Get(K.Districts.OldTown.Description),
            DistrictName.Crossroads => Loc.Get(K.Districts.Crossroads.Description),
            DistrictName.Westgate => Loc.Get(K.Districts.Westgate.Description),
            DistrictName.Riverside => Loc.Get(K.Districts.Riverside.Description),
            DistrictName.Ashfield => Loc.Get(K.Districts.Ashfield.Description),
            _ => string.Empty
        };

        internal static string Objective(string id) => Loc.Get(ObjectiveKeys(id).Title);

        internal static string ObjectiveDescription(string id) =>
            ObjectiveKeys(id).Description is string key ? Loc.Get(key) : string.Empty;

        internal static string RewardDescription(string id) =>
            ObjectiveKeys(id).Reward is string key ? Loc.Get(key) : string.Empty;

        private static (string Title, string Description, string Reward) ObjectiveKeys(string id) => id switch
        {
            "1" => (K.Restoration.Objective.Goal1, K.Restoration.Details.Goal1.Description, K.Restoration.Details.Goal1.Reward),
            "2" => (K.Restoration.Objective.Goal2, K.Restoration.Details.Goal2.Description, K.Restoration.Details.Goal2.Reward),
            "3" => (K.Restoration.Objective.Goal3, K.Restoration.Details.Goal3.Description, K.Restoration.Details.Goal3.Reward),
            "4" => (K.Restoration.Objective.Goal4, K.Restoration.Details.Goal4.Description, K.Restoration.Details.Goal4.Reward),
            "5" => (K.Restoration.Objective.Goal5, K.Restoration.Details.Goal5.Description, K.Restoration.Details.Goal5.Reward),
            "6" => (K.Restoration.Objective.Goal6, K.Restoration.Details.Goal6.Description, K.Restoration.Details.Goal6.Reward),
            "7" => (K.Restoration.Objective.Goal7, K.Restoration.Details.Goal7.Description, K.Restoration.Details.Goal7.Reward),
            "8" => (K.Restoration.Objective.Goal8, K.Restoration.Details.Goal8.Description, K.Restoration.Details.Goal8.Reward),
            "9" => (K.Restoration.Objective.Goal9, K.Restoration.Details.Goal9.Description, K.Restoration.Details.Goal9.Reward),
            "10" => (K.Restoration.Objective.Goal10, K.Restoration.Details.Goal10.Description, K.Restoration.Details.Goal10.Reward),
            _ => (K.Restoration.Protocol.Title, null, null)
        };

        internal static string ResourceDescription(GameResourceType id) => id switch
        {
            GameResourceType.Scrap => Loc.Get(K.Resources.Scrap.Description),
            GameResourceType.Energy => Loc.Get(K.Resources.Energy.Description),
            GameResourceType.Food => Loc.Get(K.Resources.Food.Description),
            GameResourceType.Water => Loc.Get(K.Resources.Water.Description),
            GameResourceType.Data => Loc.Get(K.Resources.Data.Description),
            GameResourceType.Parts => Loc.Get(K.Resources.Parts.Description),
            _ => string.Empty
        };

        internal static string BuildingDescription(BuildingType id) => id switch
        {
            BuildingType.MainBuilding => Loc.Get(K.Buildings.MainBuilding.Description),
            BuildingType.Warehouse => Loc.Get(K.Buildings.Warehouse.Description),
            BuildingType.EnergyFarm => Loc.Get(K.Buildings.EnergyFarm.Description),
            BuildingType.Greenhouse => Loc.Get(K.Buildings.Greenhouse.Description),
            BuildingType.ScrapYard => Loc.Get(K.Buildings.ScrapYard.Description),
            BuildingType.Workshop => Loc.Get(K.Buildings.Workshop.Description),
            BuildingType.RadioTower => Loc.Get(K.Buildings.RadioTower.Description),
            BuildingType.WaterExtractor => Loc.Get(K.Buildings.WaterExtractor.Description),
            _ => string.Empty
        };

        internal static string ShortDescription(BuildingType id) => id switch
        {
            BuildingType.Warehouse => Loc.Get(K.Buildings.Warehouse.ShortDescription),
            BuildingType.EnergyFarm => Loc.Get(K.Buildings.EnergyFarm.ShortDescription),
            BuildingType.Greenhouse => Loc.Get(K.Buildings.Greenhouse.ShortDescription),
            BuildingType.ScrapYard => Loc.Get(K.Buildings.ScrapYard.ShortDescription),
            BuildingType.Workshop => Loc.Get(K.Buildings.Workshop.ShortDescription),
            BuildingType.RadioTower => Loc.Get(K.Buildings.RadioTower.ShortDescription),
            BuildingType.WaterExtractor => Loc.Get(K.Buildings.WaterExtractor.ShortDescription),
            _ => string.Empty
        };
    }
}

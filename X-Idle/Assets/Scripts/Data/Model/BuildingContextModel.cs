using Data.Enum;

namespace Data.Model
{
    public class BuildingContextModel
    {
        public BuildingContextModel(BuildingType buildingType, int level, int requireLevel)
        {
            BuildingType = buildingType;
            Level = level;
            RequireLevel = requireLevel;
        }

        public BuildingType BuildingType { get; }
        public int Level { get; }
        public int RequireLevel { get; }
    }
}
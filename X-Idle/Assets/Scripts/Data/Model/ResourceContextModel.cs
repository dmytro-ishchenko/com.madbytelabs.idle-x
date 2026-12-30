using Data.Enum;

namespace Data.Model
{
    public class ResourceContextModel
    {
        public ResourceContextModel(GameResourceType resourceType, float count, float requireAmount)
        {
            Count = count;
            RequireAmount = requireAmount;
            ResourceType = resourceType;
        }

        public GameResourceType ResourceType { get; }

        public float Count { get; }

        public float RequireAmount { get; }
    }
}
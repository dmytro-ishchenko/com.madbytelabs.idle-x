using System.Collections.Generic;
using Data.Enum;

namespace Data.Model
{
    public enum BuildingRejectionReason
    {
        None,
        InvalidRequest,
        UnknownTemplate,
        PlotMissing,
        WrongDistrict,
        PlotBlocked,
        PlotLocked,
        PlotOccupied,
        PlotUnavailable,
        PlotNotOccupied,
        BuildingMissing,
        PlotStateMismatch,
        ForbiddenBuildingType,
        DuplicateNotAllowed,
        BuildingLimitReached,
        InvalidRequirement,
        RequiredBuildingLevel,
        ConstructionInProgress,
        UpgradeInProgress,
        InvalidLevel,
        MaximumLevel,
        StaleTemplate,
        StaleLevel,
        StaleOccupancy,
        InvalidCost,
        InsufficientResources
    }

    public readonly struct BuildingRejection
    {
        internal BuildingRejection(BuildingRejectionReason reason, BuildingType? building = null,
            BuildingType? requiredBuilding = null, int missingLevels = 0,
            IReadOnlyList<(GameResourceType Type, float Amount)> missingResources = null)
        {
            Reason = reason;
            Building = building;
            RequiredBuilding = requiredBuilding;
            MissingLevels = missingLevels;
            MissingResources = missingResources;
        }

        public BuildingRejectionReason Reason { get; }
        public BuildingType? Building { get; }
        public BuildingType? RequiredBuilding { get; }
        public int MissingLevels { get; }
        public IReadOnlyList<(GameResourceType Type, float Amount)> MissingResources { get; }
        public bool IsRejected => Reason != BuildingRejectionReason.None;
    }
}

using Common.Pattern.BobbleEvent;
using Data.Enum;
using Data.Model;

namespace Data.Events
{
    public class BuildingProcessEventArgs : IEventArgs
    {
        public BuildingProcessEventArgs(string buildingId, string templateId, BuildingActionType buildingRequestType)
        {
            BuildingId = buildingId;
            TemplateId = templateId;
            BuildingActionType = buildingRequestType;
        }

        // Occupancy is replaced on demolition and construction, even for the same template and level.
        internal BuildingProcessEventArgs(PlaceholderModel plot, int expectedLevel)
            : this(plot.Id, plot.TemplateId, BuildingActionType.UpgradeBuildingRequest)
        {
            ExpectedPlot = plot;
            ExpectedLevel = expectedLevel;
        }

        internal PlaceholderModel ExpectedPlot { get; }
        public int? ExpectedLevel { get; }
        public string BuildingId { get; }
        public string TemplateId { get; }
        public BuildingActionType BuildingActionType { get; }
    }
}
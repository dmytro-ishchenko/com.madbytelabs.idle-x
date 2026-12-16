using Common.Pattern.BobbleEvent;
using Data.Enum;

namespace Data.Events
{
    public class BuildingProcessEventArgs : IEventArgs
    {
        public BuildingProcessEventArgs(string buildingId, string templateId, BuildingActionType buildingRequestType, int? expectedLevel = null)
        {
            BuildingId = buildingId;
            TemplateId = templateId;
            BuildingActionType = buildingRequestType;
            ExpectedLevel = expectedLevel;
        }

        public int? ExpectedLevel { get; }
        public string BuildingId { get; }
        public string TemplateId { get; }
        public BuildingActionType BuildingActionType { get; }
    }
}
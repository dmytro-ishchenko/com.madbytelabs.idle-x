using System.Collections.Generic;
using System.Linq;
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

        private readonly ResourceContextModel[] m_reviewedCosts;

        internal BuildingProcessEventArgs(PlaceholderModel plot, int expectedLevel,
            IList<ResourceContextModel> reviewedCosts = null)
            : this(plot.Id, plot.TemplateId, BuildingActionType.UpgradeBuildingRequest)
        {
            ExpectedPlot = plot;
            ExpectedLevel = expectedLevel;
            m_reviewedCosts = reviewedCosts?.ToArray();
        }

        // Direct commands have no open review. Popup requests must still match the displayed prices.
        internal bool HasReview => m_reviewedCosts != null;

        internal bool MatchesReview(IReadOnlyDictionary<GameResourceType, float> prices)
        {
            if (prices.Count != m_reviewedCosts.Length) return false;
            foreach (var line in m_reviewedCosts)
                if (!prices.TryGetValue(line.ResourceType, out float price) || price != line.RequireAmount)
                    return false;
            return true;
        }

        // Occupancy is replaced on demolition and construction, even for the same template and level.
        internal PlaceholderModel ExpectedPlot { get; }
        public int? ExpectedLevel { get; }
        public string BuildingId { get; }
        public string TemplateId { get; }
        public BuildingActionType BuildingActionType { get; }
    }
}

using System.Collections.Generic;

namespace Data.Model.Popup
{
    public class OfflineReward : IPopupContext
    {
        public OfflineReward(long time, List<ResourceRewardModel> resourceRewardModels, List<OfflineStorageModel> storage,
            IReadOnlyList<ConstructionJob> completedJobs, IReadOnlyCollection<string> changedPlots,
            IReadOnlyList<ConstructionJob> startedJobs)
        {
            Time = time;
            ResourceRewardModels = resourceRewardModels;
            Storage = storage;
            CompletedJobs = completedJobs;
            StartedJobs = startedJobs;
            ChangedPlots = changedPlots;
        }

        private readonly List<string> m_objectives = new();
        public IReadOnlyList<string> CompletedObjectives => m_objectives;
        internal void AddObjective(string objectiveId) => m_objectives.Add(objectiveId);

        public IReadOnlyList<ConstructionJob> StartedJobs { get; }
        public IReadOnlyList<ConstructionJob> CompletedJobs { get; }
        public IReadOnlyCollection<string> ChangedPlots { get; }
        public long Time { get; }
        public List<ResourceRewardModel> ResourceRewardModels { get; }
        public List<OfflineStorageModel> Storage { get; }
    }
}

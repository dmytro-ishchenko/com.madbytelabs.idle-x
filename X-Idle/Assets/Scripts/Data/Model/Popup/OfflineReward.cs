using System.Collections.Generic;

namespace Data.Model.Popup
{
    public class OfflineReward : IPopupContext
    {
        public OfflineReward(long time, List<ResourceRewardModel> resourceRewardModels, List<OfflineStorageModel> storage)
        {
            Time = time;
            ResourceRewardModels = resourceRewardModels;
            Storage = storage;
        }

        public long Time { get; }
        public List<ResourceRewardModel> ResourceRewardModels { get; }
        public List<OfflineStorageModel> Storage { get; }
    }
}

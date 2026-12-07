using System.Collections.Generic;

namespace Data.Model.Popup
{
    public class OfflineReward : IPopupContext
    {
        public OfflineReward(long time, List<ResourceRewardModel> resourceRewardModels, List<StorageReachLimitModel> resourcesReachLimit)
        {
            Time = time;
            ResourceRewardModels = resourceRewardModels;
            ResourcesReachLimit = resourcesReachLimit;
        }

        public long Time { get; }
        public List<ResourceRewardModel> ResourceRewardModels { get; }
        public List<StorageReachLimitModel> ResourcesReachLimit { get; }
    }
}

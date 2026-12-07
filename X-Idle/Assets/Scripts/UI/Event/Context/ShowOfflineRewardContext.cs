using Data.Model.Popup;
using UI.Enum;

namespace UI.Event.Context
{
    internal struct ShowOfflineRewardContext : IShowPopupContext
    {
        public ShowOfflineRewardContext(PopupType popupType, OfflineReward offlineReward)
        {
            PopupType = popupType;
            OfflineReward = offlineReward;
        }

        public PopupType PopupType { get; }
        public OfflineReward OfflineReward { get; }
    }
}

using System.Collections.Generic;
using Common.Pattern.BobbleEvent;
using Data;
using Data.Model;
using UI.Popup;
using UnityEngine;

namespace UI.Controller
{
    internal interface IGameUIController : IMonoNode
    {
        PopupManager PopupManager { get; }
        void SetMapMode(RectTransform mapDivider);
        void UpdateUserInfo(UserResources resources);
        void InitPlaceHoldersView(IReadOnlyDictionary<string, PlaceholderModel> userPlaceHolderData, IApplicationData data);
        void UpdatePlaceHoldersView(PlaceholderModel model);

        void Pause();
        void ShowUserInfo();
        void HideUserInfo();
    }
}

using System.Collections.Generic;
using Common.Pattern.BobbleEvent;
using Data;
using Data.Model;
using Data.Enum;
using UI.Popup;
using UnityEngine;

namespace UI.Controller
{
    internal interface IGameUIController : IMonoNode
    {
        PopupManager PopupManager { get; }
        void BindTutorial(IApplicationData data, DistrictName? district, Transform cityTarget);
        void SetMapMode(RectTransform mapDivider);
        void UpdateUserInfo(UserResources resources);
        void InitPlaceHoldersView(IReadOnlyDictionary<string, PlaceholderModel> userPlaceHolderData, IApplicationData data,
            System.Action openQueue);
        void UpdatePlaceHoldersView(PlaceholderModel model);

        void Pause();
        void ShowUserInfo();
        void HideUserInfo();
    }
}

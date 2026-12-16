using System;
using AYellowpaper.SerializedCollections;
using Common.Pattern.BobbleEvent;
using Data;
using Data.Enum;
using Data.Events;
using Data.Model.Popup;
using UI.Controller;
using UI.Enum;
using UI.Event.Context;
using UnityEngine;

namespace UI.Popup
{
    internal class PopupManager : MonoBehaviour, IMonoNode
    {
        [SerializeField] private SerializedDictionary<PopupType, BasePopup> m_popupMap;
        private BasePopup m_openedPopup;
        private MenuController m_menuController;
        public Node Node { get; } = new();

        private void Awake()
        {
            foreach (var popup in m_popupMap.Values)
            {
                Node.AddChild(popup.Node);
            }
        }

        public void SelectPlaceHolder(SelectPlaceHolderEventArgs args, IApplicationData applicationData)
        {
            switch (args.PlaceHolderStatus)
            {
                case PlaceHolderStatus.Unlocked:
                    ShowPopup(new ShowCreateBuildingContext(PopupType.CreateBuilding,
                        new CreateBuildingContext(args.PlaceHolderId, applicationData.GetAvailableBuilding(),
                            applicationData)));
                    break;
                case PlaceHolderStatus.Locked:
                    ShowPopup(new ShowPlaceHolderContext(PopupType.LockedPlaceHolder,
                        new PlaceHolderContext(args.PlaceHolderId,
                            applicationData.GetPlaceHolderRequirements(args.PlaceHolderId))));
                    break;
                case PlaceHolderStatus.Blocked:
                    ShowPopup(new ShowPlaceHolderContext(PopupType.BlockedPlaceHolder,
                        new PlaceHolderContext(args.PlaceHolderId,
                            applicationData.GetPlaceHolderRequirements(args.PlaceHolderId))));
                    break;
            }
        }

        public void ShowPopup(IShowPopupContext args)
        {
            if (!m_popupMap.TryGetValue(args.PopupType, out BasePopup popup))
                return;

            CloseAllPopups();
            m_openedPopup = popup;
            popup.OnCloseRequest += OnClosePopupRequestHandler;
            popup.Show(args);
            m_menuController.HideMenu();
        }

        private void OnClosePopupRequestHandler()
        {
            if (m_openedPopup == null)
                return;

            m_openedPopup.OnCloseRequest -= OnClosePopupRequestHandler;
            m_openedPopup.Close();
        }

        public void ShowCurtains()
        {
            ShowPopup(new ShowCurtainsContext(PopupType.Curtains));
            m_menuController.HideMenu();
        }

        public void ShowCurtainImmediately(float time, Action<CurtainsState> onStateChanged)
        {
            ShowPopup(new ShowCurtainsContext(PopupType.Curtains, time, true, onStateChanged));
            m_menuController.HideMenu();
        }

        public void ShowCurtainsOnTime(float time, Action<CurtainsState> onStateChanged)
        {
            ShowPopup(new ShowCurtainsContext(PopupType.Curtains, time, false, onStateChanged));
            m_menuController.HideMenu();
        }

        public void CloseAllPopups()
        {
            if (m_openedPopup == null)
                return;

            m_openedPopup.OnCloseRequest -= OnClosePopupRequestHandler;
            m_openedPopup.CloseImmediately();
            m_openedPopup = null;
        }

        public void Bind(MenuController menuController)
        {
            m_menuController = menuController;
        }
    }
}

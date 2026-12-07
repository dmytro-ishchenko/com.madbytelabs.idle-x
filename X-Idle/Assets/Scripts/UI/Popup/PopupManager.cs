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
            if (m_popupMap.TryGetValue(args.PopupType, out BasePopup popup))
            {
                if (m_openedPopup != null && m_openedPopup.IsActive)
                {
                    m_openedPopup.Close(() =>
                    {
                        m_openedPopup = popup;
                        m_openedPopup.Show(args);
                    });
                }
                else
                {
                    m_openedPopup = popup;
                    m_openedPopup.Show(args);
                }

                m_openedPopup.OnCloseRequest += OnClosePopupRequestHandler;
            }

            m_menuController.HideMenu();
        }

        private void OnClosePopupRequestHandler()
        {
            if (m_openedPopup != null)
            {
                m_openedPopup.OnCloseRequest -= OnClosePopupRequestHandler;
                m_openedPopup.Close(() => { m_openedPopup = null; });
            }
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
            if (m_openedPopup != null && m_openedPopup.IsActive)
            {
                m_openedPopup.CloseImmediately();
                m_openedPopup = null;
            }
        }

        public void Bind(MenuController menuController)
        {
            m_menuController = menuController;
        }
    }
}

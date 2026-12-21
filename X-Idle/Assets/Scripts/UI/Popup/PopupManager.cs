using System;
using System.Threading.Tasks;
using AYellowpaper.SerializedCollections;
using Common.Pattern.BobbleEvent;
using Data;
using Data.Enum;
using Data.Events;
using Data.Model.Popup;
using UI.Controller;
using UI.Popup.Curtains;
using UI.Enum;
using UI.Event.Context;
using UnityEngine;

namespace UI.Popup
{
    internal class PopupManager : MonoBehaviour, IMonoNode
    {
        [SerializeField] private SerializedDictionary<PopupType, BasePopup> m_popupMap;
        private BasePopup m_openedPopup;
        public bool IsPopupOpen => m_openedPopup != null && m_openedPopup.IsActive;
        internal bool IsShowing(PopupType type) =>
            IsPopupOpen && m_popupMap.TryGetValue(type, out var popup) && m_openedPopup == popup;

        private MenuController m_menuController;
        private TaskCompletionSource<bool> m_navigationCoverage;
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
                case PlaceHolderStatus.Blocked:
                    ShowPopup(new ShowPlaceHolderContext(PopupType.LockedPlaceHolder,
                        new PlaceHolderContext(args.PlaceHolderId,
                            applicationData.GetPlaceHolderRequirements(args.PlaceHolderId)),
                        args.PlaceHolderStatus == PlaceHolderStatus.Blocked ||
                        applicationData.UserPlaceHolderData[args.PlaceHolderId].DistrictOwner == DistrictName.CityCore));
                    break;
            }
        }

        public void ShowPopup(IShowPopupContext args, Action complete = null)
        {
            if (args is ShowBuildingListContext && !m_popupMap.ContainsKey(args.PopupType))
            {
                var reference = m_popupMap[PopupType.CityInfo];
                Info.BuildingListPopup list = args.PopupType == PopupType.Buildings
                    ? Info.BuildingListPopup.Create<Info.BuildingsPopup>(reference)
                    : Info.BuildingListPopup.Create<Info.ResourceBalancePopup>(reference);
                Node.AddChild(list.Node);
                m_popupMap.Add(args.PopupType, list);
            }
            if (!m_popupMap.TryGetValue(args.PopupType, out BasePopup popup))
                return;

            CloseAllPopups();
            m_openedPopup = popup;
            popup.OnCloseRequest += OnClosePopupRequestHandler;
            popup.Show(args, complete);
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

        public void ShowResetCurtain(float time, Action<CurtainsState> onStateChanged)
        {
            ShowPopup(new ShowCurtainsContext(PopupType.Curtains, time, false, onStateChanged, "Resetting progress…"));
            m_menuController.HideMenu();
        }

        public Task<bool> ShowNavigationCurtain(DistrictName? district)
        {
            var coverage = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            string message = district switch
            {
                DistrictName.CityCore => "Entering City Core…",
                null => "Loading city…",
                _ => $"Entering {district}…"
            };
            ShowPopup(new ShowCurtainsContext(PopupType.Curtains, 0, false, state =>
            {
                if (state == CurtainsState.Showing)
                    coverage.TrySetResult(true);
            }, message, holdForNavigation: true));
            m_navigationCoverage = coverage;
            return coverage.Task;
        }

        public void FinishNavigationCurtain()
        {
            if (m_navigationCoverage != null && m_openedPopup is CurtainsPopup curtain)
                curtain.FinishNavigationTransition();
            m_navigationCoverage = null;
        }

        public void CloseAllPopups()
        {
            m_navigationCoverage?.TrySetResult(false);
            m_navigationCoverage = null;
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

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
using UI.Popup.Offline;
using UI.Enum;
using UI.Event.Context;
using Sound;
using UnityEngine;

namespace UI.Popup
{
    internal class PopupManager : MonoBehaviour, IMonoNode
    {
        [SerializeField] private SerializedDictionary<PopupType, BasePopup> m_popupMap;
        private BasePopup m_openedPopup;
        private OfflineRewardPopup m_pendingReport;
        internal BasePopup ActivePopup => IsPopupOpen ? m_openedPopup : null;
        public bool IsPopupOpen => m_openedPopup != null && m_openedPopup.IsActive;
        internal bool IsShowing(PopupType type) =>
            IsPopupOpen && m_popupMap.TryGetValue(type, out var popup) && m_openedPopup == popup;

        private MenuController m_menuController;
        private TaskCompletionSource<bool> m_navigationCoverage;
        public Node Node { get; } = new();

        internal Info.RestorationPopup Restoration { get; private set; }
        internal Info.JournalPopup Journal { get; private set; }

        private void Awake()
        {
            var curtains = m_popupMap[PopupType.Curtains].transform;
            var queue = Instantiate(Config.UIConfig.Instance.WorkQueue, curtains.parent);
            queue.transform.SetSiblingIndex(curtains.GetSiblingIndex());
            m_popupMap.Add(PopupType.WorkQueue, queue);
            Journal = BasePopup.CreatePanel<Info.JournalPopup>(curtains, "Journal", 1410);
            // The curtains live on the full canvas. Keep the checklist under the safe-area manager.
            Restoration = BasePopup.CreatePanel<Info.RestorationPopup>(m_popupMap[PopupType.OfflineReward].transform,
                "Restoration", 1510);
            m_popupMap.Add(PopupType.Restoration, Restoration);
            m_popupMap.Add(PopupType.Journal, Journal);

            foreach (var popup in m_popupMap.Values)
            {
                Node.AddChild(popup.Node);
            }
        }

        internal void SetBackgroundAnchors(Vector2 min, Vector2 max)
        {
            foreach (var popup in m_popupMap.Values)
            {
                if (popup.transform.Find("Background") is not RectTransform background)
                    continue;

                background.anchorMin = min;
                background.anchorMax = max;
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
                        applicationData.UserPlaceHolderData[args.PlaceHolderId].HasRubble));
                    break;
            }
        }

        public void ShowPopup(IShowPopupContext args, Action complete = null)
        {
            if (!m_popupMap.TryGetValue(args.PopupType, out BasePopup popup))
                return;

            ClosePopups(args.PopupType == PopupType.Curtains);
            m_openedPopup = popup;
            popup.OnCloseRequest += OnClosePopupRequestHandler;
            popup.Show(args, complete);
            if (args.PopupType != PopupType.Curtains)
                SoundSystem.Instance.PlaySoundEffect(SoundType.Open);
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

        public void RevealCity(float loadingTime, OfflineReward reward)
        {
            if (reward == null || !m_popupMap.TryGetValue(PopupType.OfflineReward, out var popup) ||
                popup is not OfflineRewardPopup report)
            {
                ShowPopup(new ShowCurtainsContext(PopupType.Curtains, loadingTime, true, null));
                return;
            }

            // The curtain owns input while the report is laid out on the layer below it.
            ShowPopup(new ShowCurtainsContext(PopupType.Curtains, loadingTime, true, null, revealTime: 0.7f),
                ActivateOfflineReport);
            m_pendingReport = report;
            report.PrepareBehindCurtains(reward);
        }

        private void ActivateOfflineReport()
        {
            var report = m_pendingReport;
            m_pendingReport = null;
            m_openedPopup.OnCloseRequest -= OnClosePopupRequestHandler;
            m_openedPopup = report;
            report.OnCloseRequest += OnClosePopupRequestHandler;
            report.Activate();
            SoundSystem.Instance.PlaySoundEffect(SoundType.Reward);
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

        public void CloseAllPopups() => ClosePopups(false);

        private void ClosePopups(bool replacingCurtains)
        {
            // Interrupted transitions can be dismissed without a reveal animation.
            if (!replacingCurtains && m_openedPopup is CurtainsPopup)
                SoundSystem.Instance.SetCurtainOpenness(1f);

            m_navigationCoverage?.TrySetResult(false);
            m_navigationCoverage = null;
            if (m_pendingReport != null)
            {
                m_pendingReport.CloseImmediately();
                m_pendingReport = null;
            }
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

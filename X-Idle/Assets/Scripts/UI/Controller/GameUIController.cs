using System.Collections.Generic;
using Common.Pattern.BobbleEvent;
using Data.Model;
using UI.Popup;
using UnityEngine;

namespace UI.Controller
{
    internal class GameUIController : MonoBehaviour, IGameUIController
    {
        [SerializeField] private PopupManager m_popupManager;
        [SerializeField] private ResourcesViewController m_resourcesViewController;
        [SerializeField] private PlaceholderViewController m_placeholderView;
        [SerializeField] private MenuController m_menuController;
        [SerializeField] private RectTransform m_safeArea;
        [SerializeField] private RectTransform m_headerBackground;
        [SerializeField] private RectTransform m_topDivider;
        private RectTransform m_mapDivider;
        private Rect m_lastSafeArea;
        private Vector2Int m_lastScreenSize;
        public Node Node { get; } = new();

        public PopupManager PopupManager => m_popupManager;

        public void SetMapMode(RectTransform mapDivider)
        {
            m_mapDivider = mapDivider;
            var mapActive = m_mapDivider != null;
            m_headerBackground.gameObject.SetActive(!mapActive);
            m_topDivider.gameObject.SetActive(!mapActive);
            m_menuController.SetMapMode(mapActive);
            if (!mapActive)
                m_menuController.RestoreToggleLayout();
        }

        private void OnEnable() => Canvas.preWillRenderCanvases += PositionMapMenu;

        private void OnDisable() => Canvas.preWillRenderCanvases -= PositionMapMenu;

        private void PositionMapMenu()
        {
            if (m_mapDivider != null)
                m_menuController.PositionToggleBelow(m_mapDivider);
        }

        private void Awake()
        {

            Node.AddChild(m_popupManager.Node);
            Node.AddChild(m_placeholderView.Node);
            Node.AddChild(m_resourcesViewController.Node);
            Node.AddChild(m_menuController.Node);

            m_popupManager.Bind(m_menuController);
            ApplySafeArea();
        }

        private void Update() => ApplySafeArea();

        private void ApplySafeArea()
        {
            var safeArea = Screen.safeArea;
            var screenSize = new Vector2Int(Screen.width, Screen.height);
            if (screenSize.x <= 0 || screenSize.y <= 0 ||
                (safeArea == m_lastSafeArea && screenSize == m_lastScreenSize))
                return;

            m_safeArea.anchorMin = new Vector2(safeArea.xMin / screenSize.x, safeArea.yMin / screenSize.y);
            m_safeArea.anchorMax = new Vector2(safeArea.xMax / screenSize.x, safeArea.yMax / screenSize.y);
            m_lastSafeArea = safeArea;
            m_lastScreenSize = screenSize;
        }

        public void UpdateUserInfo(UserResources resources) =>
            this.m_resourcesViewController.UpdateUserResources(resources);

        public void InitPlaceHoldersView(IReadOnlyDictionary<string, PlaceholderModel> userPlaceHolderData) =>
            m_placeholderView.InitPlaceHoldersView(userPlaceHolderData);

        public void UpdatePlaceHoldersView(PlaceholderModel model) => m_placeholderView.UpdatePlaceHoldersView(model);

        public void Pause()
        {
            m_placeholderView.Pause();
            m_popupManager.CloseAllPopups();
            m_menuController.HideMenu();
        }

        public void ShowUserInfo()
        {
            m_resourcesViewController.gameObject.SetActive(true);
        }

        public void HideUserInfo()
        {
            m_resourcesViewController.gameObject.SetActive(false);
        }
    }
}

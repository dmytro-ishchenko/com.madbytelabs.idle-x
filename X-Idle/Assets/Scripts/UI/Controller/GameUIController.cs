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
        public Node Node { get; } = new();

        public PopupManager PopupManager => m_popupManager;

        private void Awake()
        {

            Node.AddChild(m_popupManager.Node);
            Node.AddChild(m_placeholderView.Node);
            Node.AddChild(m_resourcesViewController.Node);
            Node.AddChild(m_menuController.Node);

            m_popupManager.Bind(m_menuController);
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

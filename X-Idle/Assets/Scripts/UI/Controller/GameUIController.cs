using System.Collections.Generic;
using Common.Pattern.BobbleEvent;
using Data.Model;
using UI.Enum;
using UI.Popup;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Controller
{
    internal class GameUIController : MonoBehaviour, IGameUIController
    {
        [SerializeField] private PopupManager m_popupManager;
        [SerializeField] private ResourcesViewController resources;
        [SerializeField] private PlaceholderViewController m_placeholderView;
        [SerializeField] private Button m_settingsButton;
        public Node Node { get; private set; }

        public PopupManager PopupManager => m_popupManager;

        private void Awake()
        {
            Node = new();
            Node.AddChild(m_popupManager.Node);
            Node.AddChild(m_placeholderView.Node);
            Node.AddChild(resources.Node);
            m_settingsButton.onClick.AddListener(() => { m_popupManager.ShowPopup(PopupType.Settings); });
        }

        public void UpdateUserInfo(UserResources resources) => this.resources.UpdateUserResources(resources);

        public void InitPlaceHoldersView(IReadOnlyDictionary<string, PlaceholderModel> userPlaceHolderData) =>
            m_placeholderView.InitPlaceHoldersView(userPlaceHolderData);

        public void UpdatePlaceHoldersView(PlaceholderModel model) => m_placeholderView.UpdatePlaceHoldersView(model);

        public void Pause()
        {
            m_placeholderView.Pause();
            m_popupManager.CloseAllPopups();
        }
    }
}

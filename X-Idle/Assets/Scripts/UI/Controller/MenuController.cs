using Common.Pattern.BobbleEvent;
using UnityEngine;
using UnityEngine.UI;
using Node = Common.Pattern.BobbleEvent.Node;

namespace UI.Controller
{
    internal class MenuController : MonoBehaviour, IMonoNode
    {
        [SerializeField] private Toggle m_menuToggle;
        [SerializeField] private GameObject m_menu;
        [SerializeField] private Button m_closeButton;
        [SerializeField] private MenuElementController[] m_menuElements;
        public Node Node { get; } = new();

        private void Awake()
        {
            foreach (var element in m_menuElements)
            {
                Node.AddChild(element.Node);
            }
            m_menuToggle.onValueChanged.AddListener((value) => { m_menu.SetActive(value); });
            m_closeButton.onClick.AddListener(HideMenu);
        }

        private void OnDestroy()
        {
            m_menuToggle.onValueChanged.RemoveAllListeners();
            m_closeButton.onClick.RemoveAllListeners();
        }

        public void HideMenu()
        {
            m_menuToggle.isOn = false;
        }
    }
}

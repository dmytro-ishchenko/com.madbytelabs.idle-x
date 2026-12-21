using Common.Pattern.BobbleEvent;
using UI.Enum;
using UI.Event;
using UI.Event.Context;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Controller
{
    public class MenuElementController : MonoBehaviour, IMonoNode
    {
        [SerializeField] private MenuElement m_menuElement;
        [SerializeField] private Button m_elementButton;
        [SerializeField] private Image m_itemIcon;
        [SerializeField] private Sprite m_balanceIcon;

        public Node Node { get; } = new();
        internal bool IsCityMap => m_menuElement == MenuElement.CityOverview;

        internal bool IsCityInfo => m_menuElement == MenuElement.CityInfo;

        internal MenuElementController CreateBalanceItem()
        {
            var item = Instantiate(this, transform.parent);
            item.name = "Resource Balance";
            item.m_menuElement = MenuElement.ResourceBalance;
            item.m_itemIcon.sprite = m_balanceIcon;
            var label = item.GetComponentInChildren<TMPro.TMP_Text>(true);
            label.text = "Balance";
            return item;
        }

        private void Awake()
        {
            m_elementButton.onClick.AddListener(() =>
            {
                switch (m_menuElement)
                {
                    case MenuElement.CityOverview:
                        Node.TriggerEvent(new OpenMapEventArgs());
                        break;
                    case MenuElement.CityInfo:
                        Node.TriggerEvent(new OpenCityInfoEventArgs());
                        break;
                    case MenuElement.ResourceBalance:
                        Node.TriggerEvent(new OpenBalanceEventArgs());
                        break;
                    case MenuElement.Settings:
                        Node.TriggerEvent(new ShowPopupEventArgs(new ShowEmptyContext(PopupType.Settings)));
                        break;
                }
            });
        }

        private void OnDestroy()
        {
            m_elementButton.onClick.RemoveAllListeners();
        }
    }
}

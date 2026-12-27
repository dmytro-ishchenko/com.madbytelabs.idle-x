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
        [SerializeField] private Sprite m_buildingsIcon;

        public Node Node { get; } = new();
        internal MenuElement Type => m_menuElement;
        internal Transform Target => m_elementButton.transform;
        internal Sprite Icon => m_itemIcon ? m_itemIcon.sprite : null;
        internal bool IsCityMap => m_menuElement == MenuElement.CityOverview;

        internal bool IsCityInfo => m_menuElement == MenuElement.CityInfo;

        internal MenuElementController CreateBalanceItem() =>
            CreateItem(MenuElement.ResourceBalance, "Balance", m_balanceIcon);

        internal MenuElementController CreateBuildingsItem() =>
            CreateItem(MenuElement.Buildings, "Buildings", m_buildingsIcon);

        private MenuElementController CreateItem(MenuElement type, string title, Sprite icon)
        {
            var item = Instantiate(this, transform.parent);
            item.name = title;
            item.m_menuElement = type;
            item.m_itemIcon.sprite = icon;
            var label = item.GetComponentInChildren<TMPro.TMP_Text>(true);
            label.text = title;
            return item;
        }

        private void Awake()
        {
            m_elementButton.onClick.AddWithSound(() =>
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
                    case MenuElement.Buildings:
                        Node.TriggerEvent(new OpenBuildingsEventArgs());
                        break;
                    case MenuElement.Settings:
                        Node.TriggerEvent(new ShowPopupEventArgs(new ShowEmptyContext(PopupType.Settings)));
                        break;
                    case MenuElement.About:
                        Node.TriggerEvent(new ShowPopupEventArgs(new ShowEmptyContext(PopupType.About)));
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

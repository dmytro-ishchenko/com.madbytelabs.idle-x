using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys;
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
            CreateItem(MenuElement.ResourceBalance, m_balanceIcon);

        internal MenuElementController CreateBuildingsItem() =>
            CreateItem(MenuElement.Buildings, m_buildingsIcon);

        private MenuElementController CreateItem(MenuElement type, Sprite icon)
        {
            var item = Instantiate(this, transform.parent);
            item.name = type.ToString();
            item.m_menuElement = type;
            item.m_itemIcon.sprite = icon;
            return item;
        }

        internal void RefreshLabel()
        {
            const float left = 105, right = 77;
            var label = GetComponentInChildren<TMPro.TMP_Text>(true);
            UiTypography.SingleLine(label, UiTypography.MenuItem);
            var rect = label.rectTransform;
            rect.anchorMin = Vector2.up;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, -78);
            rect.offsetMax = new Vector2(-right, -22);
            label.text = Loc.Get(m_menuElement switch
            {
                MenuElement.CityOverview => K.Hud.Menu.CityMap,
                MenuElement.CityInfo => K.Hud.Menu.CityInfo,
                MenuElement.ResourceBalance => K.Hud.Menu.Balance,
                MenuElement.Buildings => K.Hud.Menu.Buildings,
                MenuElement.Settings => K.Hud.Menu.Settings,
                MenuElement.About => K.Hud.Menu.About,
                _ => throw new System.ArgumentOutOfRangeException()
            });
        }

        internal float RequiredWidth()
        {
            var label = GetComponentInChildren<TMPro.TMP_Text>(true);
            return UiTypography.Width(label) - label.rectTransform.sizeDelta.x;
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

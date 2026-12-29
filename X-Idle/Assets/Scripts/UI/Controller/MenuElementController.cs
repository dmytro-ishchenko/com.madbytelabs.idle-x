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

        internal MenuElementController CreateJournalItem()
        {
            var item = CreateItem(MenuElement.Journal, "Journal", null);
            var icon = item.m_itemIcon;
            icon.color = Color.clear;
            var book = DialogueWidgets.Node(icon.transform, "Book", 0, 0, 64, 64);
            book.anchorMin = book.anchorMax = book.pivot = Vector2.one * .5f;
            book.localScale = Vector3.one * (icon.rectTransform.rect.height / 64);
            for (int i = 0; i < 2; i++)
            {
                int x = 3 + i * 31;
                DialogueWidgets.Graphic(book, "Cover", null, x, 7, 28, 44).color = new Color32(173, 113, 39, 255);
                DialogueWidgets.Graphic(book, "Page", null, x + 2, 13, 24, 42).color = new Color32(249, 209, 139, 255);
                for (int j = 0; j < 3; j++)
                    DialogueWidgets.Graphic(book, "Line", null, x + 6, 26 + j * 9, 16, 3).color =
                        new Color32(121, 81, 35, 255);
            }
            return item;
        }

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
                    case MenuElement.Journal:
                        Node.TriggerEvent(new ShowPopupEventArgs(new ShowEmptyContext(PopupType.Journal)));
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

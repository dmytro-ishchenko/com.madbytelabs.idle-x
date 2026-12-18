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

        public Node Node { get; } = new();
        internal bool IsCityMap => m_menuElement == MenuElement.CityOverview;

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

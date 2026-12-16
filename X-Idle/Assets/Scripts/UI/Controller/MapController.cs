using System;
using Common.Pattern.BobbleEvent;
using Data.Enum;
using UI.Event;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Controller
{
    internal class MapController : MonoBehaviour, IMapController
    {
        [SerializeField] private DistrictBlock[] m_districtBlocks;

        private Canvas m_canvas;
        private Func<DistrictName, bool> m_canEnter;
        public Node Node { get; } = new();


        private void Awake()
        {
            m_canvas = GetComponent<Canvas>();
            m_canvas.enabled = false;

            var backdrop = new GameObject("Map Backdrop", typeof(RectTransform), typeof(Image));
            var backdropRect = (RectTransform)backdrop.transform;
            backdropRect.SetParent(transform, false);
            backdropRect.SetAsFirstSibling();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;
            var background = backdrop.GetComponent<Image>();
            background.color = new Color32(43, 48, 36, 255);
            background.raycastTarget = false;

            foreach (var element in m_districtBlocks)
            {
                element.Button.onClick.AddListener(() => { ShowSelectedDistrict(element.DistrictName); });
            }
        }


        public void Show(IBobbleDispatcher dispatcher, Func<DistrictName, bool> canEnter)
        {
            Node.SetDispatcher(dispatcher);
            m_canEnter = canEnter;
            m_canvas.enabled = true;
        }

        private void ShowSelectedDistrict(DistrictName districtName)
        {
            if (!m_canvas.enabled)
                return;

            foreach (var element in m_districtBlocks)
            {
                if (element.DistrictName.Equals(districtName))
                {
                    element.Show(m_canEnter(districtName));
                    Node.TriggerEvent(new OpenDistrictInfoEventArgs(districtName));
                }
                else
                {
                    element.Hide();
                }
            }
        }

        private void OnDestroy()
        {
            foreach (var element in m_districtBlocks)
            {
                element.Button.onClick.RemoveAllListeners();
            }
        }


        [Serializable]
        public class DistrictBlock
        {
            [SerializeField] private Color m_availableColor;
            [SerializeField] private Color m_unavailableColor;
            [SerializeField] private GameObject m_highlight;
            [SerializeField] private Image m_outline;
            [SerializeField] private Image m_district;
            public DistrictName DistrictName;
            public Button Button;

            public void Show(bool isAvailable)
            {
                var color = isAvailable ? m_availableColor : m_unavailableColor;
                color.a = m_outline.color.a;
                m_outline.color = color;
                m_highlight.SetActive(true);
            }

            public void Hide()
            {
                m_highlight.SetActive(false);
            }
        }
    }
}

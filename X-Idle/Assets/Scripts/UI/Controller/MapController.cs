using System;
using Common.Enum;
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

        public Node Node { get; private set; }


        private void Awake()
        {
            Node = new Node();

            foreach (var element in m_districtBlocks)
            {
                element.Button.onClick.AddListener(() => { ShowSelectedDistrict(element.DistrictName); });
            }
        }


        private void ShowSelectedDistrict(DistrictName districtName)
        {
            foreach (var element in m_districtBlocks)
            {
                if (element.DistrictName.Equals(districtName))
                {
                    element.Show(true);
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
                if (isAvailable)
                {
                    m_outline.color = new Color(m_availableColor.r, m_availableColor.g, m_availableColor.b,
                        m_outline.color.a);
                    m_unavailableColor = new Color(m_unavailableColor.r, m_unavailableColor.g, m_unavailableColor.b,
                        m_outline.color.a);

                    m_highlight.SetActive(true);
                }
            }

            public void Hide()
            {
                m_highlight.SetActive(false);
            }
        }
    }
}

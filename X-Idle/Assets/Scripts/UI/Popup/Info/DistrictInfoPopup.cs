using System;
using TMPro;
using UI.Event.Context;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popup.Info
{
    internal class DistrictInfoPopup : BasePopup
    {
        [SerializeField] private Button m_enterButton;
        [SerializeField] private TMP_Text m_enterLabel;
        [SerializeField] private TMP_Text m_title;
        [SerializeField] private TMP_Text m_status;
        [SerializeField] private Image m_image;
        [SerializeField] private TMP_Text[] m_plotCounts;
        [SerializeField] private Image[] m_plotIcons;
        [SerializeField] private Sprite m_unavailableSurface;
        private Sprite m_availableSurface;
        private Action m_enter;

        internal Transform CityEntry { get; private set; }

        private new void Awake()
        {
            base.Awake();
            foreach (var icon in m_plotIcons)
                icon.color = Color.white;
            m_enterButton.onClick.AddWithSound(EnterDistrict);
            if (m_enterButton.targetGraphic is Image surface)
                m_availableSurface = surface.sprite;
        }

        private void OnDestroy() => m_enterButton.onClick.RemoveListener(EnterDistrict);

        public override void Show(IShowPopupContext context, Action complete = null)
        {
            var args = (ShowDistrictInfoContext)context;
            m_title.text = args.District.DistrictName switch
            {
                Data.Enum.DistrictName.CityCore => "City Core",
                Data.Enum.DistrictName.OldTown => "Old Town",
                _ => args.District.DistrictName.ToString()
            };
            m_status.text = args.Enter != null ? "District Available" : args.District.DistrictName ==
                Data.Enum.DistrictName.Ironworks ? "District Locked" : "District Unavailable";
            m_image.sprite = PopupSprite(args.District.BigIcon);
            if (m_image.sprite != null && m_image.TryGetComponent(out AspectRatioFitter panorama))
                panorama.aspectRatio = m_image.sprite.rect.width / m_image.sprite.rect.height;
            m_enter = args.Enter;
            CityEntry = args.District.DistrictName == Data.Enum.DistrictName.CityCore && m_enter != null
                ? m_enterButton.transform : null;
            m_enterLabel.text = args.EntryLabel;
            m_enterButton.interactable = m_enter != null;
            if (m_unavailableSurface != null && m_enterButton.targetGraphic is Image surface)
                surface.sprite = m_enterButton.interactable ? m_availableSurface : m_unavailableSurface;
            for (int i = 0; i < m_plotCounts.Length; i++)
                m_plotCounts[i].text = args.PlotCounts[i].ToString();
            base.Show(context, complete);
        }

        private void EnterDistrict() => m_enter?.Invoke();
    }
}

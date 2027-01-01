using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys;
using System;
using Data.Model;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popup.Info
{
    internal sealed class GoToBuildingPopup : MonoBehaviour
    {
        [SerializeField] private Image m_portrait;
        [SerializeField] private TMP_Text m_buildingName;
        [SerializeField] private TMP_Text m_district;
        [SerializeField] private TMP_Text m_level;
        [SerializeField] private Button m_background;
        [SerializeField] private Button m_close;
        [SerializeField] private Button m_cancel;
        [SerializeField] private Button m_go;
        private BuildingModel m_target;
        private Action<BuildingModel> m_visit;

        private void Awake()
        {
            var panel = (RectTransform)m_go.transform.parent;
            // Keep the portrait and dividers pinned to the top when the footer grows.
            foreach (RectTransform child in panel)
            {
                var position = child.localPosition;
                child.anchorMin = child.anchorMax = new Vector2(.5f, 1);
                child.localPosition = position;
            }
            PopupHeader.Attach(panel);
            float height = panel.rect.height;
            AdaptiveActions.Bind(panel, m_cancel.transform, m_go.transform, 52, 48,
                extra => panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height + extra));
            m_background.onClick.AddWithSound(Hide);
            m_close.onClick.AddWithSound(Hide);
            m_cancel.onClick.AddWithSound(Hide);
            m_go.onClick.AddWithSound(() => m_visit?.Invoke(m_target));
        }

        internal void Show(BuildingModel building, string district, Sprite portrait, Action<BuildingModel> visit)
        {
            m_target = building;
            m_visit = visit;
            m_portrait.sprite = portrait;
            UiTypography.Building(m_buildingName, m_level);
            m_buildingName.text = UiNames.Building(building.Template.BuildingContext.BuildingType);
            m_district.text = district;
            m_level.text = Loc.Get(K.Common.Level, building.Level);
            gameObject.SetActive(true);
        }

        internal void Hide()
        {
            m_target = null;
            m_visit = null;
            gameObject.SetActive(false);
        }
    }
}

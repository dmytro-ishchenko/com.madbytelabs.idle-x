using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys;
using System;
using System.Linq;
using Data;
using Data.Enum;
using Data.Model;
using Data.Utility;
using TMPro;
using UI.Enum;
using UI.Event.Context;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popup.Info
{
    internal sealed class CityInfoPopup : BasePopup
    {
        private static readonly GameResourceType[] Resources =
        {
            GameResourceType.Scrap, GameResourceType.Energy, GameResourceType.Water,
            GameResourceType.Food, GameResourceType.Parts, GameResourceType.Data
        };
        private static readonly DistrictName[] Districts =
        {
            DistrictName.CityCore, DistrictName.Ironworks, DistrictName.Northpoint,
            DistrictName.OldTown, DistrictName.Crossroads, DistrictName.Westgate,
            DistrictName.Riverside, DistrictName.Ashfield
        };

        [SerializeField] private TMP_Text m_headquartersLevel;
        [SerializeField] private Image[] m_resourceIcons;
        [SerializeField] private TMP_Text[] m_resourceValues;
        [SerializeField] private Button[] m_districtButtons;
        [SerializeField] private TMP_Text[] m_districtStates;
        [SerializeField] private TMP_Text[] m_districtConditions;
        [SerializeField] private Sprite m_availableSurface;
        [SerializeField] private Sprite m_lockedSurface;
        private IApplicationData m_data;
        private Action<DistrictName> m_enter;

        public override void Show(IShowPopupContext context, Action complete = null)
        {
            if (context is not ShowCityInfoContext city)
                return;

            ClearPopup();
            m_data = city.Data;
            m_enter = city.Enter;
            BuildingModel headquarters = m_data.UserBuildings.FirstOrDefault(building =>
                building.DistrictOwner == DistrictName.CityCore &&
                building.Template.BuildingContext.BuildingType == BuildingType.MainBuilding);
            UiTypography.SingleLine(m_headquartersLevel, UiTypography.Metric);
            m_headquartersLevel.text = headquarters == null
                ? UiFormat.Unavailable
                : Loc.Get(K.Common.Level, headquarters.Level);

            for (int i = 0; i < Resources.Length; i++)
                m_resourceIcons[i].sprite = PopupSprite(m_data.GetResourceInfoContext(Resources[i]).ResourceIcon);

            for (int i = 0; i < Districts.Length; i++)
            {
                DistrictName district = Districts[i];
                bool exists = m_data.TryGetDistrict(district, out _);
                bool available = exists && m_data.CanEnterDistrict(district);
                m_districtStates[i].text = available ? Loc.Get(K.Hud.City.Access) :
                    exists && district == DistrictName.Ironworks ? Loc.Get(K.Common.Locked) : Loc.Get(K.Common.Unavailable);
                m_districtStates[i].color = available ? new Color32(186,193,119,255) : new Color32(190,171,143,255);
                bool showRequirement = !available && exists && district == DistrictName.Ironworks;
                m_districtConditions[i].text = showRequirement
                    ? Loc.Get(K.Hud.City.Required, DataUtility.IronworksHeadquartersLevel) : string.Empty;
                m_districtConditions[i].gameObject.SetActive(showRequirement);
                Button button = m_districtButtons[i];
                button.interactable = available;
                if (button.targetGraphic is Image surface)
                    surface.sprite = available ? m_availableSurface : m_lockedSurface;
                if (available)
                    button.onClick.AddWithSound(() => m_enter?.Invoke(district));
            }

            UpdateResources(m_data.UserResources);
            m_data.OnUserResourcesChanged += UpdateResources;
            base.Show(context, complete);
        }

        public override void Close(Action complete = null)
        {
            ClearPopup();
            base.Close(complete);
        }

        protected override void ClearPopup()
        {
            if (m_data == null)
                return;
            m_data.OnUserResourcesChanged -= UpdateResources;
            foreach (Button button in m_districtButtons)
                button.onClick.RemoveAllListeners();
            m_data = null;
            m_enter = null;
        }

        private void OnDestroy() => ClearPopup();

        private void UpdateResources(UserResources resources)
        {
            for (int i = 0; i < Resources.Length; i++)
                m_resourceValues[i].text = UiFormat.Compact(resources.GetGameResourceValue(Resources[i]));
        }
    }
}

namespace UI.Event.Context
{
    internal readonly struct ShowCityInfoContext : IShowPopupContext
    {
        public ShowCityInfoContext(IApplicationData data, Action<DistrictName> enter)
        {
            Data = data;
            Enter = enter;
        }

        public PopupType PopupType => PopupType.CityInfo;
        public IApplicationData Data { get; }
        public Action<DistrictName> Enter { get; }
    }
}

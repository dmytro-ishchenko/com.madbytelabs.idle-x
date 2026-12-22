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
        [SerializeField] private Image[] m_districtImages;
        [SerializeField] private TMP_Text[] m_districtStates;
        [SerializeField] private TMP_Text[] m_districtConditions;
        [SerializeField] private Sprite m_availableSurface;
        [SerializeField] private Sprite m_lockedSurface;
        private IApplicationData m_data;
        private Action<DistrictName> m_enter;

        private new void Awake()
        {
            base.Awake();
            CreateDistrictGrid();
        }

        private void CreateDistrictGrid()
        {
            Button template = m_districtButtons[0];
            Transform panel = template.transform.parent;
            int listIndex = template.transform.GetSiblingIndex();
            float rowHeight = template.GetComponent<LayoutElement>().preferredHeight;

            int existingCount = m_districtButtons.Length;
            Array.Resize(ref m_districtButtons, Districts.Length);
            Array.Resize(ref m_districtImages, Districts.Length);
            Array.Resize(ref m_districtStates, Districts.Length);
            Array.Resize(ref m_districtConditions, Districts.Length);

            TMP_Text[] templateTexts = template.GetComponentsInChildren<TMP_Text>(true);
            int stateIndex = Array.IndexOf(templateTexts, m_districtStates[0]);
            int conditionIndex = Array.IndexOf(templateTexts, m_districtConditions[0]);
            Image[] templateImages = template.GetComponentsInChildren<Image>(true);
            int imageIndex = Array.IndexOf(templateImages, m_districtImages[0]);

            for (int i = existingCount; i < Districts.Length; i++)
            {
                Button row = Instantiate(template, panel);
                string title = Districts[i] == DistrictName.OldTown ? "Old Town" : Districts[i].ToString();
                row.name = title;
                TMP_Text[] texts = row.GetComponentsInChildren<TMP_Text>(true);
                texts.First(text => text != texts[stateIndex] && text != texts[conditionIndex]).text = title;
                m_districtButtons[i] = row;
                m_districtImages[i] = row.GetComponentsInChildren<Image>(true)[imageIndex];
                m_districtStates[i] = texts[stateIndex];
                m_districtConditions[i] = texts[conditionIndex];
            }

            for (int i = 0; i < Districts.Length; i += 2)
            {
                var pair = new GameObject("District pair", typeof(RectTransform),
                    typeof(LayoutElement), typeof(HorizontalLayoutGroup));
                pair.layer = panel.gameObject.layer;
                pair.transform.SetParent(panel, false);
                pair.transform.SetSiblingIndex(listIndex + i / 2);
                LayoutElement pairLayout = pair.GetComponent<LayoutElement>();
                pairLayout.minHeight = pairLayout.preferredHeight = rowHeight;
                HorizontalLayoutGroup layout = pair.GetComponent<HorizontalLayoutGroup>();
                layout.spacing = 18;
                layout.childControlWidth = layout.childControlHeight = true;
                layout.childForceExpandWidth = layout.childForceExpandHeight = true;

                ConfigureDistrictCard(i, pair.transform);
                ConfigureDistrictCard(i + 1, pair.transform);
            }
        }

        private void ConfigureDistrictCard(int index, Transform parent)
        {
            Button button = m_districtButtons[index];
            button.transform.SetParent(parent, false);
            LayoutElement cardLayout = button.GetComponent<LayoutElement>();
            cardLayout.minWidth = cardLayout.preferredWidth = 0f;
            cardLayout.flexibleWidth = 1f;
            HorizontalLayoutGroup card = button.GetComponent<HorizontalLayoutGroup>();
            card.padding = new RectOffset(22, 22, 5, 5);
            m_districtImages[index].gameObject.SetActive(false);

            TMP_Text state = m_districtStates[index];
            TMP_Text condition = m_districtConditions[index];
            TMP_Text title = button.GetComponentsInChildren<TMP_Text>(true)
                .First(text => text != state && text != condition);
            state.transform.SetParent(title.transform.parent, false);
            state.transform.SetSiblingIndex(1);

            ConfigureCardText(title, 52f, 36f, 47f);
            ConfigureCardText(state, 37f, 26f, 32f);
            ConfigureCardText(condition, 26f, 18f, 22f);
        }

        private static void ConfigureCardText(TMP_Text text, float maxSize, float minSize, float height)
        {
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.enableAutoSizing = true;
            text.fontSizeMin = minSize;
            text.fontSizeMax = maxSize;
            LayoutElement layout = text.GetComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = 0f;
            layout.flexibleWidth = 1f;
            layout.minHeight = layout.preferredHeight = height;
        }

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
            m_headquartersLevel.text = headquarters == null ? "—" : $"Lv. {headquarters.Level}";

            for (int i = 0; i < Resources.Length; i++)
                m_resourceIcons[i].sprite = PopupSprite(m_data.GetResourceInfoContext(Resources[i]).ResourceIcon);

            for (int i = 0; i < Districts.Length; i++)
            {
                DistrictName district = Districts[i];
                bool exists = m_data.TryGetDistrict(district, out _);
                bool available = exists && m_data.CanEnterDistrict(district);
                m_districtStates[i].text = available ? "Available   ›" :
                    exists && district == DistrictName.Ironworks ? "Locked" : "Unavailable";
                m_districtStates[i].color = available ? new Color32(186,193,119,255) : new Color32(190,171,143,255);
                m_districtConditions[i].text = !available && exists && district == DistrictName.Ironworks
                    ? "HQ Lv. 3 required" : string.Empty;
                m_districtConditions[i].gameObject.SetActive(m_districtConditions[i].text.Length > 0);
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
                m_resourceValues[i].text = DataUtility.ValueToString(resources.GetGameResourceValue(Resources[i]));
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

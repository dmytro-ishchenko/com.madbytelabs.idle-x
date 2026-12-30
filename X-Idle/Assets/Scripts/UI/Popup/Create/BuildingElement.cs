using System;
using Data.Interface;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popup.Create
{
    internal class BuildingElement : MonoBehaviour
    {
        [SerializeField] private Button m_elementButton;
        [SerializeField] private Image m_icon;
        [SerializeField] private Image m_border;
        [SerializeField] private TMP_Text m_name;

        IBuildingTemplate m_template;
        public IBuildingTemplate Template => m_template;
        public bool IsAvailable { get; private set; }
        public event Action<BuildingElement> OnSelect;

        void Awake()
        {
            m_elementButton.onClick.AddWithSound(() => OnSelect?.Invoke(this));
        }

        public void Init(IBuildingTemplate template, Sprite icon)
        {
            m_template = template;
            m_icon.sprite = icon;
            m_name.text = UiNames.Building(template.BuildingContext.BuildingType);
        }

        public void SetAvailability(bool available, Color color)
        {
            IsAvailable = available;
            m_name.color = color;
        }

        public void Select(bool select)
        {
            m_border.gameObject.SetActive(select);
        }
    }
}
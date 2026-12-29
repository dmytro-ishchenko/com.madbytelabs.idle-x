using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popup.Info
{
    internal sealed class BuildingListRow : MonoBehaviour
    {
        [SerializeField] private Button m_button;
        [SerializeField] private Image m_icon;
        [SerializeField] private Image m_separator;
        [SerializeField] private TMP_Text m_title;
        [SerializeField] private TMP_Text m_value;
        [SerializeField] private TMP_Text m_storage;
        private Action m_click;

        private void Awake()
        {
            if (m_button != null)
                m_button.onClick.AddWithSound(() => m_click?.Invoke());
        }

        internal void Bind(string title, string value, Sprite icon, Action click, bool first,
            string storage = null, Color? color = null)
        {
            m_click = click;
            m_separator.enabled = !first;
            m_title.text = title;
            m_value.text = value;
            if (color.HasValue)
                m_value.color = color.Value;
            if (m_storage != null)
                m_storage.text = storage;
            m_icon.sprite = icon;
            m_icon.enabled = icon != null;
            gameObject.SetActive(true);
        }

        internal void SetValue(string value) => m_value.text = value;

        internal void Hide()
        {
            m_click = null;
            gameObject.SetActive(false);
        }
    }
}

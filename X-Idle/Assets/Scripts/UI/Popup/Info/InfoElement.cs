using UnityEngine;
using TMPro;
using UnityEngine.UI;

namespace UI.Popup.Info
{
    internal class InfoElement : MonoBehaviour
    {
        [SerializeField] private Image m_icon;
        [SerializeField] private TMP_Text m_name;
        [SerializeField] private TMP_Text m_value;
        [SerializeField] private Image m_status;
        [SerializeField] private Graphic m_separator;

        public void Init(Sprite icon, string text, string value, Color color)
        {
            m_icon.sprite = icon;
            m_icon.gameObject.SetActive(icon != null);

            m_name.text = text;
            m_value.text = value;
            m_value.color = color;
        }

        public void ShowStatus(Sprite sprite)
        {
            if (m_status == null)
                return;

            m_status.sprite = sprite;
            m_status.gameObject.SetActive(sprite != null);
        }

        public void ShowSeparator(bool visible)
        {
            if (m_separator != null)
                m_separator.gameObject.SetActive(visible);
        }

        public void InitValue(string value, Color color)
        {
            m_value.text = value;
            m_value.color = color;
        }
    }
}
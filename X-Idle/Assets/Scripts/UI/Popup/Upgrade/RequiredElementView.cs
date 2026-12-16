using System;
using UnityEngine;
using TMPro;
using Color = UnityEngine.Color;
using Image = UnityEngine.UI.Image;

namespace UI.Popup.Upgrade
{
    [Serializable]
    internal class RequiredElementView : MonoBehaviour
    {
        [SerializeField] private Color m_successColor;
        [SerializeField] private Color m_failureColor;
        [SerializeField] private GameObject m_root;
        [SerializeField] private Image m_iconMet;
        [SerializeField] private Image m_iconNotMet;
        [SerializeField] private TMP_Text m_lable;

        public void Disable()
        {
            m_root.SetActive(false);
        }

        public void Init(bool buildingFollow,  string message)
        {
            m_lable.color = buildingFollow ? m_successColor : m_failureColor;
            if (m_iconMet != null)
                m_iconMet.gameObject.SetActive(buildingFollow);
            if (m_iconNotMet != null)
                m_iconNotMet.gameObject.SetActive(!buildingFollow);

            m_lable.text = message;
            m_root.SetActive(true);
        }
    }
}
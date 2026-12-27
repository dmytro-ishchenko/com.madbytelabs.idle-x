using System;
using TMPro;
using UI.Config;
using UI.Event.Context;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popup.Info
{
    internal sealed class AboutPopup : BasePopup
    {
        [SerializeField] private AboutTemplate m_template;
        [SerializeField] private TMP_Text m_title;
        [SerializeField] private RawImage m_companyIcon;
        [SerializeField] private TMP_Text m_developerLabel;
        [SerializeField] private TMP_Text m_developer;
        [SerializeField] private Button m_privacyPolicy;
        [SerializeField] private TMP_Text m_privacyPolicyLabel;
        [SerializeField] private Button m_support;
        [SerializeField] private TMP_Text m_supportLabel;

        private new void Awake()
        {
            base.Awake();
            m_privacyPolicy.onClick.AddWithSound(() => OpenLink(m_template.PrivacyPolicyUrl));
            m_support.onClick.AddWithSound(() => OpenLink(m_template.SupportUrl));
        }

        public override void Show(IShowPopupContext context, Action complete = null)
        {
            m_title.text = m_template.Title;
            m_companyIcon.texture = m_template.CompanyIcon;
            m_companyIcon.uvRect = m_template.IconRegion;
            m_companyIcon.enabled = m_template.CompanyIcon != null;
            m_developerLabel.text = m_template.DeveloperLabel;
            m_developer.text = m_template.Developer;
            m_privacyPolicyLabel.text = m_template.PrivacyPolicyLabel;
            m_supportLabel.text = m_template.SupportLabel;
            m_privacyPolicy.interactable = IsWebLink(m_template.PrivacyPolicyUrl);
            m_support.interactable = IsWebLink(m_template.SupportUrl);
            base.Show(context, complete);
        }

        internal static bool IsWebLink(string url) =>
            Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);

        private static void OpenLink(string url)
        {
            if (IsWebLink(url))
            {
                Application.OpenURL(url);
            }
        }
    }
}

using UnityEngine;

namespace UI.Config
{
    [CreateAssetMenu(fileName = "AboutTemplate", menuName = "AFTER/UI/About Template")]
    public sealed class AboutTemplate : ScriptableObject
    {
        [SerializeField] private string m_title = "ABOUT";
        [SerializeField] private Texture2D m_companyIcon;
        [Tooltip("Normalized area of the texture to display. Use (0, 0, 1, 1) for a standalone icon.")]
        [SerializeField] private Rect m_iconRegion = new(0, 0, 1, 1);
        [SerializeField] private string m_developerLabel = "Developer";
        [SerializeField] private string m_developer = "Mad Byte Labs";

        [Header("Privacy Policy")]
        [SerializeField] private string m_privacyPolicyLabel = "Privacy Policy";
        [SerializeField] private string m_privacyPolicyUrl;

        [Header("Support")]
        [SerializeField] private string m_supportLabel = "Support";
        [SerializeField] private string m_supportUrl;

        public string Title => m_title;
        public Texture2D CompanyIcon => m_companyIcon;
        public Rect IconRegion => m_iconRegion;
        public string DeveloperLabel => m_developerLabel;
        public string Developer => m_developer;
        public string PrivacyPolicyLabel => m_privacyPolicyLabel;
        public string PrivacyPolicyUrl => m_privacyPolicyUrl;
        public string SupportLabel => m_supportLabel;
        public string SupportUrl => m_supportUrl;
    }
}

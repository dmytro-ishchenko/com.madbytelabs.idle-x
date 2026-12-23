using UnityEngine;

namespace MadByteLabs.Analytics
{
    [CreateAssetMenu(menuName = "MadByteLabs/Analytics Settings", fileName = "AnalyticsSettings")]
    public sealed class AnalyticsSettings : ScriptableObject
    {
        [SerializeField] private bool m_enableGameAnalytics;
        [SerializeField] private bool m_enableCrashlytics;
        [SerializeField] private bool m_sendDevelopmentBuildEvents;
        [SerializeField] private bool m_logEventsInEditor;

        public bool EnableGameAnalytics => m_enableGameAnalytics;
        public bool EnableCrashlytics => m_enableCrashlytics;
        public bool SendDevelopmentBuildEvents => m_sendDevelopmentBuildEvents;
        public bool LogEventsInEditor => m_logEventsInEditor;
    }
}

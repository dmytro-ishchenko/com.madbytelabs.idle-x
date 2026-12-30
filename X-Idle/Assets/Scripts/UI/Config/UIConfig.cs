using Data.Enum;
using Data.Model;
using TMPro;
using UnityEngine;

namespace UI.Config
{
    [CreateAssetMenu(fileName = "UIConfig", menuName = "AFTER/UI/Config")]
    internal class UIConfig : ScriptableObject
    {
        private static UIConfig s_instance;

        public static UIConfig Instance
        {
            get
            {
                if (s_instance == null)
                    s_instance = Resources.Load<UIConfig>("UIConfig");
                return s_instance;
            }
        }

        [SerializeField] private Color m_positiveEffectColor;
        [SerializeField] private Color m_negativeEffectColor;
        [SerializeField] private Color m_positiveBonusColor;
        [SerializeField] private Color m_condition0;
        [SerializeField] private Color m_condition30;
        [SerializeField] private Color m_condition60;
        [SerializeField] private Color m_condition90;
        [SerializeField] private Color m_condition100;
        [Header("District building status")]
        [SerializeField] private Sprite m_statusFrame;
        [SerializeField] private Sprite m_working;
        [SerializeField] private Sprite m_limited;
        [SerializeField] private Sprite m_missingInput;
        [SerializeField] private Sprite m_storageFull;
        [SerializeField] private Sprite m_upgradeAvailable;

        [SerializeField] private Sprite m_buildAvailable;
        [SerializeField] private Sprite m_buildUnavailable;
        [SerializeField] private Sprite m_plotLock;

        [Header("Restoration HUD")]
        [SerializeField] private Sprite m_menuChevron;
        [SerializeField] private Sprite m_protocolCheck;

        internal Sprite MenuChevron => m_menuChevron;
        internal Sprite ProtocolCheck => m_protocolCheck;

        [Header("Construction")]
        [SerializeField] private Popup.Info.WorkQueuePopup m_workQueue;
        [SerializeField] private TMP_FontAsset m_workFont;
        [SerializeField] private Sprite m_workBuild;
        [SerializeField] private Sprite m_workClear;
        [SerializeField] private Sprite m_workClock;

        internal Popup.Info.WorkQueuePopup WorkQueue => m_workQueue;
        internal TMP_FontAsset WorkFont => m_workFont;
        internal Sprite WorkClock => m_workClock;
        internal Sprite WorkIcon(ConstructionJobKind kind) => kind switch
        {
            ConstructionJobKind.Upgrade => m_upgradeAvailable,
            ConstructionJobKind.ClearRubble => m_workClear,
            _ => m_workBuild
        };

        [Header("City tutorial")]
        [SerializeField] private Popup.PopupArtwork m_tutorialArtwork;
        [SerializeField] private Sprite m_tutorialCard;
        [SerializeField] private Sprite m_tutorialArrow;
        [SerializeField] private Sprite m_tutorialMap;
        [SerializeField] private Sprite m_tutorialScrap;

        internal Popup.PopupArtwork TutorialArtwork => m_tutorialArtwork;
        internal Sprite TutorialCard => m_tutorialCard;
        internal Sprite TutorialArrow => m_tutorialArrow;
        internal Sprite TutorialMap => m_tutorialMap;
        internal Sprite TutorialScrap => m_tutorialScrap;

        public Sprite BuildAvailable => m_buildAvailable;
        public Sprite BuildUnavailable => m_buildUnavailable;
        public Sprite PlotLock => m_plotLock;
        public Sprite UpgradeAvailable => m_upgradeAvailable;
        public Sprite StatusFrame => m_statusFrame;
        public Sprite StatusIcon(BuildingStatus status) => status switch
        {
            BuildingStatus.Working => m_working,
            BuildingStatus.Limited => m_limited,
            BuildingStatus.MissingInput => m_missingInput,
            BuildingStatus.StorageFull => m_storageFull,
            _ => null
        };

        public Color PositiveEffectColor => m_positiveEffectColor;
        public Color NegativeEffectColor => m_negativeEffectColor;
        public Color PositiveBonusColor => m_positiveBonusColor;
        public Color Condition0 => m_condition0;
        public Color Condition30 => m_condition30;
        public Color Condition60 => m_condition60;
        public Color Condition90 => m_condition90;
        public Color Condition100 => m_condition100;
    }
}

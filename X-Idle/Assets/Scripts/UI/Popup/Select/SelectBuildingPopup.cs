using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys;
using System;
using Data.Enum;
using Data.Model.Popup;
using TMPro;
using UI.Enum;
using UI.Event;
using UI.Event.Context;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popup.Select
{
    internal class SelectBuildingPopup : BasePopup
    {
        [SerializeField] private TMP_Text m_name;
        [SerializeField] private TMP_Text m_level;
        [SerializeField] private Image m_buildingImage;
        [SerializeField] private Button m_info;
        [SerializeField] private Button m_upgrade;
        [SerializeField] private GameObject[] m_upgradeObjects;
        [SerializeField] private Button m_dismantle;
        [SerializeField] private GameObject[] m_dismantleObjects;

        internal string BuildingId { get; private set; }
        internal Transform UpgradeTarget => m_upgrade.transform;

        public override void Show(IShowPopupContext context, Action complete = null)
        {
            if (context is ShowBuildingContext model)
            {
                BuildingId = model.BuildingModel.Id;
                UiTypography.Building(m_name, m_level);
                m_name.text = UiNames.Building(model.BuildingModel.Template.BuildingContext.BuildingType);
                m_level.text = Loc.Get(K.Common.Level, model.BuildingModel.Level);
                m_buildingImage.sprite = PopupSprite(model.BuildingModel.Template.IconWide);

                m_upgrade.onClick.AddWithSound(() =>
                {
                    Node.TriggerEvent(new ShowUpgradeBuildingEventArgs(model.BuildingModel));
                });
                m_info.onClick.AddWithSound(() =>
                {
                    Node.TriggerEvent(new ShowBuildingsInfoEventArgs(model.BuildingModel));
                });
                m_dismantle.onClick.AddWithSound(() =>
                {
                    Node.TriggerEvent(new ShowPopupEventArgs(new ShowBuildingContext(PopupType.ConfirmDismantle,
                        model.BuildingModel)));
                });

                if (model.BuildingModel.Level >= model.BuildingModel.Template.BuildingContext.MaxLevel)
                {
                    foreach (GameObject obj in m_upgradeObjects)
                        obj.SetActive(false);
                }
                else
                {
                    foreach (GameObject obj in m_upgradeObjects)
                        obj.SetActive(true);
                }

                if (model.BuildingModel.Template.BuildingContext.BuildingType == BuildingType.MainBuilding)
                {
                    foreach (GameObject obj in m_dismantleObjects)
                        obj.SetActive(false);
                }
                else
                {
                    foreach (GameObject obj in m_dismantleObjects)
                        obj.SetActive(true);
                }

                base.Show(context, complete);
            }
        }

        public override void Close(Action complete = null)
        {
            ClearPopup();
            base.Close(complete);
        }

        protected override void ClearPopup()
        {
            m_info.onClick.RemoveAllListeners();
            m_upgrade.onClick.RemoveAllListeners();
            m_dismantle.onClick.RemoveAllListeners();
        }
    }
}

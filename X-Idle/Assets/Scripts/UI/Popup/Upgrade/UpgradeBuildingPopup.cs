using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys;
using System;
using System.Collections.Generic;
using TMPro;
using UI.Controller;
using UI.Event.Context;
using UI.Popup.Info;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popup.Upgrade
{
    internal class UpgradeBuildingPopup : BuildingDetailPopup
    {
        private static readonly Color Cream = new Color32(235, 211, 177, 255);
        private static readonly Color Unmet = new Color32(220, 126, 99, 255);
        [SerializeField] private Image m_icon;
        [SerializeField] private TMP_Text m_buildingName;
        [SerializeField] private TMP_Text m_levels;
        [SerializeField] private Transform m_effects;
        [SerializeField] private Transform m_requirementRows;
        [SerializeField] private InfoElement m_row;
        [SerializeField] private Button m_upgrade;
        [SerializeField] private TMP_Text m_reason;
        [SerializeField] private ScrollRect m_scrollRect;
        [SerializeField] private Sprite m_requirementMet;
        [SerializeField] private Sprite m_requirementUnmet;
        private readonly List<InfoElement> m_rows = new();

        internal string BuildingId { get; private set; }
        internal Transform UpgradeTarget => m_upgrade.transform;

        public override void Show(IShowPopupContext context, Action complete = null)
        {
            if (context is not ShowUpgradeBuildingContext upgrade)
                return;

            ClearPopup();
            var model = upgrade.UpgradeBuildingContext;
            BuildingId = model.Request.BuildingId;
            m_icon.sprite = PopupSprite(model.Icon);
            UiTypography.Building(m_buildingName, m_levels);
            m_buildingName.text = UiNames.Building(upgrade.BuildingType);
            m_levels.text = Loc.Get(K.Common.Levels, model.Level, model.Level + 1);
            var output = model.OutputModel;
            if (output.Resource != null)
            {
                string name = output.ShowAsBonus ? Loc.Get(K.Common.ProductionBonus) :
                    Loc.Get(K.Common.PerMinute, UiNames.Resource(output.ResourceType));
                string FormatOutput(float value) => output.ShowAsBonus ? UiFormat.Percent(value) : UiFormat.Compact(value);
                Add(m_effects, output.Icon, name,
                    UiFormat.Change(FormatOutput(output.Resource.CurrentOutput), FormatOutput(output.Resource.NextOutput)));
            }
            if (output.Storage != null && (!output.ShowAsBonus || output.Resource == null))
                Add(m_effects, output.ShowAsBonus ? output.Icon : Artwork?.Storage ?? output.Icon,
                    output.ShowAsBonus ? Loc.Get(K.Common.StorageBonus) : Loc.Get(K.Common.Storage), output.ShowAsBonus
                    ? UiFormat.Change(UiFormat.Compact(output.Storage.CurrentOutput),
                        UiFormat.Compact(output.Storage.NextOutput))
                    : UiFormat.Compact(output.Storage.CurrentOutput));
            if (model.UseResourcesModels != null)
                foreach (var use in model.UseResourcesModels)
                    Add(m_effects, use.Icon, Loc.Get(K.Construction.UsePerMinute, UiNames.Resource(use.ResourceType)),
                        UiFormat.Change(UiFormat.Loss(use.CurrentUse), UiFormat.Loss(use.NextUse)));

            string reason = null;
            if (model.RequirementsModel.Buildings != null)
                foreach (var building in model.RequirementsModel.Buildings)
                {
                    bool met = building.Level >= building.RequireLevel;
                    Add(m_requirementRows, Artwork?.BuildingRequirement, UiNames.Building(building.BuildingType), Loc.Get(K.Common.Level, building.RequireLevel), met);
                    if (!met)
                        reason ??= Loc.Get(K.Notifications.RequiresLevel, UiNames.Building(building.BuildingType), building.RequireLevel);
                }

            if (model.RequirementsModel.Resources != null)
                foreach (var resource in model.RequirementsModel.Resources)
                {
                    bool met = resource.Count >= resource.RequireAmount;
                    Add(m_requirementRows, Artwork?.GetResource(resource.ResourceType), UiNames.Resource(resource.ResourceType),
                        UiFormat.Progress(UiFormat.Compact(resource.Count), UiFormat.Compact(resource.RequireAmount)), met);
                    if (!met)
                        reason ??= Loc.Get(K.Notifications.NeedsMore, UiFormat.Compact(resource.RequireAmount - resource.Count), UiNames.Resource(resource.ResourceType));
                }

            Add(m_requirementRows, Artwork?.WorkDuration, Loc.Get(K.Construction.UpgradeTime),
                WorkDisplay.Duration(model.DurationSeconds));
            m_upgrade.gameObject.SetActive(model.CanUpgrade);
            m_reason.transform.parent.gameObject.SetActive(!model.CanUpgrade);
            m_reason.text = reason ?? Loc.Get(K.Notifications.RequirementsNotMet);
            if (model.CanUpgrade)
                m_upgrade.onClick.AddWithSound(() =>
                {
                    Node.TriggerEvent(model.Request);
                    Close();
                });
            FitRequirements();
            ShowBuilding(context, upgrade.BuildingType, complete);
            Canvas.ForceUpdateCanvases();
            m_scrollRect.verticalNormalizedPosition = 1f;
        }

        private void FitRequirements()
        {
            var viewport = m_scrollRect.GetComponent<LayoutElement>();
            LayoutRebuilder.ForceRebuildLayoutImmediate(m_scrollRect.content);
            viewport.minHeight = viewport.preferredHeight =
                Mathf.Clamp(LayoutUtility.GetPreferredHeight(m_scrollRect.content), 380f, 1280f);
        }

        protected override void ClearPopup()
        {
            base.ClearPopup();
            foreach (var row in m_rows)
            {
                row.gameObject.SetActive(false);
                Destroy(row.gameObject);
            }
            m_rows.Clear();
            m_upgrade.onClick.RemoveAllListeners();
        }

        private void Add(Transform parent, Sprite icon, string label, string value, bool? met = null)
        {
            var row = Instantiate(m_row, parent);
            row.Init(PopupSprite(icon), label, value, met == false ? Unmet : Cream);
            row.ShowStatus(met switch { true => m_requirementMet, false => m_requirementUnmet, null => null });
            row.ShowSeparator(m_rows.Exists(item => item.transform.parent == parent));
            row.gameObject.SetActive(true);
            m_rows.Add(row);
        }
    }
}

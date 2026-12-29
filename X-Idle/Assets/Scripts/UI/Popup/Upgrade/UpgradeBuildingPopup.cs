using System;
using System.Collections.Generic;
using Data.Utility;
using TMPro;
using UI.Config;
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
            m_buildingName.text = model.Name;
            m_levels.text = $"Lv. {model.Level} → Lv. {model.Level + 1}";
            var output = model.OutputModel;
            if (output.Resource != null)
            {
                string name = output.ShowAsBonus ? "Production bonus" : $"{output.ResourceName} / min";
                Add(m_effects, output.Icon, name,
                    $"{output.Resource.CurrentOutput.Replace("/m", "")} → {output.Resource.NextOutput.Replace("/m", "")}");
            }
            if (output.Storage != null && (!output.ShowAsBonus || output.Resource == null))
                Add(m_effects, output.ShowAsBonus ? output.Icon : Artwork?.Storage ?? output.Icon,
                    output.ShowAsBonus ? "Storage bonus" : "Storage", output.ShowAsBonus
                    ? $"{output.Storage.CurrentOutput} → {output.Storage.NextOutput}" : output.Storage.CurrentOutput);
            if (model.UseResourcesModels != null)
                foreach (var use in model.UseResourcesModels)
                    Add(m_effects, use.Icon, $"{use.ResourceName} use / min",
                        $"{use.CurrentUse.Replace("/m", "")} → {use.NextUse.Replace("/m", "")}");

            string reason = null;
            if (model.RequirementsModel.Buildings != null)
                foreach (var building in model.RequirementsModel.Buildings)
                {
                    bool met = building.Level >= building.RequireLevel;
                    Add(m_requirementRows, Artwork?.BuildingRequirement, building.Name, $"Lv. {building.RequireLevel}", met);
                    if (!met)
                        reason ??= $"{building.Name} Lv. {building.RequireLevel} required";
                }

            if (model.RequirementsModel.Resources != null)
                foreach (var resource in model.RequirementsModel.Resources)
                {
                    bool met = resource.Count >= resource.RequireAmount;
                    Add(m_requirementRows, Artwork?.GetResource(resource.ResourceType), resource.Name,
                        $"{DataUtility.ValueToString(resource.Count)} / {DataUtility.ValueToString(resource.RequireAmount)}", met);
                    if (!met)
                        reason ??= $"Need {DataUtility.ValueToString(resource.RequireAmount - resource.Count)} more {resource.Name}";
                }

            Add(m_requirementRows, UIConfig.Instance.WorkClock, "Upgrade time",
                WorkDisplay.Duration(model.DurationSeconds));
            m_upgrade.gameObject.SetActive(model.CanUpgrade);
            m_reason.transform.parent.gameObject.SetActive(!model.CanUpgrade);
            m_reason.text = reason ?? "Requirements not met";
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

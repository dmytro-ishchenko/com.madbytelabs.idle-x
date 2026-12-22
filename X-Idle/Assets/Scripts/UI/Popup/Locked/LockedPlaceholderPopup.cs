using System;
using System.Collections.Generic;
using Data.Events;
using Data.Utility;
using TMPro;
using UI.Event.Context;
using UI.Popup.Info;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popup.Locked
{
    internal class LockedPlaceholderPopup : BasePopup
    {
        private static readonly Color Cream = new Color32(235, 211, 177, 255);
        private static readonly Color Unmet = new Color32(218, 126, 99, 255);
        [SerializeField] private TMP_Text m_title;
        [SerializeField] private GameObject m_locked;
        [SerializeField] private GameObject m_rubble;
        [SerializeField] private Transform m_lockedRequirements;
        [SerializeField] private ScrollRect m_lockedRequirementsScroll;
        [SerializeField] private Transform m_rubbleRequirements;
        [SerializeField] private InfoElement m_row;
        [SerializeField] private InfoElement m_lockedRow;
        [SerializeField] private Button m_unlock;
        [SerializeField] private TMP_Text m_reason;
        [SerializeField] private Sprite m_requirementMet;
        [SerializeField] private Sprite m_requirementUnmet;
        private readonly List<InfoElement> m_rows = new();

        public override void Show(IShowPopupContext context, Action complete = null)
        {
            if (context is not ShowPlaceHolderContext show)
                return;
            ClearPopup();
            var plot = show.PlaceHolderContext;
            var requirements = plot.RequirementsModel;
            bool rubble = show.ClearingRubble;
            m_locked.SetActive(!rubble);
            m_rubble.SetActive(rubble);
            m_title.text = rubble ? "CLEAR RUBBLE" : "PLOT LOCKED";
            var root = rubble ? m_rubbleRequirements : m_lockedRequirements;
            string reason = null;

            if (requirements.Buildings != null)
                foreach (var building in requirements.Buildings)
                {
                    bool met = building.Level >= building.RequireLevel;
                    Add(root, Artwork?.BuildingRequirement, building.Name, $"Lv. {building.Level} / {building.RequireLevel}", met);
                    if (!met)
                        reason ??= rubble ? $"{building.Name} Lv. {building.RequireLevel} required" :
                            $"Upgrade the {building.Name} to unlock this plot.";
                }
            if (requirements.Resources != null)
                foreach (var resource in requirements.Resources)
                {
                    bool met = resource.Count >= resource.RequireAmount;
                    Add(root, Artwork?.GetResource(resource.ResourceType), resource.Name, $"{DataUtility.ValueToString(resource.Count)} / {DataUtility.ValueToString(resource.RequireAmount)}", met);
                    if (!met)
                        reason ??= $"Need {DataUtility.ValueToString(resource.RequireAmount - resource.Count)} more {resource.Name}";
                }

            m_unlock.GetComponentInChildren<TMP_Text>(true).text = rubble ? "Clear rubble" : "Unlock";
            m_unlock.gameObject.SetActive(requirements.CanUpgrade);
            m_reason.transform.parent.gameObject.SetActive(!requirements.CanUpgrade);
            m_reason.text = reason ?? "Requirements not met";
            if (requirements.CanUpgrade)
                m_unlock.onClick.AddWithSound(() =>
                {
                    Node.TriggerEvent(new UnlockPlaceholderEventArgs(plot.Id));
                    Close();
                });
            if (!rubble)
                FitLockedRequirements();

            base.Show(context, complete);
            if (!rubble)
            {
                Canvas.ForceUpdateCanvases();
                m_lockedRequirementsScroll.StopMovement();
                m_lockedRequirementsScroll.verticalNormalizedPosition = 1;
            }
        }

        public override void Close(Action complete = null)
        {
            ClearPopup();
            base.Close(complete);
        }

        protected override void ClearPopup()
        {
            foreach (var row in m_rows)
            {
                row.gameObject.SetActive(false);
                Destroy(row.gameObject);
            }
            m_rows.Clear();
            m_unlock.onClick.RemoveAllListeners();
        }

        private void FitLockedRequirements()
        {
            const float maxVisibleHeight = 620f;
            var scroll = m_lockedRequirementsScroll;
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            var viewportSize = scroll.GetComponent<LayoutElement>();
            float contentHeight = LayoutUtility.GetPreferredHeight(scroll.content);
            viewportSize.preferredHeight = Mathf.Min(contentHeight, maxVisibleHeight);
            scroll.vertical = contentHeight > maxVisibleHeight;
            scroll.verticalScrollbar.gameObject.SetActive(scroll.vertical);
        }

        private void Add(Transform parent, Sprite icon, string label, string value, bool met)
        {
            var row = Instantiate(parent == m_lockedRequirements && m_lockedRow != null ? m_lockedRow : m_row, parent);
            row.Init(PopupSprite(icon), label, value, met ? Cream : Unmet);
            if (parent == m_rubbleRequirements)
                row.ShowStatus(met ? m_requirementMet : m_requirementUnmet);
            row.ShowSeparator(m_rows.Count > 0);
            row.gameObject.SetActive(true);
            m_rows.Add(row);
        }
    }
}

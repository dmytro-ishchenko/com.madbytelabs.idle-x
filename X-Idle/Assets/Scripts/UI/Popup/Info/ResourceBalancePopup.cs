using System;
using System.Collections.Generic;
using Data.Enum;
using Data.Model;
using Data.Utility;
using UnityEngine;

namespace UI.Popup.Info
{
    internal sealed class ResourceBalancePopup : BuildingListPopup
    {
        [SerializeField] private BuildingListSection m_production;
        [SerializeField] private BuildingListSection m_consumption;
        [SerializeField] private BuildingListSection m_balance;
        [SerializeField] private Color m_neutral;
        [SerializeField] private Color m_gain = new Color32(193, 215, 132, 255);
        [SerializeField] private Color m_loss = new Color32(255, 156, 121, 255);
        private (GameResourceType type, bool production)? m_expanded;

        protected override void Populate()
        {
            m_data.OnUserResourcesChanged += Refresh;
            Refresh(m_data.UserResources);
        }

        protected override void ClearPopup()
        {
            if (m_data != null) m_data.OnUserResourcesChanged -= Refresh;
            m_expanded = null;
            base.ClearPopup();
        }

        private void Refresh(UserResources resources)
        {
            var balances = m_data.GetResourceBalance();
            if (m_expanded is { } key)
            {
                bool visible = false;
                foreach (var row in balances)
                    if (row.Type == key.type)
                        visible = (key.production ? row.Producers : row.Consumers).Count > 0;
                if (!visible) m_expanded = null;
            }
            Section(balances, true);
            Section(balances, false);
            m_balance.Begin();
            foreach (var item in balances)
            {
                var magnitude = DataUtility.ValueToString(Math.Abs(item.Net));
                var sign = magnitude == "0" ? "" : item.Net > 0 ? "+" : "-";
                var color = sign == "" ? m_neutral : item.Net > 0 ? m_gain : m_loss;
                m_balance.Add(item.Name, sign + magnitude, PopupSprite(item.Icon), color: color,
                    storage: $"{DataUtility.ValueToString(item.Stored)} / {DataUtility.ValueToString(item.Capacity)}");
            }
            m_balance.Finish();
            FinishRows();
        }

        private void Section(IReadOnlyList<ResourceBalance> balances, bool production)
        {
            var section = production ? m_production : m_consumption;
            section.Begin();
            foreach (var item in balances)
            {
                var buildings = production ? item.Producers : item.Consumers;
                if (buildings.Count == 0) continue;
                var key = (item.Type, production);
                bool open = m_expanded == key;
                float amount = production ? item.Production : item.Consumption;
                section.Add(item.Name, $"{DataUtility.ValueToString(amount)}    {(open ? "−" : "+")}", PopupSprite(item.Icon), () =>
                {
                    m_expanded = open ? null : key;
                    Refresh(m_data.UserResources);
                });
                if (!open) continue;
                AddBuildings(section, buildings);
            }
            section.Finish();
        }
    }
}

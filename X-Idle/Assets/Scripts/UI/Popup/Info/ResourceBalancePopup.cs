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
        private static readonly Color Gain = new Color32(193, 215, 132, 255);
        private static readonly Color Loss = new Color32(255, 156, 121, 255);
        private (GameResourceType type, bool production)? m_expanded;

        protected override string Heading => "RESOURCE BALANCE";
        protected override string Caption => "Current rates per minute";
        protected override int GroupCount => 3;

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
            m_count = 0;
            Section(balances, true);
            Section(balances, false);
            Add("BALANCE", "Net / min", null, Ink, storage: "Stored / Capacity", header: true);
            int first = m_count;
            foreach (var item in balances)
            {
                var magnitude = DataUtility.ValueToString(Math.Abs(item.Net));
                var sign = magnitude == "0" ? "" : item.Net > 0 ? "+" : "-";
                var color = sign == "" ? Ink : item.Net > 0 ? Gain : Loss;
                Add(item.Name, sign + magnitude, item.Icon, color,
                    storage: $"{DataUtility.ValueToString(item.Stored)} / {DataUtility.ValueToString(item.Capacity)}");
            }
            LayoutGroup(2, first);
            FinishRows();
        }

        private void Section(IReadOnlyList<ResourceBalance> balances, bool production)
        {
            Add(production ? "PRODUCTION" : "CONSUMPTION", "", null, Ink, header: true);
            int start = m_count;
            foreach (var item in balances)
            {
                var buildings = production ? item.Producers : item.Consumers;
                if (buildings.Count == 0) continue;
                var key = (item.Type, production);
                bool open = m_expanded == key;
                float amount = production ? item.Production : item.Consumption;
                Add(item.Name, $"{DataUtility.ValueToString(amount)}    {(open ? "−" : "+")}", item.Icon, Ink, () =>
                {
                    m_expanded = open ? null : key;
                    Refresh(m_data.UserResources);
                });
                if (!open) continue;
                AddBuildings(buildings);
            }
            if (start == m_count) Add("No active buildings", "", null, Secondary);
            LayoutGroup(production ? 0 : 1, start);
        }
    }
}

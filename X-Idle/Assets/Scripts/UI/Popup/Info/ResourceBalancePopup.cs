using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys;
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
                        visible = (key.production ? row.Output : row.Input).Entries.Count > 0;
                if (!visible) m_expanded = null;
            }
            Section(balances, true);
            Section(balances, false);
            m_balance.Begin();
            foreach (var item in balances)
            {
                var magnitude = DataUtility.ValueToString(Math.Abs(item.Net));
                bool neutral = !float.IsFinite(item.Net) || Math.Round(item.Net) == 0;
                var sign = neutral ? "" : item.Net > 0 ? "+" : "-";
                var color = neutral ? m_neutral : item.Net > 0 ? m_gain : m_loss;
                m_balance.Add(UiNames.Resource(item.Type), sign + magnitude, PopupSprite(item.Icon), color: color,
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
                var flow = production ? item.Output : item.Input;
                if (flow.Entries.Count == 0) continue;
                var key = (item.Type, production);
                bool open = m_expanded == key;
                var limit = RateLimit.None;
                foreach (var entry in flow.Entries)
                {
                    if (entry.Limit == RateLimit.None) continue;
                    limit = entry.Limit;
                    if (limit == RateLimit.Input) break;
                }
                section.Add(UiNames.Resource(item.Type), $"{Rates(flow.Actual, flow.Target)}   {(open ? "−" : "+")}", PopupSprite(item.Icon), () =>
                {
                    m_expanded = open ? null : key;
                    Refresh(m_data.UserResources);
                }, color: RateColor(limit));
                if (!open) continue;
                foreach (var entry in flow.Entries)
                {
                    string status = ProductionStatus.Label(entry.Limit, entry.Actual == 0);
                    AddBuilding(section, entry.Building, Rates(entry.Actual, entry.Target), status, RateColor(entry.Limit));
                }
            }
            section.Finish();
        }

        private Color RateColor(RateLimit limit) => limit switch
        {
            RateLimit.Input => m_loss,
            RateLimit.Storage => ProductionStatus.StorageColor,
            _ => m_gain
        };

        private static string Rates(float actual, float target) =>
            $"{DataUtility.ValueToString(actual)} / {DataUtility.ValueToString(target)}";
    }

    internal static class ProductionStatus
    {
        internal static readonly Color StorageColor = new Color32(137, 167, 184, 255);

        internal static string Label(RateLimit limit, bool stopped) => limit switch
        {
            RateLimit.Input => stopped ? Loc.Get(K.Resources.Balance.Missing) : Loc.Get(K.Resources.Balance.Shortage),
            RateLimit.Storage => stopped ? Loc.Get(K.Resources.Balance.Full) : Loc.Get(K.Resources.Balance.Limited),
            _ => Loc.Get(K.Resources.Balance.Running)
        };
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Data;
using Data.ContentLibrary;
using Data.Enum;
using Data.Model;
using Data.Restoration;
using UI.Config;
using UnityEngine;

namespace UI.Controller
{
    // One projection drives both the compact action and the detailed checklist.
    internal sealed class RestorationView
    {
        internal readonly struct Row
        {
            internal readonly string Name, Value;
            internal readonly bool Met;
            internal readonly Sprite Icon;

            internal Row(string name, string value, bool met, Sprite icon)
            {
                Name = name;
                Value = value;
                Met = met;
                Icon = icon;
            }
        }

        private readonly IApplicationData m_data;
        private readonly DistrictName? m_district;
        private readonly AssetLibrary m_assets;
        private readonly Popup.PopupArtwork m_art = UIConfig.Instance.TutorialArtwork;
        private IReadOnlyList<ResourceBalance> m_balance;
        internal readonly RestorationPreview Preview;
        internal readonly List<Row> Checks = new();
        internal readonly List<Row> Costs = new();
        internal readonly string Reward;
        internal readonly List<Row> Clearance = new();
        internal string ClearanceTitle;
        internal string Task, Hint, Action, Count;
        internal Sprite Icon;
        internal float Fraction;
        internal BuildingModel Target;
        internal BuildingType? Create;
        internal bool Review, Queue, Ready, Buildings;
        internal string Protocol => $"PROTOCOL {Preview.Step:00} / {Preview.Total:00}";

        internal static string Amount(double value) =>
            Math.Floor(value).ToString("N0", CultureInfo.InvariantCulture);

        internal RestorationView(IApplicationData data, DistrictName? district, RestorationPreview preview)
        {
            m_data = data;
            m_district = district;
            Preview = preview;
            m_assets = Resources.Load<AssetLibrary>("AssetLibrary");
            var status = preview.Status;
            var modifiers = string.Join("  /  ", preview.Modifiers.Select(m => m.Kind switch
            {
                ModifierKind.EnergyProductionPercent => $"+{m.Value}% Energy production",
                ModifierKind.StoragePercent => $"+{m.Value}% storage capacity",
                ModifierKind.RecipeWaterSavingPercent => $"-{m.Value}% Water used in recipes",
                ModifierKind.OfflineHoursAdded => $"+{m.Value} h offline production",
                ModifierKind.NewBuildingDiscountPercent => $"-{m.Value}% new building cost",
                _ => $"+{m.Value}% production"
            }));
            var unlocks = string.Join("  /  ", preview.Unlocks.Select(u => u.Kind switch
            {
                UnlockKind.MinimumCrews => $"{u.Value} shared crews",
                UnlockKind.MinimumQueueSlots => $"{u.Value} shared waiting slots",
                UnlockKind.RestoredHeadquarters => "Restored HQ",
                _ => "Archive"
            }));
            Reward = modifiers.Length == 0 ? unlocks : unlocks.Length == 0 ? modifiers : modifiers + "\n" + unlocks;

            foreach (var b in status.Buildings)
            {
                if (!m_assets.TryGetBuildingTemplateByType(b.Building, out var template)) continue;
                bool copies = b.RequiredCount > 1;
                int have = copies ? b.QualifyingCount : b.HighestLevel;
                int need = copies ? b.RequiredCount : b.RequiredLevel;
                string title = copies ? $"{template.Name}  Lv. {b.RequiredLevel}+" : template.Name;
                Checks.Add(new Row(title, (copies ? "" : "Lv. ") + $"{have} / {need}", b.Met, template.IconSmall));
                if (!b.Met && Task == null)
                {
                    Progress(have, need);
                    Building(b.Building, b.RequiredLevel);
                }
            }

            foreach (var site in status.Territory)
            {
                if (site.Check == TerritoryCheck.DistrictAccess)
                {
                    Checks.Add(new Row(site.District.ToString(), site.Met ? "Open" : "Locked", site.Met, m_art.BuildingRequirement));
                    if (!site.Met && Task == null) Building(BuildingType.MainBuilding, 3);
                }
                else
                    Site(site);
            }

            foreach (var stock in status.Stock)
            {
                // A matching stock and delivery condition is a single payment.
                if (!status.Delivery.Any(d => d.Resource == stock.Resource && d.Required == stock.Required))
                    Checks.Add(Resource(stock.Resource.ToString(), stock.Resource, stock.Current + stock.Contributed, stock.Required));
                if (!stock.Met && Task == null)
                    Supply(stock.Resource, stock.Current + stock.Contributed, stock.Required, false);
            }
            foreach (var produced in status.Produced)
            {
                Checks.Add(Resource($"{produced.Resource} produced", produced.Resource, produced.Current, produced.Required));
                if (!produced.Met && Task == null)
                    Supply(produced.Resource, produced.Current, produced.Required, true);
            }
            foreach (var line in status.Delivery)
            {
                if (line.Remaining == 0) continue;
                string label = line.Resource + (line.Reserve > 0 ? $" (+{line.Reserve} reserve)" : "");
                Costs.Add(Resource(label, line.Resource, line.Current, line.Remaining + line.Reserve));
                if (!line.Met && Task == null)
                    Supply(line.Resource, line.Current, line.Remaining + line.Reserve, false);
            }
            if (status.RequirementsMet && status.Delivery.Count > 0 &&
                (status.DeliveryAvailable || preview.AllowPartialDelivery &&
                    status.Delivery.Any(d => d.Remaining > 0 && d.Current >= d.Reserve + 1d)))
            {
                Ready = Review = true;
                Icon = m_art.Storage;
                Task = status.DeliveryAvailable ? "Deliver supplies" : "Contribute supplies";
                Action = "Review delivery";
                Hint = "Check the amounts before sending.";
                Count = "Ready";
                Fraction = 1;
            }

            Icon ??= m_art.BuildingRequirement;
            Task ??= "Saving progress";
            Count ??= status.IsReady ? "Done" : "View";
            Hint ??= "Progress updates after the city is saved.";
            Action ??= "Close";
        }

        private Row Resource(string label, GameResourceType type, double have, double need) =>
            new(label, $"{Amount(have)} / {Amount(need)}", have >= need, m_art.GetResource(type));

        private void Progress(double have, double need)
        {
            Count = $"{Amount(have)} / {Amount(need)}";
            Fraction = need > 0 ? Mathf.Clamp01((float)(have / need)) : 0;
        }

        private void Site(TerritoryProgress site)
        {
            string name = site.District == DistrictName.Ironworks ? "Ironworks Data Gate" : "Inner Ring B";
            bool busy = m_data.IsPlotReserved(site.PlotId);
            string state = site.Met ? "Open" : busy ? "In progress" : "Blocked";
            Checks.Add(new Row(name, state, site.Met, m_art.BuildingRequirement));
            // Show one site price at a time. Each plot has its own confirmation.
            if (site.Met || Clearance.Count != 0) return;
            if (busy)
            {
                if (Task == null) ShowWork(site.PlotId);
                return;
            }

            var (requirements, seconds) = m_data.PreviewClearance(site.PlotId);
            if (requirements?.Resources == null) return;
            ClearanceTitle = "CLEARANCE  /  " + WorkDisplay.Duration(seconds);
            foreach (var b in requirements.Buildings)
                if (b.Level < b.RequireLevel && !Preview.Status.Buildings.Any(item =>
                        item.Building == b.BuildingType && item.RequiredLevel >= b.RequireLevel))
                {
                    Checks.Add(new Row(b.Name, $"Lv. {b.Level} / {b.RequireLevel}", false, m_art.BuildingRequirement));
                    if (Task == null) Building(b.BuildingType, b.RequireLevel);
                }
            foreach (var cost in requirements.Resources)
            {
                Clearance.Add(Resource(cost.Name, cost.ResourceType, cost.Count, cost.RequireAmount));
                if (Task == null && cost.Count < cost.RequireAmount)
                    Supply(cost.ResourceType, cost.Count, cost.RequireAmount, false);
            }
            if (Task != null) return;
            if (!requirements.CanUpgrade)
            {
                ShowWork(null);
                return;
            }
            Task = site.District == DistrictName.Ironworks ? "Open Data Gate" : "Clear Inner Ring B";
            Hint = "Review the clearance cost at the site.";
            if (m_data.UserBuildingsData.TryGetBuildingModel(site.PlotId, out Target))
            {
                Ready = true;
                Count = "Ready";
                Fraction = 1;
                Action = site.District == DistrictName.Ironworks ? "Go to Ironworks" : "Go to City Core";
            }
        }

        private void ShowWork(string id)
        {
            Queue = true;
            Task = id == null ? "Crews busy" : "Check work";
            Hint = id == null ? "Wait for a free crew or waiting slot." : "This order is already in the work list.";
            Icon = m_art.WorkDuration;
            Action = "View work queue";
            var job = m_data.ActiveJobs.FirstOrDefault(j => j.PlotId == id);
            Count = job == null ? "Queue" : WorkDisplay.Clock(WorkDisplay.Seconds(job, m_data.UtcMilliseconds));
            Fraction = job == null ? 0 : (float)job.Progress(m_data.UtcMilliseconds);
        }

        private void Building(BuildingType type, int level)
        {
            if (!m_assets.TryGetBuildingTemplateByType(type, out var template)) return;
            Icon = template.IconSmall;
            var existing = m_data.UserBuildingsData.BuildingsMap.Values
                .Where(b => b.Template.BuildingContext.BuildingType == type && m_data.CanEnterDistrict(b.DistrictOwner))
                .OrderByDescending(b => b.Level).ThenByDescending(b => b.DistrictOwner == m_district)
                .FirstOrDefault(b => level == 0 || b.IsConstructing || b.Level < level);
            if (existing != null)
            {
                if (m_data.IsPlotReserved(existing.Id))
                {
                    ShowWork(existing.Id);
                    return;
                }
                Target = existing;
                Task = (level > 0 ? "Upgrade " : "Visit ") + template.Name;
                if (level > 0) Hint = $"Raise {template.Name} to Lv. {level}.";
                Action = $"View {template.Name}";
                return;
            }

            var order = m_data.QueuedJobs.FirstOrDefault(j => j.BuildingTemplateId == template.Id);
            if (order != null)
            {
                ShowWork(order.PlotId);
                return;
            }
            Task = "Build " + template.Name;
            var plot = m_data.UserPlaceHolderData.Values.Where(p => p.Status == PlaceHolderStatus.Unlocked &&
                    m_data.CanEnterDistrict(p.DistrictOwner) && !m_data.IsPlotReserved(p.Id))
                .OrderByDescending(p => p.DistrictOwner == m_district).FirstOrDefault();
            if (plot != null && m_data.UserBuildingsData.TryGetBuildingModel(plot.Id, out Target))
            {
                Create = type;
                Action = "Find a building site";
                Hint = $"Select a site for {template.Name}.";
            }
            else
            {
                Hint = "No free site. Free a plot or clear rubble.";
                Buildings = true;
                Action = "View buildings";
            }
        }

        private void Supply(GameResourceType type, double have, double need, bool lifetime)
        {
            Progress(have, need);
            m_balance ??= m_data.GetResourceBalance();
            var balance = m_balance.FirstOrDefault(r => r.Type == type);
            if (balance == null || !m_assets.TryGetBuildingTemplateByResourceType(type, out var producer)) return;
            var building = producer.BuildingContext.BuildingType;
            if (balance.Output.Entries.Count == 0)
            {
                Building(building, 0);
                return;
            }

            double missing = need - have;
            double rate = lifetime ? balance.Production : balance.Net;
            if (balance.Stored >= balance.Capacity || !lifetime && need > balance.Capacity)
            {
                Building(BuildingType.Warehouse, 0);
                Hint = $"Spend {type} or expand storage to make room.";
            }
            else if (rate <= 0)
            {
                var input = m_balance.FirstOrDefault(r => r.Input.Entries.Any(e =>
                    e.Building.Template.BuildingContext.BuildingType == building && e.Limit == RateLimit.Input &&
                    e.Actual < e.Target && r.Stored + r.Production / 60f < e.Target / 60f));
                if (input != null && m_assets.TryGetBuildingTemplateByResourceType(input.Type, out var supplier))
                {
                    Building(supplier.BuildingContext.BuildingType, 0);
                    Task = $"Need {input.Type}";
                    Hint = $"{producer.Name} needs {input.Type}. Restore its supply.";
                }
                else
                {
                    Building(building, 0);
                    Hint = $"No {type} gain. Check inputs and consumption.";
                }
            }
            else
            {
                Building(building, 0);
                if (Queue) return;
                Task = (lifetime ? "Produce " : "Collect ") + type;
                Hint = $"{Amount(Math.Ceiling(missing))} more {type} needed.";
                if (balance.Net > 0)
                    Hint += $" About {WorkDisplay.Clock((long)Math.Ceiling(missing * 60 / rate))} at this rate.";
            }
        }
    }
}

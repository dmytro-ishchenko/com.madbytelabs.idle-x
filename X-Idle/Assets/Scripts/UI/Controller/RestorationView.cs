using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys;
using System;
using System.Collections.Generic;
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
        internal enum TaskKind { None, Delivery, Clearance, Work, Building, Construction, Supply, Saving }
        internal TaskKind Kind { get; private set; }
        internal string Task { get; private set; }
        internal string Hint, Action, Count;
        internal Sprite Icon;
        internal float Fraction;
        internal BuildingModel Target;
        internal BuildingType? Create;
        internal bool Review, Queue, Ready, Buildings;
        internal string Protocol => Loc.Get(K.Restoration.Protocol.Progress, Preview.Step, Preview.Total);

        private void SetTask(TaskKind kind, string caption)
        {
            Kind = kind;
            Task = caption;
        }

        internal static string Amount(double value) => UiFormat.Whole(value);

        internal RestorationView(IApplicationData data, DistrictName? district, RestorationPreview preview)
        {
            m_data = data;
            m_district = district;
            Preview = preview;
            m_assets = Resources.Load<AssetLibrary>("AssetLibrary");
            var status = preview.Status;
            var separator = Loc.Get(K.Restoration.Reward.Separator);
            var modifiers = string.Join(separator, preview.Modifiers.Select(m => m.Kind switch
            {
                ModifierKind.EnergyProductionPercent => Loc.Get(K.Restoration.Reward.Energy, m.Value),
                ModifierKind.StoragePercent => Loc.Get(K.Restoration.Reward.Storage, m.Value),
                ModifierKind.RecipeWaterSavingPercent => Loc.Get(K.Restoration.Reward.Water, m.Value),
                ModifierKind.OfflineHoursAdded => Loc.Get(K.Restoration.Reward.Hours, m.Value),
                ModifierKind.NewBuildingDiscountPercent => Loc.Get(K.Restoration.Reward.Cost, m.Value),
                _ => Loc.Get(K.Restoration.Reward.Production, m.Value)
            }));
            var unlocks = string.Join(separator, preview.Unlocks.Select(u => u.Kind switch
            {
                UnlockKind.MinimumCrews => Loc.Get(K.Restoration.Reward.Crews, u.Value),
                UnlockKind.MinimumQueueSlots => Loc.Get(K.Restoration.Reward.Slots, u.Value),
                UnlockKind.RestoredHeadquarters => Loc.Get(K.Restoration.Reward.Headquarters),
                _ => Loc.Get(K.Common.Archive)
            }));
            Reward = modifiers.Length == 0 ? unlocks : unlocks.Length == 0 ? modifiers :
                Loc.Get(K.Restoration.Reward.Summary, modifiers, unlocks);

            foreach (var b in status.Buildings)
            {
                if (!m_assets.TryGetBuildingTemplateByType(b.Building, out var template)) continue;
                bool copies = b.RequiredCount > 1;
                int have = copies ? b.QualifyingCount : b.HighestLevel;
                int need = copies ? b.RequiredCount : b.RequiredLevel;
                string name = UiNames.Building(b.Building);
                string title = copies ? Loc.Get(K.Restoration.RequiredLevel, name, b.RequiredLevel) : name;
                string value = Loc.Get(copies ? K.Common.Number.Progress : K.Common.LevelProgress, have, need);
                Checks.Add(new Row(title, value, b.Met, template.IconSmall));
                if (!b.Met && Kind == TaskKind.None)
                {
                    Progress(have, need);
                    Building(b.Building, b.RequiredLevel);
                }
            }

            foreach (var site in status.Territory)
            {
                if (site.Check == TerritoryCheck.DistrictAccess)
                {
                    Checks.Add(new Row(UiNames.District(site.District), site.Met ? Loc.Get(K.Common.Open) : Loc.Get(K.Common.Locked), site.Met, m_art.BuildingRequirement));
                    if (!site.Met && Kind == TaskKind.None) Building(BuildingType.MainBuilding, Data.Utility.DataUtility.IronworksHeadquartersLevel);
                }
                else
                    Site(site);
            }

            foreach (var stock in status.Stock)
            {
                // A matching stock and delivery condition is a single payment.
                if (!status.Delivery.Any(d => d.Resource == stock.Resource && d.Required == stock.Required))
                    Checks.Add(Resource(UiNames.Resource(stock.Resource), stock.Resource, stock.Current + stock.Contributed, stock.Required));
                if (!stock.Met && Kind == TaskKind.None)
                    Supply(stock.Resource, stock.Current + stock.Contributed, stock.Required, false);
            }
            foreach (var produced in status.Produced)
            {
                Checks.Add(Resource(Loc.Get(K.Restoration.Produced, UiNames.Resource(produced.Resource)), produced.Resource, produced.Current, produced.Required));
                if (!produced.Met && Kind == TaskKind.None)
                    Supply(produced.Resource, produced.Current, produced.Required, true);
            }
            foreach (var line in status.Delivery)
            {
                if (line.Remaining == 0) continue;
                string name = UiNames.Resource(line.Resource);
                string label = line.Reserve > 0 ? Loc.Get(K.Restoration.Reserve, name, Amount(line.Reserve)) : name;
                Costs.Add(Resource(label, line.Resource, line.Current, line.Remaining + line.Reserve));
                if (!line.Met && Kind == TaskKind.None)
                    Supply(line.Resource, line.Current, line.Remaining + line.Reserve, false);
            }
            if (status.RequirementsMet && status.Delivery.Count > 0 &&
                (status.DeliveryAvailable || preview.AllowPartialDelivery &&
                    status.Delivery.Any(d => d.Remaining > 0 && d.Current >= d.Reserve + 1d)))
            {
                Ready = Review = true;
                Icon = m_art.Storage;
                SetTask(TaskKind.Delivery, status.DeliveryAvailable ? Loc.Get(K.Restoration.Delivery.Full) : Loc.Get(K.Restoration.Delivery.Partial));
                Action = Loc.Get(K.Restoration.Delivery.Review);
                Hint = Loc.Get(K.Restoration.Delivery.Check);
                Count = Loc.Get(K.Restoration.Ready);
                Fraction = 1;
            }

            Icon ??= m_art.BuildingRequirement;
            if (Kind == TaskKind.None) SetTask(TaskKind.Saving, Loc.Get(K.Restoration.Saving));
            Count ??= status.IsReady ? Loc.Get(K.Restoration.Done) : Loc.Get(K.Restoration.View);
            Hint ??= Loc.Get(K.Restoration.SavedHint);
            Action ??= Loc.Get(K.Common.Close);
        }

        private Row Resource(string label, GameResourceType type, double have, double need) =>
            new(label, UiFormat.Progress(Amount(have), Amount(need)), have >= need, m_art.GetResource(type));

        private void Progress(double have, double need)
        {
            Count = UiFormat.Progress(Amount(have), Amount(need));
            Fraction = need > 0 ? Mathf.Clamp01((float)(have / need)) : 0;
        }

        private void Site(TerritoryProgress site)
        {
            string name = site.District == DistrictName.Ironworks ? Loc.Get(K.Restoration.Gate) : Loc.Get(K.Restoration.Ring);
            bool busy = m_data.IsPlotReserved(site.PlotId);
            string state = site.Met ? Loc.Get(K.Common.Open) : busy ? Loc.Get(K.Restoration.Progress) : Loc.Get(K.Common.Blocked);
            Checks.Add(new Row(name, state, site.Met, m_art.BuildingRequirement));
            // Show one site price at a time. Each plot has its own confirmation.
            if (site.Met || Clearance.Count != 0) return;
            if (busy)
            {
                if (Kind == TaskKind.None) ShowWork(site.PlotId);
                return;
            }

            var (requirements, seconds) = m_data.PreviewClearance(site.PlotId);
            if (requirements?.Resources == null) return;
            ClearanceTitle = Loc.Get(K.Restoration.Clearance, WorkDisplay.Duration(seconds));
            foreach (var b in requirements.Buildings)
                if (b.Level < b.RequireLevel && !Preview.Status.Buildings.Any(item =>
                        item.Building == b.BuildingType && item.RequiredLevel >= b.RequireLevel))
                {
                    Checks.Add(new Row(UiNames.Building(b.BuildingType), Loc.Get(K.Common.LevelProgress, b.Level, b.RequireLevel), false, m_art.BuildingRequirement));
                    if (Kind == TaskKind.None) Building(b.BuildingType, b.RequireLevel);
                }
            foreach (var cost in requirements.Resources)
            {
                Clearance.Add(Resource(UiNames.Resource(cost.ResourceType), cost.ResourceType, cost.Count, cost.RequireAmount));
                if (Kind == TaskKind.None && cost.Count < cost.RequireAmount)
                    Supply(cost.ResourceType, cost.Count, cost.RequireAmount, false);
            }
            if (Kind != TaskKind.None) return;
            if (!requirements.CanUpgrade)
            {
                ShowWork(null);
                return;
            }
            SetTask(TaskKind.Clearance, site.District == DistrictName.Ironworks ? Loc.Get(K.Restoration.OpenGate) : Loc.Get(K.Restoration.ClearRing));
            Hint = Loc.Get(K.Restoration.ClearHint);
            if (m_data.UserBuildingsData.TryGetBuildingModel(site.PlotId, out Target))
            {
                Ready = true;
                Count = Loc.Get(K.Restoration.Ready);
                Fraction = 1;
                Action = site.District == DistrictName.Ironworks ? Loc.Get(K.Restoration.GoIndustry) : Loc.Get(K.Restoration.GoCore);
            }
        }

        private void ShowWork(string id)
        {
            Queue = true;
            SetTask(TaskKind.Work, id == null ? Loc.Get(K.Restoration.Busy) : Loc.Get(K.Restoration.CheckWork));
            Hint = id == null ? Loc.Get(K.Restoration.Wait) : Loc.Get(K.Restoration.Queued);
            Icon = m_art.WorkDuration;
            Action = Loc.Get(K.Restoration.ViewQueue);
            var job = m_data.ActiveJobs.FirstOrDefault(j => j.PlotId == id);
            Count = job == null ? Loc.Get(K.Restoration.Queue) : WorkDisplay.Clock(WorkDisplay.Seconds(job, m_data.UtcMilliseconds));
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
                SetTask(TaskKind.Building, Loc.Get(level > 0 ? K.Restoration.Upgrade : K.Restoration.Visit, UiNames.Building(type)));
                if (level > 0) Hint = Loc.Get(K.Restoration.Raise, UiNames.Building(type), level);
                Action = Loc.Get(K.Restoration.Inspect, UiNames.Building(type));
                return;
            }

            var order = m_data.QueuedJobs.FirstOrDefault(j => j.BuildingTemplateId == template.Id);
            if (order != null)
            {
                ShowWork(order.PlotId);
                return;
            }
            SetTask(TaskKind.Construction, Loc.Get(K.Restoration.Build, UiNames.Building(type)));
            var plot = m_data.UserPlaceHolderData.Values.Where(p => p.Status == PlaceHolderStatus.Unlocked &&
                    m_data.CanEnterDistrict(p.DistrictOwner) && !m_data.IsPlotReserved(p.Id))
                .OrderByDescending(p => p.DistrictOwner == m_district).FirstOrDefault();
            if (plot != null && m_data.UserBuildingsData.TryGetBuildingModel(plot.Id, out Target))
            {
                Create = type;
                Action = Loc.Get(K.Restoration.Find);
                Hint = Loc.Get(K.Restoration.Select, UiNames.Building(type));
            }
            else
            {
                Hint = Loc.Get(K.Restoration.NoSite);
                Buildings = true;
                Action = Loc.Get(K.Restoration.Buildings);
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
                Hint = Loc.Get(K.Restoration.Expand, UiNames.Resource(type));
            }
            else if (rate <= 0)
            {
                var input = m_balance.FirstOrDefault(r => r.Input.Entries.Any(e =>
                    e.Building.Template.BuildingContext.BuildingType == building && e.Limit == RateLimit.Input &&
                    e.Actual < e.Target && r.Stored + r.Production / 60f < e.Target / 60f));
                if (input != null && m_assets.TryGetBuildingTemplateByResourceType(input.Type, out var supplier))
                {
                    Building(supplier.BuildingContext.BuildingType, 0);
                    SetTask(TaskKind.Supply, Loc.Get(K.Restoration.Need, UiNames.Resource(input.Type)));
                    Hint = Loc.Get(K.Restoration.Supply, UiNames.Building(building), UiNames.Resource(input.Type));
                }
                else
                {
                    Building(building, 0);
                    Hint = Loc.Get(K.Restoration.Stalled, UiNames.Resource(type));
                }
            }
            else
            {
                Building(building, 0);
                if (Queue) return;
                SetTask(TaskKind.Supply, Loc.Get(lifetime ? K.Restoration.Produce : K.Restoration.Collect, UiNames.Resource(type)));
                Hint = Loc.Get(K.Restoration.Missing, Amount(Math.Ceiling(missing)), UiNames.Resource(type));
                if (balance.Net > 0)
                    Hint = Loc.Get(K.Restoration.Estimate, Hint, WorkDisplay.Clock((long)Math.Ceiling(missing * 60 / rate)));
            }
        }
    }
}

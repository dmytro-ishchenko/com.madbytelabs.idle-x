using System;
using System.Collections.Generic;
using System.Linq;
using Data.ContentLibrary;
using Data.ContentLibrary.Templates;
using Data.ContentLibrary.Templates.Placeholder;
using Data.Enum;
using Data.Events;
using Data.Factory;
using Data.Model;
using Data.Narrative;
using Data.Restoration;
using Data.Utility;

namespace Data.Processor
{
    internal sealed class ConstructionScheduler
    {
        private readonly UserData m_user;
        private readonly IAssetLibrary m_assets;
        private readonly IPlaceholderMapTemplate m_plots;
        private readonly ConstructionBalanceTemplate m_balance;
        private readonly List<ConstructionJob> m_active;
        private readonly List<ConstructionJob> m_queue;

        internal ConstructionScheduler(UserData user, IAssetLibrary assets, IPlaceholderMapTemplate plots,
            ConstructionBalanceTemplate balance)
        {
            m_user = user;
            m_assets = assets;
            m_plots = plots;
            m_balance = balance;
            m_active = user.ActiveJobs;
            m_queue = user.QueuedJobs;
            ActiveJobs = m_active.AsReadOnly();
            QueuedJobs = m_queue.AsReadOnly();
            RefreshUnlocks();
        }

        private IReadOnlyDictionary<string, PlaceholderModel> Plots => m_user.UserPlaceHolderData.PlaceHolderDataMap;
        internal IReadOnlyList<ConstructionJob> ActiveJobs { get; }
        internal IReadOnlyList<ConstructionJob> QueuedJobs { get; }
        private readonly Queue<ConstructionJob> m_changes = new();
        internal bool TryDequeueChange(out ConstructionJob job) => m_changes.TryDequeue(out job);
        internal (int Crews, int QueueSlots) WorkUnlocks { get; private set; }
        internal int CrewCount => Math.Max(m_balance.CrewCount, WorkUnlocks.Crews);
        internal int QueueCapacity => Math.Max(m_balance.QueueCapacity, WorkUnlocks.QueueSlots);
        private bool HasCrew => m_active.Count < CrewCount;
        internal bool HasSpace => HasCrew || m_queue.Count < QueueCapacity;

        // Bind before offline catch-up. Only committed grants can raise the city-wide minima.
        internal bool RefreshUnlocks()
        {
            var completed = m_user.Restoration?.Completed;
            if (completed == null)
                return false;

            var previous = (CrewCount, QueueCapacity);
            int crews = 0, slots = 0;
            foreach (var entry in completed)
            foreach (var grant in entry.Unlocks)
            {
                if (grant.Kind == UnlockKind.MinimumCrews)
                    crews = Math.Max(crews, grant.Value);
                else if (grant.Kind == UnlockKind.MinimumQueueSlots)
                    slots = Math.Max(slots, grant.Value);
            }
            WorkUnlocks = (crews, slots);
            return previous != (CrewCount, QueueCapacity);
        }

        internal bool IsReserved(string plotId)
        {
            foreach (var job in m_active)
                if (job.PlotId == plotId)
                    return true;
            foreach (var job in m_queue)
                if (job.PlotId == plotId)
                    return true;
            return false;
        }

        internal int PendingCopies(string templateId)
        {
            int count = 0;
            foreach (var job in m_queue)
                if (job.Kind == ConstructionJobKind.Build && job.BuildingTemplateId == templateId)
                    count++;
            return count;
        }

        internal bool TrySubmit(DistrictName district, BuildingProcessEventArgs args, long nowUtcMs)
        {
            if (string.IsNullOrEmpty(args?.BuildingId) || !HasSpace || IsReserved(args.BuildingId) ||
                !Plots.TryGetValue(args.BuildingId, out var plot) || plot.DistrictOwner != district)
                return false;

            if (args.BuildingActionType == BuildingActionType.CreateBuildingRequest)
            {
                if (string.IsNullOrEmpty(args.TemplateId) ||
                    !m_assets.TryGetBuildingTemplate(args.TemplateId, out var template) ||
                    !BuildingFactory.CanBuildOn(m_user, plot, template, PendingCopies(template.Id)))
                    return false;

                return Admit(ConstructionJob.QueueBuild(plot, template, nowUtcMs), nowUtcMs);
            }

            return BuildingFactory.MatchesUpgradeRequest(m_user, args, out var building) &&
                   Admit(ConstructionJob.QueueUpgrade(building, nowUtcMs), nowUtcMs);
        }

        internal bool TryClear(PlaceholderModel plot, long nowUtcMs)
        {
            return HasSpace && plot.HasRubble && !IsReserved(plot.Id) &&
                   Admit(ConstructionJob.QueueClear(plot, nowUtcMs), nowUtcMs);
        }

        private bool Admit(ConstructionJob job, long nowUtcMs)
        {
            if (HasCrew)
                return TryStart(job, nowUtcMs);

            // A queued order reserves a plot and a copy, never inventory.
            if (!TryQuote(job, out _, out var costs, PendingCopies(job.BuildingTemplateId)) ||
                costs.Any(cost => cost.Amount > m_user.UserResources.GetGameResourceValue(cost.Type)))
                return false;

            m_queue.Add(job);
            m_changes.Enqueue(job);
            return true;
        }

        private bool TryQuote(ConstructionJob job, out int seconds,
            out IEnumerable<(GameResourceType Type, float Amount)> costs, int reservedCopies = 0)
        {
            seconds = 0;
            costs = null;
            if (!Plots.TryGetValue(job.PlotId, out var plot) || plot.DistrictOwner != job.DistrictOwner)
                return false;

            var buildings = m_user.UserBuildingsData;
            switch (job.Kind)
            {
                case ConstructionJobKind.Build:
                    if (!m_assets.TryGetBuildingTemplate(job.BuildingTemplateId, out var template) ||
                        !BuildingFactory.CanBuildOn(m_user, plot, template) ||
                        !m_balance.TryGetBuildSeconds(template.BuildingContext.BuildingType, out seconds))
                        return false;

                    costs = DataUtility.GetCreateCosts(buildings, template, reservedCopies);
                    return costs != null;

                case ConstructionJobKind.Upgrade:
                    if (plot.Status != PlaceHolderStatus.Occupied || plot.TemplateId != job.BuildingTemplateId ||
                        !buildings.TryGetBuildingModel(job.PlotId, out var building) ||
                        building.Template.Id != plot.TemplateId || building.DistrictOwner != job.DistrictOwner ||
                        building.Level != job.CurrentLevel || !DataUtility.MeetsUpgradeRequirements(buildings, building) ||
                        !m_balance.TryGetUpgradeSeconds(building.Template.BuildingContext.BuildingType,
                            job.TargetLevel, out seconds) ||
                        !DataUtility.TryGetUpgradeCosts(building, out var upgrade))
                        return false;

                    costs = upgrade.Select(cost => (cost.Key, cost.Value));
                    return true;

                case ConstructionJobKind.ClearRubble:
                    if (!m_balance.TryGetClearSeconds(plot, out seconds) ||
                        !DataUtility.TryGetUnlockCosts(plot.Id, m_plots, m_user, job.DistrictOwner, out _, out var clear))
                        return false;

                    costs = clear.Select(cost => (cost.Key, cost.Value));
                    return true;

                default:
                    return false;
            }
        }

        private bool TryStart(ConstructionJob job, long nowUtcMs)
        {
            if (!TryQuote(job, out int seconds, out var costs) ||
                !job.TryStart(nowUtcMs, seconds, m_user.UserResources, costs))
                return false;

            m_queue.Remove(job);
            m_active.Add(job);
            var buildings = m_user.UserBuildingsData;
            if (job.Kind == ConstructionJobKind.Build)
            {
                m_assets.TryGetBuildingTemplate(job.BuildingTemplateId, out var template);
                BuildingFactory.ApplyBuild(m_user, Plots[job.PlotId], template, nowUtcMs, seconds);
            }
            else
            {
                var status = job.Kind == ConstructionJobKind.Upgrade
                    ? ConstructionStatus.Upgrading : ConstructionStatus.ClearingRubble;
                buildings.StartWork(buildings.BuildingsMap[job.PlotId], status, nowUtcMs, seconds);
            }

            m_changes.Enqueue(job);
            return true;
        }

        internal bool TryCancel(string jobId)
        {
            var job = m_queue.Find(item => item.JobId == jobId);
            if (job == null || !job.TryCancel())
                return false;

            m_queue.Remove(job);
            m_changes.Enqueue(job);
            return true;
        }

        private bool CompleteDue(long nowUtcMs, bool offline)
        {
            bool changed = m_user.UserBuildingsData.CompleteDue(nowUtcMs);
            for (int i = 0; i < m_active.Count;)
            {
                var job = m_active[i];
                if (!job.TryComplete(nowUtcMs))
                {
                    i++;
                    continue;
                }

                m_active.RemoveAt(i);
                var plot = Plots[job.PlotId];
                var completed = NarrativeEvent.Completed(job, plot,
                    m_user.UserBuildingsData.BuildingsMap[job.PlotId], offline);
                if (job.Kind == ConstructionJobKind.ClearRubble)
                    DataUtility.ApplyUnlock(m_user, plot);

                m_user.Narrative.TryRecord(completed);
                m_changes.Enqueue(job);
                changed = true;
            }
            return changed;
        }

        // Between work changes only stocks can unblock an order. Quote once per batch,
        // then let the regular dispatcher revalidate and charge at the first affordable tick.
        internal Func<bool> WatchWaitingCosts()
        {
            if (!HasCrew || m_queue.Count == 0)
                return null;

            var prices = new List<(GameResourceType Type, float Amount)[]>();
            foreach (var job in m_queue)
                if (TryQuote(job, out _, out var costs))
                    prices.Add(costs.ToArray());

            bool CanAffordAny()
            {
                foreach (var price in prices)
                {
                    bool affordable = true;
                    foreach (var (type, amount) in price)
                        if (amount > m_user.UserResources.GetGameResourceValue(type))
                        {
                            affordable = false;
                            break;
                        }
                    if (affordable)
                        return true;
                }
                return false;
            }

            return prices.Count > 0 ? CanAffordAny : null;
        }

        internal bool Advance(long nowUtcMs, bool retryWaiting, bool offline = false)
        {
            bool changed = CompleteDue(nowUtcMs, offline);
            // Frame updates need only check deadlines. Retry blocked jobs on production ticks and commands.
            if (!changed && !retryWaiting)
                return false;

            // A blocked order keeps its position while later affordable jobs can use idle crews.
            for (int i = 0; HasCrew && i < m_queue.Count;)
            {
                if (TryStart(m_queue[i], nowUtcMs))
                    changed = true;
                else
                    i++;
            }
            return changed;
        }
    }
}

using System;
using System.Collections.Generic;
using Data.Enum;
using Data.Interface;
using Data.Persistent;

namespace Data.Model
{
    public enum ConstructionJobKind
    {
        Build,
        Upgrade,
        ClearRubble
    }

    public enum ConstructionJobState
    {
        Queued,
        Active,
        Completed,
        Cancelled
    }

    public sealed class ConstructionJob
    {
        private ConstructionJob(ConstructionJobKind kind, DistrictName district, string plotId,
            string buildingTemplateId, int currentLevel, int targetLevel, long queuedAtUtcMs, string jobId = null)
        {
            if (string.IsNullOrWhiteSpace(plotId))
                throw new ArgumentException("A plot ID is required.", nameof(plotId));
            if (kind != ConstructionJobKind.ClearRubble && string.IsNullOrWhiteSpace(buildingTemplateId))
                throw new ArgumentException("A building template ID is required.", nameof(buildingTemplateId));
            if (queuedAtUtcMs < 0)
                throw new ArgumentOutOfRangeException(nameof(queuedAtUtcMs));

            JobId = jobId ?? Guid.NewGuid().ToString("N");
            Kind = kind;
            DistrictOwner = district;
            PlotId = plotId;
            BuildingTemplateId = buildingTemplateId;
            CurrentLevel = currentLevel;
            TargetLevel = targetLevel;
            QueuedAtUtcMs = queuedAtUtcMs;
        }

        public string JobId { get; }
        public ConstructionJobKind Kind { get; }
        public DistrictName DistrictOwner { get; }
        public string PlotId { get; }
        public string BuildingTemplateId { get; }
        public int CurrentLevel { get; }
        public int TargetLevel { get; }
        public long QueuedAtUtcMs { get; }
        public ConstructionJobState State { get; private set; } = ConstructionJobState.Queued;
        public long StartedAtUtcMs { get; private set; }
        public long CompletesAtUtcMs { get; private set; }
        public long DurationMs => CompletesAtUtcMs - StartedAtUtcMs;
        public bool PaymentSettled => State is ConstructionJobState.Active or ConstructionJobState.Completed;

        internal ConstructionJobSaveModel ToSave() => new()
        {
            JobId = JobId, Kind = Kind, State = State, DistrictOwner = DistrictOwner,
            PlotId = PlotId, BuildingTemplateId = BuildingTemplateId,
            CurrentLevel = CurrentLevel, TargetLevel = TargetLevel,
            QueuedAtUtcMs = QueuedAtUtcMs, StartedAtUtcMs = StartedAtUtcMs, CompletesAtUtcMs = CompletesAtUtcMs
        };

        // Active orders were paid before the checkpoint. Restoring one never calls TryStart.
        internal static ConstructionJob Restore(ConstructionJobSaveModel data) =>
            new(data.Kind, data.DistrictOwner, data.PlotId, data.BuildingTemplateId, data.CurrentLevel,
                data.TargetLevel, data.QueuedAtUtcMs, data.JobId)
            {
                State = data.State,
                StartedAtUtcMs = data.StartedAtUtcMs,
                CompletesAtUtcMs = data.CompletesAtUtcMs
            };

        // Older checkpoints store only the paid operation and its deadline.
        internal static ConstructionJob FromRunning(BuildingModel site, int durationSeconds, long checkpointMs)
        {
            var kind = site.Construction switch
            {
                ConstructionStatus.Building => ConstructionJobKind.Build,
                ConstructionStatus.Upgrading => ConstructionJobKind.Upgrade,
                ConstructionStatus.ClearingRubble => ConstructionJobKind.ClearRubble,
                _ => throw new ArgumentException("No work on this site.", nameof(site))
            };
            // A shorter balance after an update must not put a paid start in the future.
            long start = Math.Clamp(site.CompletesAtUtcMs - durationSeconds * 1000L, 0, checkpointMs);
            int level = kind == ConstructionJobKind.Upgrade ? site.Level : 0;
            bool clear = kind == ConstructionJobKind.ClearRubble;
            return new ConstructionJob(kind, site.DistrictOwner, site.Id, clear ? null : site.Template.Id,
                level, clear ? 0 : level + 1, start)
            {
                State = ConstructionJobState.Active,
                StartedAtUtcMs = start,
                CompletesAtUtcMs = site.CompletesAtUtcMs
            };
        }

        internal static ConstructionJob QueueBuild(PlaceholderModel plot, IBuildingTemplate template, long nowUtcMs)
        {
            if (plot.Status != PlaceHolderStatus.Unlocked)
                throw new ArgumentException("Construction requires an open plot.", nameof(plot));
            if (template.BuildingContext.BuildingType is BuildingType.MainBuilding or BuildingType.DestroyedBuilding)
                throw new ArgumentException("This template cannot be built.", nameof(template));

            return new ConstructionJob(ConstructionJobKind.Build, plot.DistrictOwner, plot.Id,
                template.Id, 0, 1, nowUtcMs);
        }

        internal static ConstructionJob QueueUpgrade(BuildingModel building, long nowUtcMs)
        {
            var context = building.Template.BuildingContext;
            if (building.IsBusy || context.BuildingType == BuildingType.DestroyedBuilding ||
                building.Level < 1 || building.Level >= context.MaxLevel)
                throw new ArgumentException("The building cannot be upgraded.", nameof(building));

            return new ConstructionJob(ConstructionJobKind.Upgrade, building.DistrictOwner, building.Id,
                building.Template.Id, building.Level, building.Level + 1, nowUtcMs);
        }

        internal static ConstructionJob QueueClear(PlaceholderModel plot, long nowUtcMs)
        {
            if (!plot.HasRubble)
                throw new ArgumentException("Clearance requires rubble.", nameof(plot));

            return new ConstructionJob(ConstructionJobKind.ClearRubble, plot.DistrictOwner, plot.Id,
                null, 0, 0, nowUtcMs);
        }

        // The scheduler supplies the current price and duration only when a crew is available.
        internal bool TryStart(long nowUtcMs, int durationSeconds, UserResources resources,
            IEnumerable<(GameResourceType Type, float Amount)> costs)
        {
            long durationMs = durationSeconds * 1000L;
            if (State != ConstructionJobState.Queued || nowUtcMs < QueuedAtUtcMs ||
                durationMs <= 0 || nowUtcMs > long.MaxValue - durationMs ||
                costs == null || !resources.TrySpend(costs))
                return false;

            StartedAtUtcMs = nowUtcMs;
            CompletesAtUtcMs = nowUtcMs + durationMs;
            State = ConstructionJobState.Active;
            return true;
        }

        public long RemainingMs(long nowUtcMs)
        {
            if (State != ConstructionJobState.Active || nowUtcMs >= CompletesAtUtcMs)
                return 0;

            return CompletesAtUtcMs - Math.Max(StartedAtUtcMs, nowUtcMs);
        }

        public double Progress(long nowUtcMs)
        {
            if (State == ConstructionJobState.Completed)
                return 1;

            return State == ConstructionJobState.Active ? 1d - (double)RemainingMs(nowUtcMs) / DurationMs : 0;
        }

        internal bool TryComplete(long nowUtcMs)
        {
            if (State != ConstructionJobState.Active || nowUtcMs < CompletesAtUtcMs)
                return false;

            State = ConstructionJobState.Completed;
            return true;
        }

        internal bool TryCancel()
        {
            if (State != ConstructionJobState.Queued)
                return false;

            State = ConstructionJobState.Cancelled;
            return true;
        }
    }
}

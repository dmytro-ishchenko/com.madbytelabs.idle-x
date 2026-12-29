using System;
using Data.Enum;
using Data.Model;

namespace Data.Narrative
{
    internal enum NarrativeEventKind { Built, Upgraded, Dismantled, RubbleCleared, HeadquartersIntroduced }
    internal enum NarrativeEventSource { Player, OfflineCompletion, CityEntry }

    // Store values only. Buildings are reused when their plot is cleared, dismantled or rebuilt.
    internal sealed class NarrativeEvent
    {
        public const string HeadquartersKey = "intro.MainBuilding";

        public string EventId { get; }
        public NarrativeEventKind Kind { get; }
        public string EventKey { get; }
        public NarrativeEventSource Source { get; }
        public long OccurredAtUtcMs { get; }
        public DistrictName District { get; }
        public string PlotId { get; }
        public PlaceHolderType PlotType { get; }
        public PlaceHolderStatus PreviousPlotStatus { get; }
        public BuildingType? Type { get; }
        public string TemplateId { get; }
        public string InstanceId { get; }
        public int PreviousLevel { get; }
        public int TargetLevel { get; }
        public int CycleId { get; } = 1;
        public int ContentVersion { get; } = NarrativeCatalog.CurrentContentVersion;

        private NarrativeEvent(string eventId, NarrativeEventKind kind, NarrativeEventSource source,
            long timeMs, PlaceholderModel plot, BuildingModel building, int previousLevel, int targetLevel)
        {
            EventId = eventId;
            Kind = kind;
            Source = source;
            OccurredAtUtcMs = timeMs;
            District = plot.DistrictOwner;
            PlotId = plot.Id;
            PlotType = plot.PlaceHolderType;
            // A build reserves its unlocked plot by changing it to Occupied at paid start.
            PreviousPlotStatus = kind == NarrativeEventKind.Built ? PlaceHolderStatus.Unlocked : plot.Status;
            Type = building?.Template.BuildingContext.BuildingType;
            TemplateId = building?.Template.Id;
            InstanceId = building?.Id;
            PreviousLevel = previousLevel;
            TargetLevel = targetLevel;
            EventKey = kind switch
            {
                NarrativeEventKind.Built => $"build.{Type}",
                NarrativeEventKind.Upgraded => FormattableString.Invariant($"upgrade.{Type}.{targetLevel}"),
                NarrativeEventKind.Dismantled => $"dismantle.{Type}",
                NarrativeEventKind.RubbleCleared => "clear.rubble",
                NarrativeEventKind.HeadquartersIntroduced => HeadquartersKey,
                _ => throw new ArgumentOutOfRangeException(nameof(kind))
            };
        }

        internal static NarrativeEvent Completed(ConstructionJob job, PlaceholderModel plot,
            BuildingModel building, bool offline)
        {
            if (job.State != ConstructionJobState.Completed)
                throw new InvalidOperationException("Narrative capture requires completed work.");

            var kind = job.Kind switch
            {
                ConstructionJobKind.Build => NarrativeEventKind.Built,
                ConstructionJobKind.Upgrade => NarrativeEventKind.Upgraded,
                ConstructionJobKind.ClearRubble => NarrativeEventKind.RubbleCleared,
                _ => throw new ArgumentOutOfRangeException(nameof(job))
            };
            return new NarrativeEvent(job.JobId, kind,
                offline ? NarrativeEventSource.OfflineCompletion : NarrativeEventSource.Player,
                job.CompletesAtUtcMs, plot, kind == NarrativeEventKind.RubbleCleared ? null : building,
                job.CurrentLevel, job.TargetLevel);
        }

        internal static NarrativeEvent Dismantled(PlaceholderModel plot, BuildingModel building, long nowMs) =>
            new(Guid.NewGuid().ToString("N"), NarrativeEventKind.Dismantled, NarrativeEventSource.Player,
                nowMs, plot, building, building.Level, 0);

        internal static NarrativeEvent Introduced(PlaceholderModel plot, BuildingModel headquarters, long nowMs) =>
            new(HeadquartersKey, NarrativeEventKind.HeadquartersIntroduced, NarrativeEventSource.CityEntry,
                nowMs, plot, headquarters, headquarters.Level, headquarters.Level);
    }
}

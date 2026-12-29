using System;
using Data.Enum;
using Data.Model;
using Newtonsoft.Json;

namespace Data.Narrative
{
    internal enum NarrativeEventKind { Built, Upgraded, Dismantled, RubbleCleared, HeadquartersIntroduced }
    internal enum NarrativeEventSource { Player, OfflineCompletion, CityEntry }

    // Store values only. Buildings are reused when their plot is cleared, dismantled or rebuilt.
    [JsonObject(ItemRequired = Required.Always)]
    internal sealed class NarrativeEvent
    {
        public const string HeadquartersKey = "intro.MainBuilding";

        public string EventId { get; }
        public NarrativeEventKind Kind { get; }
        [JsonIgnore] public string EventKey { get; }
        public NarrativeEventSource Source { get; }
        public long OccurredAtUtcMs { get; }
        public DistrictName District { get; }
        public string PlotId { get; }
        public PlaceHolderType PlotType { get; }
        public PlaceHolderStatus PreviousPlotStatus { get; }
        [JsonProperty(Required = Required.AllowNull)] public BuildingType? Type { get; }
        [JsonProperty(Required = Required.AllowNull)] public string TemplateId { get; }
        [JsonProperty(Required = Required.AllowNull)] public string InstanceId { get; }
        public int PreviousLevel { get; }
        public int TargetLevel { get; }
        public int CycleId { get; }
        public int ContentVersion { get; }

        private NarrativeEvent(string eventId, NarrativeEventKind kind, NarrativeEventSource source,
            long timeMs, PlaceholderModel plot, BuildingModel building, int previousLevel, int targetLevel)
            : this(eventId, kind, source, timeMs, plot.DistrictOwner, plot.Id, plot.PlaceHolderType,
                // A build reserves its unlocked plot by changing it to Occupied at paid start.
                kind == NarrativeEventKind.Built ? PlaceHolderStatus.Unlocked : plot.Status,
                building?.Template.BuildingContext.BuildingType, building?.Template.Id, building?.Id,
                previousLevel, targetLevel, 1, NarrativeCatalog.CurrentContentVersion)
        {
        }

        [JsonConstructor]
        private NarrativeEvent(string eventId, NarrativeEventKind kind, NarrativeEventSource source,
            long occurredAtUtcMs, DistrictName district, string plotId, PlaceHolderType plotType,
            PlaceHolderStatus previousPlotStatus, BuildingType? type, string templateId, string instanceId,
            int previousLevel, int targetLevel, int cycleId, int contentVersion)
        {
            EventId = eventId;
            Kind = kind;
            Source = source;
            OccurredAtUtcMs = occurredAtUtcMs;
            District = district;
            PlotId = plotId;
            PlotType = plotType;
            PreviousPlotStatus = previousPlotStatus;
            Type = type;
            TemplateId = templateId;
            InstanceId = instanceId;
            CycleId = cycleId;
            ContentVersion = contentVersion;
            PreviousLevel = previousLevel;
            TargetLevel = targetLevel;
            EventKey = kind switch
            {
                NarrativeEventKind.Built => $"build.{Type}",
                NarrativeEventKind.Upgraded => FormattableString.Invariant($"upgrade.{Type}.{targetLevel}"),
                NarrativeEventKind.Dismantled => $"dismantle.{Type}",
                NarrativeEventKind.RubbleCleared => "clear.rubble",
                NarrativeEventKind.HeadquartersIntroduced => HeadquartersKey,
                _ => null // Unknown kinds invalidate the checkpoint in UserDataLoader.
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

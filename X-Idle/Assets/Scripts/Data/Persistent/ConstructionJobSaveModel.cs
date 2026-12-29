using System;
using Data.Enum;
using Data.Model;

namespace Data.Persistent
{
    [Serializable]
    public sealed class ConstructionJobSaveModel
    {
        public string JobId { get; set; }
        public ConstructionJobKind Kind { get; set; }
        public ConstructionJobState State { get; set; }
        public DistrictName DistrictOwner { get; set; }
        public string PlotId { get; set; }
        public string BuildingTemplateId { get; set; }
        public int CurrentLevel { get; set; }
        public int TargetLevel { get; set; }
        public long QueuedAtUtcMs { get; set; }
        public long StartedAtUtcMs { get; set; }
        public long CompletesAtUtcMs { get; set; }
    }
}

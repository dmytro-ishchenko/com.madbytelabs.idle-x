using System;
using System.Collections.Generic;
using System.Linq;
using Data.Enum;
using Newtonsoft.Json;

namespace Data.Restoration
{
    // The city schema versions this payload. It can be read without loading the current content catalog.
    [JsonObject(ItemRequired = Required.Always)]
    internal sealed class RestorationSave
    {
        public long TrackingStartedAtUtcMs;
        [JsonProperty(Required = Required.AllowNull)] public string CurrentObjectiveId;
        public List<ProductionTotal> Produced = new();
        public List<RestorationCompletion> Completed = new();

        internal void RecordOutput(GameResourceType resource, double credited)
        {
            if (credited <= 0 || !double.IsFinite(credited))
                return;

            // At most six entries. No per-tick allocation once a producer has run.
            foreach (var total in Produced)
            {
                if (total.Resource != resource)
                    continue;
                total.Amount += credited;
                return;
            }
            Produced.Add(new ProductionTotal { Resource = resource, Amount = credited });
        }

        internal RestorationSave Snapshot() => new()
        {
            TrackingStartedAtUtcMs = TrackingStartedAtUtcMs,
            CurrentObjectiveId = CurrentObjectiveId,
            Produced = Produced.ConvertAll(p => new ProductionTotal { Resource = p.Resource, Amount = p.Amount }),
            Completed = Completed.ConvertAll(c => c.Snapshot())
        };

        internal bool IsValid(long checkpointMs)
        {
            if (TrackingStartedAtUtcMs <= 0 || TrackingStartedAtUtcMs > checkpointMs ||
                Completed == null || Produced == null)
                return false;

            var resources = new HashSet<GameResourceType>();
            foreach (var total in Produced)
            {
                if (total == null || !double.IsFinite(total.Amount) || total.Amount < 0 ||
                    total.Resource is not (GameResourceType.Scrap or GameResourceType.Energy or GameResourceType.Food
                        or GameResourceType.Water or GameResourceType.Parts or GameResourceType.Data) ||
                    !resources.Add(total.Resource))
                    return false;
            }

            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool Reserve(string id) => !string.IsNullOrWhiteSpace(id) && !id.Any(char.IsWhiteSpace) && ids.Add(id);
            if (CurrentObjectiveId != null && !Reserve(CurrentObjectiveId))
                return false;

            long previous = TrackingStartedAtUtcMs;
            if (Completed.Count == 0)
                return true;
            var benefits = new RestorationBenefitRules();
            foreach (var completion in Completed)
            {
                if (completion == null || !Reserve(completion.ObjectiveId) || !Reserve(completion.RewardId) ||
                    completion.ContentVersion < 1 || completion.CompletedAtUtcMs < previous ||
                    completion.CompletedAtUtcMs > checkpointMs ||
                    benefits.CheckNext(completion.Modifiers, completion.Unlocks) != null)
                    return false;
                previous = completion.CompletedAtUtcMs;
            }
            return true;
        }
    }

    [JsonObject(ItemRequired = Required.Always)]
    internal sealed class ProductionTotal
    {
        public GameResourceType Resource;
        public double Amount;
    }

    // Store the granted values with their objective so a later price or reward edit cannot rewrite history.
    [JsonObject(ItemRequired = Required.Always)]
    internal sealed class RestorationCompletion
    {
        public string ObjectiveId;
        public string RewardId;
        public int ContentVersion;
        public long CompletedAtUtcMs;
        public RestorationModifier[] Modifiers = Array.Empty<RestorationModifier>();
        public RestorationUnlock[] Unlocks = Array.Empty<RestorationUnlock>();

        internal RestorationCompletion Snapshot() => new()
        {
            ObjectiveId = ObjectiveId, RewardId = RewardId, ContentVersion = ContentVersion,
            CompletedAtUtcMs = CompletedAtUtcMs,
            Modifiers = Array.ConvertAll(Modifiers, m => new RestorationModifier { Kind = m.Kind, Value = m.Value }),
            Unlocks = Array.ConvertAll(Unlocks, u => new RestorationUnlock { Kind = u.Kind, Value = u.Value })
        };
    }
}

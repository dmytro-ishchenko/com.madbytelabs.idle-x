using System;
using System.Collections.Generic;
using System.Linq;
using Data.ContentLibrary;
using Data.ContentLibrary.Templates.GameResources;
using Data.Enum;
using Data.Model;
using Data.Model.Popup;
using Data.Utility;

namespace Data.Processor
{
    internal class UserDataProcessor
    {
        // Base production window before saved Restoration rewards.
        internal const int OfflineLimitSeconds = 8 * 60 * 60;
        private static readonly GameResourceType[] s_resources =
        {
            GameResourceType.Scrap, GameResourceType.Energy, GameResourceType.Food,
            GameResourceType.Water, GameResourceType.Data, GameResourceType.Parts
        };

        private IAssetLibrary m_assetLibrary;
        private UserData m_userData;

        public void Init(IAssetLibrary assetLibrary, UserData userData)
        {
            m_assetLibrary = assetLibrary;
            m_userData = userData;
        }

        internal OfflineReward UpdateAccordingCurrentTime(long previousTime, long currentTime)
        {
            long end = Math.Clamp(currentTime, 0, long.MaxValue / 1000) * 1000;
            long start = previousTime <= 0 ? end : Math.Min(previousTime, end / 1000) * 1000;
            return SimulateOffline(start, end, null);
        }

        internal OfflineReward SimulateOffline(long startMs, long endMs, ConstructionScheduler scheduler)
        {
            // A retry can overlap an interval already processed in memory, even before a disk retry succeeds.
            startMs = Math.Max(startMs, m_userData.TimeWatermarkMs);
            endMs = Math.Max(startMs, endMs);
            long startSecond = startMs / 1000;
            int limit = m_userData.UserBuildingsData.Economy.OfflineSeconds;
            int elapsed = (int)Math.Min(limit, endMs / 1000 - startSecond);
            var before = s_resources.ToDictionary(type => type, m_userData.UserResources.GetGameResourceValue);
            var buildings = m_userData.UserBuildingsData;
            var completed = new List<ConstructionJob>();
            var changedPlots = new HashSet<string>();

            void Dispatch(long timeMs)
            {
                if (scheduler == null)
                {
                    buildings.CompleteDue(timeMs);
                    return;
                }

                scheduler.Advance(timeMs, retryWaiting: true, offline: true);
                // Consume the transitions now, before a started job can complete in the next batch.
                // The scene restores the final state instead of replaying live effects.
                while (scheduler.TryDequeueChange(out var job))
                {
                    changedPlots.Add(job.PlotId);
                    if (job.State == ConstructionJobState.Completed)
                        completed.Add(job);
                }
            }

            long cursor = startMs;
            Dispatch(cursor);
            int simulated = 0;
            while (cursor < endMs)
            {
                // Pay the preceding production second before work finishing on that tick.
                // Only production is capped. New orders may add deadlines beyond the cap.
                long next = Math.Min(buildings.NextCompletionUtcMs, endMs);
                int boundary = (int)Math.Min(elapsed, next / 1000 - startSecond);
                if (boundary > simulated)
                {
                    int ticks = boundary - simulated;
                    var affordable = scheduler?.WatchWaitingCosts();
                    if (affordable == null)
                        Advance(ticks);
                    else
                    {
                        int processed = 0;
                        SimulateTicks(ticks, m_userData.UserResources, null, out _, stopAfterTick: () =>
                        {
                            processed++;
                            return affordable();
                        });
                        boundary = simulated + processed;
                        next = (startSecond + boundary) * 1000;
                    }
                    simulated = boundary;
                }
                cursor = next;
                Dispatch(cursor);
            }

            if (endMs > startMs)
                m_userData.TimeWatermarkMs = endMs;
            var capacities = Advance(0);
            var rewards = new List<ResourceRewardModel>();
            var storage = new List<OfflineStorageModel>();

            foreach (var (resource, capacity) in capacities)
            {
                var amount = m_userData.UserResources.GetGameResourceValue(resource.GameResourceType);
                var increase = amount - before[resource.GameResourceType];
                if (increase > 1)
                    rewards.Add(new ResourceRewardModel(resource.Icon, resource.GameResourceType, increase));
                if (elapsed > 0 && capacity > 0 && (increase > 1 || amount >= capacity))
                    storage.Add(new OfflineStorageModel(resource.Icon, resource.GameResourceType, amount, capacity));
            }

            // Include only orders that started while away and were still running on return.
            var started = scheduler?.ActiveJobs.Where(job => changedPlots.Contains(job.PlotId)).ToArray()
                          ?? Array.Empty<ConstructionJob>();
            return new OfflineReward(elapsed, rewards, storage, completed, changedPlots, started);
        }

        internal IReadOnlyList<(GameResourcesTemplate Resource, float Capacity)> Advance(int ticks)
            => SimulateTicks(ticks, m_userData.UserResources, null, out _);

        internal float GetBuildingEfficiency(BuildingModel building) => GetBuildingCondition(building).Efficiency;

        internal ConditionModel GetBuildingCondition(BuildingModel building)
        {
            if (building.Template.BuildingContext.BuildingType is BuildingType.MainBuilding or BuildingType.Warehouse)
                return new ConditionModel(1, RateLimit.None);
            SimulateTicks(1, CopyStocks(), building.Id, out var condition);
            return condition ?? new ConditionModel(0, RateLimit.Input);
        }

        internal IReadOnlyDictionary<string, BuildingStatus> GetBuildingStatuses()
        {
            // One ordered preview for the entire city. Earlier recipes can supply inputs or fill storage.
            var statuses = new Dictionary<string, BuildingStatus>();
            foreach (var building in m_userData.UserBuildingsData.BuildingsMap.Values)
            {
                var type = building.Template.BuildingContext.BuildingType;
                if (type == BuildingType.DestroyedBuilding)
                    continue;

                // Passive bonuses are always active. A producer with a missing recipe needs a warning.
                statuses.Add(building.Id, type is BuildingType.MainBuilding or BuildingType.Warehouse
                    ? BuildingStatus.Working : BuildingStatus.MissingInput);
            }

            SimulateTicks(1, CopyStocks(), null, out _, statuses: statuses);
            return statuses;
        }

        internal IReadOnlyList<ResourceBalance> GetResourceBalance()
        {
            // Preview the same ordered tick as live production, including upstream inputs.
            var balances = new Dictionary<GameResourceType, ResourceBalance>();
            var capacities = SimulateTicks(1, CopyStocks(), null, out _, balances);
            return capacities.Select(item => balances[item.Resource.GameResourceType]).ToList();
        }

        private UserResources CopyStocks()
        {
            var preview = new UserResources();
            foreach (var (type, amount) in m_userData.UserResources.Resources)
                preview.SetGameResource(type, amount);
            return preview;
        }

        private IReadOnlyList<(GameResourcesTemplate Resource, float Capacity)> SimulateTicks(
            int ticks, UserResources stocks, string previewBuildingId, out ConditionModel previewCondition,
            Dictionary<GameResourceType, ResourceBalance> balances = null,
            Dictionary<string, BuildingStatus> statuses = null, Func<bool> stopAfterTick = null)
        {
            previewCondition = null;
            var buildings = m_userData.UserBuildingsData;
            buildings.TryGetBuildingsByType(BuildingType.Warehouse, out var warehouses);
            var hq = GetHeadquarters(buildings);
            var capacities = new List<(GameResourcesTemplate Resource, float Capacity)>();
            var capacityByType = new Dictionary<GameResourceType, float>();
            var producers = new Dictionary<GameResourceType, List<Recipe>>();

            foreach (var type in s_resources)
            {
                if (!TryGetResource(type, out var resource))
                    continue;

                buildings.TryGetBuildingsByResourceType(type, out var matching);
                var capacity = DataUtility.GetResourceMaxCapacity(resource, matching?.Count ?? 0,
                    warehouses, buildings.Economy);
                if (!float.IsFinite(capacity) || capacity < 0)
                    capacity = 0;

                balances?.Add(type, new ResourceBalance(type, resource.Name, resource.Icon,
                    stocks.GetGameResourceValue(type), capacity));
                capacities.Add((resource, capacity));
                capacityByType.Add(type, capacity);
                var recipes = GetRecipes(type, hq, matching).ToList();
                if (recipes.Count > 0)
                    producers.Add(type, recipes);
            }

            var ordered = new List<Recipe>();
            var visited = new HashSet<GameResourceType>();
            foreach (var type in s_resources)
                OrderProducers(type, producers, visited, ordered);

            // Forecasts use copied stocks. Legacy catch-up has no tracking state until its first checkpoint.
            var progress = ReferenceEquals(stocks, m_userData.UserResources) ? m_userData.Restoration : null;
            for (var tick = 0; tick < ticks; tick++)
            {
                foreach (var recipe in ordered)
                {
                    var current = stocks.GetGameResourceValue(recipe.Output);
                    var free = Math.Max(0, capacityByType[recipe.Output] - current);
                    var storageCoverage = Coverage(free, recipe.Amount);
                    var coverage = storageCoverage;
                    foreach (var (type, amount) in recipe.Inputs)
                        coverage = Math.Min(coverage, Coverage(stocks.GetGameResourceValue(type), amount));

                    var output = Math.Min(free, recipe.Amount * coverage);
                    var stopped = output <= 0 || current + output == current;
                    if (statuses != null)
                    {
                        statuses[recipe.BuildingId] = free <= 0 ? BuildingStatus.StorageFull
                            : stopped ? BuildingStatus.MissingInput
                            : coverage < 1 ? BuildingStatus.Limited
                            : BuildingStatus.Working;
                    }

                    var limit = coverage >= 1 && !stopped ? RateLimit.None
                        : storageCoverage < 1 && coverage == storageCoverage ? RateLimit.Storage
                        : RateLimit.Input;
                    if (recipe.BuildingId == previewBuildingId)
                        previewCondition = new ConditionModel(stopped ? 0 : coverage, limit);

                    if (balances != null)
                    {
                        // Include idle recipes in installed capacity and demand, without charging their inputs.
                        var building = buildings.BuildingsMap[recipe.BuildingId];
                        balances[recipe.Output].Output.Add(building, stopped ? 0 : output, recipe.Amount, limit);
                        foreach (var (type, amount) in recipe.Inputs)
                            balances[type].Input.Add(building, stopped ? 0 : amount * coverage, amount, limit);
                    }

                    if (stopped)
                        continue;

                    foreach (var (type, amount) in recipe.Inputs)
                        stocks.SetGameResource(type, stocks.GetGameResourceValue(type) - amount * coverage);
                    var next = Math.Min(capacityByType[recipe.Output], current + output);
                    stocks.SetGameResource(recipe.Output, next);
                    // Count the actual float increment before any downstream recipe consumes it.
                    progress?.RecordOutput(recipe.Output, (double)next - current);
                }

                if (stopAfterTick?.Invoke() == true)
                    break;
            }

            return capacities;
        }

        internal (float Production, float Use) GetResourceRates(GameResourceType resourceType)
        {
            var buildings = m_userData.UserBuildingsData;
            var hq = GetHeadquarters(buildings);
            float production = 0;
            float use = 0;

            // Rates describe the installed production and input demand per minute.
            foreach (var type in s_resources)
            {
                if (!TryGetResource(type, out _))
                    continue;

                buildings.TryGetBuildingsByResourceType(type, out var matching);
                foreach (var recipe in GetRecipes(type, hq, matching))
                {
                    if (recipe.Output == resourceType)
                        production += recipe.Amount;
                    use += recipe.Inputs.GetValueOrDefault(resourceType);
                }
            }

            return (ResourceBalance.PerMinute(production), ResourceBalance.PerMinute(use));
        }

        private bool TryGetResource(GameResourceType type, out GameResourcesTemplate resource)
            => m_assetLibrary.TryGetGameResource(type, out resource) && resource != null &&
               resource.GameResourceType == type;

        private static float Coverage(float available, float required)
        {
            // Recipes omit zero-cost inputs. Missing producers can still be covered by stored stock.
            if (available <= 0 || required <= 0 || !float.IsFinite(available) || !float.IsFinite(required))
                return 0;

            return available >= required ? 1 : available / required;
        }

        private static BuildingModel GetHeadquarters(UserBuildingsData buildings)
        {
            buildings.TryGetBuildingsByType(BuildingType.MainBuilding, out var headquarters);
            return headquarters?.FirstOrDefault(building => building.DistrictOwner == DistrictName.CityCore);
        }

        private IEnumerable<Recipe> GetRecipes(GameResourceType type, BuildingModel hq,
            ICollection<BuildingModel> matching)
        {
            if (hq == null || matching == null)
                yield break;

            foreach (var building in matching.OrderBy(model => model.Id, StringComparer.Ordinal))
            {
                var amount = DataUtility.GetProductionAmount(hq, building, m_userData.UserBuildingsData.Economy);
                if (ResourceBalance.PerMinute(amount) <= 0)
                    continue;

                var inputs = GetInputs(building);
                if (inputs == null || inputs.ContainsKey(type))
                    continue;

                yield return new Recipe(building.Id, type, amount, inputs);
            }
        }

        private Dictionary<GameResourceType, float> GetInputs(BuildingModel building)
        {
            var context = building.Template.BuildingContext;
            var inputs = new Dictionary<GameResourceType, float>();
            if (context.ResourcesUse == null)
                return inputs;

            foreach (var requirement in context.ResourcesUse)
            {
                if (requirement?.GameResource == null)
                    return null;
                var type = requirement.GameResource.GameResourceType;
                if (Array.IndexOf(s_resources, type) < 0 || !TryGetResource(type, out _))
                    return null;
                if (requirement.Amount == 0)
                    continue;

                var amount = DataUtility.GetResourceUse(requirement, building, building.Level,
                    m_userData.UserBuildingsData.Economy);
                var total = inputs.GetValueOrDefault(type) + amount;
                if (amount <= 0 || ResourceBalance.PerMinute(total) <= 0)
                    return null;
                inputs[type] = total;
            }

            return inputs;
        }

        private static void OrderProducers(GameResourceType type, Dictionary<GameResourceType, List<Recipe>> producers,
            HashSet<GameResourceType> visited, List<Recipe> ordered)
        {
            if (!visited.Add(type) || !producers.TryGetValue(type, out var recipes))
                return;

            foreach (var recipe in recipes)
            foreach (var input in recipe.Inputs.Keys)
                OrderProducers(input, producers, visited, ordered);

            ordered.AddRange(recipes);
        }

        private sealed class Recipe
        {
            public Recipe(string buildingId, GameResourceType output, float amount, Dictionary<GameResourceType, float> inputs)
            {
                BuildingId = buildingId;
                Output = output;
                Amount = amount;
                Inputs = inputs;
            }

            public string BuildingId { get; }
            public GameResourceType Output { get; }
            public float Amount { get; }
            public Dictionary<GameResourceType, float> Inputs { get; }
        }
    }
}

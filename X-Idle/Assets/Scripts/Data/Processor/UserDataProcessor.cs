using System;
using System.Collections.Generic;
using System.Linq;
using Data.ContentLibrary;
using Data.ContentLibrary.Templates.GameResources;
using Data.Enum;
using Data.Model;
using Data.Model.Popup;
using Data.Utility;
using MadByteLabs.Analytics;

namespace Data.Processor
{
    internal class UserDataProcessor
    {
        // Provisional until the slice balance and offline cap are approved.
        internal const int OfflineLimitSeconds = 8 * 60 * 60;
        private static readonly GameResourceType[] s_resources =
        {
            GameResourceType.Scrap, GameResourceType.Energy, GameResourceType.Food,
            GameResourceType.Water, GameResourceType.Data, GameResourceType.Parts
        };

        private readonly ProductionAnalytics m_analytics = new();
        private IAssetLibrary m_assetLibrary;
        private UserData m_userData;

        public void Init(IAssetLibrary assetLibrary, UserData userData)
        {
            m_assetLibrary = assetLibrary;
            m_userData = userData;
        }

        internal OfflineReward UpdateAccordingCurrentTime(long previousTime, long currentTime, long? nowUtcMs = null)
        {
            FlushProductionAnalytics();
            var elapsed = previousTime <= 0 || currentTime <= previousTime
                ? 0
                : (int)Math.Min(OfflineLimitSeconds, currentTime - previousTime);
            var before = s_resources.ToDictionary(type => type, m_userData.UserResources.GetGameResourceValue);
            // A production tick pays for the preceding second. Split only at work boundaries.
            var buildings = m_userData.UserBuildingsData;
            var startMs = previousTime * 1000L;
            int simulated = 0;
            foreach (var deadline in buildings.BuildingsMap.Values.Where(b => b.IsBusy)
                         .Select(b => b.CompletesAtUtcMs).Distinct().OrderBy(time => time).ToArray())
            {
                var boundary = (int)Math.Min(elapsed, Math.Max(0, deadline - startMs) / 1000);
                if (boundary > simulated)
                    Advance(boundary - simulated, offline: true);
                simulated = boundary;
                if (deadline > startMs + elapsed * 1000L)
                    break;
                buildings.CompleteDue(deadline);
            }

            var capacities = Advance(elapsed - simulated, offline: true);
            // Timers continue even beyond the offline production limit.
            if (buildings.CompleteDue(nowUtcMs ?? Math.Min(currentTime, long.MaxValue / 1000) * 1000))
                capacities = Advance(0, offline: true);
            var rewards = new List<ResourceRewardModel>();
            var storage = new List<OfflineStorageModel>();

            foreach (var (resource, capacity) in capacities)
            {
                var amount = m_userData.UserResources.GetGameResourceValue(resource.GameResourceType);
                var increase = amount - before[resource.GameResourceType];
                if (increase > 1)
                    rewards.Add(new ResourceRewardModel(resource.Icon, resource.Name, increase));
                if (elapsed > 0 && capacity > 0 && (increase > 1 || amount >= capacity))
                    storage.Add(new OfflineStorageModel(resource.Icon, resource.Name, amount, capacity));
            }

            m_analytics.Flush(true);
            return new OfflineReward(elapsed, rewards, storage);
        }

        internal IReadOnlyList<(GameResourcesTemplate Resource, float Capacity)> Advance(int ticks, bool offline = false)
        {
            var telemetry = AnalyticsService.IsEnabled && ticks > 0 ? m_analytics : null;
            var capacities = SimulateTicks(ticks, m_userData.UserResources, null, out _, telemetry: telemetry);
            if (!offline)
                telemetry?.Advance(ticks);
            return capacities;
        }

        internal void FlushProductionAnalytics() => m_analytics.Flush(false);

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
            Dictionary<string, BuildingStatus> statuses = null, ProductionAnalytics telemetry = null)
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
                    warehouses);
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

            for (var tick = 0; tick < ticks; tick++)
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

                float storagePotential = Math.Min(free, recipe.Amount);
                telemetry?.StorageLimited(recipe.Output, recipe.Amount - storagePotential);
                telemetry?.InputLimited(recipe.Output, storagePotential - (stopped ? 0 : output));

                if (stopped)
                    continue;

                foreach (var (type, amount) in recipe.Inputs)
                {
                    float previous = stocks.GetGameResourceValue(type);
                    stocks.SetGameResource(type, previous - amount * coverage);
                    telemetry?.Consumed(type, previous - stocks.GetGameResourceValue(type));
                }
                stocks.SetGameResource(recipe.Output, Math.Min(capacityByType[recipe.Output], current + output));
                telemetry?.Produced(recipe.Output, stocks.GetGameResourceValue(recipe.Output) - current);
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
                var amount = DataUtility.GetProductionAmount(hq, building);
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

                var amount = DataUtility.GetResourceUse(requirement.Amount, building.Level,
                    context.BuildingProduction.LevelMultiplier);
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

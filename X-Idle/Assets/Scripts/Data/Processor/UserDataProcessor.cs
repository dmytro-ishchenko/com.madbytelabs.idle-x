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
        // Provisional until the slice balance and offline cap are approved.
        internal const int OfflineLimitSeconds = 8 * 60 * 60;
        private static readonly GameResourceType[] s_resources =
        {
            GameResourceType.Scrap, GameResourceType.Energy, GameResourceType.Food,
            GameResourceType.Water, GameResourceType.Data, GameResourceType.Parts
        };

        private readonly IProcessor m_resourcesProcessor = new Processor();
        private IAssetLibrary m_assetLibrary;
        private UserData m_userData;

        public void Init(IAssetLibrary assetLibrary, UserData userData)
        {
            m_assetLibrary = assetLibrary;
            m_userData = userData;
        }

        public void StartProcessing()
        {
            m_resourcesProcessor.OnProcess += OnProcessHandler;
            m_resourcesProcessor.StartProcess(1);
        }

        public void StopProcessing()
        {
            m_resourcesProcessor.StopProcess();
            m_resourcesProcessor.OnProcess -= OnProcessHandler;
        }

        private void OnProcessHandler()
        {
            Advance(1);
            m_userData.UserResources.InvokeUpdateResources();
        }

        internal OfflineReward UpdateAccordingCurrentTime(long previousTime, long currentTime)
        {
            var elapsed = previousTime <= 0 || currentTime <= previousTime
                ? 0
                : (int)Math.Min(OfflineLimitSeconds, currentTime - previousTime);
            var before = s_resources.ToDictionary(type => type, m_userData.UserResources.GetGameResourceValue);
            var capacities = Advance(elapsed);
            var rewards = new List<ResourceRewardModel>();
            var limits = new List<StorageReachLimitModel>();
            m_assetLibrary.TryGetGameResource(GameResourceType.Storage, out var storage);

            foreach (var (resource, capacity) in capacities)
            {
                var amount = m_userData.UserResources.GetGameResourceValue(resource.GameResourceType);
                var increase = amount - before[resource.GameResourceType];
                if (increase > 1)
                    rewards.Add(new ResourceRewardModel(resource.Icon, resource.Name, increase));
                if (elapsed > 0 && capacity > 0 && amount >= capacity && storage != null)
                    limits.Add(new StorageReachLimitModel(storage.Icon, resource.Name));
            }

            return new OfflineReward(elapsed, rewards, limits);
        }

        internal IReadOnlyList<(GameResourcesTemplate Resource, float Capacity)> Advance(int ticks)
        {
            var buildings = m_userData.UserBuildingsData;
            var stocks = m_userData.UserResources;
            buildings.TryGetBuildingsByType(BuildingType.Warehouse, out var warehouses);
            buildings.TryGetBuildingsByType(BuildingType.MainBuilding, out var headquarters);
            var hq = headquarters?.FirstOrDefault(building => building.DistrictOwner == DistrictName.CityCore);
            var capacities = new List<(GameResourcesTemplate Resource, float Capacity)>();
            var capacityByType = new Dictionary<GameResourceType, float>();
            var producers = new Dictionary<GameResourceType, List<Recipe>>();

            foreach (var type in s_resources)
            {
                if (!m_assetLibrary.TryGetGameResource(type, out var resource))
                    continue;

                buildings.TryGetBuildingsByResourceType(type, out var matching);
                var capacity = DataUtility.GetResourceMaxCapacity(resource, matching?.Count ?? 0,
                    warehouses);
                if (!float.IsFinite(capacity) || capacity < 0)
                    capacity = 0;

                capacities.Add((resource, capacity));
                capacityByType.Add(type, capacity);
                if (hq == null || matching == null)
                    continue;

                foreach (var building in matching.OrderBy(model => model.Id, StringComparer.Ordinal))
                {
                    var amount = DataUtility.GetProductionAmount(hq, building);
                    if (!float.IsFinite(amount) || amount <= 0)
                        continue;

                    var inputs = GetInputs(building);
                    if (inputs == null || inputs.ContainsKey(type))
                        continue;
                    if (!producers.TryGetValue(type, out var recipes))
                    {
                        recipes = new List<Recipe>();
                        producers.Add(type, recipes);
                    }

                    recipes.Add(new Recipe(type, amount, inputs));
                }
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
                var coverage = Math.Min(1, free / recipe.Amount);
                foreach (var (type, amount) in recipe.Inputs)
                    coverage = Math.Min(coverage, stocks.GetGameResourceValue(type) / amount);

                if (coverage <= 0)
                    continue;

                var output = Math.Min(free, recipe.Amount * coverage);
                if (output <= 0 || current + output == current)
                    continue;

                foreach (var (type, amount) in recipe.Inputs)
                    stocks.SetGameResource(type, stocks.GetGameResourceValue(type) - amount * coverage);
                stocks.SetGameResource(recipe.Output, Math.Min(capacityByType[recipe.Output], current + output));
            }

            return capacities;
        }

        private static Dictionary<GameResourceType, float> GetInputs(BuildingModel building)
        {
            var context = building.Template.BuildingContext;
            var inputs = new Dictionary<GameResourceType, float>();
            if (context.ResourcesUse == null)
                return inputs;

            foreach (var requirement in context.ResourcesUse)
            {
                if (requirement.GameResource == null)
                    return null;
                var type = requirement.GameResource.GameResourceType;
                var amount = DataUtility.GetResourceUse(requirement.Amount, building.Level,
                    context.BuildingProduction.LevelMultiplier);
                var total = inputs.GetValueOrDefault(type) + amount;
                if (!float.IsFinite(total) || amount < 0)
                    return null;
                if (total > 0)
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
            public Recipe(GameResourceType output, float amount, Dictionary<GameResourceType, float> inputs)
            {
                Output = output;
                Amount = amount;
                Inputs = inputs;
            }

            public GameResourceType Output { get; }
            public float Amount { get; }
            public Dictionary<GameResourceType, float> Inputs { get; }
        }
    }
}

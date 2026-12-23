using System.Collections.Generic;
using Data.Enum;
using MadByteLabs.Analytics;

namespace Data.Processor
{
    internal sealed class ProductionAnalytics
    {
        private readonly Dictionary<GameResourceType, float> m_produced = new();
        private readonly Dictionary<GameResourceType, float> m_consumed = new();
        private readonly Dictionary<GameResourceType, float> m_storageLimited = new();
        private readonly Dictionary<GameResourceType, float> m_inputLimited = new();
        private int m_ticks;

        internal void Produced(GameResourceType type, float amount) => Add(m_produced, type, amount);
        internal void Consumed(GameResourceType type, float amount) => Add(m_consumed, type, amount);
        internal void StorageLimited(GameResourceType type, float amount) => Add(m_storageLimited, type, amount);
        internal void InputLimited(GameResourceType type, float amount) => Add(m_inputLimited, type, amount);

        internal void Advance(int ticks)
        {
            m_ticks += ticks;
            if (m_ticks >= 60)
                Flush(false);
        }

        internal void Flush(bool offline)
        {
            string itemType = offline ? "OfflineProduction" : "Production";
            foreach (var (type, amount) in m_produced)
                AnalyticsService.TrackResource(true, type.ToString(), amount, itemType, "economy");
            foreach (var (type, amount) in m_consumed)
                AnalyticsService.TrackResource(false, type.ToString(), amount, itemType, "economy");
            foreach (var (type, amount) in m_storageLimited)
                AnalyticsService.Track($"economy:storage_limited:{itemType}:{type}", amount);
            foreach (var (type, amount) in m_inputLimited)
                AnalyticsService.Track($"economy:input_limited:{itemType}:{type}", amount);

            m_produced.Clear();
            m_consumed.Clear();
            m_storageLimited.Clear();
            m_inputLimited.Clear();
            m_ticks = 0;
        }

        private static void Add(Dictionary<GameResourceType, float> totals, GameResourceType type, float amount)
        {
            if (amount > 0 && float.IsFinite(amount))
                totals[type] = totals.GetValueOrDefault(type) + amount;
        }
    }
}

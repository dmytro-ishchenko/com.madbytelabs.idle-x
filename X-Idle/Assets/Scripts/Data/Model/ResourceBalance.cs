using System.Collections.Generic;
using Data.Enum;
using UnityEngine;

namespace Data.Model
{
    public sealed class ResourceBalance
    {
        internal ResourceBalance(GameResourceType type, string name, Sprite icon, float stored, float capacity)
        {
            Type = type;
            Name = name;
            Icon = icon;
            Stored = stored;
            Capacity = capacity;
        }

        public GameResourceType Type { get; }
        public string Name { get; }
        public Sprite Icon { get; }
        public float Stored { get; }
        public float Capacity { get; }
        public float Production { get; private set; }
        public float Consumption { get; private set; }
        public float Net => Production - Consumption;
        public IReadOnlyList<BuildingModel> Producers => m_producers;
        public IReadOnlyList<BuildingModel> Consumers => m_consumers;

        private readonly List<BuildingModel> m_producers = new();
        private readonly List<BuildingModel> m_consumers = new();

        internal static float PerMinute(float amount)
        {
            var rate = amount * 60;
            return float.IsFinite(rate) && rate > 0 ? rate : 0;
        }

        internal void Produce(BuildingModel building, float amount)
        {
            var rate = PerMinute(amount);
            if (rate == 0 || !float.IsFinite(Production + rate))
                return;

            Production += rate;
            m_producers.Add(building);
        }

        internal void Consume(BuildingModel building, float amount)
        {
            var rate = PerMinute(amount);
            if (rate == 0 || !float.IsFinite(Consumption + rate))
                return;

            Consumption += rate;
            m_consumers.Add(building);
        }
    }
}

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
        public ResourceFlow Output { get; } = new();
        public ResourceFlow Input { get; } = new();
        public float Production => Output.Actual;
        public float Consumption => Input.Actual;
        public float Net => Production - Consumption;

        internal static float PerMinute(float amount)
        {
            var rate = amount * 60;
            return float.IsFinite(rate) && rate > 0 ? rate : 0;
        }

    }

    public enum RateLimit { None, Input, Storage }

    public sealed class ResourceFlow
    {
        private readonly List<(BuildingModel Building, float Actual, float Target, RateLimit Limit)> m_entries = new();
        public IReadOnlyList<(BuildingModel Building, float Actual, float Target, RateLimit Limit)> Entries => m_entries;
        public float Actual { get; private set; }
        public float Target { get; private set; }

        internal void Add(BuildingModel building, float actual, float target, RateLimit limit)
        {
            actual = ResourceBalance.PerMinute(actual);
            target = ResourceBalance.PerMinute(target);
            if (target == 0 || !float.IsFinite(Target + target) || !float.IsFinite(Actual + actual))
                return;

            Actual += actual;
            Target += target;
            m_entries.Add((building, actual, target, limit));
        }
    }
}

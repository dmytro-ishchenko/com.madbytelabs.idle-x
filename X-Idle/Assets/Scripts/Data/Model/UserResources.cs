using System;
using System.Collections.Generic;
using Data.Enum;

namespace Data.Model
{
    public class UserResources
    {
        private readonly Dictionary<GameResourceType, float> m_resources = new();

        internal IReadOnlyDictionary<GameResourceType, float> Resources => m_resources;
        internal event Action<UserResources> OnUserResourcesChanged;

        public float GetGameResourceValue(GameResourceType type)
        {
            return m_resources.GetValueOrDefault(type, 0f);
        }

        public void SetGameResource(GameResourceType type, float value)
        {
            if (!float.IsFinite(value))
                return;

            if (value < 0)
            {
                value = 0;
            }

            if (!m_resources.TryGetValue(type, out _))
            {
                m_resources.Add(type, value);
            }
            else
            {
                m_resources[type] = value;
            }
        }

        internal bool TrySpend(IEnumerable<(GameResourceType Type, float Amount)> costs)
        {
            if (costs == null)
                return true;

            var totals = new Dictionary<GameResourceType, float>();
            foreach (var (type, amount) in costs)
            {
                var total = totals.GetValueOrDefault(type) + amount;
                if (type == GameResourceType.None || !float.IsFinite(total) || amount < 0 || total > GetGameResourceValue(type))
                    return false;
                totals[type] = total;
            }

            foreach (var (type, total) in totals)
                SetGameResource(type, GetGameResourceValue(type) - total);

            return true;
        }

        public void InvokeUpdateResources()
        {
            OnUserResourcesChanged?.Invoke(this);
        }
    }
}

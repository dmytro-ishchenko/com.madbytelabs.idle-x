using System.Collections.Generic;
using AYellowpaper.SerializedCollections;
using Data.Enum;
using Data.Model;
using UnityEngine;

namespace Data.ContentLibrary.Templates
{
    public sealed class ConstructionBalanceTemplate : ScriptableObject
    {
        [Header("Shared city capacity")]
        [SerializeField, Range(1, 3)] private int m_crewCount = 1;
        [SerializeField, Range(0, 2)] private int m_queueCapacity;

        [Header("Durations in seconds")]
        [Tooltip("Use three seconds for all valid jobs without changing the balance tables.")]
        [SerializeField] private bool m_fastTimers;
        [SerializeField] private SerializedDictionary<BuildingType, int> m_buildSeconds = new();
        [SerializeField] private SerializedDictionary<int, int> m_upgradeSecondsByTargetLevel = new();
        [SerializeField] private SerializedDictionary<int, int> m_hqSecondsByTargetLevel = new();
        [SerializeField] private SerializedDictionary<PlaceHolderType, int> m_clearSeconds = new();

        public int CrewCount => Mathf.Clamp(m_crewCount, 1, 3);
        public int QueueCapacity => Mathf.Clamp(m_queueCapacity, 0, 2);

        public bool TryGetBuildSeconds(BuildingType type, out int seconds)
        {
            seconds = 0;
            return type is not (BuildingType.DestroyedBuilding or BuildingType.MainBuilding) &&
                   TryResolve(m_buildSeconds, type, out seconds);
        }

        public bool TryGetUpgradeSeconds(BuildingType type, int targetLevel, out int seconds)
        {
            seconds = 0;
            if (targetLevel < 2)
                return false;

            if (type == BuildingType.MainBuilding)
                return TryResolve(m_hqSecondsByTargetLevel, targetLevel, out seconds);

            return TryGetBuildSeconds(type, out _) &&
                   TryResolve(m_upgradeSecondsByTargetLevel, targetLevel, out seconds);
        }

        public bool TryGetClearSeconds(PlaceholderModel plot, out int seconds)
        {
            seconds = 0;
            return plot is { HasRubble: true } && TryResolve(m_clearSeconds, plot.PlaceHolderType, out seconds);
        }

        private bool TryResolve<TKey>(IReadOnlyDictionary<TKey, int> table, TKey key, out int seconds)
        {
            seconds = 0;
            if (!table.TryGetValue(key, out int configured) || configured <= 0)
                return false;

            seconds = m_fastTimers ? 3 : configured;
            return true;
        }
    }
}

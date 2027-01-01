using System.Collections.Generic;
using Data.Processor;

namespace Data.Restoration
{
    // Check rewards in order. The Editor starts with the configured crew and queue sizes.
    // Historical grants use the original minima even if the current balance has changed.
    internal sealed class RestorationBenefitRules
    {
        private readonly Dictionary<UnlockKind, int> m_unlocked = new();
        private readonly HashSet<ModifierKind> m_modifiers = new();
        private long m_offlineSeconds = UserDataProcessor.OfflineLimitSeconds;
        internal int StoragePercent { get; private set; }

        internal RestorationBenefitRules(int crews = 1, int waiting = 0)
        {
            m_unlocked[UnlockKind.MinimumCrews] = crews;
            m_unlocked[UnlockKind.MinimumQueueSlots] = waiting;
        }

        internal string CheckNext(RestorationModifier[] modifiers, RestorationUnlock[] unlocks)
        {
            if (modifiers == null || unlocks == null || modifiers.Length + unlocks.Length == 0)
                return "Empty reward.";

            bool addsTime = false;
            foreach (var modifier in modifiers)
            {
                if (modifier == null || !System.Enum.IsDefined(typeof(ModifierKind), modifier.Kind) ||
                    modifier.Value <= 0 || (modifier.Kind != ModifierKind.OfflineHoursAdded && !m_modifiers.Add(modifier.Kind)))
                    return "Invalid or duplicate modifier.";

                if (modifier.Kind == ModifierKind.OfflineHoursAdded)
                {
                    if (addsTime)
                        return "Duplicate offline hours modifier.";
                    addsTime = true;
                    m_offlineSeconds += modifier.Value * 3600L;
                    if (m_offlineSeconds > int.MaxValue)
                        return "Offline hours overflow seconds.";
                    continue;
                }
                if ((modifier.Kind is ModifierKind.RecipeWaterSavingPercent or ModifierKind.NewBuildingDiscountPercent)
                    && modifier.Value >= 100)
                    return "Discount must leave a positive cost.";
                if (modifier.Value > int.MaxValue - 100)
                    return "Percentage overflows the base rate.";
                if (modifier.Kind == ModifierKind.StoragePercent)
                    StoragePercent = modifier.Value;
            }

            var grants = new HashSet<UnlockKind>();
            foreach (var unlock in unlocks)
            {
                if (unlock == null || !grants.Add(unlock.Kind) ||
                    unlock.Value <= m_unlocked.GetValueOrDefault(unlock.Kind) ||
                    unlock.Value > (unlock.Kind switch
                    {
                        UnlockKind.MinimumCrews => 3,
                        UnlockKind.MinimumQueueSlots => 2,
                        UnlockKind.RestoredHeadquarters or UnlockKind.Archive => 1,
                        _ => 0
                    }))
                    return $"Invalid, duplicate or ineffective unlock '{unlock?.Kind}'.";
                m_unlocked[unlock.Kind] = unlock.Value;
            }
            return null;
        }
    }
}

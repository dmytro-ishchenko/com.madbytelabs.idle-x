using Data.Enum;
using Data.Processor;

namespace Data.Restoration
{
    // The default value is the original economy. Rebuild from committed rewards on load or completion.
    internal readonly struct RestorationEconomy
    {
        private readonly int m_energy;
        private readonly int m_output;
        private readonly int m_storage;
        private readonly int m_waterSaving;
        private readonly int m_buildDiscount;
        private readonly int m_extraHours;

        internal RestorationEconomy(RestorationSave progress) : this()
        {
            foreach (var completion in progress.Completed)
            foreach (var modifier in completion.Modifiers)
            {
                switch (modifier.Kind)
                {
                    case ModifierKind.EnergyProductionPercent: m_energy = modifier.Value; break;
                    case ModifierKind.AllProductionPercent: m_output = modifier.Value; break;
                    case ModifierKind.StoragePercent: m_storage = modifier.Value; break;
                    case ModifierKind.RecipeWaterSavingPercent: m_waterSaving = modifier.Value; break;
                    case ModifierKind.NewBuildingDiscountPercent: m_buildDiscount = modifier.Value; break;
                    case ModifierKind.OfflineHoursAdded: m_extraHours += modifier.Value; break;
                }
            }
        }

        internal int OfflineSeconds => UserDataProcessor.OfflineLimitSeconds + m_extraHours * 3600;

        internal float Production(GameResourceType type, float amount)
        {
            if (type == GameResourceType.Energy)
                amount = Scale(amount, m_energy);
            return Scale(amount, m_output);
        }

        internal float Input(GameResourceType type, float amount) =>
            type == GameResourceType.Water ? Scale(amount, -m_waterSaving) : amount;

        internal float Capacity(float amount) => Scale(amount, m_storage);
        internal float BuildCost(float amount) => Scale(amount, -m_buildDiscount);

        private static float Scale(float amount, int percent) =>
            percent == 0 ? amount : (float)(amount * (100d + percent) / 100d);
    }
}

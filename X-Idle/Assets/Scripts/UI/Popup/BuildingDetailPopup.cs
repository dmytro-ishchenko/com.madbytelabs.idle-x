using System;
using Data.Enum;
using Sound;
using UI.Event.Context;

namespace UI.Popup
{
    internal abstract class BuildingDetailPopup : BasePopup
    {
        private SoundSystem m_sound;

        protected void ShowBuilding(IShowPopupContext context, BuildingType type, Action complete)
        {
            m_sound = SoundSystem.Instance;
            m_sound.SetBuildingAmbient(AmbientFor(type));
            base.Show(context, complete);
        }

        internal static SoundType? AmbientFor(BuildingType type) => type switch
        {
            BuildingType.MainBuilding => SoundType.MainBuildingAmbient,
            BuildingType.Warehouse => SoundType.WarehouseAmbient,
            BuildingType.EnergyFarm => SoundType.EnergyFarmAmbient,
            BuildingType.Greenhouse => SoundType.GreenhouseAmbient,
            BuildingType.ScrapYard => SoundType.ScrapYardAmbient,
            BuildingType.Workshop => SoundType.WorkshopAmbient,
            BuildingType.RadioTower => SoundType.RadioTowerAmbient,
            BuildingType.WaterExtractor => SoundType.WaterExtractorAmbient,
            _ => null
        };

        public override void Close(Action complete = null)
        {
            ClearPopup();
            base.Close(complete);
        }

        protected override void ClearPopup() => RestoreSceneAmbient();

        protected void OnDisable() => RestoreSceneAmbient();

        private void RestoreSceneAmbient()
        {
            if (m_sound)
                m_sound.SetBuildingAmbient(null);
            m_sound = null;
        }
    }
}

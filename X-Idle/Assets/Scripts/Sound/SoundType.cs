namespace Sound
{
    public enum SoundType
    {
        Open = 0,
        Close = 1,
        Build = 2,
        Upgrade = 3,
        Dismantle = 4,
        Unlock = 5,
        Complete = 6,
        Reward = 7,
        Travel = 8,
        MapAmbient = 9,
        // Button presses are intentionally silent. Leave this slot empty in SoundTemplate.
        Click = 10,
        ClearRubble = 11,
        UpgradeComplete = 12,
        ConstructionLoop = 13,
        UpgradeLoop = 14,
        // Both curtain slots stay empty. Curtain travel still attenuates scene and work audio.
        CurtainClose = 15,
        CurtainOpen = 16,
        CityCoreAmbient = 17,
        IronworksAmbient = 18,
        DismantleComplete = 19,
        ClearRubbleComplete = 20,
        MainBuildingAmbient = 21,
        WarehouseAmbient = 22,
        EnergyFarmAmbient = 23,
        GreenhouseAmbient = 24,
        ScrapYardAmbient = 25,
        WorkshopAmbient = 26,
        RadioTowerAmbient = 27,
        WaterExtractorAmbient = 28,
        WorkQueued = 29,
        WorkCancelled = 30,
    }
}

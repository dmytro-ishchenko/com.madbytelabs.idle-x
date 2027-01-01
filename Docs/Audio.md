# AFTER game audio

Open **AFTER → Sound → Sound Template** in Unity to inspect the [clip assignments](../X-Idle/Assets/AssetDataBase/Resources/SoundTemplate.asset).

## Silent UI events

Leave **Click**, **CurtainOpen** and **CurtainClose** empty. Buttons and curtains have no dedicated sound. An action can still play its own cue, such as opening or closing a popup. The curtain position scales the scene ambience and both work loops down to silence when fully closed.

## Building ambience

Selecting a plot keeps the scene ambience. **Building Info** and **Upgrade Building** use the same loop for each building type in every district. Both opening and closing take 0.5 seconds. The current loop fades to zero in 0.25 seconds, the clip switches on the same source, and the new loop fades up to the current ambient volume in 0.25 seconds. Closing the popup resumes the scene loop from its saved position.

| Building | SoundTemplate slot | Sound |
| --- | --- | --- |
| Headquarters | `MainBuildingAmbient` | Office murmur, servers and keyboard |
| Warehouse | `WarehouseAmbient` | Moving crates and chains in a large room |
| Energy Farm | `EnergyFarmAmbient` | Generator and engine hum |
| Greenhouse | `GreenhouseAmbient` | Birds, water drops and rustling |
| Scrap Yard | `ScrapYardAmbient` | Scrap metal and chain rattles |
| Workshop | `WorkshopAmbient` | Hammer strikes and machinery |
| Radio Tower | `RadioTowerAmbient` | Tuning and bursts of interference |
| Water Extractor | `WaterExtractorAmbient` | Running water and a pump |

The [building popup](../X-Idle/Assets/Scripts/UI/Popup/BuildingDetailPopup.cs) maps building types to these slots. The WAV import metadata records the Mad Byte Labs Audio Library source IDs. Track each WAV with Git LFS and keep its Unity `.meta` file alongside it.

## Construction and upgrades

Visible construction sites share `ConstructionLoop`. Upgrades share a separate `UpgradeLoop`. Each loop fades linearly during the final 500 ms of the last visible job of its kind. A restored job uses the time left on the construction clock. At 250 ms remaining the loop plays at half of its current volume. The one-shot `Complete` or `UpgradeComplete` cue plays at the normal effects volume when the game confirms completion.

## PlayMode checks

Run `SoundPlaybackTests` and these methods in `FreshCityRouteTests` from the Unity Test Runner.

- `HeadquartersAmbienceFollowsInfoAndUpgradeUntilCloseOrReplacement` checks both popup routes for the starting HQ.
- `EveryConstructibleBuildingPlaysItsAmbienceInBothPopups` builds each remaining type in a temporary save and checks playback and restoration.
- `DistrictReloadRestoresActiveConstructionAndUpgradeOnly` covers work in progress after reloading City Core and Ironworks.

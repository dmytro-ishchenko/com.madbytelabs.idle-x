# Step 2.1 — Narrative event coverage

The current city supports **137 gameplay keys**. A fresh save reached all 122 catalog upgrade targets, seven builds, seven dismantles and both instances of one rubble clearance class. [NarrativeCoverage.csv](NarrativeCoverage.csv) lists one row per distinct key. These are proposed content identifiers for step 2.3. The game does not yet deliver dialogue.

| Scope | Keys | Lines per language at ten variants |
| --- | ---: | ---: |
| Verified gameplay | 137 | 1,370 |
| Proposed one-time `intro.MainBuilding` | 1 | 10 |
| Planned launch total | 138 | 1,380 |

For the step 2.10 pilot, Energy Farm and Water Extractor each contribute build, upgrade to L2 and dismantle. With rubble and the proposed introduction, that gives eight sets and 80 lines per language.

## Verified building events

| Building type | HQ to build | Upgrade targets | Build | Upgrade | Dismantle |
| --- | --- | --- | ---: | ---: | ---: |
| MainBuilding | Prebuilt L1 | L2–5 | 0 | 4 | 0 |
| EnergyFarm | L1 | L2–20 | 1 | 19 | 1 |
| ScrapYard | L1 | L2–20 | 1 | 19 | 1 |
| Warehouse | L1 | L2–20 | 1 | 19 | 1 |
| WaterExtractor | L2 | L2–20 | 1 | 19 | 1 |
| Greenhouse | L2 | L2–20 | 1 | 19 | 1 |
| Workshop | L3 | L2–20 | 1 | 19 | 1 |
| RadioTower | L4 | L2–5 | 1 | 4 | 1 |
| **Total** | | | **7** | **122** | **7** |

Read `upgrade.EnergyFarm.5` as completion of L4 → L5. The CSV records direct building requirements for the action. Each upgrade also needs its previous level. The configured multiplier of four requires HQ L1 for targets L2–4, L2 for L5–8, L3 for L9–12, L4 for L13–16 and L5 for L17–20. The build gate still applies when planning a route from scratch. For example, Radio Tower requires HQ L4 to build even though its L2 upgrade directly checks only HQ L1. HQ upgrades have no other building prerequisite.

Use the template ID and target level from the completed action. Copies, districts, starter waivers and rebuilds share keys. For dismantling, retain the removed building's template before the plot becomes empty. The CSV leaves the target level blank for dismantles and clearance.

## Clearance and district access

| District and plot | Before → after | Requirements | Configured duration | Key |
| --- | --- | --- | ---: | --- |
| City Core · InnerRingB | Locked → Unlocked | HQ L2, 150 Scrap, 10 Parts | 15 s | `clear.rubble` |
| Ironworks · IronworksDataGate | Blocked → Unlocked | HQ L4, Radio Tower L1, 150 Scrap, 10 Parts, 10 Data | 600 s | `clear.rubble` |

[PlaceholderModel.HasRubble](../X-Idle/Assets/Scripts/Data/Model/PlaceholderModel.cs) includes Blocked plots and City Core's Locked plots. [ApplicationData](../X-Idle/Assets/Scripts/Data/ApplicationData.cs) routes both to [ConstructionScheduler](../X-Idle/Assets/Scripts/Data/Processor/ConstructionScheduler.cs). Both complete as `ClearRubble`. The two sites share a dialogue pool, so lines must fit either district. Only two such completions are available on this fresh-city route. Avoid relying on ten clears to deliver a required story fact.

Ironworks opens at HQ L3. Its blocked plot is a separate action at HQ L4 or later. City Core's displayed L2 requirement also needs Parts, which a fresh city can produce through Workshop at HQ L3. The route uses that source. The [plot requirements](../X-Idle/Assets/AssetDataBase/Resources/PlaceholderMap.asset) and [timers](../X-Idle/Assets/AssetDataBase/Resources/ConstructionBalance.asset) alone do not establish more playable sites. No accessible plot remained Locked or Blocked after the two clears.

## Boundaries for content planning

- **Unresolved** — `intro.MainBuilding` needs a one-time trigger and an existing-save policy in steps 2.4–2.5. Present it when the HUD is free. It has no construction job. All catalog upgrade targets were resolved.
- **Deferred** — `clear.radiation` has no distinct playable transition. Revisit it when an explicit hazard and completion signal exist. No dialogue sets are budgeted for inaccessible districts or unused plot types. Physical characters remain in post-release step 2.7.
- **Excluded** — `DestroyedBuilding` is the empty site. HQ creation and dismantling are prohibited. District entry, ordinary access unlocks, previews, work starts, queue changes, cancellations, failed actions and resets produce no completion key.

## Reproduction

Run the [Edit Mode test](../X-Idle/Assets/AfterAutomationTests/NarrativeCoverageTests.cs) from the repository root with Unity 6000.7.0f1.

```sh
unity test X-Idle --mode EditMode --filter NarrativeCoverageTests
```

The test creates an isolated save through [UserData.CreateFresh](../X-Idle/Assets/Scripts/Data/Model/UserData.cs). Only the City Core HQ survives as an occupied building. It starts with the free Energy Farm and Scrap Yard, expands storage, opens Ironworks and builds the production chain. Each job uses the real admission, payment and offline completion paths. The clock can advance to let stocks replenish. The test grants no resources, overrides no timers and directly sets no levels.

The test writes `X-Idle/Library/NarrativeCoverage.csv` and compares its rows with the checked-in CSV. For catalog changes, inspect any rejected actions and review the generated differences before updating the baseline. The route establishes reachability through the data layer. It does not measure play time, prove the fastest route or exercise dialogue presentation.

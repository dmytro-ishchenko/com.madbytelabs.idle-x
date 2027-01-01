# Restoration Protocol — 3.1 feasibility audit

The [Unity Edit Mode fixture](../X-Idle/Assets/AfterAutomationTests/RestorationAuditTests.cs) reached **10/10** on a fresh city with one crew, zero waiting slots and no campaign rewards. No circular dependency blocked this route. Full delivery is feasible if the player can see capacity gaps and expand storage. Five building sites remained at the end.

[Stage plan and RB-04 reference](RestorationProtocol.md) · [Measured costs, durations and capacity](RestorationAudit.csv) · Unity baseline `704b77c57` · Balancing Lab `db925a8`

## One playable route

IDs follow the Lab's string keys `1` through `10`, displayed with a leading zero. Each objective follows the previous one. Checks use completed buildings. Extra construction in the route column is optional for the objective definition. Each delivery column pairs the amount spent with the **available capacity** for that resource. Work costs are separate in the CSV. Sites count occupied / free in all accessible districts, including HQ and excluding rubble.

| ID and objective | Checks | Delivery / capacity | Additional route decisions | Sites | Elapsed h:mm:ss / Lab target |
| --- | --- | --- | --- | --- | --- |
| 01 Emergency Power | Energy Farm L2, Scrap Yard L2 | None | Use both free first builds | 3 / 4 | 0:03:05 / 10 min |
| 02 Basic Infrastructure | HQ2, Warehouse L2 | Scrap 60 / 350 | Upgrade storage before HQ2 | 4 / 3 | 0:12:40 / 30 min |
| 03 Sustainable Settlement | Greenhouse L3, Water Extractor L3, 50 Food | Food 50 / 175, Water 60 / 175 | Farm and Yard L4. Build the extractor before the greenhouse. Count the same 50 Food once. | 6 / 1 | 0:36:25 / 2 h |
| 04 Industrial Recovery | HQ3, Workshop L5 | Parts 150 / 180 | HQ3 opens Ironworks before Workshop construction | 7 / 7 | 1:09:45 / 6 h |
| 05 Communication Network | HQ4, Radio Tower L1, Ironworks gate cleared | Gate costs 10 Data / 320 plus Scrap and Parts. No delivery. | Warehouse L5. Pay for clearance once. | 8 / 7 | 2:43:30 / 12 h |
| 06 Resource Independence | Two Warehouses, 1,200 Parts produced | Parts 700 / 1,560, Food 800 / 1,350 | Build on the former gate, stores L6 + L1, Farm L8. Measured at least 1,253 Parts. | 9 / 6 | 3:08:45 / 24 h |
| 07 District Restoration | Ironworks accessible, both paid sites open | Data 300 / 540 | Clear InnerRingB. The gate already holds a Warehouse. | 9 / 7 | 3:21:30 / 48 h |
| 08 Autonomous City | HQ5, Warehouse L11, Workshop L10 | Parts 4,500 / 8,400, Water 7,000 / 7,050 | Second store L4 and extractor L8 | 9 / 7 | 13:47:40 / 72 h |
| 09 Regional Stabilization | Farm L14, Greenhouse L13 | Data 3,000 / 6,440, Food 16,000 / 16,100 | Second Yard on InnerRingB, extractor L10, second store L13 | 10 / 6 | 24:16:10 / 120 h |
| 10 Restoration Protocol | Warehouse L16, Workshop L15, Tower L5, 120,000 Scrap produced | Parts 25,000 / 28,260, Data 6,000 / 9,440 | Keep second store L13. A third Yard expands Scrap capacity. Measured at least 122,209 Scrap. | 11 / 5 | 38:45:10 / 168 h |

The simulated clock advances through normal job deadlines and bounded waits for inputs. Each absence stays within eight hours. The route resumes promptly after jobs and can overshoot the first affordable tick when polling. The largest gap between adjacent objectives is 09 → 10. The 06 → 07 transition takes only 12 min 45 s here and could be shorter if the player cleared InnerRingB early. Treat the target differences as a reason to study session schedules before tuning. They cannot predict player completion times or justify a time gate.

## References and dependency checks

[Building assets](../X-Idle/Assets/AssetDataBase/Buildings) · [Upgrade requirements by level](NarrativeCoverage.csv) · [Live timers](../X-Idle/Assets/AssetDataBase/Resources/ConstructionBalance.asset)

| BuildingType | Template ID | First available | Copies × max level | Base build cost | Seconds |
| --- | --- | --- | --- | --- | --- |
| MainBuilding | `8de86969565a9164d7656fb` | Initial HQ | 1 × 5 | Provided | HQ2–5 take 30, 300, 3,600, 21,600 |
| EnergyFarm | `8de869af6ed8a928858cc40` | HQ1 | 3 × 20 | First free, then 60 Scrap | 15 |
| ScrapYard | `8de869b109b89b25ec328ff` | HQ1 | 3 × 20 | First free, then 75 Scrap | 10 |
| Warehouse | `8de869aee64cb6a1fa1260b` | HQ1 | 2 × 20 | 25 Scrap | 60 |
| WaterExtractor | `8de869be52cb35456f6a7b6` | HQ2 | 3 × 20 | 35 Scrap | 30 |
| Greenhouse | `8de869b03e662c8e7b1ff7` | HQ2 | 3 × 20 | 45 Scrap, 10 Water | 45 |
| Workshop | `8de869b24dd6d00d7326a31` | HQ3 | 2 × 20 | 80 Scrap, 15 Food | 120 |
| RadioTower | `8de869b2d273770a0cc3072` | HQ4 | 1 × 5 | 120 Scrap, 30 Parts, 20 Food | 300 |

Regular upgrades require HQ level equal to the target level divided by four, rounded up. Construction requirements still apply to the original purchase. Charges can be fractional. The CSV separates per-stage job charges measured at dispatch from deliveries and lists the sum of job durations in seconds.

Use [plot requirements](../X-Idle/Assets/AssetDataBase/Resources/PlaceholderMap.asset) and district identity. Both jobs emit `clear.rubble`. This event alone cannot identify the site.

- [Ironworks](../X-Idle/Assets/AssetDataBase/Resources/Districts/Ironworks.asset) `IronworksDataGate` / `8df548e0311657061adbf97` starts Blocked. HQ4 and Radio Tower L1 allow the 600 s job for 150 Scrap, 10 Parts and 10 Data. Workshop L5 belongs to 04. The RB override removes the old separate 20 Data. Credit on completion even when the payment consumed the last Data.
- [City Core](../X-Idle/Assets/AssetDataBase/Resources/Districts/CityCore.asset) `InnerRingB` / `8de88d4dccca2d89357a0c8` starts Locked. HQ2 allows the 15 s job for 150 Scrap and 10 Parts. Producing Parts needs HQ3 and a Workshop. The initial seven usable City Core sites and HQ3 district access avoid a cycle.
- Both sites transition to Unlocked and later Occupied on the tested route. Both count as open after reload. A new campaign evaluator must also exclude work still in progress.

## Decisions for implementation

1. **Keep full deliveries as the first configuration.** Show insufficient capacity separately from insufficient stock. With one producer, the [capacity rule](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs) sums both stores. For a fixed first store the Unity fixtures found these minimum second levels for the limiting resource.

   | Objective | Resource | Fixed store | Base second | With proposed +20% |
   | --- | --- | --- | --- | --- |
   | 06 | Food | L5 | L1 | L1 |
   | 08 | Water | L11 | L4 | L1 |
   | 09 | Food | L11 | L13 | L12 |
   | 10 | Parts | L16 | L12 | L9 |

   At L16 + L1, one Workshop gives 16,920 Parts or 20,304 with the bonus. A second Workshop alone raises base capacity to 33,840. It needs a free plot. Check other resources independently. For example, L16 + L1 also gives just 5,660 Data without the bonus. Offer a storage upgrade when the tower is already unique. Keep reserve checks for 3.5.

2. **Keep the proposed crew milestones for the pilot.** The shared scheduler currently stays at 1 crew and 0 waiting slots. Trial 2 crews after 04, two waiting slots for all three job types after 05 and 3 crews after 08. Compare moving that last unlock to 09 separately. The reachability test uses none of these unlocks.
3. **Replace the proposed 06 reward before release.** [Offline simulation](../X-Idle/Assets/Scripts/Data/Processor/UserDataProcessor.cs) already uses full production ticks for eight hours. Adding 20 percentage points capped at 100% has no effect. Consider moving one of the four extra hours from 09 to 06, leaving three at 09. That preserves the final 12-hour ceiling and leaves job deadlines alone. Keep 700 Parts and 800 Food as the test price. The 15 Parts example only illustrates the flow.
4. **Check the value of 07.** Seven sites are free at 07 here. Only two further purchases on this route would benefit from the proposed new-build discount. A fully built city could gain nothing. Review pricing and rounding separately before enabling it. The 01, 02, 03 and 10 modifiers and the ending remain proposals.
5. **Count real production from migration.** Schema 6 has no lifetime totals. This fixture sums positive net stock changes during production intervals without grants or queued spending. It omits output consumed within an interval. Use actual credited production in 3.4 and communicate the start of tracking to returning players.

## Reproduction and scope

Run `RestorationAuditTests` in Unity Editor Test Runner, Edit Mode. The fixture uses an isolated temporary save, actual construction, offline processing and confirmed deliveries. Since 3.6 it checks shared capacity after each objective and after reload. The route still schedules one job at a time to preserve the original comparison. It verifies the remaining balances and cleared plots after reload. Since 3.7 the test writes `Library/RestorationEconomy.csv` and checks stable columns against the [rewarded route](RestorationEconomy.csv). The [original reference](RestorationAudit.csv) remains available for comparison. Waiting time and production lower bounds can vary with tick precision.

On the same route, the storage reward raises final Parts capacity from 28,260 to 33,912. The two new Scrap Yards after 07 each cost 63.75 Scrap instead of 75. The measured time changed from 38 h 45 min 10 s to 38 h 7 min 40 s. The timing depends on the fixture's wait intervals.

This report records the original 3.1 feasibility run on one path. See the [stage plan](RestorationProtocol.md) for current implementation status.

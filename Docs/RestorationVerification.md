# Restoration Protocol verification · step 3.12

Unity Editor 6000.7.0f1 · `feat/restoration-protocol` · gameplay revision `dcb1678d4`

[Stage plan](RestorationProtocol.md) · [Paired route data](RestorationComparison.csv) · [Approved catalog](../X-Idle/Assets/AssetDataBase/Resources/Restoration/RestorationCatalog.asset)

**Both fresh cities completed all ten objectives.** The approved economy finished in **38 h 07 min 40 s**, 37 min 30 s earlier than the control (1.6%). Both ran 98 jobs and eight full deliveries. Job time was identical at 32 h 58 min 40 s. Resource waits accounted for 5 h 09 min with rewards and 5 h 46 min 30 s without them. The migrated city also finished and recovered after losing its primary save.

## Pacing findings

1. **HQ5 leaves substantial work.** The rewarded run reached HQ5 at 9 h 26 min 30 s. The last 61 jobs and deliveries 08–10 occupied another 28 h 41 min 10 s. The control reached HQ5 five minutes earlier and needed another 29 h 23 min 40 s.
2. **The transition from 06 to 07 can be very short.** The rewarded city finished 06 with 477.787 Data, enough for the 300 Data payment on 07. Only the 15-second clearance remained. The control left 06 with 219.274 Data and needed 12 min 30 s of additional waiting on 07. The rewarded city had spent 30 minutes longer waiting at 06. Earlier completion of one objective can move a wait into another.
3. **Extra capacity leaves more headroom.** The control had 49.809 Water after 08 and 100 Food after 09. The rewarded city retained 1,109.84 Water and 1,520 Food at those points. The two discounted Scrap Yards saved a combined 22.50 Scrap. The route needed no partial delivery.
4. **The final segment dominates the schedule.** Objective 10 took 14 h 29 min on both routes. The 168-hour design reference assumes a much longer campaign than this prompt-return schedule produces. Check realistic gaps between sessions before changing prices or timers. No tuning was applied.

## Results by objective

Times use h:mm:ss from the start of the city. Work and wait are durations for that objective alone. Each pair shows the approved economy first and the control second.

| Objective | Jobs | Work | Wait | Completed | Check |
| --- | ---: | ---: | --- | --- | --- |
| 01 Emergency Power | 4 | 0:00:35 | 0:02:30 / 0:02:30 | 0:03:05 / 0:03:05 | First free power and Scrap buildings reach L2 |
| 02 Basic Infrastructure | 3 | 0:01:35 | 0:08:00 / 0:08:00 | 0:12:40 / 0:12:40 | HQ2 and Warehouse L2 |
| 03 Sustainable Settlement | 10 | 0:02:45 | 0:21:00 / 0:21:00 | 0:36:25 / 0:36:25 | Food counts once toward stock and payment |
| 04 Industrial Recovery | 6 | 0:08:20 | 0:15:00 / 0:25:00 | 0:59:45 / 1:09:45 | HQ3 opens Ironworks and the Workshop reaches L5 |
| 05 Communication Network | 6 | 1:16:15 | 0:15:00 / 0:17:30 | 2:31:00 / 2:43:30 | One gate fee and one First Signal |
| 06 Resource Independence | 6 | 0:12:45 | 0:42:30 / 0:12:30 | 3:26:15 / 3:08:45 | Two warehouses and at least 1,200 Parts produced |
| 07 District Restoration | 1 | 0:00:15 | 0:00:00 / 0:12:30 | 3:26:30 / 3:21:30 | The cleared gate still counts under its Warehouse |
| 08 Autonomous City | 19 | 7:43:40 | 2:42:30 / 2:42:30 | 13:52:40 / 13:47:40 | HQ5, Warehouse L11 and Workshop L10 |
| 09 Regional Stabilization | 28 | 9:46:00 | 0:00:00 / 0:42:30 | 23:38:40 / 24:16:10 | Farm L14, Greenhouse L13 and both supplies |
| 10 Restoration Protocol | 15 | 13:46:30 | 0:42:30 / 0:42:30 | 38:07:40 / 38:45:10 | 120,000 Scrap produced, full delivery and archive |

## How to read the comparison

Run `RestorationAuditTests` in Edit Mode. The [fixture](../X-Idle/Assets/AfterAutomationTests/RestorationAuditTests.cs) writes `Library/RestorationComparison.csv` inside the Unity project. Each fresh city starts with one crew. The two runs use the same plots, building templates, target levels, work durations and full deliveries. The test compares every job in order. Each run uses its own temporary save. The control keeps the same progression, story and receipts but sets the in-memory economy to its original values after awards and reloads. Both runs dispatch one job at a time and leave the queue empty.

- All times refer to simulated city time. An objective becomes available on completion of the previous one. The end time comes from the saved completion. Targets are cumulative design references.
- A job is an accepted build, upgrade or clearance. One full delivery requires a separate confirmation on 02–04 and 06–10. The CSV separates those payments from work costs. Gate clearance belongs to work on 05.
- Wait is time outside active jobs. The fixture checks for stock after 30, 120, 600, 1,800, 7,200 and then up to 28,800 seconds per interval. Those checks can overshoot affordability. The results describe this route and polling schedule only.
- The six balances in the CSV are amounts left after the objective. Scrap and Parts production are credited lifetime totals from the save. A save size includes the whole city and journal. Allocation and save sizes measure different things.
- The serial route cannot quantify faster dispatch from extra crews, waiting slots or production beyond an eight-hour absence. Separate tests cover these effects. The production reward on 10 only affects subsequent play.

## Unity Editor results

| Run | Result | Coverage |
| --- | ---: | --- |
| Edit Mode | 410 passed | All non-explicit tests, including the paired route, catalog, economics, queue, receipts, offline progress, migration and recovery |
| Explicit Edit Mode | 1 passed | `ForegroundTicksAndTransactionsMatchSimulator` read 3,617 stored vectors for `unity-mvp-tuning-candidate-03`. Maximum absolute stock difference was zero. |
| Play Mode | 55 passed | Tutorial, timers, queue, sound, travel, narrative, HUD, delivery, offline gate, archive and continued play |

All tests ran inside Unity Editor on isolated profiles. The vector test requires `AFTER_ECONOMY_PARITY_VECTORS` pointing to the existing candidate-03 JSON export. It checks the baseline economy. The paired campaign runs cover Restoration benefits separately.

- **Pause and focus.** [Final delivery checks](../X-Idle/Assets/AfterAutomationTests/PlayMode/FreshCityRouteTests.RestorationChecks.cs) lose focus, pause, unpause while unfocused and simulate 60 seconds away. Ticks remain stopped until focus returns. The old quote cannot spend stock. Reopening still shows 10, and a new confirmation unlocks the archive exactly once.
- **Recovery.** A schema 6 city starts with its first two producers. The migration route deliberately truncates the primary save after a post-finale pause. Reload recovers the backup with the same balances, plot states, crew and waiting slots, delivery totals and final entry. A subsequent Scrap Yard upgrade succeeds. The [finale fixture](../X-Idle/Assets/AfterAutomationTests/PlayMode/FreshCityRouteTests.RestorationFinale.cs) separately blocks a write before completion, then retries.
- **Presentation.** The delivery review, ten checklists, locked and unlocked archive, updated closing card, filters and paging passed. The headquarters keeps its level and original renderers. The stage 05 checks cover an already open gate, foreground work and offline completion. A separate tutorial route reached its first paid clearance at 1,661 simulated seconds on standard timers.

## HUD cost and memory

The full suite ran first. The original thread byte counter also returned zero for a full refresh that creates new objects. The final [measurement fixture](../X-Idle/Assets/AfterAutomationTests/PlayMode/FreshCityRouteTests.RestorationChecks.cs) instead uses Unity Profiler's current-thread `GC.Alloc` event count with a known array allocation as a positive control. An isolated run also exposed two UI nodes created on first layout. The fixture now renders both checklist and confirmation before recording the baseline. The corrected measurement passed alone and with both final delivery tests. Reruns are excluded from the suite totals above.

| Operation at objective 10 | Calls per pass | Mean µs per call, two runs | Managed allocations per call |
| --- | ---: | ---: | ---: |
| Unchanged HUD tick | 10,000 | 0.003–0.004 | 0 |
| Refresh after invalidation | 100 | 51.779–51.966 | 304 |
| Rebind unchanged popup | 100 | 5.215–5.259 | 3 |

The fixture times warmed synchronous calls and records allocations in separate passes. The unchanged tick is near the timer's resolution. Ten review and back cycles retained the same 12 HUD and 76 popup transforms. The whole rewarded save grew from 22,227 bytes at 01 to 85,327 bytes at 10. These measurements exclude frame rendering, asynchronous layout and device memory pressure. Reuse of the same UI nodes cannot rule out all leaks.

**Follow-up.** Profile refresh frequency during active production on a device. Resource notifications invalidate the HUD. A full refresh rebuilds the preview and text even when the displayed task stays the same. Inspect this path first if allocations cause collection spikes.

## Device and player follow-up

The checks ran in Unity Editor without a player build. Device frame pacing, native memory pressure, thermal throttling, touch layout on physical cutouts, background termination, operating system notification order and file replacement during abrupt power loss still need device coverage. Editor timing is sensitive to the machine and other work. Neither this route nor the catalog targets establish actual return rates, comprehension or retention.

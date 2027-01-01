# Campaign verification · 4.12

Unity Editor 6000.7.0f1 · `feat/campaign-balance` · runtime revision `d3528e7c8`

[Approved settings](CampaignBalance.md#411-approved-campaign-terms-in-unity) · [Objective comparison](CampaignPacingV2.csv) · [v1 baseline](CampaignComparison.csv) · [Serial audit](RestorationComparisonV2.csv)

**Keep v2.** The three-visit route reaches the final delivery in 150 hours, one visit earlier than v1. This leaves six hours above the lower bound of the agreed 144–192 hours. The Water Extractor shortcut is actionable before the Greenhouse. Leave further pricing, timer and reward changes for a separate decision after observing players.

## Evidence

| Suite | Passed | Coverage |
| --- | ---: | --- |
| Full Edit Mode | 480 | All ordinary cases, including saves, catalog, scheduling, campaign and migration |
| Explicit Edit Mode | 1 | Stored first-hour economic vectors, selected separately |
| Full Play Mode | 68 | 58 city and UI cases, 6 audio cases and 4 City Core scene checks |
| Unique total | **549** | No failures or outstanding skipped cases |

The ordinary Edit Mode XML lists the explicit test as skipped by design. Its separate XML records the successful result. A separate HUD measurement repeats an existing Play Mode case and is excluded from the total.

The Editor ran the game project with isolated saves. The explicit vector test requires an external input file and is counted separately. No player build, external simulator run, upload or publication was performed.

## Objective timing

The reference player starts at 08:00, visits again at 14:00 and 21:00, then repeats. The opening visit lasts up to 15 minutes and later visits up to 10 minutes. The clock uses fixed 24-hour days. Tables use hours, minutes and seconds since creation unless an interval is specified. Opening notes use minutes and seconds. Earlier completion gives a positive saving.

This table compares the same original priorities from [4.3](CampaignBalance.md#43-campaign-measurements-on-v1) against the live v2 route. Both order the pump before the Greenhouse and work on the Warehouse before HQ4. The game does not force that order. The [campaign harness](../X-Idle/Assets/AfterAutomationTests/CampaignSessionTests.cs) runs each primary schedule twice and verifies equal event logs and per-objective results. It prohibits new player orders or payments during absence. Offline results are observed on return. Real players need time to read and react.

| Goal | v1 finish | v2 finish | Time saved | Visit v1 → v2 | v2 interval | Orders | Queued |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 01 | 00:07:42 | 00:06:01 | 00:01:41 | 1 → 1 | 00:06:01 | 6 | 0 |
| 02 | 00:11:18 | 00:09:38 | 00:01:40 | 1 → 1 | 00:03:37 | 1 | 0 |
| 03 | 06:04:45 | 06:00:50 | 00:03:55 | 2 → 2 | 05:51:12 | 10 | 0 |
| 04 | 13:03:13 | 13:00:45 | 00:02:28 | 3 → 3 | 06:59:55 | 6 | 0 |
| 05 | 37:00:00 | 30:00:00 | 07:00:00 | 6 → 5 | 16:59:15 | 6 | 0 |
| 06 | 37:01:00 | 30:01:00 | 07:00:00 | 6 → 5 | 00:01:00 | 3 | 1 |
| 07 | 37:01:45 | 30:01:45 | 07:00:00 | 6 → 5 | 00:00:45 | 1 | 1 |
| 08 | 72:00:00 | 61:00:00 | 11:00:00 | 10 → 9 | 30:58:15 | 22 | 14 |
| 09 | 120:00:00 | 109:00:00 | 11:00:00 | 16 → 15 | 48:00:00 | 28 | 10 |
| 10 | 157:00:00 | 150:00:00 | 07:00:00 | 21 → 20 | 41:00:00 | 15 | 2 |

- **01–03.** The longest opening wait before 01 fell from 4:02 to 2:22. The longest later wait during that visit stayed at 1:00. The first order on 03 was Scrap Yard L3 at 10:35. The player ordered the pump at 11:29 and the Greenhouse at 14:01, leaving 59 seconds to spare. Play Mode confirmed the price shown on HQ2 and the 69 Scrap debit.
- **04–07.** Giving HQ4 priority moves its submission 6 min 27 s earlier at the v2 price, preserving the same scheduled finish. Objectives 05–07 can complete within 105 seconds on the normal route. With storage and clearance prepared, 06 and 07 still require two distinct confirmations even when both use one simulated second.
- **08–10.** Storage before production advances both 08 and 09 by 11 hours. Some of that lead disappears by 10 because the next available visit depends on the calendar. Starting both final upgrade chains on 09 allows the last two deliveries in the same session. Losing both final resources at review delays payment by 18 h and adds two visits without useful actions. Production alone restores the stock. The independent 45 s Scrap Yard upgrade after 10 stays outside the finish time.

## Schedule and order sensitivity

| Schedule or route | v1 finish | v2 finish | Time saved | Visit count v1 → v2 |
| --- | ---: | ---: | ---: | ---: |
| Regular | 157:00:00 | 150:00:00 | 07:00:00 | 21 → 20 |
| Active | 22:38:35 | 22:37:19 | 00:01:16 | 1 → 1 |
| Sparse | 240:00:00 | 229:00:00 | 11:00:00 | 21 → 20 |
| MissedEvening | 253:00:00 | 240:00:00 | 13:00:00 | 21 → 20 |
| Regular-Skip | 157:00:00 | 150:00:00 | 07:00:00 | 21 → 20 |
| Regular-BaseRates | 157:00:00 | 157:00:00 | 00:00:00 | 21 → 21 |
| Regular-EightHours | 157:00:00 | 150:00:00 | 07:00:00 | 21 → 20 |
| Sparse-EightHours | 240:00:00 | 229:00:00 | 11:00:00 | 21 → 20 |
| Regular-NoQueue | 174:00:00 | 168:00:00 | 06:00:00 | 23 → 22 |
| Regular-Serial | 349:01:20 | 342:01:20 | 07:00:00 | 45 → 44 |
| Regular-EarlyClear | 157:00:00 | 157:00:00 | 00:00:00 | 21 → 21 |
| Regular-ProductionFirst | 168:00:00 | 157:00:00 | 11:00:00 | 22 → 21 |
| Regular-PrepareWarehouse | 168:00:00 | 157:00:00 | 11:00:00 | 22 → 21 |
| Regular-PrepareWorkshop | 168:00:00 | 157:00:00 | 11:00:00 | 22 → 21 |
| Regular-PrepareFinale | 126:01:20 | 120:01:20 | 06:00:00 | 17 → 16 |

Regular uses all crews and both queue slots when available. Sparse visits at 08:00 and 21:00. MissedEvening drops the second evening of Sparse, adding 11 hours to that v2 route. At 48 h the first command on return was the Radio Tower. Regular-Skip skips the tutorial. Active stays online and dispatches eligible work immediately. Its 22:37:19 finish is 127:22:41 ahead of Regular on matching priorities. Ordering HQ4 first gives 22:34:16 on the separate candidate route. No lower bound applies to Active.

The remaining rows isolate changes in behavior or rewards. BaseRates excludes economic modifiers other than offline hours. EightHours holds offline credit at eight hours. Serial uses one crew without a queue on the scheduled calendar. EarlyClear moves the extra clearance to 05. ProductionFirst prioritizes production after HQ5. PrepareWarehouse and PrepareWorkshop start one final upgrade chain at 09, while PrepareFinale starts both.

### Workload

The regular route used 20 visits, including the final confirmation, and 3 h 15 min of simulated session time. No attended return had zero useful actions. Of 98 orders, 28 waited before starting and four started while the player was away. Crews logged 32:58:40 of combined work across 20:47:45 with at least one crew active. Two or more crews overlapped for 9:24:25. After HQ5 finished, the player placed 57 more orders. The final delivery left 8,912 Parts and 5,328 Data.

Removing the queue from the regular route added two visits and 18 hours. In a separate HQ4-first comparison removing the storage reward added one visit and seven hours. These differences overlap. The CSV records time in seconds. Capacity pressure is a subset of observed stock shortage. Busy, offline and wait intervals can overlap. A missing first-affordable timestamp on 01 or 05 reflects the absence of a manual delivery.

## Economic parity

[Parity test](../X-Idle/Assets/AfterAutomationTests/EconomySimulatorParityTests.cs) · Balancing Lab fixture `unity-mvp-tuning-candidate-03`. The external simulator was not executed. Unity read the existing local export via `AFTER_ECONOMY_PARITY_VECTORS`. Run the explicit method `ForegroundTicksAndTransactionsMatchSimulator` separately with this file available.

| Replay | Rows | Actions | Maximum absolute stock difference |
| --- | ---: | ---: | ---: |
| Frozen v1 terms on a cloned HQ | 3,617 | 16 | 0 |
| Live v2 terms with the agreed HQ2 adjustment | 3,617 | 16 | 0.00302124 |

Each pass compared six stocks, six capacities and the outcome of each action through second 3,600. Stock tolerance was 0.005 and capacity tolerance was 0.001. The original export charges 115 Scrap when HQ2 is ordered at 376 s. For v2, the test expects 46 additional Scrap from that transaction onward. It checks that the offset stays below capacity throughout the remaining route. All other expectations are unchanged. The fixture compares completed configurations at fixed transaction times. It provides no independent reference for timed work, campaign rewards, return schedules or player choices. Those are exercised by the Unity routes.

## Interface and performance

The [Play Mode suite](../X-Idle/Assets/AfterAutomationTests/PlayMode/FreshCityRouteTests.cs) rendered all ten goals in two normalized safe areas, 92% × 88% and 84% × 68%. It checked bounds, titles, reward text and overflow. The opening route followed the tutorial, checked both the visible and charged HQ2 price and selected an available Water Extractor at zero Water. The legacy route verified that the original shortcut selected the unavailable Greenhouse. Coverage also includes queued starts during absence, travel, dialogue cards, sounds, focus loss, payment review and play after the archive opens.

| Warm operation in Unity Editor | Calls per pass | µs per call | Managed allocation events per call |
| --- | ---: | ---: | ---: |
| Unchanged HUD tick | 10,000 | 0.004 | 0 |
| Invalidated HUD refresh | 100 | 51.368–53.170 | 304 |
| Rebind unchanged protocol popup | 100 | 5.317–5.556 | 3 |
| HQ2 review using v1 terms | 1,000 | 3.104 | 22 |
| HQ2 review using v2 terms | 1,000 | 3.090 | 22 |

The [HUD probe](../X-Idle/Assets/AfterAutomationTests/PlayMode/FreshCityRouteTests.RestorationChecks.cs) detected a known allocation before sampling the main thread. Idle time is near timer resolution. After ten review/back cycles the same 12 HUD and 77 popup transforms remained. An isolated rerun held at 12 and 76 respectively, matching the isolated 3.12 result. Both runs kept the same objects within each test. The counts do not establish the cause of the one-node difference between runs or rule out leaks. Full refresh and popup rebind allocation counts match [3.12](RestorationVerification.md). A full refresh remains the first place to investigate if frequent resource updates cause collection spikes.

The [HQ2 probe](../X-Idle/Assets/AfterAutomationTests/CampaignSessionTests.Compatibility.cs) uses a city with a completed Warehouse and 150 Scrap. The price is the only difference between the two HQ reviews. Both use the same current code, so this comparison measures sensitivity to the terms only. Times are medians of seven warmed 1,000-call batches. The allocation pass runs separately. The repeated previews keep stock, HQ level and work slots unchanged, and the first review can still purchase one job. These measurements exclude UI layout, frame rendering, file I/O and device effects.

## Remaining risks and decision

- **Reading time.** The simulation orders the Greenhouse 59 s before closing. A player who spends longer on menus or dialogue may miss the first production window and finish later. Measure actual first-session confirmations and first orders under 03 before changing prices again.
- **Clustering.** Prepared players can complete 06 and 07 together or finish at 120:01:20 by preparing both final chains. The median player is not known. Keep the benefit of planning, monitor the gap between 09 and 10 and retain explicit payments.
- **Cadence.** Two visits a day take 9 d 13 h. The six-to-eight-day target applies only to the three-visit player. Do not infer retention or a completion distribution from deterministic routes.
- **Performance.** These are Editor measurements. Real touch cutouts, device frame pacing, thermal pressure and system termination remain unverified. Track HUD refresh frequency during sustained production before considering an optimization.

No further gameplay adjustment is recommended from this pass. Preserve the [4.11 compatibility and rollback policy](CampaignBalance.md#411-approved-campaign-terms-in-unity).

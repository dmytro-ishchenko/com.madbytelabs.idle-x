# Campaign balance · stage 4

**Planning baseline** · `feat/campaign-balance` from `a692d3055` · Unity Editor 6000.7.0f1

[Stage 3 verification](RestorationVerification.md) · [Paired runs](RestorationComparison.csv) · [Campaign catalog](../X-Idle/Assets/AssetDataBase/Resources/Restoration/RestorationCatalog.asset) · [Work timers](../X-Idle/Assets/AssetDataBase/Resources/ConstructionBalance.asset)

[Final verification](CampaignVerification.md) · **Current game content** · [4.11 approved terms](#411-approved-campaign-terms-in-unity) · v2. Earlier sections record the baseline and isolated trials.

## 4.0 Starting point

The branch starts with the approved catalog v1. The planning check reran `RestorationCatalogTests` and `RestorationAuditTests` in Unity Edit Mode. All 49 passed. Both fresh profiles completed the same 98 jobs and eight deliveries. The migrated profile recovered its finale from backup.

| Serial route | HQ5 | Campaign complete | Work time | Resource waits |
| --- | ---: | ---: | ---: | ---: |
| Approved economy | 9:26:30 | 38:07:40 | 32:58:40 | 5:09:00 |
| Economic modifiers disabled | 9:21:30 | 38:45:10 | 32:58:40 | 5:46:30 |

The 37 min 30 s difference measures one serial policy. Both cities dispatch one job at a time and return promptly at deadlines. That leaves parallel crews, waiting slots and longer offline windows unmeasured. At 06 the rewarded route retained 477.787 Data against a payment of 300 at 07. Only 15 seconds of work remained. After HQ5 there were still 61 jobs and 28 h 41 min 10 s of city time. Objective 10 alone took 14 h 29 min.

## 4.1 Approved pacing goals and measurement rules

The primary measure is elapsed calendar time from creating the city to saving the last delivery. Track time spent in sessions separately. The criteria guide balance experiments. They introduce no time gates, price changes, progress resets or automatic payments.

### Player profiles

| Scenario | Schedule | Interpretation |
| --- | --- | --- |
| Serial control | Use the original 3.12 polling intervals, one job at a time and no queued work | Reproduce 38 h 07 min 40 s on v1 with rewards. Keep this as a regression reference only. |
| Active | Stay online and dispatch useful work at the first eligible tick with every unlocked crew and waiting slot | Estimate a fast route under the chosen order. No minimum duration is enforced. |
| Regular | 08:00, 14:00 and 21:00 every day | Primary profile. Aim for completion 144–192 hours after creation, centred on 168 hours. |
| Sparse | 08:00 and 21:00 every day | Check affordability, offline limits and recovery after longer absences. Repeat with the Day 2 evening visit skipped. |

For the regular player, six to eight elapsed days means Day 7 at 08:00 through Day 9 at 08:00 inclusive. Seven elapsed days is Day 8 at 08:00. The sparse run is a stress case. The Day 2 evening omission is a reproducible test choice. Record its finish and explain any delay relative to the regular player. For the missed visit, report the additional delay and the first useful action available on return.

### Opening session and waiting

- By minute 10, complete 01 and make the reward visible. By the end of the 15-minute opening session, confirm 02 and show the next useful action for 03. Apply this to the scheduled profiles. Keep the original 30-minute catalog reference for comparison.
- Measure waiting intervals before and after the first reward separately. Record duration and cause, including the longest interval in each part of the session.
- Count later visits with no useful action available and report their share of attended visits before completion. Keep skipped visits out of this count.
- Report the active player's finish time and its difference from the regular route. Describe how much of the difference comes from parallel work, early preparation or more frequent decisions.

These three observations have no thresholds, pass criteria or penalties in 4.1. They guide the next review. The 6–8 day goal applies to the regular profile only.

### Objective calendar

The catalog measures elapsed time from city creation. Day 1 starts at 08:00 with zero elapsed time. Each entry below maps the v1 reference to the first scheduled visit at or after that instant, assuming the visit occurs. When a reference falls in an open visit, that visit is shown. These are comparison points. An earlier opportunity is valid and the player can act immediately.

| Objective | v1 reference | Three visits per day | Two visits per day | What to check |
| --- | ---: | --- | --- | --- |
| 01 Emergency Power | 10 min | Day 1 opening | Day 1 opening | Both starting producers at L2, saved reward and visible feedback |
| 02 Basic Infrastructure | 30 min | Day 1 14:00 | Day 1 21:00 | First manual payment of 60 Scrap after HQ2 and Warehouse L2 |
| 03 Sustainable Settlement | 2 h | Day 1 14:00 | Day 1 21:00 | Water and Food production can recover after payment |
| 04 Industrial Recovery | 6 h | Day 1 14:00 | Day 1 21:00 | A useful job for the second crew |
| 05 Communication Network | 12 h | Day 1 21:00 | Day 1 21:00 | One paid clearance, First Signal and two waiting slots |
| 06 Resource Independence | 24 h | Day 2 08:00 | Day 2 08:00 | Separate Parts produced from inventory available to deliver |
| 07 District Restoration | 48 h | Day 3 08:00 | Day 3 08:00 | Credit work already done and measure the combined 06–07 interval |
| 08 Autonomous City | 72 h | Day 4 08:00 | Day 4 08:00 | HQ5, support buildings and payment before the third crew |
| 09 Regional Stabilization | 120 h | Day 6 08:00 | Day 6 08:00 | Reserves after payment and the 12-hour offline benefit |
| 10 Restoration Protocol | 168 h | Day 8 08:00 | Day 8 08:00 | Final payment, closing entry and continued play |

The 30-minute, 2-hour and 12-hour references fall between visits for both schedules. The 6-hour reference also falls between visits for the two-visit player. The 30-minute reference for 02 cannot be met exactly by a manual payment in either schedule. Record any clustering of payments at the same visit. A genuine affordability problem and a payment awaiting the next visit require different adjustments. At 12 hours a gate job can already be running while the player is away. Preserve its real deadline and distinguish it from the return report.

### Measurement rules for the next steps

- Start the simulated city at 08:00. Use fixed 24-hour days without timezone changes. The first visit lasts up to 15 minutes and later visits up to 10 minutes. New player commands and delivery confirmations require an open session. Settle work due at the opening time before issuing any commands. A job may finish at the closing time, but the next manual action waits for the next visit.
- Follow the tutorial on a fresh profile. After the tutorial, prioritise missing campaign prerequisites and affordable confirmed deliveries. Record a second route that skips the tutorial for comparison. Report the actual order, including the first Warehouse, Energy Farm L2, HQ2 and the 60 Scrap payment.
- Separate eligibility, saved completion and the first time the player sees the reward. Derive the earliest eligibility time from production and work events when observable. If the city only exposes an offline result on return, report the last known interval instead of inventing a timestamp. A balance can fall below the price again before the player returns.
- On 01 and 05 the game can save completion when it reconciles the city. All other objectives need explicit delivery confirmation. During an absence, only existing work, eligible queued jobs and offline production may advance. Carry prior site clearances and production forward.
- A useful action starts or queues a needed job, resolves a production or storage constraint, or confirms an outstanding delivery. Viewing a panel, reading a card, cancelling and immediately reordering the same job, or spending on an unrelated duplicate does not qualify. Use actions the current tutorial step actually permits. Distinguish an available action the chosen route skipped from a real lack of options.
- Measure continuous time without an available useful action only while the session is open. Stop counting when availability returns, the session ends or the campaign finishes. Record the longest interval, its cause and the next affordable action. Separate work already running from a city with no running jobs. Track blocked visits and missed visits separately.
- Count a period with two crews working as one interval of elapsed work and two intervals of crew effort. Record queue occupancy, time at capacity, discarded production where observable, resource shortages and balances after delivery. Record the HQ5 timestamp and subsequent useful work separately from objective 08.
- Rate each schedule on completion time, recovery and meaningful actions. A city that can only progress with an external grant, repeats a charge, loses a receipt or cannot restart an essential producer fails regardless of speed. Verify the final receipt, a single closing record, an accessible archive and a subsequent upgrade on each completed route. Measure the finish at the saved completion of 10, before that upgrade.

### Evidence and limits

The [3.12 serial route](RestorationComparison.csv) completed 01 after 3 min 05 s and 02 after 12 min 40 s. It upgrades both starting producers before building storage. The [Play Mode tutorial](../X-Idle/Assets/AfterAutomationTests/PlayMode/FreshCityRouteTests.cs) instead builds a Warehouse, upgrades the Scrap Yard and then HQ. In the standard timer check the Warehouse finished at 165 s, the Scrap Yard reached L2 at 170 s and HQ reached L2 at 437 s. The tutorial route does not upgrade the Energy Farm to L2 during those steps. Completing the tutorial alone does not establish completion of 01 or payment for 02.

The 30 s HQ2 upgrade ends at 437 s, leaving 237 s between the Scrap Yard upgrade and the HQ2 start on that route. Check which actions are available during that interval before classifying it as forced waiting. The first paid clearance ends at 1,661 s in the uninterrupted tutorial test. It is outside a 15-minute opening session and is not the Ironworks Data Gate.

**Unity Editor 6000.7.0f1 · baseline 75731efd0.** The 59 selected Edit Mode tests passed. These cover the catalog, the serial routes, offline dispatch and the production limits at 8, 9 and 12 hours, including one second either side. Four Play Mode tests passed for standard-timer progression, tutorial sequencing, queue hints and explicit delivery review. The delivery test uses an isolated objective. Neither run measures the new session schedules. Step 4.2 implements those scenarios and 4.3 measures them.

## 4.2 Session replay in Unity Editor

Run [CampaignSessionTests](../X-Idle/Assets/AfterAutomationTests/CampaignSessionTests.cs) in the Edit Mode Test Runner. Run `RestorationAuditTests` alongside it for the unchanged serial control. The five replay cases each create two isolated cities, use the v1 assets and compare the entire event log before writing `Library/Campaign-<case>.csv` in the Unity project. The file is local and regenerated on success. The sixth test checks the calendar, including the missing visit at elapsed hour 37.

- [Route](../X-Idle/Assets/AfterAutomationTests/CampaignSessionTests.Route.cs) follows the tutorial order through HQ2 for guided runs. Regular-Skip removes that restriction. Each eligible tick confirms a ready payment and then issues as many accepted orders as there are available crews and waiting slots. The route checks outstanding targets in order and can move past an unaffordable or reserved site after the tutorial. A waiting job's quote records the cost at submission. The game settles payment at dispatch.
- Sessions use one-second foreground ticks and the normal pause and resume logic. On return the saved receipt IDs must be unchanged. The remaining and completed jobs together must match exactly the orders saved before leaving. Production receives the live offline allowance. Work keeps its actual deadlines. The simulation stops with a diagnostic after 60 scheduled days or four uninterrupted days. These limits protect the test runner only.
- [Report](../X-Idle/Assets/AfterAutomationTests/CampaignSessionTests.Report.cs) records seconds since city creation. `affordable` and `shortfall` track whether the delivery stock covers the current price and reserve. `ready` requires all conditions. `command` records manual confirmation. `completed` includes the saved time. For a transition observed on return, `earliest_s` and the observation time bound the change. For free goals, `work_done_s` records the actual triggering deadline. `visible` means the first open session with the saved reward available to the player. UI rendering and player reaction times are outside this model.
- `available` marks a later target the route could start but defers. `wait` measures time remaining after checking the planned actions. A different strategy may offer other choices. The report separates running work from idle crews, logs stock and capacity at checkpoints, and counts time beyond the production cap. It cannot reconstruct resource flows lost within an offline interval. The `job` rows at the end give request, start and deadline times. Sweeping the start and end times counts simultaneous work once for elapsed time and once per working crew for effort.
- The finish is the saved payment for 10. Each replay verifies one receipt per paid objective, ten milestone entries, access to the archive and a subsequent Scrap Yard upgrade. That upgrade is a separate check outside the timed route.

### Reproducibility check on v1

| Case | 01 (min:sec) | 02 (min:sec) | Elapsed to 10 | Visits | Jobs that waited | Started while away |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Regular | 7:42 | 11:18 | 6 d 13 h | 21 | 28 | 4 |
| Sparse | 7:42 | 11:18 | 10 d | 21 | 28 | 4 |
| MissedEvening | 7:42 | 11:18 | 10 d 13 h | 21 | 28 | 4 |
| Active | 7:42 | 11:18 | 22 h 38 min 35 s | 1 | 31 | 0 |
| Regular-Skip | 2:06 | 10:55 | 6 d 13 h | 21 | 28 | 4 |

Every pair produced identical traces across 98 jobs and eight deliveries. All used 32 h 58 min 40 s of crew effort. Regular had concurrent work for 9 h 24 min 25 s and used both waiting slots. Each scheduled case spent 3 h 25 min in sessions and had zero later visits without useful work out of 20. The missed evening delayed the sparse finish by 13 h. On the next morning, HQ4 could start immediately. Active finished 134 h 21 min 25 s earlier than Regular. These figures describe one order of work. Isolating the causes of the differences belongs to 4.3.

The guided route started the Warehouse at 1:45, HQ2 at 6:47 and Energy Farm L2 at 7:37. After paying 60 Scrap at 11:18, the first order for 03 was Scrap Yard L3 at 12:16, followed by the Water Extractor at 13:10. The longest interval without a planned action was 4:02 before 01 (5 s of work, 237 s waiting for HQ2) and 1:00 after 01 within the first 15 minutes. These are observations with no pass thresholds.

Regular-Skip started Energy Farm L2 at 2:01, the Warehouse at 2:56 and HQ2 at 8:49. Stock first covered the 60 Scrap at 6:48. Paying for HQ2 brought the balance below the price. The delivery became possible at 10:55.

**Unity Editor 6000.7.0f1 · v1 on cf910a989 with the new tests.** All 65 selected Edit Mode tests passed. The serial control reproduced 38:07:40 with rewards and 38:45:10 with economic modifiers disabled. All five selected Play Mode tests passed for tutorial timers, queue handling across travel and resume, manual delivery review, offline progression and continued play after the finale. No game assets or balance values changed.

## 4.3 Campaign measurements on v1

**Decision for the next review.** Keep the v1 prices, timers and rewards for now. The regular route reaches both opening targets and finishes within the approved range. The strongest reasons to investigate specific alternatives are the early wait for HQ2, the clustering of 05–07 and the amount of preparation possible before 10. The results do not justify increasing every timer or delivery price.

[Objective data](CampaignComparison.csv) · [Unity comparison cases](../X-Idle/Assets/AfterAutomationTests/CampaignSessionTests.Comparison.cs) · [Order of work](../X-Idle/Assets/AfterAutomationTests/CampaignSessionTests.Route.cs)

### Elapsed time at saved completion

All times below use hours, minutes and seconds since creating the city. Hours continue past 24. The table uses the same guided priorities for each schedule. MissedEvening omits the second evening of Sparse.

| Goal | Regular | Active | Sparse | MissedEvening | Regular-Skip |
| --- | ---: | ---: | ---: | ---: | ---: |
| 01 | 00:07:42 | 00:07:42 | 00:07:42 | 00:07:42 | 00:02:06 |
| 02 | 00:11:18 | 00:11:18 | 00:11:18 | 00:11:18 | 00:10:55 |
| 03 | 06:04:45 | 00:29:12 | 13:04:45 | 13:04:45 | 06:04:45 |
| 04 | 13:03:13 | 00:54:03 | 24:03:13 | 24:03:13 | 13:03:13 |
| 05 | 37:00:00 | 02:16:06 | 61:00:00 | 72:00:00 | 37:00:00 |
| 06 | 37:01:00 | 02:47:11 | 61:01:00 | 72:01:00 | 37:01:00 |
| 07 | 37:01:45 | 02:47:46 | 61:01:45 | 72:01:45 | 37:01:45 |
| 08 | 72:00:00 | 08:47:46 | 109:00:00 | 120:00:00 | 72:00:00 |
| 09 | 120:00:00 | 12:48:46 | 181:00:00 | 192:00:00 | 120:00:00 |
| 10 | 157:00:00 | 22:38:35 | 240:00:00 | 253:00:00 | 157:00:00 |

Regular spent 153 h 35 min away, including 135:48:17 with no job running. Active used the same crew effort and had 10:15:10 of parallel work against 09:24:25 for Regular. The time with a crew working fell by 00:55:45. The remaining 133:25:40 of the 134:21:25 difference was time with no work running, including time when resource production could continue. Sparse took 83 h longer than Regular. Missing the second evening added another 13 h. HQ4 was immediately available on return.

### What held up the regular route

Two-part timestamps in the opening session are minutes and seconds. Three-part timestamps are elapsed hours, minutes and seconds.

| Goal | Evidence from the order and payment log | Interpretation |
| --- | --- | --- |
| 01 | The starter Yard reached L2 at 02:50. HQ2 cost 115 Scrap and could start at 06:47. The Farm reached L2 at 07:42. | The 237 s of saving for HQ2 dominate the 242 s stretch between orders. Skipping the tutorial order moves 01 to 02:06. |
| 02 | Warehouse L2 finished at 09:18. Another 120 s passed before the 60 Scrap payment. Scrap Yard L3 was already affordable at 10:10. | Saving for delivery was a choice for part of the wait. On Regular-Skip, the first affordable moment at 06:48 preceded HQ2 spending. The payment went through at 10:55. |
| 03 | After the payment, the first order was at 12:16. The Greenhouse reached L3 at elapsed 06:01:40. Growing the remaining Food took 185 s. | The opening visit ended before the last upgrades. The 50 Food payment left zero Food. The same city recovered and ordered the Workshop without a grant. |
| 04 | HQ3 took 300 s. The Workshop started 15 s before the visit ended. Stock covered the 150 Parts on return but the Workshop still needed L2–5. | The extra crew arrived after the Workshop upgrades. It had no parallel work during 05 under the default priorities. |
| 05 | HQ4 took 1 h. The next visit built the tower in 300 s, waited 84 s for the gate order and started its 600 s clearance. The gate was clear at 30:16:24. | The city reconciled at 37:00:00. The final 06:43:36 was time until return. Shortening clearance alone would have to move completion into the open visit to advance that observation. |
| 06 | At the same return the city already had 1,116 Parts and 960 Food. The second Warehouse took 60 s. Paying left 416 Parts and 160 Food. | Active first had the delivery stock at 02:28:36 and met the full checklist at 02:47:11. The checklist requires 1,200 Parts produced over time and a delivery of 700 Parts. |
| 07 | The city had 384 Data against the 300 payment. The ring waited 30 s in the queue and took 15 s to clear. | Regular spent 105 s on 06 and 07 combined. Active needed 35 s after 06 to reach 300 Data, including 15 s clearing the ring. |
| 08 | HQ5 finished at 43:01:45. Warehouse L11 and Workshop L10 finished by 61:25:00. The next visit started at 72 h. | During all 2,295 observed foreground seconds on 08, capacity was below at least one delivery requirement. There were still 57 orders to place after HQ5. |
| 09 | At 109 h the city could afford the shipment. The last Farm upgrade took until 110:30:00. The next payment was at 120 h. | Upgrades and the return schedule determined the last stretch. The payment left 3,320 Food. |
| 10 | Stock first covered the price at 126 h. Both final Warehouse and Workshop upgrades started at 150 h. Warehouse L16 finished at 153 h. | The final visit at 157 h paid 25,000 Parts and 6,000 Data. The city retained 8,912 Parts and 5,328 Data. The closing entry, archive and subsequent upgrade all succeeded. |

### Holding the calendar and priorities fixed

All comparisons here use the regular calendar unless a different schedule is named. Each control changes one group of modifiers or one rule for assigning work. The same priorities can result in different orders when resources or crews differ.

| Control | Finish | Visits | Measured effect |
| --- | ---: | ---: | --- |
| Standard | 157:00:00 | 21 | 98 orders, 28 waited and four started during an absence. |
| BaseRates | 157:00:00 | 21 | Retain offline grants and work unlocks. Removing the other economic modifiers delayed 03 by 125 s and 04 by 10:56:47. Both routes reached 05 together. |
| EightHours | 157:00:00 | 21 | Keep other bonuses and cap production at 8 h. Time beyond the cap rose from 10:10 to 17:00 (hours and minutes). |
| Sparse-EightHours | 240:00:00 | 21 | The same control on Sparse raised time beyond the cap from 50:05 to 76:35. Both Sparse cases finished in 10 days. |
| NoQueue | 174:00:00 | 23 | Use every available crew but issue only orders that can start immediately. 08 stayed at 72 h. 09 moved from 120 h to 133 h. The queue saved two visits and 17 h overall. |
| Serial | 349:01:20 | 45 | Use one crew and no queue. Relative to NoQueue, using the additional crews saved 24 visits and 175:01:20. This scheduled run differs from the 3.12 serial control, which returns promptly at deadlines. |

Serial completed before ordering the last optional Scrap Yard and used 97 jobs. Its crew effort was only 10 s lower than NoQueue. The elapsed differences above include the effect of missing the next decision window. They are specific to this order of work.

The economic grants left more margin even where the completion visit was unchanged. Regular retained 1,460 Water at 08 and 3,320 Food at 09. BaseRates retained 50 Water and 100 Food respectively. The offline extensions provided an additional 6 h 50 min of eligible production on Regular and 26 h 30 min on Sparse. Actual output depends on inputs and free storage.

### Changing the order of work

| Regular variant | Change | 09 saved | 10 saved | Visits |
| --- | --- | ---: | ---: | ---: |
| Standard | Start the final Warehouse and Workshop upgrades at 10 | 120:00:00 | 157:00:00 | 21 |
| EarlyClear | Make the City Core ring available for clearance during 05 | 120:00:00 | 157:00:00 | 21 |
| ProductionFirst | On 08 prioritise the Workshop and pump ahead of the Warehouses | 126:00:00 | 168:00:00 | 22 |
| PrepareWarehouse | Allow Warehouse L12–16 during 09 | 126:00:00 | 168:00:00 | 22 |
| PrepareWorkshop | Allow Workshop L11–15 during 09 | 126:00:00 | 168:00:00 | 22 |
| PrepareFinale | Allow both upgrade chains during 09 | 126:00:00 | 126:01:20 | 17 |

EarlyClear cleared the ring once during 05. The player could confirm 06 and 07 separately at the same simulated second, saving 45 s locally and no visits. ProductionFirst delayed 08 by a visit. Advancing just one of the final two chains also used an extra visit because the remaining chain still required five upgrade decisions after 09.

Advancing both chains let the player complete **09 and 10 on the same visit**. The city had 33,912 Parts and 8,328 Data immediately after 09. Four Radio Tower upgrades took 80 s. The city also built the last optional Scrap Yard in parallel. This strategy saved 30:58:40 against Standard, finishing 17:58:40 before the six-day goal. The two paths used the same 98 jobs, eight deliveries and 32:58:40 of crew effort. A price increase would also affect the standard and sparse paths. Test that trade-off before selecting a change.

### Implications for the approved reviews

- **4.4** Keep the opening prices as the control. Compare ways to shorten the HQ2 saving interval while retaining the tutorial sequence. Check the visibility of the next action and recovery from zero Food in Play Mode.
- **4.5** Investigate timing around the end of a visit, including work for the second crew. The default tower and clearance sequence takes 984 s in a 600 s visit. The gate order uses 10 Data. A small price reduction alone cannot fit the two timers into that window.
- **4.6** Review 06 and 07 together. A pre-cleared city already meets both checklists in one visit. Compare supply requirements before considering any additional condition. Preserve credit for earlier work.
- **4.7–4.8** Compare late preparation and early preparation before choosing any change to 09 or 10. The first observed stock above the final price is often hours ahead of the last upgrades. Review how the two paths differ in meaningful work after 09.
- **4.9** Measure each reward separately. Delivery reserves and recovery are useful even when the next visit fixes the finish time.

### Reproduction and limits

Run `CampaignSessionTests` in Unity Edit Mode. Every case writes its order log and `Library/Objectives-<case>.csv`. The [combined CSV](CampaignComparison.csv) contains the resulting rows with one header. Standard schedules replay twice and compare both files. Controls use isolated cities. The two economic controls filter a detached copy of the earned modifiers for the runtime calculation after each award. The saved rewards and unlocks remain intact. Serial and NoQueue restrict submitted work, leaving the actual scheduler in charge of deadlines and debits.

Each row spans the previous saved completion up to the current one. `visit` is the attended visit number. `finish_s` and `first_affordable_s` are elapsed times from creation. The latter is the first observed sufficient stock during this objective, blank for free goals. Offline changes can occur earlier within the observation interval. A zero-length objective can still contain a manual delivery.

- `online_s` plus `away_s` equals `elapsed_s`. `capped_s` counts absence beyond the production allowance. `away_idle_s` counts seconds away with no active job. Production may still be running and the player may still need resources.
- `busy_s` counts elapsed time with any crew working. `parallel_s` is the subset with multiple crews. `crew_s` counts each working crew. A job crossing a goal boundary contributes time to both windows. `orders` and `queued` count requests by submission time.
- `slots_full_s` counts open seconds when the chosen policy has no work slot left. `deferred_s` counts open seconds when a later target was available. `short_s` counts open seconds with insufficient delivery stock after decisions. `capacity_s` is the subset where storage cannot yet hold the required payment and reserve. These observations can overlap with work. They do not measure the amount of production discarded offline.

These are deterministic scenarios, with decisions on the first eligible tick. They do not measure player reading time, retention or the distribution of real build orders.

**Unity Editor 6000.7.0f1 · v1 on ffd3d7d83 with the comparison tests.** All 75 selected Edit Mode tests passed, including the original serial checks, both replay passes for the five baseline cases, ten comparison cases, offline limits and the catalog. Only tests and evidence changed.

## 4.4 Opening balance and the next action

[Unity results for all 18 routes](CampaignOpening.csv) · [Edit Mode comparison](../X-Idle/Assets/AfterAutomationTests/CampaignSessionTests.Opening.cs) · [Play Mode checks](../X-Idle/Assets/AfterAutomationTests/PlayMode/FreshCityRouteTests.Opening.cs)

### Isolated changes through objective 04

Both profiles begin with the real tutorial order, a free Energy Farm, a free Scrap Yard, one crew and no waiting slots. Regular follows the approved 15-minute and 10-minute visits. Active continues without closing the first session. Each comparison changes a single input in a temporary city. The current catalog, templates and saved player data remain untouched. The table uses minutes and seconds from city creation except for the HQ wait, which runs from completion of Yard L2 to starting HQ2.

| Change from v1 | HQ wait | 01 saved | 02 paid | First order for 03 | Active 03 paid |
| --- | ---: | ---: | ---: | ---: | ---: |
| Current terms | 03:57 | 07:42 | 11:18 | 12:16 | 29:12 |
| HQ2 at 92 Scrap | 03:07 | 06:51 | 10:28 | 11:26 | 28:22 |
| HQ2 at 69 Scrap | 02:17 | 06:01 | 09:38 | 10:35 | 27:31 |
| Warehouse at 15 instead of 25 Scrap | 03:57 | 07:10 | 10:46 | 11:44 | 28:40 |
| HQ2 in 15 instead of 30 s | 03:57 | 07:41 | 11:18 | 12:15 | 29:11 |
| Scrap storage factor 1.5 instead of 1 | 03:57 | 07:42 | 11:18 | 12:16 | 30:23 |
| 02 at 40 instead of 60 Scrap | 03:57 | 07:42 | 10:36 | 11:34 | 28:30 |
| 03 at 35 instead of 50 Food | 03:57 | 07:42 | 11:18 | 12:16 | 29:12 |
| 03 at 40 instead of 60 Water | 03:57 | 07:42 | 11:18 | 12:16 | 29:12 |

The first order under 03 is the Scrap Yard L3 upgrade. The separate UI check follows the protocol shortcut to the building site. All 18 routes reached the first reward by 10 minutes, confirmed 02 and ordered more work before the first 15 minutes elapsed. All paid 04 without grants, with exactly one receipt per paid goal. Idle measurements have no pass threshold.

### What changes the opening

- **HQ2 price.** With 115 Scrap the longest stretch without an available planned action was 4:02, including 5 s of Yard work. At 92 it fell to 3:12 and at 69 to 2:22. Both lower prices let Regular build the Greenhouse early enough to accumulate Food while away. After paying 03 each retained 160 Food. Regular reached 04 at 13:00:45 in both cases, compared with 13:03:13 on v1.
- **Other purchases and timers.** A less expensive Warehouse moved the opening forward by 32 s while leaving the HQ wait unchanged. Cutting the HQ timer in half saved one second on 01 because the Farm upgrade still needed Scrap. The larger Scrap storage factor raised L1 capacity from 200 to 250. It had no effect on the opening milestones and delayed Active 03 by 71 s under the chosen priorities.
- **Deliveries and recovery.** Paying 40 Scrap at 02 brought the next order forward by 42 s. Each route paid as soon as possible, leaving less than one Scrap. With the original 03 payment, Regular regrew 15 Food in 60 s. Reducing the Food payment to 35 while keeping the stock requirement at 50 left 15 immediately and advanced Active 04 by 31 s. Regular 04 stayed unchanged. Reducing Water added 20 units to the reserve without advancing either schedule.

The CSV records all timestamps in seconds. `food15_seen_s` is the first observation at or after 03 with enough Food for the Workshop. `longest_before01_s` and `longest_after01_s` cover only the first 900 seconds. The regular return times include any delay until the next visit. No reaction time is added for reading or tapping.

### Play Mode and recommendation

In the current checklist the HUD says **Build Greenhouse** after 02. Following the shortcut with enough Scrap for a pump selects an unavailable Greenhouse. Its recipe needs 10 Water and the city has no producer. It also costs 45 Scrap versus 35 for the Water Extractor. Selecting the Water Extractor manually allowed the current route to continue. A cloned checklist with the two building conditions reversed showed **Build Water Extractor** and selected the available row. Both buildings still had to reach L3.

The continuous Play Mode route completed the tutorial, followed the HUD and both delivery confirmations, then upgraded HQ to L3 and built the Workshop using only production. The tests checked the saved milestone, one receipt for each delivery, text fit and the stock after paying 03. Times below are minutes and seconds since the start of the city.

| HUD order at 03 | HQ2 Scrap | 01 | 02 | Pump ordered | Greenhouse ordered | Greenhouse built | 03 | Workshop built |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Greenhouse first, manual correction | 115 | 07:42 | 11:18 | 13:10 | 15:42 | 16:27 | 29:12 | 36:12 |
| Water first | 115 | 07:42 | 11:18 | 13:10 | 15:42 | 16:27 | 29:12 | 36:12 |
| Water first | 92 | 06:51 | 10:28 | 12:19 | 14:51 | 15:36 | 28:22 | 35:22 |
| Water first | 69 | 06:01 | 09:38 | 11:29 | 14:01 | 14:46 | 27:31 | 34:31 |

**Candidate for 4.10.** Lead with the Water Extractor on 03 and quote 69 Scrap for HQ2 only. Keep both free starters, the tutorial sequence, other prices, timers, storage and payments unchanged. The 69 price leaves 59 s to place the Greenhouse order before closing compared with 9 s at 92. Ordering in time allows work and production to continue offline. Finishing it in the first session is optional. The tests advance a controlled clock and cannot predict how quickly people read or tap. Compare this candidate with v1 across the full campaign before adoption.

HQ currently uses one curve for every upgrade. The tests change a copy for L2 and restore the standard base before L3, verified at 230 Scrap. Applying the change to the shared base would also reduce later prices. A level-specific price would need explicit support and review in 4.11. The HUD order is also limited to the trial catalog. The live shortcut still selects the Greenhouse.

**Unity Editor 6000.7.0f1 · f88faad5f plus the opening tests.** All 53 selected Edit Mode tests and 7 Play Mode tests passed. The two Edit Mode opening tests each run nine trials. Recreate the CSV by running `CompareOpening` and joining `Library/Opening-Regular.csv` and `Library/Opening-Active.csv` under a single header. Run `OpeningWith` in Play Mode for the four UI routes.

## 4.5 Industrial Recovery and Communication Network

**4.4 approved for the candidate comparison.** Charge 69 Scrap for HQ2 only, keep the HQ3 quote at 230 Scrap and list the Water Extractor before the Greenhouse in the 03 checklist. The v1 assets remain in use pending 4.10 and 4.11. All 4.5 trials except V1 include this opening. No change to the 04 or 05 story, unlocks or delivery amounts is assumed.

[All measurements](CampaignIndustry.csv) · [Edit Mode comparisons](../X-Idle/Assets/AfterAutomationTests/CampaignSessionTests.Industry.cs) · [Play Mode route](../X-Idle/Assets/AfterAutomationTests/PlayMode/FreshCityRouteTests.Industry.cs)

### Effect of the approved opening

Times are elapsed hours, minutes and seconds since creation. The fourth visit for Regular begins at 24 h and the fifth at 30 h. For Sparse these visits begin at 37 h and 48 h.

| Schedule | Opening | 04 saved | HQ4 ordered | Gate cleared | 05 saved | 07 saved |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Regular | V1 | 13:03:13 | 24:00:00 | 30:16:24 | 37:00:00 | 37:01:45 |
| Regular | Approved | 13:00:45 | 13:09:17 | 24:16:24 | 30:00:00 | 30:01:45 |
| Active | V1 | 00:54:03 | 00:59:42 | 02:16:06 | 02:16:06 | 02:47:46 |
| Active | Approved | 00:52:22 | 00:58:01 | 02:14:25 | 02:14:25 | 02:46:05 |
| Sparse | V1 | 24:03:13 | 37:00:00 | 48:16:24 | 61:00:00 | 61:01:45 |
| Sparse | Approved | 24:00:45 | 24:09:17 | 37:16:24 | 48:00:00 | 48:01:45 |

The earlier opening lets both scheduled players start HQ4 before the third visit closes. Regular can now start it at 13:09:17, with **43 seconds left**. Completing HQ4 before the next visit moves First Signal forward by 7 h for Regular and 13 h for Sparse. In Active the opening advances 04 and 05 by 101 s each.

### Inputs and power

The Workshop still costs 80 Scrap and 15 Food, takes 120 s to build and needs L5 for the 150 Parts delivery. The Radio Tower costs 120 Scrap, 30 Parts and 20 Food. Each input comparison reduced a single recipe input by 25% while keeping the output, level multipliers and purchase prices fixed.

| Change relative to Approved | Regular and Sparse | Active |
| --- | --- | --- |
| Workshop Scrap from 0.12 to 0.09 | Same 04 and 05 times. HQ4 started 4 s earlier. | 04 advanced by 3 s and 05 by 7 s. |
| Workshop Energy from 1 to 0.75 | Same 04 and 05 times. HQ4 started 4 s later. | 04 advanced by 65 s and 05 by 61 s. |
| Tower Parts from 0.04 to 0.03 | Same timing. 0.01 extra Parts at the gate. | Same timing. 0.841 extra Parts at the gate. |
| Tower Energy from 1 to 0.75 | Same timing. | Same timing. |

The approved route reached zero stored Energy in all three profiles. The Workshop was input-limited for 468 sampled seconds on each scheduled run and 2,544 s in Active. The tower had zero sampled input-limited seconds on those routes. The meter combines all recipe inputs and excludes full storage. A zero reading alone cannot identify which input constrained a particular tick.

**Earlier Energy Farm L5.** FarmBeforeWorkshop prioritises the Farm between HQ3 and the Workshop. Active completed 04 at 00:47:59, 4 min 23 s earlier, and 05 at 02:10:29, 3 min 56 s earlier. Regular still paid 04 at 13:00:45, while its HQ4 order slipped to 13:09:57. That leaves only 3 s in the visit. FarmWithHq instead prioritises the Farm after ordering HQ4, before the Warehouse. It increases simultaneous work on 05 from 75 to 120 s relative to HqFirst. It does not improve the 05 finish on any of the three schedules. On Regular the Parts stock before opening the gate falls from 1,115.96 to 737.642. Keep the Farm upgrade optional.

### How the second crew and queue are used

The **HqFirst** trial reserves 345 Scrap for HQ4 before spending on the next Warehouse levels. This matches the priority of the HQ prerequisite in the 05 checklist. Warehouse L3, L4 and L5 then occupy the second crew for 10, 20 and 45 s while HQ4 is in progress. The 75 s total excludes time spent waiting to afford an order. The previous warehouse-first order had no simultaneous work at this stage.

Regular ordered HQ4 at 13:02:50, leaving 7 min 10 s in the third visit. Sparse had the same margin. Both profiles still returned for 05 at the same time. In Active, 05 moved from 02:14:25 to 02:08:46, saving 5 min 39 s. Only 44 s of that difference remained by 07. Both crews are available before 05. The two waiting slots become available only when 05 is saved.

**PreparePump** keeps the HQ-first order and brings forward the Water Extractor L4 upgrade already on the route to 08. Once the gate is open, the player can build a second Warehouse and upgrade the original to L6, then queue Energy Farm L5 and Water Extractor L4. NoQueue makes the same jobs eligible but waits for a crew before submitting. OneCrew adds a one-job limit. These comparisons restrict player orders and preserve all unlocks.

| Policy | Regular 05 | Regular 07 | Active 05 | Active 07 | Peak waiting |
| --- | ---: | ---: | ---: | ---: | ---: |
| HqFirst | 30:00:00 | 30:01:45 | 02:08:46 | 02:45:21 | 1 |
| PreparePump | 30:00:00 | 30:02:00 | 02:08:46 | 02:45:21 | 2 |
| NoQueue | 30:00:00 | 30:02:05 | 02:08:46 | 02:45:21 | 0 |
| OneCrew | 30:10:00 | 48:00:35 | 02:35:06 | 03:23:44 | 0 |

With both crews, filling both slots saved only 5 s by 07 against the same work without queuing on Regular. The pump displaced the ring clearance by 15 s compared with HqFirst. It makes sense to keep the second slot available for players about to leave, without requiring the pump early. With one crew, Regular completed the gate exactly at the visit boundary. The next manual order had to wait for a later visit.

### Clearance and First Signal

After HQ4, the tower took 300 s to build. At full output the city accumulated 10.08 Data in 84 s. The gate consumed 150 Scrap, 10 Parts and 10 Data. The layout of the visit leaves 216 s from the first possible order to closing, assuming immediate decisions.

| Gate duration | Regular 05 | Regular 07 | Sparse 05 | Sparse 07 | Active 05 | Active 07 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 600 s | 30:00:00 | 30:01:45 | 48:00:00 | 48:01:45 | 02:14:25 | 02:46:05 |
| 300 s | 30:00:00 | 30:01:45 | 48:00:00 | 48:01:45 | 02:09:25 | 02:46:05 |
| 180 s | 24:09:24 | 30:00:15 | 37:09:24 | 48:00:15 | 02:07:25 | 02:46:05 |

The three-minute option leaves 36 s to place the second Warehouse before the scheduled visit closes. It brings First Signal into the fourth visit under ideal timing, yet advances 07 by only 90 s on the two schedules. Active still needs the same production and Data for subsequent deliveries. Real travel and decision time could consume the 36 s margin.

### Play Mode checks

The fresh-city tests use the approved opening, the real tutorial, manual delivery confirmations and the HQ-first route. No stock is injected. The Workshop occupies the final starter plot in City Core. The protocol button takes the player to a free site in Ironworks for the Radio Tower. The production clock advances only when the test steps it. Travel, reading and input latency are excluded.

The tests check the 150 Scrap, 10 Parts and 10 Data debit even after a repeated request on the reserved plot. They check one saved 05, one First Signal decision and one journal entry. After the gate opens, one Warehouse job runs in each district. The HUD shows 2/2 working and 2/2 waiting. On return after 95 s, the IDs of the two newly active jobs match the original queued orders in sequence. No manual delivery has occurred in the player's absence. The 600 s test reconciles the clearance on return from a 600 s absence. In the 180 s trial the queue is still locked at 179 s and opens on the next tick.

### Reading and repeating the comparison

Run `CompareIndustry` in Unity Edit Mode. Each schedule tests 14 cases in isolated cities from creation through 07. The 06 and 07 checkpoints show where a time saving carries through to the next visit. Their terms are unchanged. Combine `Library/Industry-Regular.csv`, `Library/Industry-Active.csv` and `Library/Industry-Sparse.csv` in that order, keeping the first header.

- All timestamps use seconds from city creation. `workshop_s` is completion of the first Workshop. `gate_done_s` is the paid deadline. `goal05_s` is the observation at reconciliation. The two can differ by a full return interval.
- `parallel05_s` counts overlapping paid work between the saves of 04 and 05. `parts_at_gate` and `data_at_gate` are stocks immediately before the one clearance payment. Energy and input limits are observed on foreground ticks while pursuing 04 and 05. The simulations do not estimate inventory between offline checkpoints.
- `peak_queue` and `queued_starts` count simultaneous waiting jobs and delayed starts respectively through the save of 07. `farm5_start_s` is blank if Farm L5 has yet to start. No player commands or deliveries are issued during an absence.

### Recommendation for 4.10

Keep the current Workshop and Radio Tower inputs, purchase prices, 04 and 05 deliveries, 600 s clearance and reward timing. Prioritise HQ4 in the route and use the second crew for Warehouse upgrades. The scheduled player gains 6 min 27 s of margin for placing the HQ order. Keep both waiting slots available for an absence. Leave early Farm and Water Extractor upgrades optional.

The 180 s gate is worth revisiting if seeing First Signal before leaving becomes a design priority. Getting there in one visit requires spending at most 36 s on travel, reading and decisions. The 300 s option still crosses the visit boundary. Neither alternative advances 07 in Active.

**Unity Editor 6000.7.0f1 · f7e131da7 plus the industrial tests.** All 66 selected Edit Mode and 8 selected Play Mode tests passed. The 42 industrial comparisons cover 14 variants on three schedules. No player build was produced.

## 4.6 Resource Independence and District Restoration

**4.5 approved for comparison.** All trials start fresh with the 69 Scrap HQ2 quote, Water Extractor first on 03, HQ4 before Warehouse upgrades, current production recipes, 600 s at the Ironworks gate and two waiting slots after 05. The applied game catalog stays at v1 until the combined review. No changes to the conditions, the reward values or the story were tested.

[Measurements](CampaignSupply.csv) · [Edit Mode comparisons](../X-Idle/Assets/AfterAutomationTests/CampaignSessionTests.Supply.cs) · [Play Mode deliveries](../X-Idle/Assets/AfterAutomationTests/PlayMode/FreshCityRouteTests.Supply.cs)

### Current terms and separate payments

06 checks for two Warehouses and at least 1,200 Parts produced since tracking began. Confirmation spends 700 Parts and 800 Food and adds one hour to offline production. 07 checks Ironworks access and the two specified sites in Ironworks and City Core. Clearing the City Core site costs 150 Scrap and 10 Parts in its own order. Confirmation spends 300 Data and grants a 15% discount on new buildings.

Times below start at city creation. The 05 column uses the first reconciliation that records completion. The last three columns give elapsed time between checkpoints, including missed visits. A zero interval means two confirmations in the same simulated second. These runs exclude reading time, navigation and input latency.

| Schedule | 05 saved | 06 saved | 07 saved | 06 duration | 07 duration | Combined |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Regular | 30:00:00 | 30:01:00 | 30:01:45 | 00:01:00 | 00:00:45 | 00:01:45 |
| Sparse | 48:00:00 | 48:01:00 | 48:01:45 | 00:01:00 | 00:00:45 | 00:01:45 |
| MissedEvening | 61:00:00 | 61:01:00 | 61:01:45 | 00:01:00 | 00:00:45 | 00:01:45 |
| Active | 02:08:46 | 02:45:06 | 02:45:21 | 00:36:20 | 00:00:15 | 00:36:35 |

Regular returns with 1,437.465 Parts already produced and 1,116 in storage, 960 Food and 384 Data. The second Warehouse takes 60 s. Paying leaves 416 Parts and 160 Food. Both crews are busy, so the ring waits 30 s before 15 s of work. 07 leaves 89.4 Data.

Active reaches 05 with 706.302 Parts produced and 488.936 available. The supplies for 06 are affordable at 02:27:38. Production reaches 1,200.212 at 02:45:06, another 17 min 28 s later. The player already has 333.673 Data then. Only the 15 s clearance remains. Increasing the delivery can consume a useful reserve even when the production condition already sets the pace.

### Changing one delivery at a time

The table gives durations for the Normal route. Parts1000 increases the Parts charge on 06 from 700 to 1,000. Food1000 increases Food from 800 to 1,000. SplitData transfers 100 Data from 07 to 06 and keeps the total at 300. Data420 and Data450 change only the Data charge on 07.

| Terms | Regular 06 | Regular 07 | Regular total | Sparse total | MissedEvening total | Active total |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Current | 00:01:00 | 00:00:45 | 00:01:45 | 00:01:45 | 00:01:45 | 00:36:35 |
| Parts1000 | 00:01:00 | 00:00:45 | 00:01:45 | 00:01:45 | 00:01:45 | 00:46:48 |
| Food1000 | 00:03:26 | 00:00:15 | 00:03:41 | 00:03:41 | 00:03:41 | 00:36:35 |
| SplitData | 00:01:00 | 00:00:45 | 00:01:45 | 00:01:45 | 00:01:45 | 00:36:35 |
| Data420 | 00:01:00 | 00:05:01 | 00:06:01 | 00:06:01 | 00:06:01 | 00:48:20 |
| Data450 | 00:01:00 | 06:59:00 | 07:00:00 | 13:00:00 | 11:00:00 | 00:52:30 |

- **Parts1000** leaves Regular with 116 Parts after 06 and saves no time. Active has 0.177 Parts left. Replenishing the 10 Parts needed to clear the ring contributes to the extra 10 min 13 s across both objectives.
- **Food1000** exceeds the initial 960 capacity. On Regular the second Warehouse raises it to 1,080. The payment leaves 0.269 Food and the intervening production shortens the ring wait. The net increase across 06 and 07 is 116 s. Active already waits for Parts production.
- **SplitData** adds a third line to the 06 delivery for no change in completion time on the Normal route.
- **Data420** leaves Regular with 0.119 Data and Active with 0.069. It adds 4 min 16 s on Regular and 11 min 45 s on Active. The extra wait comes after the ring is already clear.
- **Data450** initially exceeds the 432 Data capacity of a second L1 Warehouse alongside the original L5. The planned L6 upgrade removes this restriction after another 30 s. Even with space, production misses the end of the visit. Regular finishes at 37 h, Sparse at 61 h and MissedEvening at 72 h.

### Credit for earlier work

Normal builds the second Warehouse on the cleared gate after 05 and clears the City Core ring after 06. Cleared makes the ring eligible during 05. Storage builds the second Warehouse on another free site and upgrades the first to L6 during 05. Both combines these actions. The GateThen rows defer preparation until the Ironworks gate order is paid. All times in this table use the current delivery amounts.

| Preparation | Regular 05 | Regular 06 | Regular 07 | Active 06 | Active 07 | Data at 05, Regular |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Normal | 30:00:00 | 30:01:00 | 30:01:45 | 02:45:06 | 02:45:21 | 384 |
| Cleared | 30:10:00 | 37:01:00 | 37:01:00 | 02:47:22 | 02:47:22 | 384 |
| Storage | 30:10:00 | 37:00:00 | 37:00:15 | 03:10:01 | 03:10:16 | 648 |
| Both | 30:10:00 | 37:00:00 | 37:00:00 | 03:11:02 | 03:11:02 | 648 |
| GateThenCleared | 30:00:00 | 30:01:00 | 30:01:00 | 02:45:06 | 02:45:06 | 384 |
| GateThenStorage | 30:00:00 | 30:00:00 | 30:00:15 | 02:51:18 | 02:51:33 | 648 |
| GateThenBoth | 30:00:00 | 30:00:00 | 30:00:00 | 02:51:11 | 02:51:11 | 648 |

Early spending can cost a visit. On Regular, starting preparations as soon as possible during 05 pushes the gate deadline to the exact visit boundary at 30:10:00. The first manual payment has to wait until 37 h. A zero gap between confirmations hides this delay.

Waiting until the 600 s gate order is paid gives the second crew enough time for the 15 s clearance, the 60 s build and the 90 s upgrade in the remaining 216 s of that visit. With both preparations, Regular returns at 30 h to 1,872 Parts, 1,620 Food and 648 Data. Each payment requires a separate confirmation. All three scheduled profiles can immediately pay both even at 450 Data. Pre-clearing alone saves 45 s with the current price. Preparing only storage leaves the 15 s clearance.

On Active, GateThenBoth finishes 5 min 50 s later than Normal. At 05 the prepared city has credited 641.579 Parts against 706.302 on Normal. Less production has accumulated by the time the gate opens. GateThenCleared alone saves 15 s on Active.

### Play Mode

Two fresh cities continue through the actual tutorial and 600 s gate. Both start the two queued upgrades during a 95 s absence, then spend another six hours offline before confirming 06. The current-price city clears the ring after 06. The second city queues the ring before the long absence and uses 420 Data on a cloned catalog. These are UI and persistence checks with a different visit pattern from the Edit Mode measurements.

The offline report leaves 06 pending. Both cities use Review delivery, Deliver and Continue twice. With 300 Data due, 15 s separate the confirmations. In the prepared city the player can confirm both at the same simulated time. An earlier quote for either payment is stale after confirmation. The saved city has five receipts through 07 and points to 08.

### Repeating the trials

Run `CompareSupply` and `CompareGateFirstSupply` in Unity Edit Mode. For each of Regular, Sparse, Active and MissedEvening the first test runs four preparations with six supply variants. The second runs three preparations with Current, Data420 and Data450. Combine the four `Library/Supply-<schedule>.csv` files in the schedule order above, then the four `Library/GateFirstSupply-<schedule>.csv` files in the same order, retaining one header.

- `goalNN_s` is the observed completion time in seconds since creation. `stockNN_s` is the first observation of sufficient delivery stock while that objective is current. `elapsed06_s` and `elapsed07_s` sum to `combined_s`. A running order can finish at the exact visit boundary, when no further payment is possible.
- `produced05` and `produced06` measure cumulative credited Parts when 06 opens and immediately before its payment. Inventory columns refer to live stock, with `capacity05` in Data units. `capacity_block_s` counts foreground seconds during 06 and 07 when a delivery exceeds storage capacity.
- `ring_done_s` is the paid job deadline. The tests verify one clearance, two separate receipts, stale quote rejection, exact deductions, a nine-hour offline allowance, the new-building discount and saved progress to 08. No inventory grants or automatic delivery commands are used.

### Recommendation for 4.10

Keep the 06 delivery of 700 Parts and 800 Food, the 1,200 production requirement and the 07 delivery of 300 Data. Preserve full credit for previously cleared sites. Give the Ironworks order priority before optional preparation for the next visit.

The two objectives can still be confirmed back to back, and Regular completes 07 about 18 h ahead of its 48 h reference. Higher prices do not consistently separate them. They drain the unprepared city's stock or cost a visit while a prepared city can still pay immediately. Keep the consecutive confirmations as a benefit of preparation. Any requirement for a separate visit would need a new design decision. This comparison ends at 07 and makes no claim about the final campaign duration.

**Unity Editor 6000.7.0f1 · 25d25b9d0 plus the supply tests.** Both Edit Mode runs passed (4/4 and 89/89, 92 distinct tests). The repeated Regular comparison reproduced the same 24 rows. There are 132 distinct schedule, preparation and delivery combinations. All five selected Play Mode tests passed. No player build or changes to game assets.

## 4.7 Autonomous City and Regional Stabilization

**4.6 approved for comparison.** The trials keep the approved opening, HQ4 priority, 600 s gate and original 06 and 07 payments. The main route starts preparations for the second Warehouse after 05. Prepared uses the optional GateThenBoth route from 4.6. Each Edit Mode run starts from the tutorial, earns its stock and stops immediately after 09.

[Measurements](CampaignRegion.csv) · [Edit Mode routes](../X-Idle/Assets/AfterAutomationTests/CampaignSessionTests.Region.cs) · [Play Mode checkpoint](../X-Idle/Assets/AfterAutomationTests/PlayMode/FreshCityRouteTests.Region.cs)

### HQ5 and the storage path

08 requires HQ5, Warehouse L11, Workshop L10 and a delivery of 4,500 Parts and 7,000 Water. 09 requires Energy Farm L14, Greenhouse L13 and a delivery of 3,000 Data and 16,000 Food. StorageFirst prioritises both Warehouses after ordering HQ5. ProductionFirst puts the Workshop and Water Extractor ahead of the Warehouses. Each policy can use available crews for other eligible orders. All times below are elapsed from city creation.

| Schedule | 07 | HQ5 | 08 storage | 08 production | 09 storage | 09 production |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Regular | 30:01:45 | 36:01:45 | 61:00:00 | 72:00:00 | 109:00:00 | 120:00:00 |
| Sparse | 48:01:45 | 54:01:45 | 96:00:00 | 109:00:00 | 168:00:00 | 181:00:00 |
| MissedEvening | 61:01:45 | 67:01:45 | 109:00:00 | 120:00:00 | 181:00:00 | 192:00:00 |
| Active | 02:45:21 | 08:45:21 | 08:45:21 | 08:45:21 | 12:46:21 | 12:46:21 |

On Regular, HQ5 takes six hours and finishes at 36:01:45. From that deadline through 09 there are 42 more player orders. Fourteen precede the 08 delivery. The remaining 28 cover six Energy Farm upgrades, ten Greenhouse upgrades, nine Warehouse upgrades, two Water Extractor upgrades and a new Scrap Yard. The two manual deliveries are additional decisions.

On each scheduled profile storage first saves one visit on both objectives. On Regular, 08 spends 2,295 foreground seconds below a required storage capacity, against 2,895 for production first. On Active both paths have the necessary stock before the six-hour HQ upgrade completes. The upgrade itself determines 08, and 28 orders remain through 09.

The Regular player reaches 08 at 61 h and 09 at 109 h, 11 h earlier than each calendar reference. For 09 the stock is already sufficient at 102 h, yet the building requirements still prevent immediate delivery. Lowering a price cannot remove a pending upgrade.

### How much the third crew contributes

The player earns a third crew on saving 08 in every run. TwoDirect and ThreeDirect limit submissions on 09 to two and three simultaneous jobs respectively, with no waiting jobs. This isolates the value of ordering a third job when a crew is idle. The third comparison restores the two waiting slots. The four rightmost columns refer to StorageFirst with the queue. “All three busy” counts the wall time with three simultaneous paid jobs, including any overlap during absence.

| Schedule | 09 two direct | 09 three direct | 09 with queue | Orders on 09 | Delayed starts | All three busy | Of which away |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Regular | 150:00:00 | 120:00:00 | 109:00:00 | 28 | 10 | 02:45:00 | 01:45:00 |
| Sparse | 229:00:00 | 181:00:00 | 168:00:00 | 28 | 10 | 02:45:00 | 01:45:00 |
| MissedEvening | 240:00:00 | 192:00:00 | 181:00:00 | 28 | 10 | 02:45:00 | 01:45:00 |
| Active | 14:00:40 | 12:45:21 | 12:46:21 | 28 | 13 | 02:50:00 | 00:00:00 |

On Regular, a third simultaneous order moves 09 from visit 20 to visit 16, saving 30 h. Using the queue saves another 11 h and one visit. Three crews work concurrently for 2 h 45 min during 09, including 1 h 45 min while away. The 28 orders include 10 delayed starts. The two direct policies each finish with 27 orders, because Warehouse L12 alongside L11 already holds enough Food. The queued route completes L13 and leaves 3,320 Food after payment, compared with 1,520 on the direct routes. These results describe each policy up to 09, including its choices about storage.

On Active, three direct jobs save 1 h 15 min 19 s over two, while queuing takes 60 s longer than three direct jobs. In the two-job case the Food balance at confirmation falls to 0.304. The value of queuing depends on whether the player can issue a new order immediately when a crew becomes free.

### Preparation and resource costs

| Route | Regular 08 | Regular 09 | Active 08 | Active 09 | Water after 08¹ | Food after 09¹ | Orders after HQ5¹ |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| StorageFirst | 61:00:00 | 109:00:00 | 08:45:21 | 12:46:21 | 1460 | 3320 | 42 |
| Prepared | 61:00:00 | 109:00:00 | 08:51:11 | 12:52:11 | 1460 | 3320 | 43 |
| PrepareFinale | 61:00:00 | 120:00:00 | 08:45:21 | 15:29:36 | 1460 | 12320 | 52 |
| Water6000 | 61:00:00 | 109:00:00 | 08:45:21 | 12:46:21 | 2460 | 3320 | 42 |
| Food14000 | 61:00:00 | 109:00:00 | 08:45:21 | 12:46:21 | 1460 | 5320 | 42 |
| EmptyWater | 72:00:00 | 120:00:00 | 11:59:37 | 16:00:37 | 1460 | 3320 | 42 |
| EmptyFood | 61:00:00 | 120:00:00 | 08:45:21 | 17:19:45 | 1460 | 3320 | 42 |

¹ Inventory and order counts in the last three columns are for Regular.

Prepared reaches 07 immediately on the scheduled return. It still pays 08 and 09 at the same visits as StorageFirst. In PrepareFinale the player also orders upgrades towards Warehouse L16 and Workshop L15 during 09. Regular pays 09 at 120 h with 52 orders since HQ5 and 12,320 Food left. Active pays at 15:29:36. A later payment on 09 may include useful preparation for 10. Its effect on finishing the campaign belongs to 4.8.

Reducing only the Water price to 6,000 brings the first sufficient stock on Regular from 61 h to 54 h. Reducing only the Food price to 14,000 brings it from 102 h to 96 h. Neither reduction changes the payment time for Regular or Active. Regular retains 1,460 Water and 5,580 Parts after the original 08 delivery, then 3,320 Food and 4,728 Data after 09.

### Recovery after losing a delivery input

EmptyWater removes all Water after the first valid quote on 08. EmptyFood removes all Food at the corresponding point on 09. In both cases the original quote returns InsufficientStock. The other resource remains untouched and no receipt exists until the player can pay again. Only city production replenishes the missing resource.

With continuous play, 7,000 Water takes 03:14:16 to recover and 16,000 Food takes 04:33:24 in separate runs. The payment leaves 0.672 Water or 0.239 Food respectively. Regular can pay at the following visit, 11 h later in both cases. This measures the wait until the next confirmation opportunity. There is no observation of the exact second the stock recovers while away.

### Play Mode

The UI test loads a focused checkpoint with seven objectives complete, HQ5, Warehouse levels 11 and 12, Workshop L10, Energy Farm L13, Greenhouse L12 and Water Extractor L10. The fixture supplies the exact Parts, Water and Data payments and 5,000 Scrap for upgrades. The Edit Mode timings use separate fresh cities without stock grants.

The player reviews and confirms 08. Water, Food and Parts are then empty. The HUD shows three busy crews and zero of two waiting slots occupied when the Farm, Greenhouse and second Warehouse upgrades start. On return from 11 h away, the game credits 9 h of production, reports the three original jobs complete and leaves 09 ready for review. Water reaches about 16,485 and Food fills to 19,320. The second confirmation saves 09. Reloading the saved city after a simulated 13 h absence credits 12 h, keeps three crews and two slots, and opens 10 without repeating completed work.

### Repeating the comparison

Run `CompareRegion` and `CompareRegionActive` in Unity Edit Mode. Combine the five `Library/Region-<report>.csv` files for Regular, Sparse, MissedEvening, Active-Orders and Active-Economy in that order, retaining one header. Each profile covers two priority orders and both direct policies. Regular and Active also cover preparation before 05, preparation during 09, two isolated price reductions and two depletion cases.

- `goalNN_s` is the observed save time. `hq5_s` is the job deadline, which can fall between visits. `orders_after_hq5` counts orders submitted from that deadline through the payment of 09. Orders already in the queue at the deadline are excluded. `store08` and `store09` give the two Warehouse levels at payment.
- `stockNN_s` is the first observation of sufficient supplies, including any stock later removed in a depletion test. `capacityNN_s` counts foreground seconds when at least one delivery line exceeds available storage. Recovery is measured from depletion to the successful manual confirmation. No commands or deliveries occur during absence.
- The overlap calculation clips each paid job to the interval from 08 to 09 and intersects periods of three simultaneous jobs with actual absences. The results exclude menu and reading time. They do not measure the end of the campaign.

### Recommendation for 4.10

Keep the current 08 and 09 deliveries, building levels, timers and reward timing. Prioritise the Warehouses after placing HQ5 and keep both waiting slots available when the third crew unlocks. A player staying online can choose to dispatch manually. Keep early preparation for 10 optional until the comparison of finishing times in 4.8.

**Unity Editor 6000.7.0f1 · 519c4a52e plus the regional tests.** The final run passed all 89 selected Edit Mode tests and all five selected Play Mode tests. The first continuous group exceeded the 180 s per-test timeout. Splitting its ten routes into two groups of five took 105 s and 121 s, and the rerun reproduced all 28 measurement rows. No game assets changed and no player build was produced.

## 4.8 Restoration Protocol and continued play

**4.7 approved for comparison.** The recommended route uses the approved opening and priorities through HQ4, the 600 s Ironworks gate, the original 06 and 07 deliveries, storage first after ordering HQ5, three crews after 08 and the 12 h offline limit after 09. V1 and V1Early use the unchanged opening and original order of work. All Edit Mode routes begin with a new city, use the tutorial and stop the campaign clock at the saved payment. No stock is granted.

[Measurements](CampaignFinale.csv) · [Edit Mode routes](../X-Idle/Assets/AfterAutomationTests/CampaignSessionTests.Finale.cs) · [Play Mode checks](../X-Idle/Assets/AfterAutomationTests/PlayMode/FreshCityRouteTests.RestorationFinale.cs)

### Reaching the full delivery

10 checks for Warehouse L16, Workshop L15, Radio Tower L5 and 120,000 Scrap produced since tracking began. Scrap production is cumulative and spending Scrap on upgrades preserves this progress. The player reviews and confirms 25,000 Parts and 6,000 Data in a single transaction.

On the V1 Regular route, 09 is paid at 120 h. The city has Warehouse L11 and L13, Workshop L10 and Radio Tower L1. It starts upgrading the L11 Warehouse and the Workshop together, upgrades the tower four times and adds one more Scrap Yard. With the first pair of upgrades complete, the next observed stock covers the payment at 126 h. Continue both chains at 126, 133, 144 and 150 h. Workshop L15 completes at 152 h and Warehouse L16 at 153 h. The first visit after both deadlines is at 157 h. The city can store 33,912 Parts and 11,328 Data and retains 8,912 Parts and 5,328 Data after confirmation.

### Preparation during 09

All times are elapsed hours, minutes and seconds from city creation except the interval from 09 to 10. Orders on 10 are new submissions from the confirmation of 09. The two manual deliveries are excluded.

| Regular route | 09 | 10 | Interval | Orders on 10 | Visits | Parts left | Data left |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| V1 | 120:00:00 | 157:00:00 | 37:00:00 | 15 | 21 | 8912 | 5328 |
| V1Early | 126:00:00 | 126:01:20 | 00:01:20 | 5 | 17 | 8855.156 | 2339.191 |
| Late | 109:00:00 | 150:00:00 | 41:00:00 | 15 | 20 | 8912 | 5328 |
| WarehouseFirst | 120:00:00 | 157:00:00 | 37:00:00 | 10 | 21 | 8912 | 5328 |
| WorkshopFirst | 120:00:00 | 157:00:00 | 37:00:00 | 10 | 21 | 8912 | 5328 |
| Early | 120:00:00 | 120:01:20 | 00:01:20 | 5 | 16 | 8855.156 | 2339.191 |
| EarlyTower | 120:00:00 | 120:01:05 | 00:01:05 | 3 | 16 | 8878.363 | 2337.258 |
| LateParts | 109:00:00 | 150:00:00 | 41:00:00 | 15 | 20 | 3912 | 5328 |
| EarlyParts | 120:00:00 | 120:01:20 | 00:01:20 | 5 | 16 | 3855.156 | 2339.191 |
| LateData | 109:00:00 | 150:00:00 | 41:00:00 | 15 | 20 | 8912 | 2328 |
| EarlyData | 120:00:00 | 126:00:00 | 06:00:00 | 5 | 17 | 8912 | 2328 |
| Empty | 109:00:00 | 168:00:00 | 59:00:00 | 15 | 22 | 8911.953 | 3846.855 |

Late follows the approved route and starts both final chains after 09. The schedule advances by one visit from V1. The player can cover the price at 120 h, yet needs another 30 h to complete the upgrades and return. At 150 h the city finishes in 6 days 6 h, within the 144–192 h reference range for Regular.

WarehouseFirst and WorkshopFirst move one chain into 09. Each still needs five upgrade orders on the other chain, and each finishes at 157 h. Early moves both chains into 09. This leaves 33,912 Parts and 8,328 Data immediately after paying 09. The player can complete 10 at 120:01:20 after four Radio Tower upgrades. EarlyTower also allows tower upgrades during 09 and saves another 15 s. The city can finish almost a day before the lower bound of the target window. The 6–8 day range is a design reference, with no mandatory delay.

### Price sensitivity by schedule

Each comparison changes a single price on an isolated catalog. LateParts and EarlyParts charge 30,000 Parts (+5,000, 20%) with Data held at 6,000. LateData and EarlyData charge 9,000 Data (+3,000, 50%) with Parts held at 25,000. Both price increases fit the tested city's storage. The Data trial deliberately exceeds the 8,328 Data left immediately after 09 in the prepared scheduled cities.

| Schedule | Late | Early | LateData | EarlyData |
| --- | ---: | ---: | ---: | ---: |
| Regular | 150:00:00 | 120:01:20 | 150:00:00 | 126:00:00 |
| Sparse | 229:00:00 | 181:01:20 | 229:00:00 | 192:00:00 |
| MissedEvening | 240:00:00 | 192:01:20 | 240:00:00 | 205:00:00 |
| Active | 22:34:16 | 23:06:41 | 26:36:23 | 27:05:18 |

The Regular baseline already has 30,000 Parts by the last visit. The higher price leaves 3,912 Parts on Late and 3,855.156 on Early, saving no visits and adding none. Raising Data to 9,000 leaves the Late finish unchanged. Early must return for another visit at 126 h. That is still 18 h short of six days. The prepared Sparse player finishes at 192 h and MissedEvening at 205 h. Both need an extra visit.

### What determines the finish

| Route | First Scrap check met | Stock covers price | Warehouse L16 | Workshop L15 | Radio Tower L5 | 10 saved |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Regular V1 | 120:07:28 | 126:00:00 | 153:00:00 | 152:00:00 | 120:01:30 | 157:00:00 |
| Regular Late | 109:08:06 | 120:00:00 | 147:00:00 | 146:00:00 | 109:01:30 | 150:00:00 |
| Regular Early | 120:00:00 | 120:00:00 | 99:25:00 | 111:00:00 | 120:01:20 | 120:01:20 |
| Regular LateData | 109:08:06 | 126:00:00 | 147:00:00 | 146:00:00 | 109:01:30 | 150:00:00 |
| Regular EarlyData | 120:00:00 | 126:00:00 | 99:25:00 | 111:00:00 | 120:01:20 | 126:00:00 |
| Regular Empty | 109:08:06 | 120:00:00 | 147:00:00 | 146:00:00 | 109:01:30 | 168:00:00 |
| Active Late | 22:34:16 | 21:07:24 | 20:56:21 | 18:21:21 | 12:47:51 | 22:34:16 |
| Active Early | 23:06:41 | 21:36:20 | 18:27:36 | 15:49:51 | 15:31:06 | 23:06:41 |
| Active LateParts | 22:34:16 | 22:53:48 | 20:56:21 | 18:21:21 | 12:47:51 | 22:53:48 |
| Active LateData | 22:34:16 | 26:36:23 | 20:56:21 | 18:21:21 | 12:47:51 | 26:36:23 |
| Active EarlyData | 23:06:41 | 27:05:18 | 18:27:36 | 15:49:51 | 15:31:06 | 27:05:18 |

In continuous play, the original price is affordable at 21:07:24 on Late. The final building is ready by 20:56:21. Production reaches 120,000 Scrap at 22:34:16, setting the finish time. Early reaches that requirement 32 min 25 s later. The higher prices move the last constraint to the delivery itself. LateParts adds 19 min 32 s and leaves 0.330 Parts. LateData adds 4 h 2 min 7 s and leaves 0.089 Data. EarlyData leaves 0.032 Data.

### Recovery and continued play

In Empty the city loses both Parts and Data after reviewing a valid quote at 150 h. The old quote is rejected, with no receipt or final reward. By the 157 h return production is still insufficient. The next visit at 168 h covers the full price and leaves 8,911.953 Parts and 3,846.855 Data. The 18 h interval measures the time until the player can confirm the recovered payment. It includes the wait for a scheduled visit.

Play Mode also starts with empty Parts and Data on a separate checkpoint. It has nine completed objectives, 120,000 credited Scrap, Warehouse levels 16 and 13, Workshop L15, Radio Tower L5, Energy Farm L14 and Scrap Yard L4. After 6 h offline the city has about 14,783 Parts and 3,281 Data. After another 12 h it has about 33,912 Parts and 9,847 Data. Neither absence triggers payment. The player reviews and confirms once, closes the dialogue, upgrades the Scrap Yard through its popup and reloads at L5 with the archive and production bonus intact.

Every fresh-city trial also checks the final receipt, stale quote rejection, the 10% production bonus, ten journal milestones and a further Scrap Yard upgrade. Separate Play Mode checks cover a failed save and retry, a quote invalidated by focus loss, the final checklist, the approved Marcus line, unchanged HQ renderers and archive navigation.

### Repeating the comparison

Run `CompareFinale` and `CompareFinaleActive` in Unity Edit Mode. Combine the `Library/Finale-<report>.csv` files in order, retaining one header. The reports are Regular, Sparse, MissedEvening, Active-Late, Active-Early, Active-LateParts, Active-LateData and Active-EarlyData.

- All times use seconds from city creation except the interval from 09 to 10, capacity pressure and the duration of the post-campaign upgrade. The latter is outside the measured finish time.
- Building columns record the actual deadlines. `scrap_seen_s`, `stock_seen_s` and `first_ready_s` record the first observed cumulative production requirement, sufficient combined supplies and full readiness while 10 is active. Stocks may have been sufficient before that observation. Empty retains the first ready time before the loss.
- `capacity_block_s` counts foreground seconds when a delivery line exceeds storage. The simulations omit reading, menu and travel time. The 6–8 day target applies to the regular schedule. The faster strategies and continuous profile remain diagnostic comparisons.

### Recommendation for 4.10

Keep the single delivery of 25,000 Parts and 6,000 Data, the current prerequisites, the text-only HQ event, the archive and the 10% production bonus. Both storage capacity and recovery are sufficient in the tested cities. Partial payments are unnecessary for these routes.

Treat the five-day prepared finish as a benefit of planning. The main risk is that 09 and 10 can occur within the same visit. Raising the tested prices either fails to change that timing or adds one visit while still missing the six-day reference. Keep both preparation timings in the combined comparison.

**Unity Editor 6000.7.0f1 · ff3f9a4ff plus the finale tests.** All 91 selected Edit Mode tests passed across two runs (86 and 5), including 25 fresh-city routes. All five selected Play Mode tests passed. Each fresh-city run completed the next upgrade in 45 s. No player build or runtime asset changes.

## 4.9 Value of the ten campaign rewards

**4.8 approved for comparison.** The control is the Late route from 4.8 with all rewards. It uses the 69 Scrap HQ2 opening, HQ4 first, the original 600 s gate and payments through 10, Warehouse priority after HQ5 and both final upgrade chains after 09. The recommendations remain isolated from the v1 game assets.

[Paired measurements](CampaignRewards.csv) · [Edit Mode comparisons](../X-Idle/Assets/AfterAutomationTests/CampaignSessionTests.Rewards.cs) · [Play Mode returns](../X-Idle/Assets/AfterAutomationTests/PlayMode/FreshCityRouteTests.Rewards.cs)

The finish clock stops at the saved delivery of 10. Each comparison holds the schedule and order priorities fixed. For economic controls the test omits one modifier when projecting a detached copy of the earned rewards onto the test city. It repeats the projection after each award, leaving saved history intact. Crew and queue comparisons limit submissions and keep the original unlocks. The EightHours case removes both extensions to measure their combined value. The time differences below have different controls and cannot be summed.

### 01, 02, 03 and 07 · Production, storage and construction prices

Goal columns give elapsed hours, minutes and seconds since creation. The last two columns show stock immediately after the corresponding delivery.

| Trial | 03 | 04 | 05 | 08 | 09 | 10 | Water after 08 | Food after 09 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Regular All | 06:00:50 | 13:00:45 | 30:00:00 | 61:00:00 | 109:00:00 | 150:00:00 | 1460 | 3320 |
| Regular NoEnergy | 06:00:50 | 13:00:45 | 30:00:00 | 61:00:00 | 109:00:00 | 150:00:00 | 1460 | 3320 |
| Regular NoStorage | 06:00:50 | 13:00:45 | 30:10:00 | 72:00:00 | 120:00:00 | 157:00:00 | 50 | 100 |
| Regular NoWaterSaving | 06:00:50 | 13:00:45 | 30:00:00 | 61:00:00 | 109:00:00 | 150:00:00 | 1460 | 3320 |
| Regular NoDiscount | 06:00:50 | 13:00:45 | 30:00:00 | 61:00:00 | 109:00:00 | 150:00:00 | 1460 | 3320 |
| Active All | 00:27:31 | 00:52:22 | 02:08:46 | 08:45:21 | 12:46:21 | 22:34:16 | 1459.827 | 2043.848 |
| Active NoEnergy | 00:29:07 | 00:55:59 | 02:12:23 | 08:49:43 | 13:29:29 | 24:28:00 | 1459.827 | 3320 |
| Active NoStorage | 00:26:44 | 00:50:43 | 02:07:07 | 08:39:20 | 12:40:20 | 22:33:09 | 49.828 | 100 |
| Active NoWaterSaving | 00:27:31 | 00:52:31 | 02:08:55 | 08:45:29 | 12:46:29 | 22:34:25 | 1459.809 | 2043.574 |

- **01, +10% Energy production.** The installed rate after 01 rises from 295.68 to 325.248 per minute. Regular reaches the same visits. Active saves 1 h 53 min 44 s, including 3 min 37 s through 04. Without this bonus, Active finishes with only 0.133 Data and 8,272.148 Parts. With the bonus the balance shifts to 791.494 Data and 4,199.158 Parts.
- **02, +20% storage.** Scrap capacity after 02 increases from 350 to 420. Regular spends 2,400 fewer foreground seconds below the required delivery capacity, saves one visit and finishes 7 h earlier. Without the increase, 05 finishes on the visit boundary. Regular retains only 50 Water after 08 and 100 Food after 09. On Active the bonus adds 67 s to elapsed time but preserves far more stock at both payments.
- **03, 10% lower recipe Water use.** At the award the installed recipes need 10.343 Water per minute at full output, down from 11.492. Active saves 9 s through 10. No scheduled visit changes for Regular. Actual savings depend on how much the city produces.
- **07, 15% off new buildings.** The two additional Scrap Yards cost 63.75 Scrap each instead of 75. Regular spends 127.5 Scrap on these orders and saves 22.5. The finish visit stays the same. The original Warehouse and other early purchases precede this grant. Upgrades and site clearance do not qualify.

### 04, 05 and 08 · Crews and waiting slots

Direct submits work only when it can start. DirectWithoutSecond keeps one concurrent job during 05–08 and resumes using all three crews after 08. DirectWithoutThird keeps two concurrent jobs after 08. Compare each of those rows against Direct. Compare OneSlot and All against Direct to value the queue. All uses both slots.

| Trial | 08 | 09 | 10 | Visits | Orders | Delayed starts | Started away |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Regular DirectWithoutSecond | 102:00:00 | 168:00:00 | 205:00:00 | 27 | 98 | 0 | 0 |
| Regular DirectWithoutThird | 61:00:00 | 150:00:00 | 198:00:00 | 26 | 98 | 0 | 0 |
| Regular Direct | 61:00:00 | 126:00:00 | 168:00:00 | 22 | 98 | 0 | 0 |
| Regular OneSlot | 61:00:00 | 109:00:00 | 150:00:00 | 20 | 98 | 28 | 3 |
| Regular All | 61:00:00 | 109:00:00 | 150:00:00 | 20 | 98 | 28 | 4 |
| Sparse DirectWithoutSecond | 157:00:00 | 253:00:00 | 312:00:00 | 27 | 98 | 0 | 0 |
| Sparse DirectWithoutThird | 96:00:00 | 229:00:00 | 301:00:00 | 26 | 98 | 0 | 0 |
| Sparse Direct | 96:00:00 | 192:00:00 | 253:00:00 | 22 | 98 | 0 | 0 |
| Sparse OneSlot | 96:00:00 | 168:00:00 | 229:00:00 | 20 | 98 | 28 | 3 |
| Sparse All | 96:00:00 | 168:00:00 | 229:00:00 | 20 | 98 | 28 | 4 |

- **04, second crew.** Regular finishes at 168 h instead of 205 h with direct orders, saving 37 h and five visits. Sparse saves 59 h. At one crew the Regular clearance ends exactly at the visit boundary. The manual payment of 06 moves to the next visit and the city reaches 08 at 102 h instead of 61 h.
- **05, two waiting slots.** Regular saves 18 h and Sparse saves 24 h against Direct, two visits each. One waiting slot already produces the same completion times on these schedules. With both slots, four delayed orders start while away instead of three. The second slot can serve a player leaving immediately after dispatch.
- **08, third crew.** Regular saves 30 h and four visits with direct orders. Sparse saves 48 h. These tests restrict the queue throughout the direct runs. The comparison in 4.7 restricted it only on 09. With the full queue Regular also retains 3,320 Food after 09 against 1,520 for Direct.

### 06 and 09 · Offline production

06 adds one hour and 09 adds three more. NoHour06 retains the three-hour grant on 09, so the last limit is 11 h. NoHours09 retains only the one-hour grant. The two middle time columns sum all eligible and excluded seconds across absences before 10, including time before either grant. Offline Parts and Data are actual cumulative production during those absences.

| Trial | After 06 | After 09 | Time credited | Time capped | Extra vs 8 h | Offline Parts | Offline Data |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Regular EightHours | 8 h | 8 h | 129:45:00 | 17:00:00 | 00:00:00 | 43314.431 | 14309.119 |
| Regular NoHour06 | 8 h | 11 h | 135:25:00 | 11:20:00 | 05:40:00 | 43314.431 | 14309.119 |
| Regular NoHours09 | 9 h | 9 h | 134:45:00 | 12:00:00 | 05:00:00 | 43314.431 | 14309.119 |
| Regular All | 9 h | 12 h | 138:25:00 | 08:20:00 | 08:40:00 | 43314.431 | 14309.119 |
| Sparse EightHours | 8 h | 8 h | 152:00:00 | 73:45:00 | 00:00:00 | 43314.431 | 14309.119 |
| Sparse NoHour06 | 8 h | 11 h | 166:40:00 | 59:05:00 | 14:40:00 | 43314.431 | 14309.119 |
| Sparse NoHours09 | 9 h | 9 h | 167:00:00 | 58:45:00 | 15:00:00 | 43314.431 | 14309.119 |
| Sparse All | 9 h | 12 h | 179:40:00 | 46:05:00 | 27:40:00 | 43314.431 | 14309.119 |

Both extensions together credit 8 h 40 min more on Regular and 27 h 40 min more on Sparse. Actual offline Parts and Data totals are unchanged on these routes, as are the finish times. The limits overlap with visits of different lengths. Removing the 06 hour alone costs Regular 3 h of credit, and removing the 09 grant alone costs 3 h 40 min. Neither one-at-a-time difference measures the full change from 8 to 12 h.

To isolate a return with room to produce, Play Mode starts three copies of the same prepared city before 10 with no Parts or Data and simulates a 13 h absence. The copies differ only in the production limit. The three histories keep the same nine awards.

| Credited window | Parts | Data | Can pay 25,000 Parts and 6,000 Data on return? |
| --- | ---: | ---: | --- |
| 8 h | 19,707.59 | 4,374.755 | No |
| 9 h | 22,168.53 | 4,921.435 | No |
| 12 h | 29,551.34 | 6,561.474 | Yes |

The ninth hour yields about 2,461 more Parts and 547 more Data. The last three hours yield about 7,383 more Parts and 1,640 more Data. A ready shipment still requires confirmation. All measured cities kept their stock until the player chose to pay.

### 10 · Production after the finale

The paired Regular cities both finish at 150 h, retain the archive and upgrade the original Scrap Yard to L5. NoFinalBoost omits only the 10% production modifier for the next 60 s. All prior modifiers stay active. The measurement uses the change in cumulative credited output over one minute, before subtracting resources consumed by other producers.

| First measured minute | Without boost | With boost | Gain |
| --- | ---: | ---: | ---: |
| Parts produced | 44.004 | 48.398 | 4.394 |
| Data produced | 9.111 | 10.020 | 0.909 |
| Parts added to inventory | 41.074 | 45.469 | 4.395 |

The measured production gain is approximately 10%. Resource storage uses floating point values. The Radio Tower consumes some of the Parts, so the percentage change in net inventory differs from the output multiplier. Play Mode additionally compares two copies of one just-completed city over the same minute. The Data balance grows by 9.115 without the modifier and 10.027 with it. The Parts balance grows by 41.045 and 45.439 respectively.

### Repeating the comparison

Run `CompareRewardEconomy`, `CompareRewardWork` and `CompareRewardActive` in Unity Edit Mode. Combine `Library/Rewards-<report>.csv` in the order Economy, Regular, Sparse, Active-All, Active-NoEnergy, Active-NoStorage and Active-NoWaterSaving, retaining one header. Economy holds the Regular control and five economic comparisons. Regular and Sparse cover work and offline limits. Continuous play has separate cases for the three opening bonuses.

- Goal times are seconds since creation, including all absences. Stock after a goal is captured immediately after payment. Installed output and recipe demand are sampled from the live balance at the award. The discount column sums Scrap quotes for accepted new buildings after 07 and the test cross-checks their count against paid starts.
- Delayed starts are paid orders started later than submission. Offline starts are the subset whose start falls inside a recorded absence. Capacity pressure and stock shortages are foreground seconds and can overlap. The production minute after completion is excluded from campaign time and offline totals.
- All Edit Mode cities begin from the tutorial without stock grants. The Play Mode production check uses a prepared checkpoint and the same live production rules. Timing excludes reading, travel and player reaction time.

### Recommendation for 4.10

Carry all ten current rewards into the combined comparison. Crew availability, the queue and storage have the clearest effect on scheduled progress. Keep both offline grants for longer absences and recovery from low stock. The final bonus is measurable after completion.

The Water saving on 03 and the new-building discount on 07 have the least effect on this route. Increasing their percentages solely to speed up the campaign has little support in these results. The second waiting slot adds flexibility without saving another visit. Treat these findings as specific to the tested city layout and order priorities.

**Unity Editor 6000.7.0f1 · 5b565e8eb plus the reward tests.** All 90 selected Edit Mode tests passed across two runs (86 and 4), including 25 full campaigns. All seven selected Play Mode tests passed. No player build or runtime asset changes.

## 4.10 Combined comparison and decision for 4.11

[Full campaigns](CampaignCandidates.csv) · [Edit Mode cases](../X-Idle/Assets/AfterAutomationTests/CampaignSessionTests.Candidates.cs) · [Play Mode shortcut](../X-Idle/Assets/AfterAutomationTests/PlayMode/FreshCityRouteTests.Opening.cs)

### Proposed value sheet

Approve **WaterFirst69** for the next step. This review changes only test copies. The production catalog is still v1.

| Setting | Current v1 | WaterFirst | WaterFirst69 |
| --- | --- | --- | --- |
| First building check and shortcut on 03 | Greenhouse L3 | Water Extractor L3 | Water Extractor L3 |
| Second building check on 03 | Water Extractor L3 | Greenhouse L3 | Greenhouse L3 |
| Main Building L1 → L2, Scrap | 115 | 115 | 69 |
| Main Building L2 → L3, Scrap | 230 | 230 | 230 |
| L3 → L4 and L4 → L5, Scrap | 345 and 460 | 345 and 460 | 345 and 460 |

The two proposed edits cover a misleading shortcut and the longest opening wait. The player retains control over the order of work. HQ4 priority, reserving the gate price before optional work and upgrading storage after placing HQ5 are player strategies. None requires an automatic order, a new condition or a forced delay.

Keep every other v1 value, including both free starters, tutorial sequence, all recipes, building levels, territory checks, reference times, 30 s HQ2 upgrade, 600 s gate, job durations and unlock timing. The gate still costs 150 Scrap, 10 Parts and 10 Data once. Retain the 50 Food stock check at 03, 1,200 cumulative Parts at 06 and 120,000 cumulative Scrap at 10.

| Goal | Manual delivery | Reward after completion |
| --- | --- | --- |
| 01 | None | +10% Energy output |
| 02 | 60 Scrap | +20% storage |
| 03 | 50 Food and 60 Water | 10% less Water in production recipes |
| 04 | 150 Parts | Second crew |
| 05 | None | Two waiting slots |
| 06 | 700 Parts and 800 Food | Offline limit 8 → 9 h |
| 07 | 300 Data | 15% off new buildings |
| 08 | 4,500 Parts and 7,000 Water | Third crew |
| 09 | 3,000 Data and 16,000 Food | Offline limit 9 → 12 h |
| 10 | 25,000 Parts and 6,000 Data | +10% production, text-only HQ restoration and archive |

### Comparison design

Three sheets use the same route priorities for the first comparison. **Original** places Warehouse upgrades ahead of HQ4. **HqFirst** saves Scrap for HQ4 and then lets the second crew work on the Warehouse. Both place the gate order before optional preparations, prefer storage after ordering HQ5 and leave the two final upgrade chains until 10. The simulator already orders the Water Extractor before the Greenhouse in every case. Only the Play Mode comparison exercises the shortcut.

The Edit Mode harness applies the reduced base only to a cloned HQ template. It restores the original curve when HQ2 finishes. A player skipping the tutorial can finish 01 while the HQ is still L1, so using 01 as the price boundary would lose the discount. Each candidate checks the HQ2 and HQ3 quotes. The proposed implementation should set a level-specific price directly.

Play Mode started at zero Water. At the point where the pump was affordable, v1 selected a Greenhouse requiring 10 Water and the test selected the pump manually. Both proposed checklists led directly to the available pump. At 115 Scrap the pump order was placed at 13:10 with either checklist. At 69 Scrap it was placed at 11:29. These controlled times exclude time spent reading, navigating and deciding.

### Calendar time to delivery 10

Elapsed hours continue past 24. Columns hold the sheet and the order of work. Only Regular has the 144–192 h target.

| Schedule | V1 Original | WaterFirst Original | WaterFirst69 Original | V1 HqFirst | WaterFirst69 HqFirst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Regular | 157:00:00 | 157:00:00 | 150:00:00 | 157:00:00 | 150:00:00 |
| Sparse | 240:00:00 | 240:00:00 | 229:00:00 | 240:00:00 | 229:00:00 |
| MissedEvening | 253:00:00 | 253:00:00 | 240:00:00 | 253:00:00 | 240:00:00 |
| Regular-Skip | 157:00:00 | 157:00:00 | 150:00:00 | 157:00:00 | 150:00:00 |
| Active | 22:38:35 | 22:38:35 | 22:37:19 | 22:35:33 | 22:34:16 |

WaterFirst alone leaves every simulated finish unchanged. Lowering HQ2 saves one attended visit on each scheduled profile. Regular moves from 6 d 13 h to 6 d 6 h, leaving six hours above the lower bound. HqFirst has no additional effect on the scheduled finish in either economy. In Active the price change saves 76 s under Original and 77 s under HqFirst. Choosing HqFirst on WaterFirst69 saves another 3 min 03 s. The fastest measured finish is 127 h 25 min 44 s ahead of the proposed regular route. This reflects continuous decisions and dispatch at deadlines with the same earned crews and slots. The active finish has no minimum.

| Schedule | V1 Original visits | Proposed visits | Empty | Online | Beyond offline cap | Max wait before 01 | Max wait after 01 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Regular | 21 | 20 | 0 | 03:15:00 | 08:20:00 | 00:02:22 | 00:01:00 |
| Sparse | 21 | 20 | 0 | 03:15:00 | 46:05:00 | 00:02:22 | 00:01:00 |
| MissedEvening | 21 | 20 | 0 | 03:15:00 | 58:15:00 | 00:02:22 | 00:01:00 |
| Regular-Skip | 21 | 20 | 0 | 03:15:00 | 08:20:00 | 00:00:54 | 00:01:00 |
| Active | 1 | 1 | 0 | 22:34:16 | 00:00:00 | 00:02:22 | 00:01:00 |

Proposed columns use WaterFirst69 with HqFirst. Visits include the opening and the final confirmation. Online time counts simulated open sessions through delivery. Beyond cap counts absence time without production credit. Both waits are measured within the first 900 s. Skipping the tutorial changes the order of purchases. Regular-Skip earns 01 at 02:06 in both economies and pays 02 at 09:15 instead of 10:55.

Two visits per day add 79 h to the proposed regular route. Skipping the second evening adds another 11 h. At 48 h the first command on return was a Radio Tower on WaterFirst69 under either policy. On v1 it was HQ4 under Original and Warehouse L3 under HqFirst. There was no missed-visit penalty beyond the lost opportunity to place orders and the normal offline limit.

### Regular milestones

| Goal | V1 Original | WaterFirst69 Original | V1 HqFirst | WaterFirst69 HqFirst |
| --- | ---: | ---: | ---: | ---: |
| 01 | 00:07:42 | 00:06:01 | 00:07:42 | 00:06:01 |
| 02 | 00:11:18 | 00:09:38 | 00:11:18 | 00:09:38 |
| 03 | 06:04:45 | 06:00:50 | 06:04:45 | 06:00:50 |
| 04 | 13:03:13 | 13:00:45 | 13:03:13 | 13:00:45 |
| 05 | 37:00:00 | 30:00:00 | 30:10:00 | 30:00:00 |
| 06 | 37:01:00 | 30:01:00 | 37:01:00 | 30:01:00 |
| 07 | 37:01:45 | 30:01:45 | 37:01:45 | 30:01:45 |
| 08 | 72:00:00 | 61:00:00 | 72:00:00 | 61:00:00 |
| 09 | 120:00:00 | 109:00:00 | 120:00:00 | 109:00:00 |
| 10 | 157:00:00 | 150:00:00 | 157:00:00 | 150:00:00 |

Both economies reach 01 by 10 min and 02 by 15 min. The next useful order, Scrap Yard L3, moves from 12:16 to 10:35. The proposed price leaves 59 s after ordering the Greenhouse at 14:01. V1 places it 40 s into the next visit. The longer production window helps 03 and 04. The longest early wait falls from 4:02 to 2:22.

At 69 Scrap, reserving HQ4 moves its order from 13:09:17 to 13:02:50, a gain of 6 min 27 s of margin in a ten-minute visit. On v1 prioritising HQ4 completes 05 at the closing boundary of a visit. Manual delivery 06 still waits until the next one. On the proposed sheet the player can act immediately after 05. Objectives 05–07 take just 105 s from the first completion to the last. Keep separate confirmations and allow consecutive progress.

### Regular alternatives and recovery

Each row uses HqFirst. The last three columns describe WaterFirst69. Recovery runs from deliberate stock loss at the first valid review to a successful manual payment, including time away.

| Scenario | V1 finish | WaterFirst69 finish | Visits | Empty | Recovery |
| --- | ---: | ---: | ---: | ---: | ---: |
| HqFirst | 157:00:00 | 150:00:00 | 20 | 0 | — |
| PreparedSupply | 157:00:00 | 150:00:00 | 20 | 0 | — |
| ProductionFirst | 168:00:00 | 157:00:00 | 21 | 0 | — |
| PrepareFinale | 126:01:20 | 120:01:20 | 16 | 0 | — |
| NoQueue | 174:00:00 | 168:00:00 | 22 | 0 | — |
| EmptyWater | 168:00:00 | 157:00:00 | 21 | 0 | 11:00:00 |
| EmptyFood | 168:00:00 | 157:00:00 | 21 | 0 | 11:00:00 |
| EmptyFinale | 168:00:00 | 168:00:00 | 22 | 2 | 18:00:00 |

- **PreparedSupply** pays the gate first, starts storage work and clears the extra site early. The proposed route can confirm 06 and 07 at the same clock time with two different receipts. The finish stays unchanged.
- **ProductionFirst** prioritises production over storage after placing HQ5. **NoQueue** leaves unlocked waiting slots unused. Both choices still allow completion within the regular target.
- **PrepareFinale** starts Warehouse L12–16 and Workshop L11–15 during 09. Both sheets finish 80 s after paying 09, earlier than the regular reference. Keep this reward for planning. The higher prices in 4.8 did not reliably restore six days.
- **EmptyWater**, **EmptyFood** and **EmptyFinale** remove Water at 08, Food at 09 or both Parts and Data at 10. The payment fails without a receipt. The city uses normal production to recover. EmptyFinale loses the entire seven-hour advantage and records two visits without a useful action. The 18 h recovery spans the 7 h and 11 h gaps between visits. No hard limit on idle visits was agreed.

The CSV records elapsed seconds, order submission times, both longest waits, queue use, recovery and the independent upgrade after 10. Goal times reflect observed completion, including reconciliation on return. Zero time between confirmations is possible in the simulator. Each full run verifies eight receipts, the archive, ten journal milestones, final production and a subsequent Scrap Yard upgrade. The upgrade takes 45 s outside the campaign clock.

### Proposed compatibility and rollback for 4.11

- Bump catalog content from 1 to 2 for the reordered checklist. Keep the existing save schema, objective IDs, reward IDs and story IDs. A current 03 reads the new order without losing progress on either building. All outstanding quantities and costs of deliveries remain identical. Keep the version recorded on each existing receipt and completion.
- Apply 69 Scrap to an unpaid HQ2 order in a new or existing city. Use one price calculation for the tutorial, preview, affordability and actual charge. Expire any open review if its terms change and request fresh confirmation. Paid work keeps its price and deadline. No retroactive refunds, recharges, timer restarts or changes to earned crews and slots. Ordinary HQ2 occurs before the queue unlocks. Check restored orders separately.
- Leave finished cities finished. Preserve journal entries, the archive, text-only HQ event, production grants and all historical rewards. Test fresh, in-progress, migrated, completed and backup saves against both versions before shipping.
- If only the price needs reverting, keep the Water-first checklist and restore 115 for future uncommitted orders. For full rollback, restore the original order as well. After deployment publish restored terms under a new content revision so prior history stays identifiable. Keep the reader compatible with earlier versions. Never rewind city saves. Verify stale previews, single charges, running deadlines and another upgrade after completion on the rollback path.
- Until approval there is no runtime migration to undo. The original production snapshot is `4b9863daa`. This step adds only Editor test code, measurements and the decision sheet.

**Unity Editor 6000.7.0f1.** Edit Mode passed 57 scheduled, opening and regression tests plus five continuous tests. The new cases produced 39 full campaign rows. Play Mode passed ten selected tests on the production UI and isolated scenarios, including the three opening variants, two offline starts, separate payments, regional recovery, checklist fit, 12 h production and play after the finale. The complete schedules use Edit Mode simulation. Migration and rollback are proposed for 4.11. No player build or publication.

## 4.11 Approved campaign terms in Unity

**Content v2** applies the WaterFirst69 sheet from 4.10. The catalog schema remains 1 and the save schema remains 8. The existing save reader can apply the new presentation order and price without rewriting the history of earlier objectives.

| Change | v1 | v2 |
| --- | --- | --- |
| HQ L1 → L2 | 115 Scrap | 69 Scrap |
| HQ L2 → L3 → L4 → L5 | 230, 345, 460 Scrap | 230, 345, 460 Scrap |
| First shortcut on 03 when neither producer exists | Greenhouse | Water Extractor |
| Both building checks on 03 | L3 each | L3 each |
| Offline limits, job durations, deliveries, rewards, IDs, story and artwork | Original | Unchanged |

The [HQ template](../X-Idle/Assets/AssetDataBase/Buildings/MainBuilding.asset) defines the price for the first upgrade. A zero override on other cost lines preserves their existing formula. The shared price calculation covers eligibility, the tutorial, the review, the debit and the scheduler. When a price changes after a popup opens, its request is rejected without starting work or spending stock. Reopening the review uses the current terms.

### Saved cities and rollback

[Compatibility cases](../X-Idle/Assets/AfterAutomationTests/CampaignSessionTests.Compatibility.cs) exercise both v1 → v2 and v2 → a test-only revision 3 carrying the original terms. Only v2 is configured in the game.

| State | Checked behavior |
| --- | --- |
| HQ L1, no order | One Scrap below the new price blocks the upgrade. Exact stock buys one 30 s job. A stale review and a repeated request spend nothing. |
| Paid HQ2 | Reopening five seconds into the job preserves its ID, remaining 25 s, original debit and final balance on another restart. |
| Waiting HQ2 | The job keeps its ID and starts at the current price once the crew is available. This test enables a waiting slot on copies because a regular HQ1 city has none. |
| Active 03 | Both buildings still count. A previous review expires. The new review charges 50 Food and 60 Water once, records the new content version and preserves the older 02 receipt. A damaged primary recovers at 04 from backup. |
| Finished 10 | All eight receipts, ten completed objectives, journal milestones, three crews, two slots, 12 h offline limit, production grant and archive survive. The next Scrap Yard upgrade finishes in 45 s. |
| Pre-Protocol save | A schema 6 city with both starter producers migrates, reaches 10 and recovers the completed city from backup. |

For a full rollback keep this reader and the review check. Set the first-upgrade override to zero, return Greenhouse to the first position and assign the next unused content version. A price-only rollback can keep the Water-first order. Preserve paid work and old receipts in both cases. No rollback asset, backup replacement or player profile edit is part of this commit.

### Results and reference data

| Measurement | v1 | v2 |
| --- | ---: | ---: |
| Guided HQ2 completion | 07:17 | 05:37 |
| First reward | 07:42 | 06:01 |
| Manual delivery 02 | 11:18 | 09:38 |
| Water Extractor order | 13:10 | 11:29 |
| First paid clearance on the separate tutorial route | 27:41 | 26:00 |
| Regular campaign with HQ4 priority | 157 h, 21 visits | 150 h, 20 visits |
| Serial audit with rewards | 38:07:40 | 38:05:10 |
| Serial audit with economic modifiers disabled | 38:45:10 | 38:42:40 |

Opening times use minutes and seconds. Serial times use hours, minutes and seconds. The fixed serial polling intervals differ from the three-visit schedule. The 98-job serial comparison changes the 02 work subtotal from 186 to 140 Scrap. Its separate 60 Scrap delivery stays intact.

The v1 [audit](RestorationAudit.csv), [rewarded run](RestorationEconomy.csv) and [paired comparison](RestorationComparison.csv) remain available. The v2 [audit](RestorationAuditV2.csv), [rewarded run](RestorationEconomyV2.csv) and [paired comparison](RestorationComparisonV2.csv) come from the Unity Editor. Stable price, duration, slot and capacity columns are checked against the versioned files. The catalog tests verify identical deliveries against both versions.

**Unity Editor 6000.7.0f1.** The final selected runs passed 290/290 Edit Mode and 9/9 Play Mode tests. Both scheduled order policies finished in 150 h for Regular with or without the tutorial, 229 h for Sparse and 240 h for MissedEvening. The first Play Mode run reached the paid clearance at 1,560 s, one second earlier than the initial estimate. The replay checks the observed deadline together with the actual charges and unlocked plot. Play Mode also checks the displayed HQ2 price and debit for both versions. All tests used isolated cities. Full regression, parity where applicable and profiling remain in 4.12. No player build or publication.

## 4.12 Final verification

[Unity results, performance and risks](CampaignVerification.md) · [All 150 objective comparisons](CampaignPacingV2.csv)

**Retain v2.** The regular player completed the campaign in 6 d 6 h over 20 visits, meeting both opening goals and the 6–8 day target. All 549 distinct Unity tests passed, including the separately selected economic comparison. Further balance decisions should use observed first-session behavior, the time between the last two confirmations and actual return schedules. No gameplay settings changed in this step.

## Steps and approval points

Each step has one local commit on this branch. Report the change, Unity results, relevant differences from v1 and the decision for the next step. Wait for approval before moving on. Run experiments in Unity Editor on isolated profiles. Keep the game assets at v1 until the selected values and compatibility policy are approved.

| Step | Work | Evidence for approval |
| --- | --- | --- |
| 4.1 | Agree on the reference player, session calendar, completion range and opening milestones. Measure idle time, visits without useful actions and active completion without thresholds. | Approved goals and calendar above. Record references that fall between visits. |
| 4.2 | Extend the [Edit Mode route](../X-Idle/Assets/AfterAutomationTests/RestorationAuditTests.cs) with session boundaries, concurrent jobs and queued work. Separate affordability, readiness and actual delivery. | Reproduce the serial baseline. Repeat each new schedule with stable actions and results. Confirm no new player commands while away. |
| 4.3 | Measure v1 for each schedule with the same priorities. Isolate changes in economic modifiers, work capacity and offline limits. Include alternative build orders and early site clearance. | Per-objective comparison showing delays caused by timers, shortages, capacity and absence. Decide which values need experiments. Keep v1 if it meets the targets. |
| 4.4 | Evaluate 01–03 using first-build costs, early upgrade durations, storage and the first two payments. Preserve free starters and tutorial order. | Play Mode reaches the first reward, shows a clear next action and leaves a viable recovery route after each payment. |
| 4.5 | Evaluate 04–05 using Workshop inputs, power, Radio Tower demand and clearance duration. Compare actual use of the second crew and two waiting slots. | One gate charge, a single First Signal, correct offline return and useful queued work. Verify in Edit and Play Mode. |
| 4.6 | Evaluate 06–07 with normal, pre-cleared and pre-funded cities. First compare current terms against changes to the supply mix or amount. Consider a new condition only with separate approval. | Report each objective and the combined interval. Reject a change that merely shifts waiting from 06 to 07, invalidates past work or charges twice. |
| 4.7 | Evaluate 08–09 using the HQ5 path, Warehouse levels, Water and Food reserves, upgrades and third-crew utilisation. | Compare storage-first and production-first routes. Report remaining useful actions after HQ5, resource pressure and recovery from an empty input. |
| 4.8 | Evaluate 10 and continued play. Compare the current full delivery with feasible variants. Consider partial contributions only if capacity or recovery blocks a viable route. | Show how to reach 25,000 Parts and 6,000 Data under v1, quote any proposed deltas and verify another upgrade after completion. Keep the text-only HQ event and archive. |
| 4.9 | Measure reward value across the whole campaign, including new-building discounts, offline limits at 8, 9 and 12 hours, extra crews and waiting slots. Measure the final production bonus after completion. | Paired runs with one effect changed at a time. Show useful jobs, stock saved, time saved and any displaced shortages. |
| 4.10 | Combine only useful changes in isolated candidates. Compare v1, a minimal adjustment and a broader variant if justified. Rerun all session schedules and adverse cases. | Approve one exact value sheet or retain v1. Show before and after results, trade-offs and a rollback strategy. |
| 4.11 | Apply the approved values. Version changed catalog content and preserve stable IDs. Define outstanding terms for active goals before migration. Preserve historical rewards, receipts, paid work and running deadlines. | Validate fresh, in-progress, migrated and finished cities. Reject stale quotes and verify safe retry, backup recovery and rollback without duplicate charges. If v1 wins, record the decision without a version bump. |
| 4.12 | Run full Edit Mode and Play Mode regression, economy parity where applicable, UI fit, workload and allocation checks. Keep the original v1 evidence alongside any new reference data. | Publish a per-objective comparison, tested profile, outstanding risks and final recommendation. No build or publication as part of this stage. |

A proposed adjustment must preserve a reachable path without external grants. Keep construction costs and campaign deliveries separate. Version-specific reference data must be reviewed before replacing expected results. Any new mechanic, story change or change to HQ artwork requires a separate decision. Device performance and actual retention remain outside Unity Editor evidence.

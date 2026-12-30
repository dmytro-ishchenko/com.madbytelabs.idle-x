# Campaign balance · stage 4

**Planning baseline** · `feat/campaign-balance` from `a692d3055` · Unity Editor 6000.7.0f1

[Stage 3 verification](RestorationVerification.md) · [Paired runs](RestorationComparison.csv) · [Campaign catalog](../X-Idle/Assets/AssetDataBase/Resources/Restoration/RestorationCatalog.asset) · [Work timers](../X-Idle/Assets/AssetDataBase/Resources/ConstructionBalance.asset)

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

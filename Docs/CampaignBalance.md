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

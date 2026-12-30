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

## Proposed pacing decision for 4.1

Keep the existing cumulative references while investigating the time between sessions. Treat seven days as a hypothesis for a regular returning player. An earlier finish for highly active play is acceptable. Do not multiply all timers by the ratio of 168 hours to 38 hours. Preserve earlier progress when a player clears a site or saves resources ahead of schedule.

| Objective | Reference from city creation | Decision to evaluate |
| --- | ---: | --- |
| 01 Emergency Power | 10 min | Can a newcomer see the first reward during the opening session? |
| 02 Basic Infrastructure | 30 min | Can the first 60 Scrap delivery coexist with storage and HQ upgrades? |
| 03 Sustainable Settlement | 2 h | Can production restart after spending Food and Water? |
| 04 Industrial Recovery | 6 h | Does the second crew have a useful job the player can afford? |
| 05 Communication Network | 12 h | Can the player earn Data, pay for one gate clearance and use the queue? |
| 06 Resource Independence | 24 h | Can the player distinguish lifetime output from inventory and choose how much to retain? |
| 07 District Restoration | 48 h | Is there a meaningful land or supply choice when the gate is already clear? |
| 08 Autonomous City | 72 h | Does the third crew provide value after HQ5 without exhausting inputs? |
| 09 Regional Stabilization | 120 h | Do reserves and longer offline production support the next delivery? |
| 10 Restoration Protocol | 168 h | Can at least two viable development paths reach the final payment and continue play? |

Suggested schedules for approval in 4.1 use the same 15-minute opening session. Subsequent visits last up to 10 minutes. Times below describe a repeatable simulation clock starting at 08:00. The labels are test assumptions, with no claim about actual player behaviour.

| Scenario | Visits | Purpose |
| --- | --- | --- |
| 3.12 control | Original serial route and polling intervals | Detect unintended changes to prices, durations and thresholds |
| Active | Dispatch at the first eligible tick, using available crews and queue | Estimate a fast route under the chosen action order |
| Regular | 08:00, 14:00 and 21:00 daily | Evaluate a proposed 6–8 day finish and first-session progress |
| Sparse | 08:00 and 21:00 daily, plus a missed visit variant | Stress storage caps, offline windows, stalled production and recovery |

During absences only the existing scheduler and offline production may advance. The fixture can plan orders and explicitly confirm payments only during a visit. Record the first eligible instant separately from the actual visit and payment. Report calendar time, time in sessions, active jobs, parallel work, time with no affordable action, queue usage, capped output, costs and stock after payment. Count overlapping jobs once for elapsed time. Keep the sum of crew work as a separate metric.

## Steps and approval points

Each step has one local commit on this branch. Report the change, Unity results, relevant differences from v1 and the decision for the next step. Wait for approval before moving on. Run experiments in Unity Editor on isolated profiles. Keep the game assets at v1 until the selected values and compatibility policy are approved.

| Step | Work | Evidence for approval |
| --- | --- | --- |
| 4.1 | Agree on the reference player, session calendar, completion range, first-session milestones and acceptable idle time. Define how much faster an active player may progress. | A signed-off target table and constraints. Flag references that fall between visits. |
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

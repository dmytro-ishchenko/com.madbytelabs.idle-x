# Restoration Protocol — stage 3

[Integration task TASK-QJMWRK](https://app.notion.com/p/4457ba91531780e097a0efcef9b83424) · `feat/restoration-protocol` · baseline `74ff5a3fa`

**3.12 verifies the ten objectives, recovery and the cost of updating the interface.** See the [verification report](RestorationVerification.md) and [paired city routes](RestorationComparison.csv). See the [feasibility report](RestorationAudit.md) and [Unity results](RestorationAudit.csv). The [rewarded route](RestorationEconomy.csv) uses the same purchase order. Each subsequent step needs explicit approval, its own local commit and a verification report before the next step. Keep the whole stage on this branch. Run tests exclusively in Unity Editor. No builds or releases.

## 3.2 catalog and validation

The [approved catalog](../X-Idle/Assets/AssetDataBase/Resources/Restoration/RestorationCatalog.asset) contains ten objectives. Unity Editor and the game now load the same asset. Step 3.11 retains all audited prices, effects, IDs and English objective descriptions. The [schema](../X-Idle/Assets/Scripts/Data/Restoration/RestorationCatalog.cs) and content version both start at 1. Increment the content version for approved data changes. Change the schema version when the format changes. Keep objective and reward IDs stable across revisions.

Edit the asset in the Unity Inspector, then run **Tools → A.F.T.E.R. → Restoration → Validate catalog**. The [Editor validator](../X-Idle/Assets/Editor/Restoration/RestorationValidator.cs) reports the objective index and ID for each error. Run `RestorationCatalogTests` and `RestorationAuditTests` in Edit Mode before accepting a balance change. The validator checks an upper bound for storage. The audit checks a particular sequence of purchases and production. If reference prices change, review the audited route and regenerate its CSV.

- **Order.** Only the first objective has an empty `PreviousId`. Every later entry references the one directly above it. `TargetSeconds` is cumulative pacing guidance.
- **Conditions.** Require all listed checks. Each building row counts completed copies at or above its level. Territory distinguishes district access from an open paid plot. Use the district and plot ID together. The 05 gate reuses the scheduler's price and duration. It has no separate stock check or delivery.
- **Resources.** `Stock` checks the balance before a full `Delivery`. Only the delivery is spent. `Produced` measures lifetime production and has no storage ceiling. All three lists use positive whole units.
- **Rewards.** Modifiers use positive magnitudes. The kind specifies whether to add production, storage or hours, or reduce a cost. Following the audit, the catalog uses +1 offline hour at 06 and +3 at 09. Crew and waiting slot values are absolute minima. The restored HQ and archive are one-time unlocks. Only successfully saved completions change the economy.

## 3.3 city checkpoint

[Save format](../X-Idle/Assets/Scripts/Data/Restoration/RestorationSave.cs) · [Checkpoint tests](../X-Idle/Assets/AfterAutomationTests/CheckpointTests.Restoration.cs)

- A new or reset profile starts with empty production totals and completion history. A null current ID can represent an unassigned profile or a completed campaign. Resolve against the history and catalog before assigning an objective.
- For schemas through 6, the existing load path restores the city and settles the elapsed offline interval first. The first snapshot with Restoration progress records that checkpoint time as the tracking boundary. If writing fails, the running session keeps that boundary for retry. Old stock, events and pre-migration income grant no historical production or rewards.
- Production totals store fractional units per resource. Each completion stores its objective ID, reward ID, content revision, completion time and a separate copy of the awarded modifiers and unlocks. Loading does not consult the draft catalog or reapply benefits.
- The same replacement operation commits the city, work, tutorial, dialogue and Restoration progress. Schema 7 and later require a valid Restoration block. An incomplete or invalid block rejects the entire checkpoint. Recovery tries the backup and then the temporary file without combining profiles. Existing protections for a newer schema still apply.

## 3.4 objective progress and actual production

[Checkpoint projection](../X-Idle/Assets/Scripts/Data/Restoration/RestorationStatus.cs) · [Production ticks](../X-Idle/Assets/Scripts/Data/Processor/UserDataProcessor.cs) · [Progress tests](../X-Idle/Assets/AfterAutomationTests/CheckpointTests.RestorationProgress.cs)

- `IApplicationData.Restoration` exposes the latest successful checkpoint. Loading, transactions, work completion, pause, resume and periodic saves refresh it. A failed write keeps the previous view until retry. The view can lag running production by the normal checkpoint interval. Delivery confirmation must always recheck live balances.
- A fresh city starts at 01 when a catalog is available. An existing assignment uses its stable ID. An unassigned city selects the first incomplete objective with its predecessor complete. Preserve unknown IDs across catalog changes. Never reopen completed objectives because a building or resource was spent.
- Compare the highest finished level and number of qualifying buildings. Upgrades keep their previous level until the job finishes. Check district access separately from paid plot identity and open state. The gate can already be occupied. No generic clearance event substitutes for a specific plot.
- Stock and delivery are separate checks against the same inventory. The snapshot distinguishes requirements met, enough stock for delivery, and overall readiness. Reading progress alone has no side effects.
- The real recipe tick records the increase actually credited to inventory after input and storage limits, before the next recipe can consume it. Totals use double precision and survive spending. Previews simulate copied stocks. Resource setters, purchases, refunds and grants cannot increment production.
- Gameplay and offline simulation share the city's time boundary. Replaying an absence processes only uncovered time, including when a write fails. The whole absence is covered even when production reaches its current production cap. Schema 6 catch-up still precedes tracking.

## 3.5 confirmation and completion

[Delivery contract](../X-Idle/Assets/Scripts/Data/Restoration/RestorationDelivery.cs) · [Transaction tests](../X-Idle/Assets/AfterAutomationTests/CheckpointTests.RestorationDelivery.cs)

- For the future objective panel, call `GetRestorationQuote()` when opening confirmation. Show the exact `Payment`, the contributed and remaining units, protected balances and whether this finishes the objective. Only enable confirmation on `Ready`. Never submit a quote automatically. No player-facing panel is wired in this step.
- Pass the same quote to `ConfirmRestorationDelivery` on explicit acceptance. The latest quote belongs to one running session. Pause, reset, replacement and successful submission invalidate it. The transaction settles due city jobs first, rechecks the objective, terms, stock, production and reserves, then stages the quoted amount. A rise in available stock never increases the payment.
- All ten draft objectives use full delivery with no fixed reserve, following RB-04. `ProtectedReserve` configures a minimum retained amount per payment resource. Optional `AllowPartialDelivery` offers up to the outstanding amount in whole units above that minimum. Prior contributions count toward the matching stock condition on that objective only. At 03 the same 50 Food satisfy the check and the charge.
- City stock, receipt, completion, granted values, pending story marker and next ID commit together. A failed write leaves the live balances and progress unchanged. The same quote can be explicitly retried while valid. Periodic retries never perform a pending debit. A partial payment advances only the receipt totals.
- Objectives without a delivery complete at a successful city checkpoint, including on return. At 05 the work scheduler remains the only payer. Both an open gate and an occupied former gate qualify. At 10 the current ID clears and the city remains playable. See 3.9 for story delivery.
- The schema 8 receipt list is mandatory. Schema 7 keeps its tracking boundary, production, completion history and existing assignment with an empty receipt list. Earlier saves keep the migration rule above. The [route audit](../X-Idle/Assets/AfterAutomationTests/RestorationAuditTests.cs) confirms real payments for 01–10 and checks work capacity at each objective.

## 3.6 shared crews and waiting slots

[Scheduler](../X-Idle/Assets/Scripts/Data/Processor/ConstructionScheduler.cs) · [Checkpoint tests](../X-Idle/Assets/AfterAutomationTests/CheckpointTests.RestorationCapacity.cs) · [Play Mode route](../X-Idle/Assets/AfterAutomationTests/PlayMode/FreshCityRouteTests.cs)

| Last completed milestone | Shared crews | Shared waiting slots |
| --- | ---: | ---: |
| Starting city | 1 | 0 |
| 04 Industrial Recovery | 2 | 0 |
| 05 Communication Network | 2 | 2 |
| 08 Autonomous City | 3 | 2 |

- City Core and Ironworks share these limits for construction, upgrades and clearance. The scheduler takes the higher of the configured baseline and each saved minimum. HQ level alone grants no capacity. Resetting the city clears the grants.
- The scheduler reads the awarded values before offline catch-up and refreshes them after a successful checkpoint. A failed delivery leaves the existing limits in place. Paid jobs keep their original start times and deadlines.
- On confirmation of 08 the third crew can start work immediately. Dispatch checks current requirements and costs against the stock remaining after delivery. A blocked job keeps its place while the next eligible job starts. A separate work checkpoint records the charge and deadline. If interrupted between saves, offline dispatch retries from the committed delivery time.
- The district HUD and open queue reflect capacity changes. One-time hints explain the new crew or waiting slots. The map still hides the work HUD. The Play Mode test uses a short route with the authored rewards. See 3.8 for the objective controls.

## 3.7 economic rewards

[Economy rules](../X-Idle/Assets/Scripts/Data/Restoration/RestorationEconomy.cs) · [Edit Mode scenarios](../X-Idle/Assets/AfterAutomationTests/CheckpointTests.RestorationEconomy.cs) · [Updated route](RestorationEconomy.csv)

| Objective | Effect after completion |
| --- | --- |
| 01 | Multiply Energy output by 1.10. |
| 02 | Multiply storage by 1.20 after combining completed warehouses and producer copies. The same factor applies to base storage without a warehouse. |
| 03 | Multiply Water used in recipes by 0.90. Construction, clearance and delivery still use their own prices. |
| 06 | Extend the eight-hour offline production window to nine hours. |
| 07 | Multiply each resource total for new buildings by 0.85. Free starters remain free. Upgrades, site clearance, refunds and deliveries keep their existing formulas. |
| 09 | Add three more hours, bringing the offline production window to twelve hours. |
| 10 | Multiply all output by 1.10. With 01, Energy reaches 1.21 times the original rate. |

### Timing and precision

- Each city reads saved reward values before offline catch-up. A successful completion replaces the derived factors using the full history. Partial contributions, failed writes and repeated loads grant nothing extra. Catalog edits leave existing awards intact. Reset restores base rates.
- Calculate production from the building level and HQ bonus, then apply the resource-specific factor followed by the global factor. Scale recipe demand after level growth. Input availability and free storage determine actual output. Only the credited increase counts toward production objectives.
- Apply the original rounding per warehouse before summing capacity. Use the same capacity for previews, production, offline storage, dismantling losses and refund limits. The upgrade panel includes all completed warehouses and producers in the city.
- Percentage arithmetic uses a double intermediate and returns a float for simulation. Fractional inventory, usage, storage and prices carry through to transactions. Rate and storage labels retain the game's existing rounded format. Construction prices show up to two decimals, so a 25 Scrap warehouse displays and charges 21.25 Scrap after 07.
- Recheck queued prices when dispatching and retry waiting jobs immediately after a completed delivery. Paid work keeps its charge and deadline. Offline time beyond the earned production limit still advances work and cannot be harvested again.
- A non-hour modifier can appear once. Savings and discounts must stay below 100%. Added hours accumulate across awards within the signed 32-bit seconds limit. The validator and save reader enforce these constraints.

## 3.8 current action and objective details

[District HUD](../X-Idle/Assets/Scripts/UI/Controller/RestorationHud.cs) · [Action selection](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs) · [Objective and confirmation](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs)

- In a district the player sees the campaign position, one action and a separate progress counter under the resource bar. The arrow folds it into a token. Tap the token to expand. The choice lasts for the current session and survives travel.
- The map and active tutorial use the token. Tap it to open details directly. The widget stays on the HUD behind menus and modal windows. The open window takes input. Character cards keep their bottom position. A city without an active objective has no widget.
- The panel shows conditions, stock or cumulative production, charges and the reward. The shortcut visits an existing building, opens a site with the missing building selected or shows work already ordered. No shortcut places an order automatically.
- On 05 the player can inspect Ironworks clearance terms from City Core or the map. The price and duration come from the plot and timer settings. Missing Data directs the player to a producer or its missing input. Time estimates require positive net production. The original clearance popup owns the final decision. A work order already in progress leads to the queue.
- On 06 lifetime Parts production and the Parts available for delivery are separate. Reviewing a delivery creates a fresh quote. The player can go back without spending. Only the explicit confirmation calls the existing transaction. Failed or stale submissions require another review.
- `GetRestorationPreview()` reads live progress without replacing a quote or saving. The [Edit Mode tests](../X-Idle/Assets/AfterAutomationTests/CheckpointTests.RestorationPreview.cs) cover preview isolation and district permissions. The [Play Mode scenarios](../X-Idle/Assets/AfterAutomationTests/PlayMode/FreshCityRouteTests.cs) exercise the HUD, safe areas, all ten checklists, the gate and delivery confirmation on isolated test profiles. The continuous 05 to 06 pilot follows in 3.10.

## 3.9 Restoration stories in Living World

[Story lines](../X-Idle/Assets/AssetDataBase/Resources/Restoration/Story.json) · [Milestone delivery](../X-Idle/Assets/Scripts/Data/Narrative/RestorationStory.cs) · [Edit Mode checks](../X-Idle/Assets/AfterAutomationTests/CheckpointTests.RestorationStory.cs)

- Step 3.9 approved ten English lines. Step 3.11 replaced Marcus's closing line with an approved report of the restoration. The normal profile loads the supplemental story pack from `Resources/Restoration/Story.json`. The isolated Living World previews leave campaign story markers untouched.
- The existing launch catalog retains its 1,380 lines. Each line uses the stable ID `story.restoration.<objective ID>` and its speaker's role fact. The selector checks the supported locale, portrait, approval, retirement, stage and known facts. Milestones grant no flags and cannot depend on a random line.
- A completed objective with `StoryPending` reserves its exact line in the same candidate checkpoint as the reward. Each reservation includes a copy for the journal. Only a successful write makes the new decision visible. The normal ledger clears the marker on reservation. A missing or gated chapter keeps its place and holds later chapters until a compatible pack and stage are available. Pending completions from previous versions use this path without another payment or reward.
- A city returning from an absence lists newly completed objectives in **City Work**. Earlier completions and message retries stay out of the report. The report, travel, map, menus and tutorial retain the existing presentation rules. After the report closes in a district, stories and the HQ introduction have priority over ordinary work reactions. Stories follow completion order. The journal lists newest first.
- At 05 the journal labels Iris's entry **Restoration 05 / First Signal**. On site, the card waits for the clearance effect. The Ironworks clearance reaction keeps its own message and unread state. The three-card limit, nine-second reading time, interruption handling and read receipts are shared with Living World. Opening an unread entry acknowledges that message. Rereading it cannot issue rewards.
- The [Play Mode fixture](../X-Idle/Assets/AfterAutomationTests/PlayMode/FreshCityRouteTests.cs) isolates 05, finishes a paid clearance offline and verifies the report, Iris, the separate reaction and the journal. Step 3.10 covers the continuous 05 → 06 pilot.

## 3.10 Play Mode pilot from 05 to 06

Run the three [ProtocolPilot scenarios](../X-Idle/Assets/AfterAutomationTests/PlayMode/FreshCityRouteTests.RestorationPilot.cs) in Unity Editor. Each uses a private save, all ten catalog objectives, the normal English journal, standard timers and a controlled game clock. The starting point represents a city after 04 with HQ level 4, one level 5 Warehouse, 187 Parts produced historically and no active Workshop. Prior grants and output are seeded to isolate this transition. See the route audit for the economy from a fresh city.

| Checkpoint | Observed result |
| --- | --- |
| Missing tower and interrupted supply | The shortcut selects Radio Tower. At zero Energy the panel identifies the missing input. With power restored and 6 Data, the panel estimates 34 seconds and points to the tower. |
| Shared Parts stock | Under these conditions 34 ticks raise Data to 10.08 and reduce Parts from 10 to 8.64. The player still needs Parts. The panel updates the requirement and offers a Workshop site. This estimate covers Data production only. |
| Gate confirmation | With Parts replenished the shortcut travels to Ironworks. Reducing Data to 9 before confirmation rejects the order without charging any resource. At exact cost, one job spends 150 Scrap, 10 Parts and 10 Data. Repeated requests cannot start a second job. |
| Active order | The paid ID survives reload. At 599 seconds 05 is still active with one second left and zero waiting slots. The player does not need to earn another 10 Data. |
| At 600 seconds | Foreground completion, resume and a fresh application loading the paid save all open the gate, activate two waiting slots and advance to 06. A previously opened gate grants the same progress without a new order. |
| Return and story | The offline report comes first. First Signal and the regular clearance reaction have separate records. Reload during Iris's card keeps an unread message without replaying her card. Reload after dismissal preserves the read state. |
| Resource Independence | The panel distinguishes 187 / 1,200 Parts produced from 0 / 700 Parts and 0 / 800 Food for delivery. The second Warehouse is still missing. No automatic delivery occurs. |

The title now leaves the close button clear. To review the layout, set `AFTER_RESTORATION_REVIEW` to a local output folder before running the pilot. An optional temporary camera renders the district and live canvas at 540 × 1080. The test restores the original canvas settings after each capture. These are Editor previews. Physical-device layout and performance remain unverified.

## 3.11 Campaign completion

The ten objectives keep the prices from the [audited route](RestorationEconomy.csv). The table at the end of this document records the original study. In the Unity catalog, objective 06 adds one offline hour and 09 adds three more. After HQ5, the audited route still requires storage and workshop upgrades at 08, regional supply at 09 and the final production and delivery goals at 10.

- **Final delivery.** Warehouse 16, Workshop 15, Radio Tower 5 and 120,000 Scrap produced qualify the city. The player reviews the outstanding portion of 25,000 Parts and 6,000 Data. Only a saved completion adds 10% production, restores headquarters and opens the archive.
- **Summary.** The completion panel adds up the actual saved receipts, including partial deliveries. The full route accounts for 60 Scrap, 16,850 Food, 7,060 Water, 9,300 Data and 30,350 Parts. It counts only recorded campaign messages. A city with missing historical receipts shows only recorded payments.
- **Headquarters.** The restoration is a recorded event. The summary and Marcus's final message confirm completion. The building keeps its original artwork, lighting and level.
- **Journal.** Continue returns to play and lets Marcus's closing message use the normal card rules. Journal → Archive lists the campaign's saved messages with the latest first. Returning to the journal restores the speaker and unread filters. Reading an entry in either view updates the same record.
- **Continued play.** The objective widget retires. Buildings, work slots, inventory and upgrades remain available. Completion never triggers Prestige, a reset, a purchase or an external reward.

### Unity Editor verification

- Edit Mode runs the whole route on a fresh profile and on a schema 6 city with its first Energy Farm and Scrap Yard. Both routes check each reward, restart after the final delivery and upgrade the original Scrap Yard to level 5.
- Play Mode starts from a fixture with nine previous completions and receipts. It blocks the last save, retries through the popup, checks the final card and archive, reopens the saved city, revisits City Core and explicitly resets the test profile. Set `AFTER_RESTORATION_REVIEW` to capture the summary, closing card, journal and archive.

## 3.12 Final verification

The [Unity Editor report](RestorationVerification.md) compares two fresh cities and checks recovery of a migrated city. It records simulated time and work by objective, distinguishes resource waits from construction and lists the remaining device checks. The [CSV](RestorationComparison.csv) includes balances after delivery and measured production. The test fixture is the only place where the economic effects are disabled.

## Original pilot criteria

One current objective helps the player decide what to do in a city they can still manage freely. Completed work stays credited. Check conditions on entry to each objective so early progress counts. Elapsed time is a pacing measurement. No countdown gates the campaign.

Start with the transition from **05 Communication Network** to **06 Resource Independence** on an isolated profile. This crosses the existing jobs, payment, offline, journal and UI systems. It must work before we expand to all ten objectives.

1. With 6 of 10 Data, show the player's actual stock and a shortcut to Radio Tower. If the tower is missing, lead to construction. If production is stalled, show the limiting input or storage. Estimate time only from positive net production.
2. When the tower and HQ requirements are met and all resources are available, lead to the existing Ironworks gate confirmation. Show 150 Scrap, 10 Parts, 10 Data and the work duration from Unity data. Recheck before starting. Do not add a Workshop L5 gate condition.
3. Use the [city work scheduler](../X-Idle/Assets/Scripts/Data/Processor/ConstructionScheduler.cs). Its paid clearance takes 600 seconds under the [current configuration](../X-Idle/Assets/AssetDataBase/Resources/ConstructionBalance.asset). Show the existing work state and remaining time while active. Starting the job cannot complete the objective.
4. Credit the specific Ironworks gate once it is open, including an occupied former gate plot. Spending Data on clearance must leave the player eligible. A City Core clearance uses the same generic narrative key and cannot stand in for the gate. A migrated city with an open gate never pays again.
5. Persist the completion, queue entitlement, new objective and one pending story record together. Show the offline summary first on return. Deliver Iris's approved *First Signal* once through the existing journal and cards. Keep the ordinary clearance reaction separate, and avoid two simultaneous cards. The record and rewards survive dismissal, interruption and restart.
6. Objective 06 shows actual production and the outstanding delivery. Compare the design's 15 Parts example with the simulator's larger delivery before setting values. Never commit stock while the player is offline.

## Proposed sequence and acceptance

| Step | Work | Evidence for review |
| --- | --- | --- |
| 3.1 | Audit all ten objectives against the current Unity assets and gameplay code. Record IDs, prerequisites, limits, prices, timing and differences from RB-04. | Unity Edit Mode report with a row per objective, attainable storage, required plots, any circular dependencies, and a resource-only route or a named blocker. Use test fixtures for hypothetical effects. No live economy changes. |
| 3.2 | Define the versioned objective, condition, delivery, reward, modifier and unlock data. Add an Editor validator. | Reject duplicate IDs, loops, unknown buildings or plots, invalid resource amounts, unusable rewards and missing text. Keep reference prices configurable. |
| 3.3 | Add progress and benefit state to city checkpoints. Migrate [schema 6](../X-Idle/Assets/Scripts/Data/Persistent/SaveModel.cs). | Fresh city, established city, reset, interrupted write, retry, backup and reload. Preserve timers, queued jobs, the tutorial and both dialogue histories. No invented historical production. |
| 3.4 | Evaluate the current objective from committed city state. Count actual lifetime production online and offline. | Distinguish stock, production, level, count and permanent facts. Ignore purchases, grants, forecasts and repeated offline processing. Spending or dismantling cannot undo a completed objective. |
| 3.5 | Add explicit delivery confirmation and exactly-once completion. Reuse existing territory payments. | Handle insufficient stock, protected reserves, repeated taps, stale quotes, failure and retry. Test full and optional partial delivery. Keep payment, credit and reward in one recoverable checkpoint. |
| 3.6 | Connect shared crews and queue capacity to saved unlocks. | Verify 1 → 2 → 3 crews and 0 → 2 waiting slots across both districts. Preserve already paid jobs and deadlines. Validate prices and prerequisites on dispatch. Update HUD and tutorial when capacity changes. |
| 3.7 | Apply approved economic effects to the existing simulation and quotes. | Compare live rates, UI previews, storage, costs and offline boundaries. Document modifier order, limits, rounding and exactly-once activation. Test the baseline with all modifiers disabled. |
| 3.8 | Add a collapsible objective widget, details, cost preview and action shortcuts. | Check portrait safe areas, tutorials, selection panels, cards, map and district transitions. Distinguish campaign position from a resource counter. Explain the next action at zero output. |
| 3.9 | Connect milestones to [Living World](LivingWorldNarrative.md), the journal and offline summary. | Guaranteed story IDs independent of random draws. Check spoilers, ordering, interruption, unread status, replay and no duplicate rewards. Physical characters remain deferred. |
| 3.10 | Run the 05 → 06 pilot in Unity Play Mode. | Show the missing Data case, an unavailable tower, a rejected payment, normal and offline completion, a previously opened gate and reload at each boundary. Review the UI and Iris's line before continuing. |
| 3.11 | Complete objectives 01–10 with approved prices, effects, copy, HQ appearance and ending. | Verify a fresh profile and a migrated city, meaningful goals after HQ5, the final archive entry and continued play. No automatic Prestige, reset, purchase or external grant. |
| 3.12 | Run final Unity Editor coverage, regression and performance checks. | Publish a per-objective report, compare identical city routes with and without benefits, check pause, focus, recovery and memory, and record remaining device-only risks. No claims about retention without player data. |

## Candidate balance for the audit

The [design](https://app.notion.com/p/4457ba9153178125b3cdc4dbfd3dc823) defines the experience. The [soft launch study](https://app.notion.com/p/4457ba91531781e9b981e513df0becb1) proposes RB-04 as control. The following numbers are **experimental**. Sources in the separate Balancing Lab repo at `db925a8` include `docs/CITY_RESTORATION.md`, `progression/objectives.py`, `progression/rewards.py` and `progression/campaign.py`. The RB override removes the old 20 Data investment from 05. Read the table as the comparison baseline for 3.1.

| Objective | RB-04 checks | Separate delivery | Candidate result |
| --- | --- | --- | --- |
| 01 Emergency Power | Energy Farm L2, Scrap Yard L2 | None | +10% Energy production |
| 02 Basic Infrastructure | HQ2, Warehouse L2 | 60 Scrap | +20% capacity |
| 03 Sustainable Settlement | Greenhouse L3, Water Extractor L3, 50 Food in stock | 50 Food, 60 Water | −10% Water for recipes |
| 04 Industrial Recovery | HQ3, Workshop L5 | 150 Parts | Minimum two shared crews |
| 05 Communication Network | HQ4, Radio Tower L1 and open Ironworks Data Gate | None | Two waiting slots and auto dispatch |
| 06 Resource Independence | 1,200 Parts produced, two Warehouses | 700 Parts, 800 Food | +20 percentage points offline efficiency, capped at 100% |
| 07 District Restoration | Ironworks accessible and both paid sites open | 300 Data | −15% new building cost |
| 08 Autonomous City | HQ5, Warehouse L11, Workshop L10 | 4,500 Parts, 7,000 Water | Minimum three shared crews |
| 09 Regional Stabilization | Energy Farm L14, Greenhouse L13 | 3,000 Data, 16,000 Food | +4 hours of offline production |
| 10 Restoration Protocol | Warehouse L16, Workshop L15, Radio Tower L5, 120,000 Scrap produced | 25,000 Parts, 6,000 Data | +10% production, restored HQ, archive and closing milestone |

## Decisions to bring back after the audit

- **Crews and queue.** Unity currently starts with one shared crew and no waiting slots. Prefer RB-04 unlocks on 04, 05 and 08. Compare the third crew at 09 separately. RB-04 mentions builds and upgrades. The Unity queue also supports clearance. Recommend retaining all three types after unlock and avoiding an independent HQ crew bonus.
- **Deposits.** RB-04 defaults to full delivery. Check reachability before choosing that option. For example, [Unity's capacity rule](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs) with a Warehouse L16, a Warehouse L1 and one Workshop gives 16,920 Parts before modifiers, or 20,304 with the proposed 20% bonus. The 25,000 Parts delivery needs more capacity or partial payments even when the minimum facility requirements are met. Check room for another Workshop and the feasibility of upgrading the second Warehouse. Protect resources needed to restart production.
- **Offline and discounts.** [Offline processing](../X-Idle/Assets/Scripts/Data/Processor/UserDataProcessor.cs) currently uses the same production ticks for up to eight hours. At full efficiency the 06 bonus adds nothing. Validate a replacement before promising it. Check if 07 arrives after all plots are used. Separate a proposed 12-hour production cap from job deadlines.
- **Returning players.** Reuse confirmed plot states, existing buildings and available durable events. Decide how to credit pre-migration lifetime goals where totals were never saved. Propose starting from measured output at migration and showing this rule before any contribution.
- **Presentation and telemetry.** Approve visible copy, art, reward changes and any analytics scope separately. No live experiment, external reporting, automatic Prestige or changes to the Balancing Lab repository in 3.0.

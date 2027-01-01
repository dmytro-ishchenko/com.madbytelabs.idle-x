# Living World Narrative System

Stage 2 implementation plan for [TASK-KQWZPV](https://app.notion.com/p/4457ba91531780dd9ac2ebe291612168). Baseline `36e8394d8` on `feat/timer-ballance`. Step 2.0 records the proposed sequence only. Each numbered step below needs separate approval, a focused commit, evidence of verification and a review before the next step.

## Release scope

Complete steps 2.1–2.6, then 2.8–2.12 for launch. Step 2.7 keeps its number and moves to a post-release update. This decision supersedes the physical presence requirement in the v0.2 design. Launch dialogue and the journal work without character models, animations or scene anchors.

## Player experience

On the first visit to City Core, introduce the HQ coordinator once through a portrait card when the HUD is clear. When a crew finishes the first Energy Farm, a card shows the specialist’s portrait, name, role and response. The player can keep building, continue the tutorial or read the entry later. A second farm shares that specialist and the same set of lines. A level 2 upgrade draws from a separate set.

Shared continuity with the comics, protected prebuilt HQ, complete dossiers and full launch coverage are requirements in the [v0.2 design](https://app.notion.com/p/4447ba91531781f290d5e71ef9ef6ca8). The [roadmap](https://app.notion.com/p/4447ba91531781cba1e5cfc72696a960) and implementation details below are proposals. Narrative feedback leaves timers, crews, costs, production and rewards unchanged.

## Steps and acceptance criteria

[Step 2.1 results](NarrativeCoverage.md) and [verified gameplay keys](NarrativeCoverage.csv) establish the baseline for cast mapping and catalog validation. [Step 2.2 review](NarrativeCast.md) and the [approved launch assignments](NarrativeCast.csv) cover all 137 gameplay keys plus the HQ introduction. [Step 2.3 catalogs and validation](NarrativeCatalogs.md) track release readiness separately from role approval. Step 2.12 records approval of the English dialogue, nine role facts, cast and portraits. New story material and additional languages need separate review.

| Step | Deliverable | Verification before approval |
| --- | --- | --- |
| 2.1 | Generate a coverage report from the Unity building catalog, requirements, progression and plot transitions. List available, deferred and unresolved event keys. | Check every reachable upgrade target individually. Exclude the empty placeholder, HQ construction and demolition, district access and failed actions. Establish whether there are one or two playable clearance classes. |
| 2.2 | Review the [cast](https://app.notion.com/p/4447ba9153178102847ecb981d0e1ae7) and [17 dossiers](https://app.notion.com/p/4447ba91531781cbae5cdc60fac4a65c) against the comic chronology. Map launch speakers to buildings, HQ and clearance. | Sign off identities, biographies, portraits, facts, languages and spoiler rules. Keep draft assignments separate from approved canon. |
| 2.3 | Define versioned character, fact and localized dialogue catalogs. Build an editor validator against the 2.1 report. | Reject duplicate IDs and lines, missing portraits, sources or translations, drafts in release, invalid prerequisites and incomplete sets. Allow isolated test fixtures. |
| 2.4 | Capture immutable events for build, upgrade, dismantle, clearance and HQ introduction. Use the job ID for timed actions and a stable operation ID for each demolition. | Test free builds, promotions, rebuilds, different target levels and replay. Capture the old plot state and removed model before mutation. A preview, start, queue entry, cancellation, failed action or reset never produces a completion line. |
| 2.5 | Persist the event record with the city change. Migrate old saves and reconcile offline completions through the same path. | Test interrupted writes, retries, restart, time rollback and a chain of offline jobs. Existing cities retain progress without a flood of historical build lines. Agree on introducing the coordinator once to existing players. |
| 2.6 | Select one approved, eligible, unseen line per event using a reproducible weighted draw. Save the selected ID before display. Track reveal conditions separately from building level. | Ten eligible lines give ten different results. The eleventh event is silent. Replaying an event consumes no new line. Locked story facts never leak. Important clues have a guaranteed delivery path. |
| 2.7 | **Post-release update.** Place characters at designated buildings, restore placement on scene load and add a short arrival or idle animation. Define where each specialist goes after the last building of their type is demolished. | Reuse launch character IDs and preserve the journal and HQ introduction state. Verify one person per type across copies and districts, relocation, demolition, return, camera zoom and tap targets in City Core and Ironworks. No duplicate characters, repeated introductions or construction sounds on reload. |
| 2.8 | Present one nonblocking portrait card at a time, including the one-time HQ introduction. Defer during tutorial focus, dialogs, travel and offline reports. Keep dialogue delivery independent of the construction queue. | Verify camera and construction input, small screens, long text, simultaneous completions and manual dismissal. Review card timing and any optional sound with existing work cues. |
| 2.9 | Provide a journal with unread status, filters and explicit rereading. | Preserve deferred and interrupted entries. Send outdated reactions to history. Test a crash before, during and after presentation. A manual reread never spends another line or reveals locked content. |
| 2.10 | Play through Energy Farm and Water Extractor in a staging build. Cover construction, upgrade to L2 and demolition, HQ introduction and confirmed clearance classes. | Review 80 lines across six building events, one shared rubble event and the proposed HQ introduction, assuming ten variants per key. Verify the end-to-end experience online and offline before scaling up. |
| 2.11 | Author, review, localize and integrate the remaining launch content in batches by building and event. | Every active key has exactly ten unique approved variants per supported language with consistent IDs. Reconcile the release build with the [content matrix](https://app.notion.com/p/4447ba915317814da801e14b46224889). |
| 2.12 | Run launch checks and publish a coverage and regression report. | Edit Mode, Play Mode and mobile lifecycle checks pass. Compare identical city routes with presentation on and off. Verify save isolation, frame cost, memory and full approved coverage. Test the HQ introduction, dialogue cards and journal recovery without character models or scene anchors. |

## Step 2.4 — Event capture

Each city owns an ordered [event log](../X-Idle/Assets/Scripts/Data/Narrative/NarrativeEventLog.cs). The data layer can read committed [snapshots](../X-Idle/Assets/Scripts/Data/Narrative/NarrativeEvent.cs) through `ApplicationData.NarrativeEvents`. Recording an event never selects a line, advances a reveal or invokes HUD callbacks. The log accepts the first snapshot for each event ID and ignores replays.

| Trigger | Identity and snapshot |
| --- | --- |
| Paid work finishes, including free starter builds | Use the construction job ID and scheduled UTC deadline. Record the immutable previous and target levels from the job. Build starts on an Unlocked plot even though it is already Occupied by completion. |
| Rubble cleared | Capture the original Locked or Blocked state and plot type before the unlock. Both districts use `clear.rubble` without a building identity. |
| Successful dismantle | Allocate one operation ID after validation. Copy the old template, building type and level before the factory reuses the model. Retry the recorded snapshot with the same ID. A later removal after a rebuild is a distinct operation, even if the request object is reused. |
| First City Core entry for a new or migrated city | Record `intro.MainBuilding` once on binding an occupied HQ. Reset creates an empty log and the next City Core visit can introduce the new city. |

The current model uses the plot ID as the building instance ID. The event ID distinguishes repeated work at that site. Level zero denotes no building. The current game has one cycle. The content revision must match the dialogue asset. The live and offline paths share capture in the scheduler, with the source recorded separately.

## Step 2.5 — City checkpoints and recovery

[Save schema 3](../X-Idle/Assets/Scripts/Data/Persistent/SaveModel.cs) introduced immutable narrative snapshots with plots, buildings, jobs, resources and tutorial progress. Each snapshot carries its original ID, UTC time in milliseconds, source, district, plot, building details, levels, cycle and content version. The event key follows from the kind, building type and target level.

- On loading schemas 0–2, start with an empty log. Keep existing city progress and paid work. Completed buildings never generate retrospective events. Jobs that finish during catch-up use the same scheduler as live jobs.
- On binding an occupied HQ in City Core, save the introduction immediately. Its fixed ID prevents repeats, including while a write is pending. Leaving before this visit keeps the introduction available. Binding while paused preserves the offline interval.
- A successful checkpoint exposes new snapshots through `ApplicationData.NarrativeEvents`. A failed write keeps them pending until the next successful save. The normal retry interval is five seconds. Gameplay callbacks retain their existing timing.
- After a crash, recover the entire last valid checkpoint. A paid job still present there can finish again with its original ID and deadline. An unsaved direct action such as demolition rolls back together with its event. Offline chains retain completion order and deadlines even if the device clock moves back.
- The [loader](../X-Idle/Assets/Scripts/Data/Loader/UserDataLoader.cs) checks IDs against unfinished work and other events, validates snapshot fields and rejects timestamps beyond the checkpoint. Existing backup and temporary file recovery also cover narrative records. A newer save blocks writes even if its event format has changed.

[Scheduler tests](../X-Idle/Assets/AfterAutomationTests/ConstructionSchedulerTests.cs) and [checkpoint tests](../X-Idle/Assets/AfterAutomationTests/CheckpointTests.cs) cover migration, restart, failed writes, retries, replay, clock rollback and interrupted recovery. The log currently retains all snapshots. Measure save size and latency on long-running profiles before launch.

## Step 2.6 — Dialogue selection and story progress

[DialogueSelector](../X-Idle/Assets/Scripts/Data/Narrative/DialogueSelector.cs) uses the exact event key, including the target upgrade level. It checks approval, speaker knowledge, prerequisites, story stage and translations in all configured locales. It orders eligible IDs using ordinal comparison. The profile seed and immutable event ID determine the weighted draw. Moving an entry in the Inspector has no effect.

[DialogueProgress](../X-Idle/Assets/Scripts/Data/Narrative/DialogueProgress.cs) records one outcome per processed event. A reservation immediately excludes the line from later draws in the same offline batch. Ten available alternatives produce ten distinct reservations. An exhausted pool stays silent. A gated event stays silent even after a later unlock. A new event can use newly eligible lines.

Save schema 4 keeps the profile seed, ordered decisions, confirmed IDs, flags and stage with the city. A schema 3 city retains its original events and starts with no prior selections. Older saves follow the existing city migration. The selector waits when the entire pack is missing, empty, incompatible or has no approved usable lines. Once a compatible pack is active, an absent key receives a gated result. Historical event revisions never draw from a different pack.

- `ApplicationData.PendingDialogue` exposes only committed reservations in order. A failed write keeps the new selection private for the next retry.
- `IDialogueFeed.Confirm` confirms a committed line and applies its grants once. Only actual presentation can satisfy a required dialogue ID.
- `AdvanceStory(stage, flags)` accepts forward progress and declared external flags from the main story. Building levels have no effect on the stage. Each eligible `story.clue` gets a separate reservation without waiting for another city event. See [catalog rules](NarrativeCatalogs.md) for authoring constraints.

The [Edit Mode fixtures](../X-Idle/Assets/AfterAutomationTests/NarrativeCatalogTests.cs) supply temporary lines and portraits. No production lines, plot milestones or HUD cards are included in this step.

## Step 2.8 — District dialogue cards

The [presenter](../X-Idle/Assets/Scripts/UI/Controller/DialoguePresenter.cs) binds to the shared UI scene at district entry. The [card](../X-Idle/Assets/Scripts/UI/Controller/DialogueCardView.cs) uses the existing Safe Area, tutorial frame, popup artwork and TextMesh Pro fonts. It sits at the bottom, occupies at most a quarter of the safe height, and leaves controls outside its graphics available. The portrait sits in front of the panel. A short line gets a shallower panel.

- The panel enters in 0.30 seconds and the portrait slides in from the left in 0.35 seconds. A quiet copy of the existing opening cue plays once at 22% gain with the effects volume. No voice track is needed.
- The entire line appears together. The nine-second reading interval begins at full visibility. Tap the card to hold or resume it. The cross dismisses it. The exit lasts 0.25 seconds.
- Show district events only in their district. Prioritize story clues and the HQ introduction. Wait for the relevant site’s completion effect, including demolition and clearance. The map, menus, popups, offline report, travel, camera visits and application pause suppress cards. Temporary interruptions freeze the timer.
- A tutorial hint closes the current card immediately. The message stays unread in the journal and never resumes automatically. Queued cards wait until the hint clears.
- Separate consecutive cards by 1.5 seconds. After three, preserve excess reservations in the unread inbox for step 2.9. Other districts keep their place. Construction timers, payments and crew availability stay independent.

Save schema 5 adds an inbox of line IDs. Before revealing a card, checkpoint it in the inbox. A failed write defers display. An interrupted reveal stays unread without granting flags or repeating automatically on restart. Confirmation after the first fully visible frame moves the ID to presented and applies grants. Schema 4 reservations migrate with an empty inbox.

### Trying the card in Unity

In Editor Play Mode the [staged catalog](../X-Idle/Assets/Resources/Narrative/Dialogue.asset) uses the [nine Synty portraits](../X-Idle/Assets/AssetDataBase/Narrative/Portraits) and the normal city journal. Enter City Core and let tutorial focus clear or skip it. Complete an Energy Farm to see Tessa. See [step 2.11](#step-211--english-launch-dialogue) for the full set.

The [Play Mode tests](../X-Idle/Assets/AfterAutomationTests/PlayMode/FreshCityRouteTests.cs) cover the tutorial, UI input, short and long text, temporary interruptions, manual and automatic dismissal, and overflow after three cards.

## Step 2.9 — Dialogue journal

Tap the **envelope** beside the menu button on the map or in a district to open the journal. A round gold badge on the envelope shows the unread count up to **99+**. It disappears when all messages have been read. Browse four entries per page, newest first, or combine **All speakers** and **Unread** to filter by a character you have already met. Open a message for its original text, portrait, role and event context. The detail stays open until dismissed.

- Eligible new cards appear automatically in the relevant district. Journal filters affect only the list.
- A later completion or demolition on a plot sends its earlier reactions to history, including when the later event has no eligible line. The HQ introduction remains independent.
- Browsing the list leaves messages unread. Finishing or dismissing a HUD card marks it read. Closing the game during the nine-second display keeps it unread without another automatic presentation. Opening the full entry for a frame acknowledges the original line. Only the first presentation of a matching approved line can grant its flags. Rereading never draws another line.
- Schema 6 saves read IDs and the selected speaker and text with the city checkpoint. Schemas 4 and 5 treat previously confirmed lines as read. Earlier schema 6 preferences are ignored. Archived messages stay in history. Older reservations acquire their text when the matching catalog is available. Saved copy remains readable after retirement, even without a portrait. A full profile reset clears the journal.

[Edit Mode tests](../X-Idle/Assets/AfterAutomationTests/NarrativeCatalogTests.cs) cover recovery, save migration and stale events. [Play Mode tests](../X-Idle/Assets/AfterAutomationTests/PlayMode/FreshCityRouteTests.cs) exercise the menu, filters, pending cards, reading, paging and badge with the isolated preview.

## Step 2.10 — Pilot for editorial review

The [English pilot](NarrativePilot.tsv) contains 80 drafts. Review each row by its stable line ID. The first variant keeps the original preview ID and copy. Other variants use suffixes `.02` through `.10`. Reordering the rows does not change their IDs. The pilot has no personal reveals, prerequisite flags or gameplay grants.

| Speaker | Event keys | Variants |
| --- | --- | ---: |
| [Marcus](https://app.notion.com/p/4447ba91531781a0903ce393fc9e57ab) | `intro.MainBuilding` | 10 |
| [Tessa](https://app.notion.com/p/4447ba915317810eb1ccdfe5683e8054) | `build.EnergyFarm`, `upgrade.EnergyFarm.2`, `dismantle.EnergyFarm` | 30 |
| [Elias](https://app.notion.com/p/4447ba915317815aa0e6cdaa437bae87) | `build.WaterExtractor`, `upgrade.WaterExtractor.2`, `dismantle.WaterExtractor` | 30 |
| [Viktor](https://app.notion.com/p/4447ba91531781e49d09f12c79465972) | `clear.rubble` shared by City Core and Ironworks | 10 |

### Run the pilot

Use **Tools → A.F.T.E.R. → Narrative → Build Windows pilot** with Windows selected in Unity. The [builder](../X-Idle/Assets/Editor/Narrative/NarrativePilotBuild.cs) checks the eight pools against the cast manifest and writes a Windows x64 development player to a fresh folder under `X-Idle/Builds`. To choose another empty folder set `AFTER_PILOT_OUTPUT`. Keep the data folder beside `AfterPilot.exe`. Only this build uses the `AFTER_NARRATIVE_PILOT` define and copies the TSV and temporary atlas into the output. Its saves live in `NarrativePilot/UserData` under the player data directory. The in-memory approval status allows the preview to exercise the real selector. The authoring catalogs and release validation remain independent.

Enter City Core and finish or skip the tutorial to see Marcus introduce himself once. Complete each site, upgrade to level 2 and dismantle. Water Extractor requires HQ level 2. Clear rubble when the site requirements are met. Reopen Journal to see the original event context. A fresh profile sees only one HQ variant and can clear at most two sites.

### Verification

- Edit Mode validates all eight pools and simulates eleven occurrences of each repeatable key, restoring the ledger after five. Ten selections are unique and the eleventh is silent.
- Play Mode runs the eight events in City Core twice using an isolated, funded test profile. One route advances the foreground clock. The other pauses during timed work, advances the offline clock and checks that the report appears before the card. Both verify the speaker, portrait, text fit, journal and restored ledger. Demolition is always a player action.
- Check the drafts and temporary portraits before approving further writing. This pilot leaves final art, shipping locales and the remaining event sets open.

## Step 2.11 — English launch dialogue

[Dialogue.asset](../X-Idle/Assets/AssetDataBase/Narrative/Dialogue.asset) holds the working English copy for the [launch matrix](https://app.notion.com/p/4447ba915317814da801e14b46224889). Each slot has a stable ID, event key, speaker, category, dossier URL and English translation. The [writing guide](https://app.notion.com/p/4447ba91531781eea4bccc4ba3f0ee6f) informs the voices, maintenance details, humor and attributed rumors. Personal observations avoid unconfirmed backstories. No entry unlocks a fact or changes the economy.

| Speaker | Subject | Introduction | Build | Upgrade | Dismantle | Clearance | Total |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Marcus | Main Building | 10 | 0 | 40 | 0 | 0 | 50 |
| Nora | Warehouse | 0 | 10 | 190 | 10 | 0 | 210 |
| Tessa | Energy Farm | 0 | 10 | 190 | 10 | 0 | 210 |
| Ruth | Greenhouse | 0 | 10 | 190 | 10 | 0 | 210 |
| Iris | Radio Tower | 0 | 10 | 40 | 10 | 0 | 60 |
| Mara | Scrap Yard | 0 | 10 | 190 | 10 | 0 | 210 |
| Elias | Water Extractor | 0 | 10 | 190 | 10 | 0 | 210 |
| Arthur | Workshop | 0 | 10 | 190 | 10 | 0 | 210 |
| Viktor | Rubble in both districts | 0 | 0 | 0 | 0 | 10 | 10 |
| **Total** | **138 pools** | **10** | **70** | **1,220** | **70** | **10** | **1,380** |

The 80 pilot slots have been edited for the launch catalog, including conditional wording about power and water. The original pilot stays reproducible. The other 1,300 lines cover 130 additional pools. Both playable clearance sites use `clear.rubble`. Radiation access has no verified completion event. The protected headquarters has a one-time introduction and four upgrade pools.

**Review in Unity.** Open the authoring asset to inspect a line by its stable ID, such as `dlg.warehouse.upgrade.l12.003`. Run Play Mode to read the approved cards or tap the envelope next to the menu. Isolated preview tests use the original preview IDs and their separate ledger. Older journal entries retain their saved text. The pilot fixture stays separate.

**Publication.** The only configured locale is `en`. Keep the same line IDs when adding translations. All 1,380 lines, nine characters and nine role facts are `Approved`. The [release validator](NarrativeCatalogs.md) checks the working catalog before staging. Preview history remains separate from the normal profile.

**Unity coverage.** Edit Mode compares IDs, assignments and all ten slots per key against the verified manifest. It checks exhaustion and restart across every Energy Farm target level. Play Mode lays out the full set in the actual dialogue card and checks text, role and display name. Existing tests cover the pilot, interruption, burst limit and journal.

## Cast portraits

The [nine portrait models](../X-Idle/Assets/Editor/Narrative/PortraitModels) use Synty Polygon Apocalypse bodies with Apocalypse and Military accessories. Each prefab stores the pose, head proportions and attachments. These are editor assets for still renders. No character is spawned in the city. The isolated 80-line pilot retains its original test atlas.

Edit the prefabs and the [portrait profiles](../X-Idle/Assets/Editor/Narrative/CastPortraits.cs) together. Profiles control camera framing, hair and clothing colours, face details and accessory tints by renderer name. Colours apply during capture. The prefab inspector displays the original Synty materials. Use **Tools → A.F.T.E.R. → Narrative → Render cast portraits** in a graphics-enabled Unity Editor to regenerate all nine transparent 384 × 384 sprites and refresh the character references. The card and journal share the same sprite. Rendering leaves approval flags unchanged.

## Step 2.12 — Launch checks

See the [Unity Editor regression report](NarrativeLaunchChecks.md) and [coverage by event and speaker](NarrativeLaunchCoverage.csv). The checks use the approved snapshot, including the one-time HQ introduction. Physical presence in districts stays deferred to step 2.7 after release.

## Integration points and estimates

- [ConstructionScheduler](../X-Idle/Assets/Scripts/Data/Processor/ConstructionScheduler.cs) applies clearance before publishing the job. [UserDataProcessor](../X-Idle/Assets/Scripts/Data/Processor/UserDataProcessor.cs) drains job changes while simulating offline time. Both paths record events before the city checkpoint. A live HUD subscription alone misses offline changes.
- [ApplicationData](../X-Idle/Assets/Scripts/Data/ApplicationData.cs) publishes work changes after a save attempt, including when a retry is needed. The narrative log withholds pending events until the save succeeds, including direct demolition.
- [CityTutorial](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorial.cs) owns tutorial focus. Coordinate display with it and existing popups. Narrative delivery never consumes a crew or a waiting slot.
- Step 2.1 verified 137 gameplay keys across the two accessible districts. Add the proposed one-time HQ introduction for 138 launch sets, or 1,380 lines per language at ten variants each. Both playable clearance sites share one rubble key.

## Follow-up scope

Keep profile identifiers and the journal compatible with a future Prestige adapter. Treat a full profile reset separately. Consent-based measurement, additional story arcs and authoring automation follow the [technical design](https://app.notion.com/p/4447ba91531781ab9f38d1494f78f7c6) and separate approvals. Restoration Protocol and its rewards remain stage 3.

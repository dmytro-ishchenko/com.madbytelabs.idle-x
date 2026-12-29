# Step 2.12 — Living World Narrative release checks

Unity 6000.7.0f1 • English • `feat/world-living-narrative-system` • 29 December 2026

## Result

**All 319 checks passed in Unity Editor.** The approved [runtime catalog](../X-Idle/Assets/Resources/Narrative/Dialogue.asset) covers every launch event. Device lifecycle, mobile performance and player packaging remain unverified. No build was produced.

| Unity suite | Passed | Failed | Scope |
| --- | ---: | ---: | --- |
| Edit Mode | 277 | 0 | Catalog, city, queue, recovery, selection and scene wiring |
| Explicit Edit Mode parity test | 1 | 0 | Existing `unity-mvp-tuning-candidate-03` fixture, 3,617 comparisons |
| Play Mode | 41 | 0 | 31 city routes and UI tests, six audio tests and four hybrid scene tests |

The default Edit Mode run lists the explicit parity case as skipped. Running it separately with the existing vector fixture produced zero maximum absolute stock difference. The two Edit Mode rows count each test once.

## Catalog approval

The nine speakers, their portraits, nine role facts and 1,380 English lines are approved. The [Unity audit](NarrativeLaunchCoverage.csv) reports zero issues. Every event has ten distinct approved and initially eligible variants. The hero models stay in Editor assets. Only portrait sprites are used for dialogue in the city and journal. Scene presence remains deferred to step 2.7.

| Action | Keys | Approved lines |
| --- | ---: | ---: |
| Headquarters introduction | 1 | 10 |
| Build | 7 | 70 |
| Upgrade by target level | 122 | 1,220 |
| Dismantle | 7 | 70 |
| Clear rubble in either district | 1 | 10 |
| **Total** | **138** | **1,380** |

The [catalog tests](../X-Idle/Assets/AfterAutomationTests/NarrativeCatalogTests.cs) compare the staged records with their sources and the [gameplay manifest](NarrativeCoverage.csv). For each of the 137 repeatable event keys, the test creates five synthetic completions, restores the saved state, and continues to eleven. The first ten draws use all ten IDs. The eleventh is exhausted. This checks selection independently of how often an event is reachable in a single city. The HQ introduction has its own once-per-profile check. Play Mode renders every staged line and checks the correct portrait, name, role and body text fit.

## Regression evidence

- **Economy and construction.** [Checkpoint tests](../X-Idle/Assets/AfterAutomationTests/CheckpointTests.cs) replay one route on three independent profiles with no content, journal only, and cards acknowledged through the feed. These are test modes. The game has no notification toggle. The fixture uses one crew, one waiting slot, three-second jobs and controlled scrap. Ten checkpoints match for resource stocks, capacity, production, consumption, offers, prerequisites, plots, building states, deadlines and district access. The route queues a second Energy Farm, cancels it, queues it again, promotes it, resumes after 63 seconds, restarts mid-upgrade, dismantles and rebuilds. Additional tests cover default timers, paid clearance and offline queue completion.
- **Restart and journal.** A fresh session opens the last saved HQ checkpoint without a graceful quit. An unshown reservation can still appear. A recorded intent without confirmation stays unread in history. A confirmed card remains unread until dismissal or explicit reading. A dismissed card stays read. Reopening the entry consumes no additional line. Preview and normal read IDs stay separate in the same city. Another profile starts with its own seed and unread introduction.
- **Pause and focus.** [Play Mode](../X-Idle/Assets/AfterAutomationTests/PlayMode/FreshCityRouteTests.cs) suspends a visible Marcus card, restores focus while still paused, then resumes after two simulated seconds. The offline report has priority. Closing it restores the same message and portrait. The initial test waited for an empty screen while the report was open. The corrected test verifies the report and dismisses it before checking the card. No game timing was changed.
- **Interaction.** The suite covers tutorial focus, manual hold and dismissal, nine-second reading, the three-card burst limit, unread overflow, journal filtering, rebuilding, travel between districts and sound. The pilot fixture still tests both foreground and offline routes. The staged pack drives the live introduction and the full text fit check.

## Performance sample

The Editor measured 240 calls to `DialoguePresenter.Tick` per run while the HQ card was visible. Unity reported 10,625,184 bytes (10.13 MiB) across nine portrait textures in both runs.

| Run | Mean CPU time per call | Managed allocation on the calling thread across 240 calls |
| --- | ---: | ---: |
| Isolated pause and resume | 48.695 µs | 0 bytes |
| Final Play Mode suite | 39.025 µs | 0 bytes |

The timing measures only the presenter's CPU update during steady reading. Layout, checkpoint writes, rendering, total frame time and GPU work fall outside the sample. The texture number is Unity's Editor memory estimate. No device budget was supplied. Use a device profile before making mobile frame-rate or memory claims.

## Reproduction

Use [Validate release and Stage approved catalog](NarrativeCatalogs.md#working-in-unity) after approved changes. Staging refreshes a separate copy with embedded cast and facts. The PNGs are shared. Run the complete Edit Mode and Play Mode suites in Unity Test Runner. For the explicit parity test, supply the existing fixture path in `AFTER_ECONOMY_PARITY_VECTORS` and run `EconomySimulatorParityTests.ForegroundTicksAndTransactionsMatchSimulator`. The Play Mode test `DialogueLaunchResumesTheSameCardAndMeasuresSteadyUpdates` writes a `NARRATIVE_QA` line to the Editor log.

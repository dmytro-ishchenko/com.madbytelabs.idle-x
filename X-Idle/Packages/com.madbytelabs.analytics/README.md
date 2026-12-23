# MadByteLabs Analytics

The package provides a shared analytics API for Unity and initializes GameAnalytics and Firebase Crashlytics on Android and iOS. AFTER defines its game-specific events in its own assemblies.

Create or edit the Analytics Settings asset at `Assets/Resources/AnalyticsSettings.asset`. Enable Editor logging to inspect event names and values locally. Use separate test projects for device development traffic when enabling development build events.

## GameAnalytics

Configure the Android and iOS games in the GameAnalytics SDK settings under Window > GameAnalytics. Use the corresponding platform game and secret keys. Enable GameAnalytics in Analytics Settings after registration.

The bootstrap registers the game's resource currencies and item types before initialization. Session metrics are collected by the SDK. The advertising ID is disabled.

## Firebase Crashlytics

Register the Android and iOS application identifiers in Firebase, download `google-services.json` and `GoogleService-Info.plist` and place them under Assets. Enable Crashlytics in Analytics Settings and verify the Android and iOS device builds. Firebase's native collection behavior follows its platform configuration. The Analytics Settings flag controls the package's managed initialization.

Upload Android native symbols for release builds, and verify the iOS symbol upload during the Xcode build. See [Crashlytics setup for Unity](https://firebase.google.com/docs/crashlytics/unity/get-started).

## AFTER events

The connected GameAnalytics games are [Android](https://tool.gameanalytics.com/game/369554/overview) and [iOS](https://tool.gameanalytics.com/game/369553/overview). Firebase project `after-inception` contains both apps registered as `com.madbytelabs.after.inception`. Keep development build event submission disabled except during intentional verification.

- `screen:entered:<scene>` records navigation after loading and binding the destination.
- `tutorial:step:<step>`, `tutorial:completed`, and `tutorial:skipped` follow tutorial progress.
- `building:<action>:<district>:<building>:L<level>` records accepted construction and upgrade requests and completion.
- `plot:unlocked:<district>` records successful paid plot unlocks.
- `transaction:rejected:<action>` counts rejected requests, once per attempted transaction.
- `transaction:rejection_reason:<action>:<reason>:<building>` records the first condition that rejects a construction or upgrade request. The building is `UnknownBuilding` when its type cannot be determined.
- `transaction:shortage:<action>:<building>:<resource>` records the missing units of each insufficient resource. `transaction:requirement:<action>:<building>:<requiredBuilding>` records the number of missing prerequisite levels.
- `transaction:blocked_reason:<action>:<reason>:<building>`, `transaction:blocked_shortage:<action>:<building>:<resource>` and `transaction:blocked_requirement:<action>:<building>:<requiredBuilding>` record the same details when a player selects unavailable construction or opens unavailable upgrade information. They are emitted on interaction, and not on periodic resource refreshes.
- `progress:new_game` and `progress:reset` record saving and resetting city progress.
- `offline:return_seconds` records absence duration, and `offline:simulated_seconds` records the simulated portion.
- Resource events record actual positive and negative amounts for building transactions, foreground production and offline production. Foreground totals are sent every 60 production ticks or at lifecycle transitions.
- `economy:storage_limited:<itemType>:<resource>` and `economy:input_limited:<itemType>:<resource>` report potential production lost to those constraints.

Navigation, construction, tutorial and plot milestone numeric values are application uptime in seconds at the time of the event.

# Step 2.3 — Narrative catalogs

The [dialogue asset](../X-Idle/Assets/AssetDataBase/Narrative/Dialogue.asset) links the [cast](../X-Idle/Assets/AssetDataBase/Narrative/Characters.asset) and [facts](../X-Idle/Assets/AssetDataBase/Narrative/Facts.asset). The three authoring assets live outside Resources. The Editor can load them for selection tests. They contain nine launch speakers, nine sourced role notes and [1,380 English lines in review](LivingWorldNarrative.md#step-211--english-launch-dialogue). The card and journal use the [cast portraits](LivingWorldNarrative.md#cast-portraits) assigned in the character catalog. No review content is exported automatically.

## Working in Unity

1. Open the three assets under `Assets/AssetDataBase/Narrative` in the Inspector. The dialogue asset defines the supported locales. Only `en` is configured for authoring. Confirm shipping languages before content sign-off.
2. Run **Tools → A.F.T.E.R. → Narrative → Audit catalogs**. Review `Library/NarrativeCatalogCoverage.csv` for counts by event and `Library/NarrativeCatalogIssues.txt` for individual issues. The audit tolerates work in progress and makes no asset edits.
3. Run **Validate release** in the same menu to enforce the checks. The command throws a build failure on invalid data. This is an explicit validation step. Ordinary builds do not require unfinished narrative content.

The release check can also run from the repository root in CI.

```sh
unity run X-Idle -- -nographics -executeMethod After.Narrative.Editor.NarrativeCatalogAudit.ValidateRelease
```

For the step 2.11 review snapshot the audit reports 1,380 lines in review, 138 pools awaiting approval, nine missing portraits and 18 draft cast and fact records. The Editor can preview the text while the release check keeps publication blocked.

## Content contract

- **Versioning.** All assets use the supported schema and the same positive content revision. Advance the revision together when publishing an updated pack. This version is separate from the save schema. Preserve existing IDs across translations and reordering. Move retired IDs to the corresponding catalog’s `RetiredIds` list so validation rejects reuse. The journal retains the original text of past messages.
- **Cast.** The [step 2.2 assignments](NarrativeCast.csv) determine the speaker for each [step 2.1 event](NarrativeCoverage.csv) and `intro.MainBuilding`. Only the nine approved assignments are active. A role assignment alone does not approve a portrait, localized name or biographical text. Each character requires a sprite and names and roles for every configured locale. Existing comic IDs are optional unique cross-references.
- **Facts.** Provide a summary, knowledge owners in `KnownBy`, a minimum reveal stage and any prerequisite fact IDs or flags. `RequiredFactIds` describe prior facts that must also be available. Use an explicit story flag when an actual prior reveal is required. A referenced fact must be known by the speaker. The line cannot precede the fact’s stage.
- **Dialogue.** Set a stable ID that doubles as the localization key, exact event key, speaker, category, positive weight and translations. Add `SourceFactIds` for factual claims. A line may depend on a previous line or a story flag. Optional dialogue can grant its own flags. The main story owns `ExternalFlags` and optional lines cannot grant them.
- **Approval.** Every entry requires a source URL. The release check accepts Approved and Published. Draft and InReview fail even if a set also contains ten approved alternatives. Test fixtures are created only in memory and use the same rules.

## Selection and mandatory clues

For player builds, stage the approved dialogue pack at `Resources/Narrative/Dialogue.asset` with references to its matching cast and facts. The Editor falls back to the authoring path when the staged pack is absent. Run the release check on the authoring data before staging. Keep draft assets out of the player. An empty catalog leaves city events unprocessed.

Use the special event key `story.clue` for a mandatory line. Assign an approved speaker, a unique ID, translations and at least one flag declared in `ExternalFlags`. Set its minimum stage and gate every source fact appropriately. All required flags, including prerequisites inherited through facts, must come from the main story. A required dialogue ID or a dependency on a random grant fails validation. Each eligible clue is reserved once independently of gameplay draws. These additional records do not count toward any of the 138 sets.

## Reading the report

Each of the 138 keys needs exactly ten distinct approved lines with one nonblank text per locale. A translation shares its ID with the other languages. Exact duplicates after Unicode normalization, case folding and whitespace collapse fail across all sets within the same language. Review paraphrases, semantic accuracy, reference art and source credibility separately.

The report separates authored records, approval status and opening eligibility. Counts alone cannot certify a release. The issues file includes invalid IDs, missing references, translations, portraits, incorrect speakers and dependency errors. The first eligibility pass assumes Recovery, no flags and no prior dialogue. Each set needs at least one opening option. The second pass allows later stages and external flags, then follows facts, lines and grants until no more entries become reachable. This catches circular dependencies without assuming a mandatory story clue will come from a random line. It does not simulate event frequency, mutually exclusive choices or actual delivery on a player profile.

[Editor tests](../X-Idle/Assets/AfterAutomationTests/NarrativeCatalogTests.cs) exercise a small fixture and all 1,380 IDs in two languages. Run them with `unity test X-Idle --mode EditMode --filter NarrativeCatalogTests`. See [step 2.6](LivingWorldNarrative.md#step-26--dialogue-selection-and-story-progress) for selection, replay and save behavior.
